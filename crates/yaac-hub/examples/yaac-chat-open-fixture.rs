//! A real attach server backed solely by a disposable, deterministic transcript cache.

use serde_json::{Value, json};
use std::io::Write;
use std::net::{IpAddr, SocketAddr};
use std::sync::Arc;
use std::time::{Duration, Instant};
use yaac_hub::{DefaultConnectors, HubConfig, HubPaths};
use yaac_hub::cache::{Cache, LiveState};
use yaac_hub::client::HubClient;
use yaac_hub::protocol::{StatusResult, TailscaleAttach, names};
use yaac_hub::settings::Settings;
use yaac_hub::tailnet::{Tailnet, ThisNode};
use yaac_protocol::{Epoch, Item, JournalPosition, Seq, TargetId, ThreadId, ThreadSummary};
use yaac_transport::{BoxFuture, LocalConfig};

const BUILD: &str = concat!(env!("CARGO_PKG_VERSION"), "+91087");
const LOGIN: &str = "isolated-fixture";
const TARGET: &str = "chat-open-fixture";
const THREAD: &str = "chat-open-long";
const WAIT: Duration = Duration::from_secs(10);

struct FixturePeer {
    bind: IpAddr,
    guest: IpAddr,
    local: IpAddr,
}

impl Tailnet for FixturePeer {
    fn this_node(&self) -> BoxFuture<'static, Result<ThisNode, String>> {
        let bind = self.bind;
        Box::pin(async move { Ok(ThisNode { addresses: vec![bind], login: LOGIN.into() }) })
    }

    fn login_of(&self, peer: IpAddr) -> BoxFuture<'static, Result<String, String>> {
        let allowed = peer == self.guest || peer == self.local;
        Box::pin(async move {
            if allowed { Ok(LOGIN.into()) } else { Err("Not the fixture peer".into()) }
        })
    }
}

fn append(items: &mut Vec<Item>, id: String, turn: &str, body: Value) {
    let mut item = json!({ "id": id, "turnId": turn, "status": "completed" });
    item.as_object_mut().unwrap().extend(body.as_object().unwrap().clone());
    items.push(serde_json::from_value(item).expect("fixture item"));
}

fn messages(items: &mut Vec<Item>, turn: &str, reply: &str, tools: usize) {
    append(items, format!("{turn}-prompt"), turn, json!({
        "kind": "userMessage", "parts": [{"type":"text", "text": format!("Check the synthetic fixture for {turn}.")}],
    }));
    let output = "Synthetic output for transport and paging.\n".repeat(195);
    for n in 0..tools {
        append(items, format!("{turn}-tool-{n}"), turn, json!({
            "kind": "toolCall", "tool": "other", "title": "Synthetic tool", "output": output,
        }));
    }
    append(items, reply.to_owned(), turn, json!({
        "kind": "agentMessage", "text": "The synthetic report is ready. All fixture steps passed.",
    }));
}

fn seed(paths: &HubPaths) {
    for dir in [&paths.config_dir, &paths.data_dir, &paths.runtime_dir] {
        yaac_hub::paths::ensure_private_dir(dir).unwrap();
    }
    let mut settings = Settings::first_run(false, false);
    settings.hub.tailscale_attach = true;
    settings.targets.push(serde_json::from_value(json!({
        "id": TARGET, "name": "Synthetic fixture", "transport": {"kind":"local"}, "enabled": false,
    })).unwrap());
    settings.save(&paths.settings_file()).unwrap();
    let summary: ThreadSummary = serde_json::from_value(json!({
        "id": THREAD, "instance": "fixture-provider", "title": "Synthetic chat-open fixture",
        "cwd": "/synthetic", "state": "idle", "control": "free", "originKind": "yaac",
        "createdAt":"2026-01-01T00:00:00Z", "updatedAt":"2026-01-01T00:00:00Z",
    })).expect("fixture thread summary");
    let mut items = Vec::new();
    for n in 0..256 {
        messages(&mut items, &format!("old-{n}"), &format!("reply-{n}"), 0);
    }
    messages(&mut items, "large", "large-reply", 72);
    for n in 0..7 {
        messages(&mut items, &format!("recent-{n}"), &format!("recent-reply-{n}"), 0);
    }
    append(&mut items, "profile-code-prompt".into(), "profile-code", json!({
        "kind":"userMessage", "parts":[{"type":"text", "text":"Check a small synthetic example."}],
    }));
    append(&mut items, "profile-tool".into(), "profile-code", json!({
        "kind":"toolCall", "tool":"command", "title":"Checked synthetic output", "output":"done",
    }));
    let fence = "`".repeat(3);
    append(&mut items, "profile-code-reply".into(), "profile-code", json!({
        "kind":"agentMessage",
        "text":format!("The fixture produced the following output.\n\n{fence}rust\nlet fixture = 1;\nprintln!(\"{{fixture}}\");\n{fence}"),
    }));
    append(&mut items, "newest-prompt".into(), "newest", json!({
        "kind":"userMessage", "parts":[{"type":"text", "text":"The synthetic report is ready. All fixture steps passed."}],
    }));
    append(&mut items, "chat-open-newest-reply".into(), "newest", json!({
        "kind":"agentMessage", "text":"The synthetic report is ready. All fixture steps passed.",
    }));
    let target = TargetId::new(TARGET);
    let mut cache = Cache::open(&paths.cache_file()).unwrap();
    cache.apply_index(&target, &[summary], &[], &"fixture-index".into(), true).unwrap();
    cache.replace_thread(&target, &ThreadId::new(THREAD), &items,
        JournalPosition { epoch: Epoch(1), seq: Seq(items.len() as u64) }, &LiveState::default()).unwrap();
}

fn fixture_port(ip: IpAddr) -> u16 {
    // Ask the kernel for an ephemeral port without listening. If it chooses
    // the product's well-known port, this fixture never opens a listener there.
    loop {
        let socket = socket2::Socket::new(socket2::Domain::IPV4, socket2::Type::STREAM, None).unwrap();
        socket.bind(&SocketAddr::new(ip, 0).into()).unwrap();
        let port = socket.local_addr().unwrap().as_socket().unwrap().port();
        if port != yaac_hub::tailnet::TAILSCALE_ATTACH_PORT {
            return port;
        }
    }
}

fn main() {
    let args: Vec<_> = std::env::args().collect();
    assert_eq!(args.len(), 4, "usage: yaac-chat-open-fixture BIND_IP GUEST_PEER_IP LOCAL_PEER_IP");
    let bind: IpAddr = args[1].parse().expect("numeric fixture bind IP");
    let guest: IpAddr = args[2].parse().expect("numeric fixture guest IP");
    let local: IpAddr = args[3].parse().expect("numeric fixture local IP");
    assert_eq!(bind, local, "local client source is the fixture bind IP");
    assert!(matches!(bind, IpAddr::V4(ip) if ip.is_private() || ip.is_loopback()));
    let root = tempfile::tempdir().unwrap();
    let paths = HubPaths::under(root.path());
    seed(&paths);
    let socket = paths.socket();
    let local_config = LocalConfig::from_lookup(root.path(), |_| None);
    let mut config = HubConfig::new(BUILD, paths, Arc::new(DefaultConnectors { local: local_config, wsl: Default::default() }));
    config.seed_local_target = false;
    config.handle_signals = false;
    config.tailscale_port = fixture_port(bind);
    config.tailnet = Arc::new(FixturePeer { bind, guest, local });
    let hub = std::thread::spawn(move || yaac_hub::run_hub(config));
    let deadline = Instant::now() + WAIT;
    let client = loop {
        if let Ok(client) = HubClient::connect(&socket) { break client; }
        assert!(Instant::now() < deadline && !hub.is_finished(), "fixture hub did not start");
        std::thread::sleep(Duration::from_millis(10));
    };
    client.request_blocking(yaac_protocol::attach::names::HELLO, json!({ "build": BUILD }), WAIT).unwrap();
    let endpoint = loop {
        let response = client.request_blocking(names::STATUS, json!({}), WAIT).unwrap();
        let status: StatusResult = serde_json::from_value(response).unwrap();
        if let TailscaleAttach::Listening { addresses, .. } = status.tailscale {
            let addr: SocketAddr = addresses[0].parse().unwrap();
            assert_eq!(addr.ip(), bind);
            assert_ne!(addr.port(), yaac_hub::tailnet::TAILSCALE_ATTACH_PORT);
            break addr;
        }
        assert!(Instant::now() < deadline, "fixture listener did not start");
        std::thread::sleep(Duration::from_millis(20));
    };
    println!("{}", json!({ "endpoint": endpoint.to_string() }));
    std::io::stdout().flush().unwrap();
    // The launcher closes the pipe for a clean stop and imposes an external deadline.
    let mut input = String::new();
    let _ = std::io::stdin().read_line(&mut input);
    client.request_blocking(yaac_protocol::attach::names::SHUTDOWN, json!({}), WAIT).unwrap();
    hub.join().unwrap().unwrap();
}

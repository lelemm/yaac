//! Runs on the hub host. All target preparation is routed through the live YAAC hub.
use crate::{attach::AttachConfig, updater};
use serde_json::{Value, json};
use std::{
    fs,
    path::{Path, PathBuf},
    process::Command,
    time::{Duration, Instant},
};
use yaac_hub::{HubPaths, client::HubClient};
use yaac_protocol::attach::names;

type Result<T> = std::result::Result<T, String>;
#[cfg(windows)]
fn output(cmd: &mut Command) -> Result<String> {
    // A detached Windows service can inherit the launcher's output handles. Read the
    // child's output at process exit without waiting for the service to close a pipe.
    use std::io::{Read, Seek};
    let mut capture = || -> std::io::Result<_> {
        let mut stdout = tempfile::tempfile()?;
        let mut stderr = tempfile::tempfile()?;
        let status = cmd
            .stdout(stdout.try_clone()?)
            .stderr(stderr.try_clone()?)
            .status()?;
        let file = if status.success() {
            &mut stdout
        } else {
            &mut stderr
        };
        file.rewind()?;
        let mut bytes = Vec::new();
        file.take(16 * 1024 * 1024).read_to_end(&mut bytes)?;
        Ok((status, String::from_utf8_lossy(&bytes).trim().to_owned()))
    };
    let (status, message) = capture().map_err(|e| e.to_string())?;
    if status.success() {
        Ok(message)
    } else {
        Err(format!("{status}: {message}"))
    }
}

#[cfg(not(windows))]
fn output(cmd: &mut Command) -> Result<String> {
    let result = cmd.output().map_err(|e| e.to_string())?;
    if !result.status.success() {
        return Err(format!(
            "{}: {}",
            result.status,
            String::from_utf8_lossy(&result.stderr).trim()
        ));
    }
    Ok(String::from_utf8_lossy(&result.stdout).trim().into())
}
fn run(exe: &Path, args: &[&str]) -> Result<String> {
    output(Command::new(exe).args(args))
}
fn rpc(client: &HubClient, name: &str, params: Value) -> Result<Value> {
    client
        .request_blocking(name, params, Duration::from_secs(180))
        .map_err(|e| e.message)
}
fn fetch_asset(
    cfg: &updater::Config,
    m: &yaac_core::update::Manifest,
    name: &str,
    dir: &Path,
    installed: &str,
) -> Result<PathBuf> {
    let asset = m
        .asset(name)
        .ok_or_else(|| format!("Missing HIRD release asset {name}"))?;
    let wanted = format!(
        "https://github.com/lelemm/hird/releases/download/{}/{name}",
        m.tag
    );
    if asset.url != wanted && (cfg.https_only || !asset.url.starts_with("http://127.0.0.1:")) {
        return Err(format!("Unexpected release URL for {name}"));
    }
    fs::create_dir_all(dir).map_err(|e| e.to_string())?;
    let dest = dir.join(installed);
    if dest.try_exists().map_err(|e| e.to_string())? {
        if updater::hash_file(&dest).map_err(|e| e.to_string())?
            == (asset.sha256.clone(), asset.size)
        {
            return Ok(dest);
        }
        return Err(format!("Different installation at {}", dest.display()));
    }
    let tmp = tempfile::NamedTempFile::new_in(dir).map_err(|e| e.to_string())?;
    let hash = updater::fetch(cfg, &asset.url, asset.size, tmp.path(), &mut |_, _| {})?;
    if hash != asset.sha256 {
        return Err(format!("Invalid SHA-256 for {name}"));
    }
    #[cfg(unix)]
    {
        use std::os::unix::fs::PermissionsExt;
        fs::set_permissions(tmp.path(), fs::Permissions::from_mode(0o700))
            .map_err(|e| e.to_string())?;
    }
    tmp.persist_noclobber(&dest).map_err(|e| e.to_string())?;
    Ok(dest)
}

fn validate(hello: &Value, old: &Value) -> bool {
    if hello["hubId"] != old["hubId"]
        || hello["clientId"] != old["clientId"]
        || hello["hubKind"] != old["hubKind"]
    {
        return false;
    }
    let (Some(a), Some(b)) = (old["targets"].as_array(), hello["targets"].as_array()) else {
        return false;
    };
    a.len() == b.len()
        && a.iter().all(|t| {
            b.iter().any(|u| {
                t["id"] == u["id"]
                    && t["enabled"] == u["enabled"]
                    && (t["enabled"] != true || u["state"]["status"] == "connected")
            })
        })
}

fn addressable_paths() -> Result<HubPaths> {
    let defaults = HubPaths::from_lookup(|k| {
        if k.starts_with("YAAC_") {
            None
        } else {
            std::env::var_os(k)
        }
    })
    .map_err(|e| e.to_string())?;
    let var = |k| {
        std::env::var_os(k)
            .filter(|s| !s.is_empty())
            .map(PathBuf::from)
    };
    let explicit = var("HIRD_DATA_DIR");
    let data_dir = explicit
        .clone()
        .unwrap_or_else(|| defaults.data_dir.with_file_name("hird"));
    let runtime_dir = var("HIRD_RUNTIME_DIR").unwrap_or_else(|| {
        if explicit.is_some() {
            data_dir.join("run")
        } else {
            var("XDG_RUNTIME_DIR")
                .map(|p| p.join("hird"))
                .unwrap_or_else(|| data_dir.join("run"))
        }
    });
    Ok(HubPaths {
        config_dir: var("HIRD_CONFIG_DIR")
            .unwrap_or_else(|| defaults.config_dir.with_file_name("hird")),
        data_dir,
        runtime_dir,
    })
}

pub(crate) fn upgrade(op: &str) -> Result<()> {
    if !yaac_hub::transfer::op_id_ok(op) {
        return Err("invalid operation id".into());
    }
    let cfg = AttachConfig::from_env()?;
    let paths = &cfg.paths;
    let state = paths.data_dir.join("hird-migration");
    yaac_hub::paths::ensure_private_dir(&state).map_err(|e| e.to_string())?;
    let _lock =
        yaac_hub::HubLock::acquire(&state.join("operation.lock")).map_err(|e| e.to_string())?;
    let log = state.join(op);
    fs::OpenOptions::new()
        .write(true)
        .create_new(true)
        .open(&log)
        .map_err(|e| format!("operation already recorded or unavailable: {e}"))?;
    let progress = |s: &str| {
        let mut f = fs::OpenOptions::new()
            .append(true)
            .open(&log)
            .map_err(|e| e.to_string())?;
        use std::io::Write;
        writeln!(f, "{s}")
            .and_then(|_| f.sync_data())
            .map_err(|e| e.to_string())
    };
    let result = cutover(&cfg, op, &state, &progress);
    match &result {
        Ok(()) => progress("HIRD pronto.")?,
        Err(e) => progress(&format!("Falhou: {e}"))?,
    }
    result
}

fn cutover(
    cfg: &AttachConfig,
    op: &str,
    state: &Path,
    progress: &impl Fn(&str) -> Result<()>,
) -> Result<()> {
    let paths = &cfg.paths;
    let new = addressable_paths()?;
    let client = HubClient::connect(&paths.socket())
        .map_err(|e| format!("YAAC hub is not serving on this host: {e}"))?;
    let hello = rpc(&client, names::HELLO, json!({"build":crate::BUILD}))?;
    let mode = hello["hubKind"]
        .as_str()
        .ok_or("YAAC did not report its service type")?;
    if !matches!(
        mode,
        "standalone" | "userUnit" | "systemUnit" | "wsl" | "windows"
    ) || hello["hubId"].as_str().is_none()
    {
        return Err("unknown YAAC hub identity or service type".into());
    }
    let system = matches!(mode, "wsl" | "systemUnit");
    let enabled = if system {
        let enabled = system_cmd(mode, "inspect", &[])? == "enabled";
        if mode == "systemUnit" {
            output(privileged(mode)?.args(["-c", "test \"$(id -u)\" = 0"]))?;
        } else {
            // Inspect the Windows launcher locally. The actual WSL elevation is deferred
            // until the source hub has released its target transports.
            let _ = privileged(mode)?;
            if !Path::new("/mnt/c/Windows/System32/wsl.exe").is_file() {
                return Err("Windows WSL launcher not found".into());
            }
        }
        enabled
    } else if mode == "userUnit"
        && cfg
            .autostart
            .as_ref()
            .and_then(|entry| entry.service.as_ref())
            .is_none()
    {
        return Err("Cannot identify this profile's YAAC user service.".into());
    } else {
        cfg.autostart
            .as_ref()
            .is_some_and(yaac_hub::autostart::autostart_installed)
    };
    let login = if enabled { "on" } else { "off" };
    if new
        .settings_file()
        .try_exists()
        .map_err(|e| e.to_string())?
    {
        return Err(format!(
            "O HIRD já tem um perfil em {}. Confira qual hub deseja manter.",
            new.config_dir.display()
        ));
    }
    let rolled_back = crate::hird_migration::recover_ssh_import(state, &new, &hello["hubId"])
        .map_err(|e| e.to_string())?;
    let targets = hello["targets"]
        .as_array()
        .ok_or("YAAC did not list targets")?;
    for t in targets {
        if t["enabled"] == true && t["state"]["status"] != "connected" {
            return Err(format!(
                "target {} must be connected before migration",
                t["name"]
            ));
        }
    }
    progress("Baixando e verificando o hub HIRD nesta máquina.")?;
    let release = updater::Config {
        latest_url: "https://api.github.com/repos/lelemm/hird/releases/latest".into(),
        dir: state.into(),
        https_only: true,
        timeout: Duration::from_secs(30),
    };
    #[cfg(debug_assertions)]
    let release = match std::env::var("YAAC_HIRD_TEST_RELEASE") {
        Ok(url) if url.starts_with("http://127.0.0.1:") => updater::Config {
            latest_url: url,
            https_only: false,
            ..release
        },
        _ => release,
    };
    let manifest = updater::hird_release(&release)?;
    let name = match (std::env::consts::OS, std::env::consts::ARCH) {
        ("linux", "x86_64") => "hird-hub-linux-x86_64",
        ("windows", "x86_64") => "hird.exe",
        _ => return Err("no HIRD hub release for this platform".into()),
    };
    let bin = new.data_dir.join("bin");
    // Probe the verified binary in staging before installing it. Older public builds have no importer.
    let staging = tempfile::tempdir_in(state).map_err(|e| e.to_string())?;
    let filename = if cfg!(windows) { "hird.exe" } else { "hird" };
    let probe = fetch_asset(&release, &manifest, name, staging.path(), filename)?;
    if !run(&probe, &["--help"])?.contains("import-yaac") {
        return Err("aguardando uma release HIRD com suporte à importação do YAAC".into());
    }
    fs::create_dir_all(&bin).map_err(|e| e.to_string())?;
    let exe = bin.join(filename);
    if exe.exists() {
        if updater::hash_file(&exe).map_err(|e| e.to_string())?
            != updater::hash_file(&probe).map_err(|e| e.to_string())?
        {
            return Err("a different HIRD hub binary already exists".into());
        }
    } else {
        let tmp = tempfile::NamedTempFile::new_in(&bin).map_err(|e| e.to_string())?;
        fs::copy(&probe, tmp.path()).map_err(|e| e.to_string())?;
        tmp.persist_noclobber(&exe).map_err(|e| e.to_string())?;
    }
    if cfg!(windows) {
        for asset in ["hirdd.mjs", "hirdd-mcp.mjs"] {
            fetch_asset(&release, &manifest, asset, &bin, asset)?;
        }
        let runtime = fetch_asset(
            &release,
            &manifest,
            "hird-runtime-windows-x86_64.tar.gz",
            staging.path(),
            "runtime.tar.gz",
        )?;
        run(
            &exe,
            &[
                "migration-runtime",
                runtime.to_str().ok_or("invalid runtime archive path")?,
            ],
        )?;
    }
    if !system {
        run(&exe, &["migration-service", "check", mode, login])?;
    }
    let active: Vec<_> = targets.iter().filter(|t| t["enabled"] == true).collect();
    let on_target = |connection: &HubClient, target: &Value, phase: &str| {
        rpc(
            connection,
            names::REQUEST,
            json!({
                "target":target["id"],"method":"migration/prepareHird","params":{
                    "opId":format!("{op}-{phase}-{}",target["id"].as_str().unwrap_or_default()), "migrationId":op,"phase":phase,
                    "tag":manifest.tag,"windowsBridge":target["transport"]["kind"]=="windowsInterop"
                }
            }),
        )
    };
    let mut staged = Vec::new();
    let mut bridge = None;
    let fence = paths.data_dir.join(yaac_hub::paths::HIRD_CUTOVER);
    let preparation = (|| -> Result<()> {
        for target in &active {
            progress(&format!("Preparando hirdd em {}.", target["name"]))?;
            let phase = if rolled_back {
                "prepareAfterRollback"
            } else {
                "prepare"
            };
            let result = on_target(&client, target, phase)?;
            staged.push(*target);
            if let Some(path) = result["bridge"].as_str() {
                bridge = Some(output(Command::new("wslpath").args(["-u", path]))?);
            }
        }
        for target in &active {
            on_target(&client, target, "arm")?;
        }
        let mut f = fs::OpenOptions::new()
            .write(true)
            .create_new(true)
            .open(&fence)
            .map_err(|e| e.to_string())?;
        use std::io::Write;
        f.write_all(op.as_bytes())
            .and_then(|_| f.sync_all())
            .map_err(|e| e.to_string())?;
        Ok(())
    })();
    if let Err(e) = preparation {
        let mut errors = vec![e];
        for target in staged {
            if let Err(cancel) = on_target(&client, target, "cancel") {
                errors.push(cancel);
            }
        }
        return Err(errors.join("\n"));
    }
    let mut started = false;
    let mut manager = None;
    let transition: Result<()> = (|| {
        progress("Encerrando o hub YAAC e exportando o perfil.")?;
        rpc(&client, names::SHUTDOWN, json!({}))?;
        drop(client);
        drop(crate::local_hub::wait_for_hub_lock(paths)?);
        let backup = crate::hird_migration::export_hub(
            paths,
            state
                .parent()
                .unwrap()
                .parent()
                .ok_or("no backup directory")?,
        )
        .map_err(|e| e.to_string())?;
        progress(&format!("Cópia YAAC: {}", backup.display()))?;
        let mut import = Command::new(&exe);
        if let Some(path) = bridge {
            import.env("HIRD_WINDOWS_INTEROP_EXE", path);
        }
        let view = crate::hird_migration::import_view(&backup).map_err(|e| e.to_string())?;
        output(
            import
                .arg("import-yaac")
                .arg(view.as_ref().map_or(backup, |dir| dir.path().join("hub"))),
        )?;
        progress("Iniciando HIRD e conferindo a identidade do hub e as conexões dos alvos.")?;
        fs::write(new.data_dir.join("yaac-import.verify"), op).map_err(|e| e.to_string())?;
        started = true;
        if system {
            let units: Value = serde_json::from_str(&run(&exe, &["migration-system-units"])?)
                .map_err(|e| e.to_string())?;
            manager = Some(start_system(
                mode,
                &[
                    units["hub"].as_str().ok_or("missing unit")?,
                    units["rollback"].as_str().ok_or("missing rollback unit")?,
                    login,
                ],
            )?);
        } else {
            run(&exe, &["migration-service", "start", mode, login])?;
        }
        progress("Serviço HIRD iniciado. Conferindo as conexões dos alvos.")?;
        let deadline = Instant::now() + Duration::from_secs(240);
        loop {
            if run(&exe, &["migration-health"])
                .ok()
                .and_then(|s| serde_json::from_str(&s).ok())
                .is_some_and(|h| validate(&h, &hello))
            {
                break;
            }
            if Instant::now() >= deadline {
                return Err(
                    "HIRD did not confirm the hub identity and every enabled target".into(),
                );
            }
            std::thread::sleep(Duration::from_millis(750));
        }
        Ok(())
    })();
    if let Err(e) = transition {
        if started {
            if system {
                // Release the HIRD target connections before recovery through WSL.
                if let Some(child) = manager.take() {
                    run(&exe, &["quit"])?;
                    finish_system(child, "rollback")?;
                }
            } else {
                run(&exe, &["quit"])?;
                run(&exe, &["migration-service", "remove", mode, login])?;
            }
        }
        fs::remove_file(&fence).map_err(|e| e.to_string())?;
        if system {
            system_cmd(mode, "restore", &[])?;
        } else if mode == "userUnit" {
            cfg.autostart
                .as_ref()
                .and_then(|a| a.service.as_ref())
                .ok_or("YAAC user unit unavailable")?
                .start()?;
        } else {
            crate::attach::spawn_detached(&cfg.exe, &["hub".into()], paths)
                .map_err(|e| e.to_string())?;
        }
        let deadline = Instant::now() + Duration::from_secs(120);
        loop {
            if let Ok(restored) = HubClient::connect(&paths.socket())
                && let Ok(report) = rpc(&restored, names::HELLO, json!({"build":crate::BUILD}))
                && validate(&report, &hello)
            {
                for target in &active {
                    on_target(&restored, target, "cancel").map_err(|failure|
                        format!("{e}. YAAC retomou o hub, mas não confirmou o cancelamento em {}: {failure}", target["name"]))?;
                }
                return Err(format!("{e}. YAAC retomou o hub e os alvos ativos."));
            }
            if Instant::now() >= deadline {
                return Err(format!(
                    "{e}. A recuperação não confirmou a identidade e as conexões do YAAC."
                ));
            }
            std::thread::sleep(Duration::from_millis(750));
        }
    }
    progress("Hub e alvos conectados. Confirmando a migração no HIRD.")?;
    run(
        &exe,
        &[
            "migration-commit",
            hello["hubId"].as_str().ok_or("missing YAAC hub id")?,
        ],
    )?;
    // HIRD answered with the original identity and target set. Keep the fence against stale YAAC clients.
    progress("HIRD respondeu. Removendo o serviço e a inicialização do YAAC.")?;
    if system {
        finish_system(manager.ok_or("system unit dispatcher lost")?, "finish")?;
    } else if let Some(entry) = &cfg.autostart {
        #[cfg(not(windows))]
        if mode == "standalone" {
            yaac_hub::autostart::remove_xdg_entry(entry).map_err(|e| e.to_string())?;
        } else {
            yaac_hub::autostart::retire_autostart(entry).map_err(|e| e.to_string())?;
        }
        #[cfg(windows)]
        yaac_hub::autostart::retire_autostart(entry).map_err(|e| e.to_string())?;
    }
    Ok(())
}

/// Fixed unit names. WSL operates inside the original distro. Other system units require
/// the service account's existing noninteractive elevation. Probe that before stopping YAAC.
fn system_cmd(mode: &str, stage: &str, args: &[&str]) -> Result<String> {
    if stage == "inspect" {
        return output(Command::new("sh").args([
            "-ec",
            include_str!("hird_system_cutover.sh"),
            "yaac-cutover",
            stage,
        ]));
    }
    let mut cmd = privileged(mode)?;
    output(
        cmd.args([
            "-ec",
            include_str!("hird_system_cutover.sh"),
            "yaac-cutover",
            stage,
        ])
        .args(args),
    )
}

fn distro_from_unc(root: &str) -> Option<&str> {
    let unc = root.trim().strip_prefix(r"\\")?;
    let (host, share) = unc.split_once('\\')?;
    let name = share.trim_end_matches('\\');
    ((host.eq_ignore_ascii_case("wsl.localhost") || host.eq_ignore_ascii_case("wsl$"))
        && !name.is_empty()
        && !name.contains(['\\', '/', '\0']))
    .then_some(name)
}

#[test]
fn system_service_resolves_the_registered_wsl_root() {
    assert_eq!(
        distro_from_unc(r"\\wsl.localhost\Work Ubuntu\"),
        Some("Work Ubuntu")
    );
    assert_eq!(
        distro_from_unc(r"\\WSL$\Ubuntu-24.04"),
        Some("Ubuntu-24.04")
    );
    for other in [r"C:\", r"\\server\Ubuntu", r"\\wsl$\Ubuntu\etc", r"\\wsl$\"] {
        assert_eq!(distro_from_unc(other), None);
    }
}

fn privileged(mode: &str) -> Result<Command> {
    Ok(if mode == "wsl" {
        let distro = std::env::var("WSL_DISTRO_NAME")
            .ok()
            .filter(|s| !s.is_empty())
            .or_else(|| {
                output(Command::new("/usr/lib/wsl/lib/wslinfo").arg("--distro-name"))
                    .ok()
                    .filter(|s| !s.is_empty())
            })
            .or_else(|| {
                // A systemd service can lack WSL_DISTRO_NAME. The UNC share for the
                // distro root carries its registered name, including custom names.
                let unc = output(Command::new("wslpath").args(["-w", "/"])).ok()?;
                distro_from_unc(&unc).map(str::to_owned)
            })
            .ok_or("Não foi possível identificar a distribuição deste hub WSL. Confira a saída de wslpath -w / dentro da distribuição.")?;
        let mut c = Command::new("/mnt/c/Windows/System32/wsl.exe");
        c.args(["-d", &distro, "-u", "root", "--exec", "sh"]);
        c
    } else {
        let mut c = Command::new("sudo");
        c.args(["-n", "sh"]);
        c
    })
}

fn start_system(mode: &str, args: &[&str]) -> Result<std::process::Child> {
    use std::{io::BufRead, process::Stdio};
    let mut child = privileged(mode)?
        .args([
            "-ec",
            include_str!("hird_system_cutover.sh"),
            "yaac-cutover",
            "transaction",
        ])
        .args(args)
        .stdin(Stdio::piped())
        .stdout(Stdio::piped())
        .spawn()
        .map_err(|e| e.to_string())?;
    let mut line = String::new();
    std::io::BufReader::new(child.stdout.take().unwrap())
        .read_line(&mut line)
        .map_err(|e| e.to_string())?;
    if line.trim() != "HIRD_STARTED" {
        drop(child.stdin.take());
        let _ = child.wait();
        return Err("could not start HIRD system unit".into());
    }
    Ok(child)
}
fn finish_system(mut child: std::process::Child, action: &str) -> Result<()> {
    use std::io::Write;
    writeln!(
        child.stdin.take().ok_or("system dispatcher is closed")?,
        "{action}"
    )
    .map_err(|e| e.to_string())?;
    let status = child.wait().map_err(|e| e.to_string())?;
    if status.success() {
        Ok(())
    } else {
        Err(format!("system service {action} failed: {status}"))
    }
}

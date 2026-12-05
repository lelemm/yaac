import os, pathlib as P, json, subprocess as sp, tempfile, time, threading, http.server, functools, hashlib, shutil, sys

# Run with debug YAAC + its daemon, and a stripped HIRD hub + daemon bundles
# built with HIRD_BUILD_ID=1003. All profiles, downloads and sockets are isolated.
import argparse

parser = argparse.ArgumentParser()
parser.add_argument("yaac", type=P.Path)
parser.add_argument("yaacd", type=P.Path)
parser.add_argument("hird_assets", type=P.Path)
parser.add_argument(
    "--case",
    choices=["hub-only", "target", "bad-checksum", "import-conflict"],
    default="target",
)
parser.add_argument("--previous-yaac", type=P.Path, help="Reproduce the build 1095 SSH import failure before retrying")
args = parser.parse_args()
if args.previous_yaac and args.case != "target":
    parser.error("--previous-yaac requires --case target")
yaac = args.yaac.resolve()
tmp = tempfile.TemporaryDirectory(prefix="yaac-hird-test-")
root = P.Path(tmp.name)
assets = root / "assets"
assets.mkdir()
windows = os.name == "nt"
names = [
    "hird.exe" if windows else "hird-hub-linux-x86_64",
    "hirdd.mjs",
    "hirdd-mcp.mjs",
]
if windows:
    names.append("hird-runtime-windows-x86_64.tar.gz")
for name in names:
    shutil.copyfile(args.hird_assets / name, assets / name)
print(root, flush=True)
http = http.server.ThreadingHTTPServer(
    ("127.0.0.1", 0),
    functools.partial(http.server.SimpleHTTPRequestHandler, directory=str(assets)),
)
url = f"http://127.0.0.1:{http.server_port}"
threading.Thread(target=http.serve_forever, daemon=True).start()
tag = "v0.1.0-build.1003"
items = [
    {
        "name": p.name,
        "component": p.name,
        "version": "0.1.0+1003",
        "size": p.stat().st_size,
        "sha256": hashlib.file_digest(p.open("rb"), "sha256").hexdigest(),
        "url": url + "/" + p.name,
    }
    for p in (assets / n for n in names)
]
if args.case == "bad-checksum":
    next(entry for entry in items if entry["name"] == "hirdd.mjs")["sha256"] = "0" * 64
(assets / "manifest.json").write_text(
    json.dumps(
        dict(
            schema=1,
            version="0.1.0",
            build=1003,
            tag=tag,
            releasedAt="2026-12-05T00:00:00Z",
            artifacts=items,
        )
    )
)
(assets / "latest").write_text(
    json.dumps(
        dict(
            tag_name=tag,
            assets=[
                dict(name="manifest.json", browser_download_url=url + "/manifest.json")
            ],
        )
    )
)
patch = root / "fetch.mjs"
patch.write_text(
    "const f=globalThis.fetch;globalThis.fetch=(u,...a)=>f(String(u).replace("
    + json.dumps("https://github.com/lelemm/hird/releases/download/" + tag)
    + ","
    + json.dumps(url)
    + "),...a);"
)
env = {
    **os.environ,
    "NODE_OPTIONS": "--import " + patch.as_uri(),
    "YAAC_HIRD_TEST_RELEASE": url + "/latest",
}
# A test may itself run as a child of the real desktop hub. Never reach its service manager.
env.update(
    HOME=str(root),
    XDG_CONFIG_HOME=str(root / "xdg-config"),
    XDG_RUNTIME_DIR=str(root / "xdg-run"),
    DBUS_SESSION_BUS_ADDRESS="unix:path=" + str(root / "no-session-bus"),
)
(root / "xdg-run").mkdir(mode=0o700)
for brand in ("YAAC", "HIRD"):
    for key, folder in [
        ("CONFIG_DIR", "c"),
        ("DATA_DIR", "d"),
        ("RUNTIME_DIR", "r"),
        ("HOME", "daemon"),
        ("AUTOSTART_DIR", "login"),
    ]:
        env[brand + "_" + key] = str(root / brand / folder)
    env.update(
        {
            brand + "_FAKE_PROVIDER": "1",
            brand + "_IDLE_TIMEOUT_MS": "5000",
            brand + "_CODEX_PROVIDER": "0",
            brand + "_CLAUDE_PROVIDER": "0",
            brand + "_NODE": shutil.which("node"),
            brand + "_RUNTIME": shutil.which("node"),
        }
    )
env["YAAC_DAEMON_BUNDLE"] = str(args.yaacd.resolve())
if windows:
    import winreg

    assert not (yaac.parent / "runtime/node.exe").exists()
    for key in ("HIRD_RUNTIME", "HIRD_NODE", "HIRD_DAEMON_BUNDLE", "YAAC_RUNTIME"):
        env.pop(key, None)
    for brand in ("YAAC", "HIRD"):
        env[brand + "_AUTOSTART_KEY"] = "Software\\MigrationTests\\" + root.name + brand
    with winreg.CreateKey(winreg.HKEY_CURRENT_USER, env["YAAC_AUTOSTART_KEY"]) as key:
        winreg.SetValueEx(
            key, "YAAC hub", 0, winreg.REG_SZ, f'"{yaac}" hub --if-wanted'
        )
else:
    env["HIRD_DAEMON_BUNDLE"] = str(assets / "hirdd.mjs")
exe = P.Path(env["HIRD_DATA_DIR"]) / "bin" / ("hird.exe" if windows else "hird")
cfg = P.Path(env["YAAC_CONFIG_DIR"])
cfg.mkdir(parents=True)
has_target = args.case != "hub-only"
(cfg / "hub.json").write_text(
    json.dumps(
        {
            "hubId": "h-e2e",
            "clientId": "c-e2e",
            "hub": {"always": True},
            "ssh": [{"host": "example.invalid", "port": 22, "user": "fixture",
                     "record": {"kind": "installedByYaac", "line": "ssh-ed25519 AAAA yaac:test:1",
                                "comment": "yaac:test:1", "atMs": 1}}],
            "targets": (
                [
                    {
                        "id": "target-e2e",
                        "name": "Here",
                        "enabled": True,
                        "transport": {"kind": "local"},
                    }
                ]
                if has_target
                else []
            ),
        }
    )
)
if args.case == "import-conflict":
    conflict = P.Path(env["HIRD_DATA_DIR"]) / "drafts.json"
    conflict.parent.mkdir(parents=True)
    conflict.write_text("existing HIRD data")
proc = sp.Popen([args.previous_yaac.resolve() if args.previous_yaac else yaac, "hub"], env=env, stdout=sys.stderr, stderr=sp.STDOUT)


def call(args, timeout=330):
    # A detached daemon may inherit a stdio handle on Windows. Process exit, not
    # the lifetime of every descendant holding that handle, completes a command.
    with tempfile.TemporaryFile() as stdout, tempfile.TemporaryFile() as stderr:
        result = sp.run(args, env=env, stdout=stdout, stderr=stderr, timeout=timeout)
        stdout.seek(0)
        stderr.seek(0)
        return sp.CompletedProcess(
            args,
            result.returncode,
            stdout.read().decode("utf-8", "replace"),
            stderr.read().decode("utf-8", "replace"),
        )


try:
    time.sleep(4)
    if has_target:
        for i in range(35):
            if (P.Path(env["YAAC_HOME"]) / "state.json").exists():
                break
            time.sleep(1)
        time.sleep(1)
    if args.previous_yaac:
        previous = call([args.previous_yaac.resolve(), "hird-migration", "upgrade", "previous"])
        assert previous.returncode and "unknown variant `installedByYaac`" in previous.stderr, previous
        assert (P.Path(env["HIRD_DATA_DIR"]) / "yaac-import.pending").is_file()
        assert (P.Path(env["HIRD_HOME"]) / "yaac-predecessor.json").is_file()
        # The update changes the YAAC hub build. Restart only this isolated test hub.
        assert call([args.previous_yaac.resolve(), "quit"]).returncode == 0
        proc.wait(timeout=15)
        proc = sp.Popen([yaac, "hub"], env=env, stdout=sys.stderr, stderr=sp.STDOUT)
        time.sleep(5)
    cmd = call([yaac, "hird-migration", "upgrade", "e2e"])
    print(cmd.returncode, cmd.stderr, flush=True)
    log = P.Path(env["YAAC_DATA_DIR"]) / "hird-migration/e2e"
    print(log.read_text(), flush=True)
    if args.case == "bad-checksum":
        assert cmd.returncode != 0 and "invalid HIRD download" in log.read_text()
        assert proc.poll() is None
        assert not (P.Path(env["YAAC_DATA_DIR"]) / "hird-cutover").exists()
        assert not (P.Path(env["HIRD_HOME"]) / "state.json").exists()
        sys.exit(0)
    if args.case == "import-conflict":
        assert cmd.returncode != 0 and "YAAC retomou o hub" in log.read_text()
        assert conflict.read_text() == "existing HIRD data"
        assert not (P.Path(env["YAAC_DATA_DIR"]) / "hird-cutover").exists()
        sys.exit(0)
    assert cmd.returncode == 0

    record = json.loads((P.Path(env["HIRD_CONFIG_DIR"]) / "hub.json").read_text())["ssh"][0]["record"]
    assert record["kind"] == "installedByHird" and record["comment"] == "yaac:test:1"
    if args.previous_yaac:
        assert list(P.Path(env["HIRD_HOME"]).parent.glob(".hird-before-retry-*/daemon/state.json"))
    if windows:
        with winreg.OpenKey(winreg.HKEY_CURRENT_USER, env["YAAC_AUTOSTART_KEY"]) as key:
            try:
                winreg.QueryValueEx(key, "YAAC hub")
            except FileNotFoundError:
                pass
            else:
                raise AssertionError(
                    "YAAC login registration survived the service handoff"
                )
        with winreg.OpenKey(winreg.HKEY_CURRENT_USER, env["HIRD_AUTOSTART_KEY"]) as key:
            command, _ = winreg.QueryValueEx(key, "HIRD hub")
            program, args = command.removeprefix('"').split('"', 1)
            assert exe.samefile(program) and args.split() == ["hub", "--if-wanted"]
        node = exe.parent / "runtime" / "node.exe"
        assert call([node, "--version"]).stdout.strip() == "v22.22.3"
        assert (node.parent / "mermaid/render.cjs").is_file()
    h = json.loads(call([exe, "migration-health"]).stdout)
    assert h["hubId"] == "h-e2e" and len(h["targets"]) == int(has_target)
    assert bool((P.Path(env["HIRD_HOME"]) / "state.json").exists()) == has_target
except Exception:
    report = P.Path(env["YAAC_DATA_DIR"]) / "hird-migration/e2e"
    if report.exists():
        print(report.read_text(encoding="utf-8", errors="replace"), flush=True)
    for brand in ("YAAC", "HIRD"):
        logs = P.Path(env[brand + "_HOME"]) / "logs"
        for file in logs.glob("*d.log"):
            print(
                file.name,
                file.read_text(encoding="utf-8", errors="replace")[-4000:],
                flush=True,
            )
    raise
finally:
    if exe.exists():
        call([exe, "quit"], timeout=30)
    call([yaac, "quit"], timeout=30)
    proc.wait(timeout=10)
    http.shutdown()
    if windows:
        for brand in ("YAAC", "HIRD"):
            try:
                winreg.DeleteKey(
                    winreg.HKEY_CURRENT_USER, env[brand + "_AUTOSTART_KEY"]
                )
            except FileNotFoundError:
                pass
    # A migrated daemon can still be closing its journals after its hub exits.
    for attempt in range(60):
        try:
            tmp.cleanup()
            break
        except PermissionError:
            if attempt == 59:
                raise
            time.sleep(1)

#!/usr/bin/env python3
"""Run one instrumented, timing-only egui sample against the disposable fixture."""
import argparse
import ipaddress
import json
import os
from pathlib import Path
import selectors
import subprocess
import tempfile


def run(args):
    host, port = args.endpoint.rsplit(":", 1)
    addr = ipaddress.IPv4Address(host)
    if not (addr.is_private or addr.is_loopback) or not 0 < int(port) < 65536 or int(port) == 47380:
        raise ValueError("expected the approved fixture endpoint")
    with tempfile.TemporaryDirectory(prefix="yaac-chat-open-") as directory:
        root = Path(directory)
        env = os.environ.copy()
        env.pop("WAYLAND_DISPLAY", None)
        env.pop("XAUTHORITY", None)
        env.update({
            "YAAC_CONFIG_DIR": str(root / "config"),
            "YAAC_DATA_DIR": str(root / "data"),
            "YAAC_RUNTIME_DIR": str(root / "run"),
            "YAAC_HOME": str(root / "daemon"),
            "YAAC_CHAT_OPEN_METRICS": str(root / "metrics.jsonl"),
            "LIBGL_ALWAYS_SOFTWARE": "1",
        })
        process = subprocess.Popen([
            str(args.xvfb.resolve()), "-displayfd", "1", "-screen", "0", "1280x800x24",
            "-dpi", "96", "-nolisten", "tcp", "-noreset",
        ], env=env, stdout=subprocess.PIPE)
        try:
            with selectors.DefaultSelector() as selector:
                selector.register(process.stdout, selectors.EVENT_READ)
                if not selector.select(timeout=5):
                    raise TimeoutError("Xvfb did not start")
                display = process.stdout.readline().strip().decode("ascii")
            env["DISPLAY"] = f":{int(display)}"
            subprocess.run([
                str(args.binary.resolve()), "--hub", args.endpoint, "--renderer", "glow", "--theme", "dark",
            ], env=env, check=True, timeout=45, stdout=subprocess.DEVNULL)
            metrics = json.loads((root / "metrics.jsonl").read_text())
            assert set(metrics) == {"wallMs", "uiCpuMs", "pages", "pageBytes"}
            assert metrics["pages"] > 0 and metrics["pageBytes"] > 0
            print(json.dumps(metrics))
        finally:
            process.terminate()
            try:
                process.wait(timeout=3)
            except subprocess.TimeoutExpired:
                process.kill()
                process.wait()


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--binary", type=Path, required=True)
    parser.add_argument("--xvfb", type=Path, required=True)
    parser.add_argument("--endpoint", required=True)
    run(parser.parse_args())

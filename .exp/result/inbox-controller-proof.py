"""Exercise only synthetic inbox edits through the desktop controller's local stdio."""
import json
import os
import queue
import subprocess
import sys
import tempfile
import threading
import time
from pathlib import Path

def inbox_view(child, views, predicate):
    deadline = time.monotonic() + 10
    while True:
        try:
            line = views.get(timeout=max(0, deadline - time.monotonic()))
        except queue.Empty:
            raise TimeoutError("Controller did not send an inbox frame matching the test") from None
        if line is None:
            raise RuntimeError(f"Controller exited early: {child.poll()}")
        frame = json.loads(line)
        if "error" in frame:
            raise RuntimeError(frame["error"])
        inbox = frame.get("views", {}).get("shell", {}).get("inboxDialog") or {}
        if inbox and predicate(inbox):
            return inbox

def send(child, command, payload):
    child.stdin.write(json.dumps({"command": command, "payload": payload}) + "\n")
    child.stdin.flush()

def reason(inbox):
    for action in inbox["presentation"]["actions"]:
        if action["name"] == "b:go":
            return action.get("disabled")
    raise RuntimeError("The input fixture does not expose Deploy")

with tempfile.TemporaryDirectory(prefix="yaac-ref02-controller-") as temp:
    data = Path(temp)
    for sub in ("config", "data", "runtime"):
        (data / sub).mkdir(mode=0o700)
    for theme in ("dark", "light"):
        env = os.environ | {
            "YAAC_CONFIG_DIR": str(data / "config"),
            "YAAC_DATA_DIR": str(data / "data"),
            "XDG_RUNTIME_DIR": str(data / "runtime"),
        }
        process = subprocess.Popen(
            [sys.argv[1], "--wpf-controller", "fleet", theme, "d-inbox-inputs"],
            stdin=subprocess.PIPE, stdout=subprocess.PIPE, text=True, env=env,
        )
        try:
            views = queue.Queue()

            def read_views():
                for line in process.stdout:
                    views.put(line)
                views.put(None)

            reader = threading.Thread(target=read_views, daemon=True)
            reader.start()
            initial = inbox_view(process, views, lambda view: view.get("editRevision") == 0)
            assert reason(initial) == "Choose an environment", reason(initial)
            key = {name: initial[name] for name in ("target", "requestId")}
            send(process, "shell.ready", {})
            send(process, "inbox.edit", key | {"revision": 1, "id": "env", "value": "staging"})
            chosen = inbox_view(process, views, lambda view: view.get("editRevision") == 1)
            assert reason(chosen) is None, reason(chosen)
            assert chosen["layout"] == initial["layout"]
            print(f"{theme}: revision 1 is acknowledged, Deploy is enabled, field layout is unchanged", flush=True)
            send(process, "inbox.edit", key | {"revision": 2, "id": "env", "value": None})
            cleared = inbox_view(process, views, lambda view: view.get("editRevision") == 2)
            assert reason(cleared) == "Choose an environment", reason(cleared)
            print(f"{theme}: revision 2 is acknowledged, Deploy is blocked again", flush=True)
        finally:
            process.stdin.close()
            try:
                process.wait(timeout=4)
            except subprocess.TimeoutExpired:
                process.kill()
                process.wait()

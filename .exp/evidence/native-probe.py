import json
import os
import subprocess as sp
import sys
import threading
from pathlib import Path

controller, exe, root = map(Path, sys.argv[1:4])
stage_script = exe.parent / 'native-inbox-probe.ps1'
stage_script.write_bytes((root / 'native-probe.ps1').read_bytes())
win = lambda path: sp.check_output(['wslpath', '-w', path], text=True).strip()
ps = '/mnt/c/Windows/System32/WindowsPowerShell/v1.0/powershell.exe'
renderer = win(exe)
find = "$ErrorActionPreference='SilentlyContinue'; Get-Process Yaac.WpfPreview | Where-Object {$_.Path -eq '" + renderer + "'} | Stop-Process"

def probe(scene, theme):
    with sp.Popen([controller, '--wpf-controller', 'fleet', theme, scene], stdin=sp.PIPE, stdout=sp.PIPE) as rust, \
         sp.Popen([exe, '--pipe', '--demo', 'fleet'], stdin=rust.stdout, stdout=sp.PIPE) as wpf:
        commands = []

        def pump():
            for line in wpf.stdout:
                message = json.loads(line)
                commands.append(message)
                rust.stdin.write(line)
                rust.stdin.flush()

        pipe = threading.Thread(target=pump, daemon=True)
        pipe.start()
        try:
            result = sp.run([ps, '-NoProfile', '-STA', '-ExecutionPolicy', 'Bypass', '-File', win(stage_script),
                             '-Renderer', renderer, '-Scene', scene], capture_output=True, text=True, timeout=30)
            print(scene, theme, 'exit', result.returncode, flush=True)
            print(result.stdout + result.stderr, flush=True)
            actions = [c['payload'] for c in commands if c['command'] == 'inbox.action']
            (root / f'native-{scene}-{theme}.json').write_text(json.dumps(actions, indent=2))
            if result.returncode:
                return False
            if scene == 'd-inbox-inputs':
                assert len(actions) == 1 and actions[0]['action'] == 'dialog:go', actions
                assert actions[0]['values'] == {'env': 'staging', 'replicas': '7', 'canary': '25', 'notify': True}, actions
            elif scene == 'd-inbox-image':
                assert len(actions) == 1 and actions[0]['action'] == 'dialog:send', actions
                assert actions[0]['values'] == {'verdict': 'no'}, actions
            elif scene == 'd-inbox-nested':
                assert len(actions) == 1 and actions[0]['action'] == 'later', actions
            return True
        finally:
            sp.run([ps, '-NoProfile', '-Command', find], capture_output=True, timeout=8)
            wpf.terminate()
            rust.terminate()
            pipe.join(timeout=2)

success = True
cases = sys.argv[4:] or ['d-inbox-inputs:dark', 'd-inbox-image:light', 'd-inbox-nested:dark']
for case in cases:
    scene, theme = case.split(':')
    if not probe(scene, theme):
        success = False
sys.exit(0 if success else 1)

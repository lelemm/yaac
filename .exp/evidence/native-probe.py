from pathlib import Path
import json, subprocess, sys, threading

controller, renderer, out = map(Path, sys.argv[1:4])
scenario = sys.argv[4]
out.mkdir(parents=True, exist_ok=True)
native = subprocess.check_output(["wslpath", "-w", renderer], text=True).strip().replace("'", "''")
ps = "/mnt/c/Windows/System32/WindowsPowerShell/v1.0/powershell.exe"
support = r'''
$ErrorActionPreference='Stop'
Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes
Add-Type @'
using System;
using System.Runtime.InteropServices;
public static class ProbeForeground {
  [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr window, out uint process);
}
'@
for ($i=0; $i -lt 35 -and -not $p; $i++) {
  $p=Get-Process Yaac.WpfPreview -ErrorAction SilentlyContinue | Where-Object {$_.Path -eq '__PATH__' -and $_.MainWindowHandle -ne 0} | Select-Object -First 1
  if(-not $p){Start-Sleep -Milliseconds 200}
}
if(-not $p){throw 'Dedicated preview window did not appear'}
$r=[System.Windows.Automation.AutomationElement]::FromHandle($p.MainWindowHandle)
$scope=[System.Windows.Automation.TreeScope]::Descendants
function Find($id, $base=$r) {
  $q=New-Object System.Windows.Automation.PropertyCondition ([System.Windows.Automation.AutomationElement]::AutomationIdProperty),$id
  return $base.FindFirst($scope,$q)
}
function WaitId($id, $visible=$true) {
  for($i=0;$i -lt 35;$i++){
    $found=Find $id
    if($visible -and $found){return $found}
    if(-not $visible -and -not $found){return}
    Start-Sleep -Milliseconds 100
  }
  throw "Unexpected visibility for $id"
}
$keys=New-Object -ComObject WScript.Shell
function Send($key){
  [uint32]$owner=0
  [void][ProbeForeground]::GetWindowThreadProcessId([ProbeForeground]::GetForegroundWindow(), [ref]$owner)
  if($owner -ne $p.Id){
    [void]$keys.AppActivate($p.Id)
    Start-Sleep -Milliseconds 250
    [void][ProbeForeground]::GetWindowThreadProcessId([ProbeForeground]::GetForegroundWindow(), [ref]$owner)
  }
  if($owner -ne $p.Id){throw "Dedicated preview lost foreground (actual $owner, expected $($p.Id))"}
  $keys.SendKeys($key)
  Start-Sleep -Milliseconds 250
}
function FocusId(){ return [System.Windows.Automation.AutomationElement]::FocusedElement.Current.AutomationId }
function FocusName(){ return [System.Windows.Automation.AutomationElement]::FocusedElement.Current.Name }
'''.replace("__PATH__", native)

footer = r'''
$status='sidebar.footer.status'
$settings='sidebar.footer.settings'
$usage='menu.surface.sidebar.usage'
$story='menu.item.shell.story'
$update='menu.item.status.components'
$demo='menu.surface.sidebar.demo'
function ExpectFocus($id) {
  if ((FocusId) -ne $id) { throw "Expected $id, focus $(FocusId) / $(FocusName)" }
}
$r.GetCurrentPattern([System.Windows.Automation.WindowPattern]::Pattern).SetWindowVisualState([System.Windows.Automation.WindowVisualState]::Maximized)
Start-Sleep -Milliseconds 300
function ProbeFooter($compact) {
  $button=WaitId $status
  if($button.Current.Name -ne 'Usage and hub'){ throw "Unexpected name $($button.Current.Name)" }
  if($compact) {
    $button.SetFocus()
    Send '{TAB}'
    ExpectFocus $settings
    Send '+{TAB}'
    ExpectFocus $status
  } else {
    (WaitId $settings).SetFocus()
    Send '{TAB}'
    ExpectFocus $status
    Send '+{TAB}'
    ExpectFocus $settings
    Send '{TAB}'
    ExpectFocus $status
  }
  Send '{ENTER}'
  $null=WaitId $usage
  $null=WaitId $update
  ExpectFocus $update
  Send '{TAB}'
  ExpectFocus $story
  Send '+{TAB}'
  ExpectFocus $update
  Send '{ESC}'
  WaitId $usage $false
  ExpectFocus $status
  Send ' '
  $null=WaitId $usage
  Send '{TAB}'
  ExpectFocus $story
  Send '{ENTER}'
  $null=WaitId $demo
  Send '{ESC}'
  WaitId $demo $false
  ExpectFocus $status
}
ProbeFooter $false
Send '^b'
Start-Sleep -Milliseconds 500
ProbeFooter $true
(WaitId $status).SetFocus()
Send '{ENTER}'
$null=WaitId $update
Send '{ENTER}'
WaitId $status $false
$null=WaitId 'settings.section.components.action.about.refresh'
@{expanded=$true; compact=$true; tab=$true; shiftTab=$true; escape=$true; demoMenu=$true; aboutUpdate=$true} | ConvertTo-Json -Compress
'''
script = support + footer
scene = "19"
for theme in ("dark", "light"):
    with subprocess.Popen([controller, "--wpf-controller", "fleet", theme, scene], stdin=subprocess.PIPE, stdout=subprocess.PIPE) as rust:
        with subprocess.Popen([renderer,"--pipe","--demo","fleet"], stdin=rust.stdout, stdout=rust.stdin) as wpf:
            try:
                p = subprocess.run([ps, "-NoProfile", "-Command", script], capture_output=True, text=True, timeout=35)
                if p.returncode:
                    record = {"result":"failed","error": p.stderr.strip() or p.stdout.strip()}
                else:
                    record = {"result":"pass", **json.loads(p.stdout)}
            except Exception as error:
                record = {"result":"failed","error":str(error)}
            finally:
                subprocess.run([ps,"-NoProfile","-Command",
                    f"Get-Process Yaac.WpfPreview -ErrorAction SilentlyContinue | Where-Object {{$_.Path -eq '{native}'}} | Stop-Process"],
                    capture_output=True, timeout=8)
                wpf.terminate()
                rust.terminate()
    (out/f"{scenario}-keyboard-{theme}.json").write_text(json.dumps(record,indent=2)+"\n")
    print(theme,record,flush=True)

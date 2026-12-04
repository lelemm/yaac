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
if(-not $keys.AppActivate($p.Id)){throw 'Dedicated preview could not activate'}
function Send($key){
  [uint32]$owner=0
  [void][ProbeForeground]::GetWindowThreadProcessId([ProbeForeground]::GetForegroundWindow(), [ref]$owner)
  if($owner -ne $p.Id){throw 'Dedicated preview lost foreground'}
  $keys.SendKeys($key)
  Start-Sleep -Milliseconds 250
}
function FocusId(){ return [System.Windows.Automation.AutomationElement]::FocusedElement.Current.AutomationId }
function FocusName(){ return [System.Windows.Automation.AutomationElement]::FocusedElement.Current.Name }
'''.replace("__PATH__", native)

appearance = r'''
function Selector($name) {
  $id="settings.row.$name.choice"
  $surface="menu.surface.settings.$name"
  (WaitId $id).SetFocus()
  Send '{ENTER}'
  $null=WaitId $surface
  Send '{DOWN}'
  if(-not (FocusId).StartsWith("menu.item.settings.$name.")){throw "Arrow did not move within $name menu: $(FocusId)"}
  Send '{ESC}'
  WaitId $surface $false
  if((FocusId) -ne $id){throw "Escape did not restore ${name}: $(FocusId)"}
}
Selector 'themeMode'
Selector 'normalFont'
@{themeMenu=$true; fontMenu=$true; arrows=$true; escapeRestored=$true} | ConvertTo-Json -Compress
'''
files = r'''
$r.GetCurrentPattern([System.Windows.Automation.WindowPattern]::Pattern).SetWindowVisualState([System.Windows.Automation.WindowVisualState]::Maximized)
Start-Sleep -Milliseconds 450
if(-not (Find 'pane.files.row.src/app.rs.git')) {
  $qTab=New-Object System.Windows.Automation.PropertyCondition ([System.Windows.Automation.AutomationElement]::NameProperty),'Files'
  $tab=$r.FindAll($scope,$qTab) | Where-Object {$_.Current.ControlType -eq [System.Windows.Automation.ControlType]::Button} | Select-Object -First 1
  if($tab) {$tab.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()}
}
$mark=WaitId 'pane.files.row.src/app.rs.git'
$q=New-Object System.Windows.Automation.PropertyCondition ([System.Windows.Automation.AutomationElement]::NameProperty),'app.rs'
for ($i=0; $i -lt 20 -and -not $file; $i++) {
  $file=$r.FindAll($scope,$q) | Where-Object { $_.Current.ControlType -eq [System.Windows.Automation.ControlType]::Button -and -not $_.Current.IsOffscreen -and $_.Current.AutomationId -ne "PaneTabPick"} | Select-Object -First 1
  if(-not $file){Start-Sleep -Milliseconds 100}
}
if(-not $file){throw 'File row button was not found'}
$file.SetFocus()
Start-Sleep -Milliseconds 200
if((FocusName) -ne 'app.rs'){throw "Could not focus file row: $(FocusId) / $(FocusName)"}
Send '{TAB}' 
if((FocusId) -ne $mark.Current.AutomationId){throw "Tab did not reach Git action: $(FocusId) / $(FocusName)"}
Send '+{TAB}'
if((FocusName) -ne 'app.rs'){throw "Shift+Tab did not return to file row: $(FocusName)"}
@{tabToGit=$true; reverseTabToName=$true} | ConvertTo-Json -Compress
'''

distro = r'''
$opener='settings.section.wsl.action.openDistro'
$picker='settings.flow.addDistro.field.distro'
$user='settings.flow.addDistro.field.user'
$menu='menu.surface.settings.wsl'
(WaitId $opener).SetFocus()
Send '{ENTER}'
$null=WaitId $picker
if((FocusId) -ne $picker){throw "Unexpected initial focus $(FocusId)"}
Send '{ENTER}'
$null=WaitId $menu
Send '{ESC}'
WaitId $menu $false
if((FocusId) -ne $picker){throw "Escape did not restore the distro selector"}
Send '{TAB}'
if((FocusId) -ne $user){throw "Tab did not reach User: $(FocusId)"}
Send '+{TAB}'
if((FocusId) -ne $picker){throw "Shift+Tab did not return to the selector"}
Send '{ESC}'
WaitId $picker $false
if((FocusId) -ne $opener){throw "Escape did not restore Add distro: $(FocusId)"}
@{menuEscape=$true; tabToUser=$true; reverseTab=$true; cancelRestored=$true} | ConvertTo-Json -Compress
'''
landing = r'''
$r.GetCurrentPattern([System.Windows.Automation.WindowPattern]::Pattern).SetWindowVisualState([System.Windows.Automation.WindowVisualState]::Maximized)
Start-Sleep -Milliseconds 600
$addressId='pane.browser.address.input'
$address=Find $addressId
if(-not $address) {
  $qTab=New-Object System.Windows.Automation.PropertyCondition ([System.Windows.Automation.AutomationElement]::AutomationIdProperty),'PaneTabPick'
  $tabs=$r.FindAll($scope,$qTab)
  foreach($tab in $tabs) {
    if($tab.Current.Name -ne 'Chat' -and $tab.Current.Name -ne 'Conversation' -and -not $tab.Current.IsOffscreen) {
      $tab.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
      Start-Sleep -Milliseconds 250
      $address=Find $addressId
      if($address){break}
    }
  }
}
if(-not $address) {
  $controls=$r.FindAll($scope,[System.Windows.Automation.Condition]::TrueCondition) |
    Where-Object { -not $_.Current.IsOffscreen -and ($_.Current.AutomationId -match 'pane|Tab' -or $_.Current.ControlType -eq [System.Windows.Automation.ControlType]::Edit) } |
    ForEach-Object { "$($_.Current.AutomationId) / $($_.Current.Name)" }
  throw "Address control absent. Visible pane and text controls: $($controls -join ', ')"
}
$server='pane.browser.server.localhost:5173'
$null=WaitId $server
$address.SetFocus()
Send '{TAB}'
if((FocusId) -ne $server){throw "Tab did not reach the first server: $(FocusId) / $(FocusName)"}
Send '+{TAB}'
if((FocusId) -ne $addressId){throw "Shift+Tab did not restore Address: $(FocusId) / $(FocusName)"}
Send '1234'
Send '{ESC}'
$v=$address.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern)
if($v.Current.Value -ne ''){throw "Escape did not clear the unsubmitted address"}
(WaitId $server).SetFocus()
Send '^l'
if((FocusId) -ne $addressId){throw "Ctrl+L did not reach the address: $(FocusName)"}
@{tabToServer=$true; reverseTabToAddress=$true; reset=$true; controlL=$true} | ConvertTo-Json -Compress
'''
providers = r'''
$target='settings.row.providerTarget.choice'
(WaitId $target).SetFocus()
Send '{ENTER}'
$null=WaitId 'menu.surface.settings.providerTarget'
Send '{DOWN}'
if(-not (FocusId).StartsWith('menu.item.settings.providerTarget.')){throw "No target menu item focused: $(FocusId)"}
Send '{ESC}'
WaitId 'menu.surface.settings.providerTarget' $false
if((FocusId) -ne $target){throw "Target menu did not restore focus: $(FocusId)"}
$toggle='settings.row.provider.devbox.codex.toggle'
$refresh='settings.row.provider.devbox.codex.action.refresh'
(WaitId $toggle).SetFocus()
Send '{TAB}'
if((FocusId) -ne $refresh){throw "Instance Tab did not reach Refresh: $(FocusId) / $(FocusName)"}
Send '+{TAB}'
if((FocusId) -ne $toggle){throw "Instance reverse Tab did not reach Enable: $(FocusId) / $(FocusName)"}
$guidance='settings.row.provider.devbox.codex.modelGuidance'
(WaitId $guidance).SetFocus()
Send '{ENTER}'
$open=(WaitId $guidance).Current.Name
if(-not $open.StartsWith('Hide Model guidance')){throw "Expanding Model guidance did not update the control: $open"}
if((FocusId) -ne $guidance){throw "Expanding Model guidance moved focus: $(FocusId)"}
Send '{ENTER}'
$closed=(WaitId $guidance).Current.Name
if(-not $closed.StartsWith('Show Model guidance')){throw "Collapsing Model guidance did not update the control: $closed"}
@{targetMenu=$true; instanceTab=$true; instanceShiftTab=$true; guidanceDisclosure=$true} | ConvertTo-Json -Compress
'''
provider_add = r'''
$opener='settings.section.providerInstances.action'
$kind='settings.row.providerKind.choice'
$form='settings.flow.addInstance'
(WaitId $opener).SetFocus()
Send '{ENTER}'
$null=WaitId $kind
if((FocusId) -ne $kind){throw "Add instance did not focus Kind: $(FocusId)"}
Send '{ENTER}'
$menu='menu.surface.settings.providerKind'
$null=WaitId $menu
Send '{ESC}'
WaitId $menu $false
if((FocusId) -ne $kind){throw "Escape did not close only the Kind menu: $(FocusId)"}
foreach ($field in 'name','socket','home') {
    Send '{TAB}'
    if((FocusId) -ne "$form.field.$field"){throw "Tab did not reach ${field}: $(FocusId)"}
}
Send '+{TAB}'
if((FocusId) -ne "$form.field.socket"){throw "Reverse Tab did not reach Socket: $(FocusId)"}
Send '{ESC}'
WaitId $kind $false
if((FocusId) -ne $opener){throw "Escape did not restore Add instance: $(FocusId)"}
@{kindInitialFocus=$true; nestedEscape=$true; fieldTab=$true; reverseTab=$true; openerEscape=$true} | ConvertTo-Json -Compress
'''
script = support + {"appearance": appearance, "files": files, "distro": distro, "landing": landing, "providers": providers, "provider-add": provider_add}[scenario]
scene = {"appearance": "settings-appearance", "files": "pane-wide-files", "distro": "13", "landing": "pane-wide-servers", "providers": "17", "provider-add": "17"}[scenario]
for theme in ("dark", "light"):
    with subprocess.Popen([controller, "--wpf-controller", "fleet", theme, scene], stdin=subprocess.PIPE, stdout=subprocess.PIPE) as rust:
        with subprocess.Popen([renderer,"--pipe","--demo","fleet"], stdin=rust.stdout, stdout=rust.stdin) as wpf:
            try:
                p = subprocess.run([ps, "-NoProfile", "-Command", script], capture_output=True, text=True, timeout=28)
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

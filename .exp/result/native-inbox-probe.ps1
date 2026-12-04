param([string]$Renderer, [string]$Scene)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Windows.Forms
Add-Type @"
using System;
using System.Runtime.InteropServices;
public static class NativeInboxProbe {
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr window);
  [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr window, int command);
}
"@
$deadline = [DateTime]::UtcNow.AddSeconds(10)
do {
    $process = Get-Process Yaac.WpfPreview -ErrorAction SilentlyContinue |
        Where-Object { $_.Path -eq $Renderer -and $_.MainWindowHandle -ne 0 } |
        Select-Object -First 1
    if (!$process) { Start-Sleep -Milliseconds 150 }
} while (!$process -and [DateTime]::UtcNow -lt $deadline)
if (!$process) { throw 'Native window did not start' }
[NativeInboxProbe]::ShowWindow($process.MainWindowHandle, 9) | Out-Null
[NativeInboxProbe]::SetForegroundWindow($process.MainWindowHandle) | Out-Null
$window = [Windows.Automation.AutomationElement]::FromHandle($process.MainWindowHandle)
$scope = [Windows.Automation.TreeScope]::Descendants
$ids = [Windows.Automation.AutomationElement]::AutomationIdProperty
$focused = { [Windows.Automation.AutomationElement]::FocusedElement }
function Find-Id([string]$Id) {
    $condition = [Windows.Automation.PropertyCondition]::new($ids, $Id)
    $window.FindFirst($scope, $condition)
}
function Key([string]$Keys) {
    if ([NativeInboxProbe]::GetForegroundWindow() -ne $process.MainWindowHandle) { throw "Native window lost foreground before key $Keys" }
    [Windows.Forms.SendKeys]::SendWait($Keys)
    Start-Sleep -Milliseconds 180
}
function Tab-To([string]$Id) {
    Key '{TAB}'
    $f = & $focused
    if ($f.Current.AutomationId -ne $Id) {
        throw "Tab reached '$($f.Current.AutomationId)' ($($f.Current.Name)), expected '$Id'"
    }
    "Tab $Id"
}
function Value($control) {
    $control.GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern).Current.Value
}
function Focus-Id([string]$Id) {
    $element = Find-Id $Id
    if (!$element) { throw "Missing $Id" }
    $element.SetFocus()
    Start-Sleep -Milliseconds 150
    $element
}
function Verify([bool]$Condition, [string]$Message) {
    if (!$Condition) { throw $Message }
    $Message
}
$modal = Find-Id 'dialog.inbox.action.later'
Verify ($null -ne $modal) "Native $Scene dialog rendered"
if ($Scene -eq 'd-inbox-inputs') {
    $field = 'dialog.inbox.field.env'
    $menu = 'menu.surface.dialog.inbox.field.env'
    $env = Focus-Id $field
    Verify ($env.Current.ControlType -eq [Windows.Automation.ControlType]::Button) 'Environment is a button'
    $original = $env.Current.ItemStatus
    Key '{ENTER}'
    Verify ($null -ne (Find-Id $menu)) 'Enter opens environment selector'
    Key '{ESC}'
    Verify ($null -eq (Find-Id $menu)) 'First Escape closes selector'
    Verify ((& $focused).Current.AutomationId -eq $field) 'Escape restores selector focus'
    Verify ($env.Current.ItemStatus -eq $original) 'Escape preserves the draft'
    Key '{ESC}'
    Verify ($null -ne (Find-Id 'dialog.inbox.action.later')) 'Dialog-level Escape leaves pending dialog open'
    Key '{ENTER}'
    Verify ((& $focused).Current.AutomationId -eq 'menu.item.dialog.select.env.staging') 'Reopen focuses Staging'
    Key '{DOWN}'
    Verify ((& $focused).Current.AutomationId -eq 'menu.item.dialog.select.env.prod') 'Down focuses Production'
    Key '{UP}'
    Key '{ENTER}'
    Verify ($null -eq (Find-Id $menu)) 'Enter closes the menu after choosing'
    Verify (($env.Current.ItemStatus -eq 'Staging') -and ((& $focused).Current.AutomationId -eq $field)) 'Selection updates the draft and restores focus'
    Tab-To 'dialog.inbox.field.replicas'
    Key '+{TAB}'
    Verify ((& $focused).Current.AutomationId -eq $field) 'Shift+Tab returns to Environment'
    Tab-To 'dialog.inbox.field.replicas'
    $replicas = Find-Id 'dialog.inbox.field.replicas'
    Key '^a'
    Key '7'
    Verify ((Value $replicas) -eq '7') 'Numerical editor updates draft'
    Tab-To 'dialog.inbox.field.canary'
    $slider = Find-Id 'dialog.inbox.field.canary'
    $range = $slider.GetCurrentPattern([Windows.Automation.RangeValuePattern]::Pattern)
    Key '{RIGHT}'
    Verify ($range.Current.Value -eq 15) 'Right increments slider by its step'
    Key '{TAB}'
    $readout = & $focused
    Verify ($readout.Current.Name -eq 'Canary share value' -and (Value $readout) -eq '15') 'Tab reaches editable slider readout'
    Key '^a'
    Key '27'
    Key '{ENTER}'
    Verify ($range.Current.Value -eq 25 -and (Value $readout) -eq '25') 'Slider readout clamps to a valid step'
    Tab-To 'dialog.inbox.field.notify'
    $toggle = Find-Id 'dialog.inbox.field.notify'
    Key ' '
    $state = $toggle.GetCurrentPattern([Windows.Automation.TogglePattern]::Pattern)
    Verify ($state.Current.ToggleState -eq 'On') 'Space checks toggle'
    $deploy = Find-Id 'dialog.inbox.action.b:go'
    $deploy.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
    Start-Sleep -Milliseconds 400
} elseif ($Scene -eq 'd-inbox-image') {
    $yes = Focus-Id 'dialog.inbox.field.verdict.yes'
    Key ' '
    $selection = $yes.GetCurrentPattern([Windows.Automation.SelectionItemPattern]::Pattern)
    Verify $selection.Current.IsSelected 'Space selects first radio row'
    Tab-To 'dialog.inbox.field.verdict.no'
    Key ' '
    Verify (!$selection.Current.IsSelected) 'Selecting second radio clears first'
    $no = Find-Id 'dialog.inbox.field.verdict.no'
    Verify ($no.GetCurrentPattern([Windows.Automation.SelectionItemPattern]::Pattern).Current.IsSelected) 'Second radio reports selected'
    $send = Find-Id 'dialog.inbox.action.b:send'
    $send.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
    Start-Sleep -Milliseconds 400
} else {
    $clipboard = [Windows.Forms.Clipboard]::GetDataObject()
    try {
        $repo = Focus-Id 'dialog.inbox.field.repo'
        Key '^a'
        Key '^c'
        Verify ([Windows.Forms.Clipboard]::GetText() -eq 'acme/platform') 'Text copy uses normal native editing'
        Key '^a'
        Key 'mirror/example'
        $secret = Focus-Id 'dialog.inbox.field.token'
        Verify $secret.Current.IsPassword 'Token exposes the password semantics'
        Key 'inbox-probe'
        Key '^a'
        Key '^c'
        Verify ([Windows.Forms.Clipboard]::GetText() -eq 'acme/platform') 'Secret does not copy to clipboard'
        $later = Find-Id 'dialog.inbox.action.later'
        $later.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
        Start-Sleep -Milliseconds 400
        Verify ($null -eq (Find-Id 'dialog.inbox.action.later')) 'Later closes the pending dialog'
        $name = [Windows.Automation.AutomationElement]::NameProperty
        $button = $window.FindAll($scope, [Windows.Automation.Condition]::TrueCondition) |
            Where-Object { $_.GetCurrentPropertyValue($name) -like 'Mirror a repository*' -and $_.Current.ControlType.ProgrammaticName -eq 'ControlType.Button' } |
            Select-Object -First 1
        if (!$button) { throw 'Missing Needs you inbox row' }
        $button.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
        Start-Sleep -Milliseconds 400
        $repo = Find-Id 'dialog.inbox.field.repo'
        Verify ((Value $repo) -eq 'mirror/example') 'Draft survives Later and reopening'
    } finally {
        if ($null -ne $clipboard) { [Windows.Forms.Clipboard]::SetDataObject($clipboard, $true) }
        else { [Windows.Forms.Clipboard]::Clear() }
    }
}

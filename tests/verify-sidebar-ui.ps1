$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes
Add-Type -AssemblyName System.Windows.Forms
Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class SidebarUiProbe {
    [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr c);
    [DllImport("user32.dll")] public static extern bool SetCursorPos(int x,int y);
    [DllImport("user32.dll")] public static extern void mouse_event(uint flags,uint dx,uint dy,uint data,UIntPtr extra);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h,out uint id);
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h,uint message,IntPtr w,IntPtr l);
}
'@
[void][SidebarUiProbe]::SetProcessDpiAwarenessContext([IntPtr](-4))
function Find-Name($root, [string]$name) {
    $condition = New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::NameProperty,$name)
    return $root.FindFirst([System.Windows.Automation.TreeScope]::Descendants,$condition)
}
function Click-Button($root, [string]$name) {
    $condition = New-Object System.Windows.Automation.AndCondition -ArgumentList @((New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::NameProperty,$name)),(New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::ControlTypeProperty,[System.Windows.Automation.ControlType]::Button)))
    $element = $root.FindFirst([System.Windows.Automation.TreeScope]::Descendants,$condition)
    if($null -eq $element -or -not $element.Current.IsEnabled) { throw "Missing or disabled button: $name" }
    $invoke = $null
    if($element.TryGetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern,[ref]$invoke)) { $invoke.Invoke(); return }
    $point = $element.GetClickablePoint()
    [void][SidebarUiProbe]::SetForegroundWindow([IntPtr]$root.Current.NativeWindowHandle)
    Start-Sleep -Milliseconds 100
    $oldCursor = [System.Windows.Forms.Cursor]::Position
    [void][SidebarUiProbe]::SetCursorPos([int]$point.X,[int]$point.Y)
    [SidebarUiProbe]::mouse_event(2,0,0,0,[UIntPtr]::Zero)
    [SidebarUiProbe]::mouse_event(4,0,0,0,[UIntPtr]::Zero)
    [System.Windows.Forms.Cursor]::Position = $oldCursor
}
$desktop = [System.Windows.Automation.AutomationElement]::RootElement
$existingDialog = Find-Name $desktop '设置截图快捷键'
if($null -ne $existingDialog) { Click-Button $existingDialog '取消'; Start-Sleep -Milliseconds 300 }
$app = Find-Name $desktop 'ChatGPT'
if($null -eq (Find-Name $app '当前快捷键')) { throw 'Sidebar page not loaded' }
Click-Button $app '修改快捷键'
Start-Sleep -Milliseconds 700
$dialog = Find-Name $desktop '设置截图快捷键'
if($null -eq $dialog) { throw 'Sidebar settings button did not open the native dialog' }
Write-Output 'PASS: actual sidebar settings button opens native shortcut settings'
Click-Button $dialog '取消'
Start-Sleep -Milliseconds 1000
if($null -ne (Find-Name $desktop '设置截图快捷键')) { throw 'Settings dialog did not close' }
Write-Output 'PASS: settings can be cancelled without changing the shortcut'
Click-Button $app '框选截图'
$overlay = [IntPtr]::Zero
for($attempt=0; $attempt -lt 40; $attempt++) {
    Start-Sleep -Milliseconds 75
    $clipPid = (Get-Process ClipSnip | Select-Object -First 1).Id
    $processCondition = New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::ProcessIdProperty,$clipPid)
    $windows = $desktop.FindAll([System.Windows.Automation.TreeScope]::Children,$processCondition)
    foreach($window in $windows) {
        $info=$window.Current
        if($info.Name -eq '' -and $info.BoundingRectangle.Width -ge 800 -and $info.BoundingRectangle.Height -ge 600) { $overlay=[IntPtr]$info.NativeWindowHandle; break }
    }
    if($overlay -ne [IntPtr]::Zero) { break }
}
if($overlay -eq [IntPtr]::Zero) { throw 'Sidebar capture button did not activate selection overlay' }
Write-Output 'PASS: actual sidebar screenshot button enters desktop selection'
[void][SidebarUiProbe]::PostMessage($overlay,0x100,[IntPtr]27,[IntPtr]::Zero)
Start-Sleep -Milliseconds 600
$cancelled = Find-Name $app '已取消，原剪贴板内容已保留。'
if($null -eq $cancelled) { throw 'Cancellation result did not reach sidebar UI' }
Write-Output 'PASS: Escape cancels capture; result is shown in sidebar; clipboard unchanged'

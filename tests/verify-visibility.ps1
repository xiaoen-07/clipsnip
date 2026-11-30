$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms
Add-Type -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
public static class VisibilityProbe {
    public delegate bool EnumProc(IntPtr h, IntPtr p);
    [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc cb, IntPtr p);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int cmd);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder text, int n);
    public static IntPtr Find(string processName, string title) {
        IntPtr found=IntPtr.Zero;
        EnumWindows((h,p)=> {
            uint pid; GetWindowThreadProcessId(h,out pid);
            try {
                if(!System.Diagnostics.Process.GetProcessById((int)pid).ProcessName.Equals(processName,StringComparison.OrdinalIgnoreCase)) return true;
                var text=new StringBuilder(512); GetWindowText(h,text,512);
                if(text.ToString()==title) { found=h; return false; }
            } catch { }
            return true;
        },IntPtr.Zero);
        return found;
    }
}
'@
function Assert-State([bool]$Condition, [string]$Message) {
    if (-not $Condition) { throw "FAIL: $Message" }
    Write-Output "PASS: $Message"
}
$hostWindow = [VisibilityProbe]::Find('ChatGPT', 'ChatGPT')
$toolbarWindow = [VisibilityProbe]::Find('ClipSnip', 'ClipSnip 截图助手')
Assert-State ($hostWindow -ne [IntPtr]::Zero) 'host window found'
Assert-State ($toolbarWindow -ne [IntPtr]::Zero) 'toolbar window found, including when hidden'
$initialForeground = [VisibilityProbe]::GetForegroundWindow()
$initialMinimized = [VisibilityProbe]::IsIconic($hostWindow)
$testWindow = New-Object System.Windows.Forms.Form
$testWindow.Text = 'ClipSnip visibility verification'
$testWindow.Width = 320
$testWindow.Height = 100
try {
    [void][VisibilityProbe]::ShowWindow($hostWindow, 9)
    [void][VisibilityProbe]::SetForegroundWindow($hostWindow)
    Start-Sleep -Milliseconds 650
    Assert-State ([VisibilityProbe]::IsWindowVisible($toolbarWindow)) 'toolbar appears when host is in foreground'
    $testWindow.Show()
    [void][VisibilityProbe]::SetForegroundWindow($testWindow.Handle)
    [System.Windows.Forms.Application]::DoEvents()
    Start-Sleep -Milliseconds 650
    Assert-State (-not [VisibilityProbe]::IsWindowVisible($toolbarWindow)) 'toolbar hides when another application is in foreground'
    [void][VisibilityProbe]::ShowWindow($hostWindow, 6)
    Start-Sleep -Milliseconds 650
    Assert-State ([VisibilityProbe]::IsIconic($hostWindow)) 'host is minimized for test'
    Assert-State (-not [VisibilityProbe]::IsWindowVisible($toolbarWindow)) 'toolbar remains hidden when host is minimized'
    [void][VisibilityProbe]::ShowWindow($hostWindow, 9)
    [void][VisibilityProbe]::SetForegroundWindow($hostWindow)
    Start-Sleep -Milliseconds 650
    Assert-State ([VisibilityProbe]::IsWindowVisible($toolbarWindow)) 'toolbar reappears when host is restored'
} finally {
    $testWindow.Close()
    $testWindow.Dispose()
    if ($initialMinimized) { [void][VisibilityProbe]::ShowWindow($hostWindow, 6) }
    [void][VisibilityProbe]::SetForegroundWindow($initialForeground)
}

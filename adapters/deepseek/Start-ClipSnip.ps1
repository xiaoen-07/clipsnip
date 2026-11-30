$ErrorActionPreference = 'Stop'
if ($env:OS -ne 'Windows_NT') { throw '需要使用者实际登录的 Windows 桌面。' }
$exePath = Join-Path $PSScriptRoot 'ClipSnip.exe'
if (-not (Test-Path -LiteralPath $exePath)) { throw '找不到 ClipSnip.exe，请重新部署完整安装包。' }
if (@(Get-Process ClipSnip -ErrorAction SilentlyContinue).Count -gt 0) {
    Write-Output 'ClipSnip 已在运行。请使用当前快捷键或托盘菜单。'
    return
}
$appProcess = Start-Process -FilePath $exePath -ArgumentList '--shortcut-only' -WindowStyle Hidden -PassThru
Start-Sleep -Milliseconds 500
if ($appProcess.HasExited) { throw '截图程序未能持续运行，请检查是否已有其他实例。' }
Write-Output "Running: ClipSnip PID $($appProcess.Id)"
Write-Output '按 Alt+A 框选截图；如已修改快捷键，以托盘设置为准。'

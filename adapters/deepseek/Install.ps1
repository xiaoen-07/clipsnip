param(
    [string]$InstallDir = (Join-Path $env:LOCALAPPDATA 'ClipSnip'),
    [switch]$Start
)
$ErrorActionPreference = 'Stop'
if ($env:OS -ne 'Windows_NT') { throw '请在使用者实际登录的 Windows 桌面上部署。' }
$sourceExe = Join-Path $PSScriptRoot 'ClipSnip.exe'
if (-not (Test-Path -LiteralPath $sourceExe)) { throw '部署包缺少 ClipSnip.exe，请先运行 scripts/package-deepseek.ps1 生成完整 ZIP。' }
$InstallDir = [IO.Path]::GetFullPath($InstallDir)
$running = @(Get-Process ClipSnip -ErrorAction SilentlyContinue)
if ($running.Count -gt 0 -and $Start) { throw '已有 ClipSnip 正在运行。请先粘贴要保留的截图，再从原程序托盘退出，之后重新运行部署。' }
$runningHere = @($running | Where-Object { $_.Path -and [string]::Equals($_.Path,(Join-Path $InstallDir 'ClipSnip.exe'),[StringComparison]::OrdinalIgnoreCase) })
if ($runningHere.Count -gt 0) { throw '目标目录中的 ClipSnip 正在运行，请先从托盘退出后更新。' }
New-Item -ItemType Directory -Force -Path $InstallDir | Out-Null
if (-not [string]::Equals($sourceExe,(Join-Path $InstallDir 'ClipSnip.exe'),[StringComparison]::OrdinalIgnoreCase)) {
    foreach ($name in @('ClipSnip.exe','Start-ClipSnip.ps1','DEPLOY_FOR_DEEPSEEK.md','使用说明.md')) {
        Copy-Item -LiteralPath (Join-Path $PSScriptRoot $name) -Destination (Join-Path $InstallDir $name) -Force
    }
}
$sourceHash = (Get-FileHash -LiteralPath $sourceExe -Algorithm SHA256).Hash
$targetHash = (Get-FileHash -LiteralPath (Join-Path $InstallDir 'ClipSnip.exe') -Algorithm SHA256).Hash
if ($sourceHash -ne $targetHash) { throw '安装文件校验失败。' }
Write-Output "Installed: $InstallDir"
Write-Output '默认快捷键 Alt+A；已有 settings.xml 会保留。托盘菜单可修改快捷键。'
if ($Start) { & (Join-Path $InstallDir 'Start-ClipSnip.ps1') }

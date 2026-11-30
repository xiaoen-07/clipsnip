param([string]$OutputDirectory)
$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path $PSScriptRoot
if (-not $OutputDirectory) { $OutputDirectory = Join-Path $repoRoot 'dist' }
$OutputDirectory = [IO.Path]::GetFullPath($OutputDirectory)
& (Join-Path $PSScriptRoot 'build.ps1')
$stageRoot = Join-Path $repoRoot 'build\deepseek-package'
New-Item -ItemType Directory -Force -Path $stageRoot,$OutputDirectory | Out-Null
foreach ($name in @('Install.ps1','Start-ClipSnip.ps1','DEPLOY_FOR_DEEPSEEK.md','使用说明.md')) {
    Copy-Item -LiteralPath (Join-Path $repoRoot "adapters\deepseek\$name") -Destination $stageRoot -Force
}
Copy-Item -LiteralPath (Join-Path $repoRoot 'build\native\ClipSnip.exe') -Destination (Join-Path $stageRoot 'ClipSnip.exe') -Force
$payloadNames = @('ClipSnip.exe','Install.ps1','Start-ClipSnip.ps1','DEPLOY_FOR_DEEPSEEK.md','使用说明.md')
$hashLines = foreach ($name in $payloadNames) { '{0}  {1}' -f (Get-FileHash -LiteralPath (Join-Path $stageRoot $name) -Algorithm SHA256).Hash.ToLowerInvariant(),$name }
$hashLines | Set-Content -LiteralPath (Join-Path $stageRoot 'SHA256SUMS.txt') -Encoding utf8
$payload = @($payloadNames + 'SHA256SUMS.txt' | ForEach-Object { Join-Path $stageRoot $_ })
$zipPath = Join-Path $OutputDirectory 'ClipSnip-DeepSeek-Harness-Windows-x64.zip'
Compress-Archive -LiteralPath $payload -DestinationPath $zipPath -Force
Write-Output "Package: $zipPath"

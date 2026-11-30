$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path $PSScriptRoot
$probeRoot = Join-Path $repoRoot 'build\startup-probe'
New-Item -ItemType Directory -Force -Path $probeRoot | Out-Null
Copy-Item -LiteralPath (Join-Path $repoRoot 'build\native\ClipSnip.exe') -Destination (Join-Path $probeRoot 'ClipSnip.exe') -Force
# Use a separate test configuration; do not touch the installed shortcut.
'<Settings><Modifiers>7</Modifiers><Key>123</Key><Sidebar>true</Sidebar></Settings>' | Set-Content -LiteralPath (Join-Path $probeRoot 'settings.xml') -Encoding utf8
$compilerPath = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$probeExe = Join-Path $probeRoot 'HiddenStartupTest.exe'
& $compilerPath /nologo /target:winexe "/out:$probeExe" /reference:System.Windows.Forms.dll (Join-Path $PSScriptRoot 'HiddenStartupTest.cs')
if ($LASTEXITCODE -ne 0) { throw 'Startup test build failed' }
$probe = Start-Process -FilePath $probeExe -WindowStyle Hidden -PassThru
if (-not $probe.WaitForExit(12000)) { $probe.Kill(); throw 'Hidden startup message loop did not exit' }
Get-Content -LiteralPath (Join-Path $probeRoot 'startup-test.txt')
if ($probe.ExitCode -ne 0) { throw 'Hidden startup verification failed' }

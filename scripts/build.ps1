param([string]$OutputPath)
$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path $PSScriptRoot
if (-not $OutputPath) { $OutputPath = Join-Path $repoRoot 'build\native\ClipSnip.exe' }
$OutputPath = [IO.Path]::GetFullPath($OutputPath)
New-Item -ItemType Directory -Force -Path (Split-Path $OutputPath) | Out-Null
$compilerPath = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compilerPath)) { throw '需要 Windows x64 和 .NET Framework 4.x 编译器。' }
$frameworkPath = Split-Path $compilerPath
$sourceFiles = @(Get-ChildItem -LiteralPath (Join-Path $repoRoot 'src\ClipSnip') -Filter '*.cs' | Select-Object -ExpandProperty FullName)
$sourceFiles += Join-Path $repoRoot 'tests\SelfTest.cs'
$compilerArguments = @('/nologo','/target:winexe','/platform:x64','/optimize+',"/out:$OutputPath",'/reference:System.Windows.Forms.dll','/reference:System.Drawing.dll','/reference:System.Xml.dll',"/reference:$frameworkPath\WPF\UIAutomationClient.dll","/reference:$frameworkPath\WPF\UIAutomationTypes.dll","/reference:$frameworkPath\WPF\WindowsBase.dll")
& $compilerPath @compilerArguments @sourceFiles
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
Write-Output "Built: $OutputPath"

param([switch]$PrepareOnly)
$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path $PSScriptRoot
$nodePath = (Get-Command node -ErrorAction Stop).Source
& (Join-Path $PSScriptRoot 'build.ps1')
$marketplaceRoot = Join-Path $repoRoot 'build\marketplace'
$pluginRoot = Join-Path $marketplaceRoot 'plugins\clip-snip'
New-Item -ItemType Directory -Force -Path $pluginRoot,(Join-Path $pluginRoot 'native'),(Join-Path $marketplaceRoot '.agents\plugins') | Out-Null
Copy-Item -LiteralPath (Join-Path $repoRoot 'plugins\clip-snip\server.mjs'),(Join-Path $repoRoot 'plugins\clip-snip\sidebar.html') -Destination $pluginRoot -Force
Copy-Item -LiteralPath (Join-Path $repoRoot 'plugins\clip-snip\.codex-plugin') -Destination $pluginRoot -Recurse -Force
Copy-Item -LiteralPath (Join-Path $repoRoot 'build\native\ClipSnip.exe') -Destination (Join-Path $pluginRoot 'native\ClipSnip.exe') -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'marketplace.template.json') -Destination (Join-Path $marketplaceRoot '.agents\plugins\marketplace.json') -Force
# Generate absolute paths on the recipient's machine. No personal paths enter Git.
$mcpConfig = @{mcpServers=@{clipsnip=@{command=$nodePath;args=@((Join-Path $pluginRoot 'server.mjs'));env=@{CLIPSNIP_HOME=(Join-Path $pluginRoot 'native')}}}}
$mcpConfig | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $pluginRoot '.mcp.json') -Encoding utf8
if ($PrepareOnly) { Write-Output "Prepared: $marketplaceRoot"; return }
Get-Command codex -ErrorAction Stop | Out-Null
& codex plugin marketplace add $marketplaceRoot
if ($LASTEXITCODE -ne 0) { throw '添加本地插件源失败。' }
& codex plugin add 'clip-snip@clipsnip-local'
if ($LASTEXITCODE -ne 0) { throw '安装插件失败。' }
Write-Output '已安装截图助手。首次安装可能需要重启 Codex；请保留 build\marketplace 目录。'

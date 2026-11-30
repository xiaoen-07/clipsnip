# 安装、更新与卸载

## 从源码安装

1. 将仓库放在你有写入权限、准备长期保留的目录。
2. 确认 `node --version` 显示 Node.js 20+，`codex --help` 可用。
3. 在 PowerShell 中运行 `./scripts/install.ps1`。
4. 在 Codex 左侧找到“截图助手”。若入口未出现，重启客户端。

安装过程不需要管理员权限。若组织限制运行 PowerShell 脚本或安装本地插件，请遵循组织策略。无需安装 npm 包。

生成的目录如下：

```text
build/
  native/ClipSnip.exe
  marketplace/
    .agents/plugins/marketplace.json
    plugins/clip-snip/
      .codex-plugin/plugin.json
      .mcp.json
      server.mjs
      sidebar.html
      native/ClipSnip.exe
```

`.mcp.json` 由脚本写入当前机器上的 Node.js、服务脚本和原生程序路径，因此不提交 Git。Codex 会维护自己的安装缓存，生成目录仍是服务启动来源，请保留它。不要直接安装源码目录中的清单；请先运行安装脚本生成完整包。

## 已有旧版本

插件身份保持为 `clip-snip@clipsnip-local`。安装会更新这个本地插件源；不会改变其他插件。

旧截图程序运行时，请先粘贴要保留的图片，再从托盘菜单退出。程序使用单实例锁和固定本地管道，同一用户中不要同时运行两份原生程序。

安装脚本不自动迁移旧目录中的 `settings.xml`。如需保留快捷键，可在程序退出后，将旧文件复制到新生成的 `build/marketplace/plugins/clip-snip/native/` 中，或直接在设置窗口重新选择快捷键。

## 更新

```powershell
git pull
.\scripts\install.ps1
```

安装脚本不删除已有设置。若源目录被移动、Node.js 路径变化或插件元数据变化，重新安装并重启 Codex。

## 只运行独立工具

```powershell
.\scripts\build.ps1
.\build\native\ClipSnip.exe
```

初始快捷键为 Alt+A。冲突时可使用悬浮按钮或托盘打开菜单修改。

## 卸载

先粘贴需要保留的截图，再退出截图程序。然后运行：

```powershell
codex plugin remove clip-snip@clipsnip-local
codex plugin marketplace remove clipsnip-local
```

也可在 Codex 插件管理界面中卸载。本工具不安装系统服务或开机启动项；不再使用的构建目录可以自行删除。删除前请确认其中是否保留了需要的本地设置。

## 排查

| 现象 | 检查方式 |
| --- | --- |
| 左侧没有入口 | 检查 `codex plugin list --marketplace clipsnip-local --json`，并重启客户端 |
| 侧栏显示未连接 | 确认生成目录存在，Node.js 路径有效，截图程序没有在另一 Windows 用户下运行 |
| 快捷键无响应 | 在侧栏设置新组合；检查是否与其他截图工具冲突 |
| 点击打开的是旧程序 | 先退出旧版，再重新打开侧栏；同一会话只运行一份 |
| 文件夹不能粘贴 PNG | 先在 Windows 资源管理器中验证；第三方文件管理器可能不支持虚拟文件 |
| 退出后无法粘贴 | 图片由常驻进程持有，必须先粘贴再退出 |

官方背景资料：[插件打包](https://developers.openai.com/plugins/build/plugins)、[侧栏扩展](https://developers.openai.com/plugins/build/extensions)。

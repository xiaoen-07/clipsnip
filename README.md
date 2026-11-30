# ClipSnip 截图助手

一个用于 Windows 的框选截图工具，提供 Codex 桌面端侧栏插件和独立悬浮按钮两种入口。框选后直接复制到剪贴板，回到聊天框按 **Ctrl+V** 即可粘贴图片。

截图不会由本工具自动写入图片文件；需要保存时，在 Windows 资源管理器的文件夹中按 **Ctrl+V**，由资源管理器创建 PNG 文件。

## 功能

- 按全局快捷键或点击侧栏“框选截图”进入框选，松开鼠标完成复制。
- 默认快捷键 **Alt+A**，可在界面中修改，冲突时会提示。
- **Esc** 或鼠标右键取消，保留原来的剪贴板内容。
- 提供 PNG、DIB 和虚拟 PNG 文件格式，兼顾聊天框和资源管理器粘贴。
- Codex 侧栏内可截图、修改快捷键，侧栏模式不显示悬浮框。
- 可选悬浮按钮支持拖动、跟随窗口；最小化宿主或切换应用时隐藏。
- 图片保留在本机内存中；MCP 工具不向模型返回截图像素。

## 运行条件

| 组件 | 条件 |
| --- | --- |
| 系统 | Windows 10/11 x64，普通用户桌面会话 |
| 原生程序 | .NET Framework 4.x 及对应的系统 C# 编译器 |
| 侧栏服务 | Node.js 20 或更新版本，无 npm 依赖 |
| 插件宿主 | 支持本地 MCP 插件和 MCP Apps 侧栏的 Codex 桌面版本 |
| 安装命令 | PowerShell；安装插件时需要可用的 `codex` 命令 |

仅运行独立截图程序时，不需要 Node.js 或 Codex。

## DeepSeek Harness 快捷键部署包

需要让 DeepSeek Harness 部署全局快捷键截图功能时，在 Windows 执行：

```powershell
.\scripts\package-deepseek.ps1
```

将生成的 `dist/ClipSnip-DeepSeek-Harness-Windows-x64.zip` 交给 Harness，并让它阅读包中的 `DEPLOY_FOR_DEEPSEEK.md`。解压后运行 `./Install.ps1 -Start`，默认安装到当前用户的本地应用目录。

此模式使用 `--shortcut-only` 后台运行，无悬浮框。Alt+A 默认框选、托盘修改快捷键、Ctrl+V 粘贴图片；无需 MCP 或 API 配置。必须部署到实际登录的 Windows 桌面。详见 [部署说明](adapters/deepseek/DEPLOY_FOR_DEEPSEEK.md)。

## 安装侧栏插件

在 PowerShell 中进入仓库目录，运行：

```powershell
.\scripts\install.ps1
```

脚本会编译截图程序、在 `build/marketplace/` 生成包含本机路径的安装包，并通过 Codex CLI 安装 `clip-snip@clipsnip-local`。运行前请检查脚本内容。脚本不会设置开机启动，也不会发布到公开插件商店。

安装后在 Codex 左侧打开 **截图助手**。首次安装若没有出现入口，请重启客户端。也可以打开：

```text
codex://plugins/clip-snip@clipsnip-local/app/open_screenshot?path=%2F
```

安装配置引用 `build/marketplace/` 中的文件，**请保留该目录**。移动仓库后重新运行安装脚本。安装细节、更新和卸载见 [安装指南](docs/installation.md)。

## 使用

1. 点击侧栏的“框选截图”，或按设置好的快捷键。
2. 按住鼠标左键拖动选区，松开后复制。
3. 返回聊天输入框，按 **Ctrl+V** 粘贴图片。
4. 需要 PNG 文件时，在资源管理器目标文件夹的空白处按 **Ctrl+V**。

点击“修改快捷键”，在设置窗口中按下包含 Ctrl 或 Alt 的新组合，再保存。用户设置只写入本机的 `settings.xml`，不会进入 Git 仓库。

若想使用悬浮按钮，可以在系统托盘菜单中选择“恢复悬浮按钮”。重新打开侧栏会再次切换到侧栏模式。

## 单独构建运行

```powershell
.\scripts\build.ps1
.\build\native\ClipSnip.exe
```

构建侧栏安装包但不安装：

```powershell
.\scripts\install.ps1 -PrepareOnly
```

## 项目结构

```text
src/ClipSnip/        Windows 窗口、框选、快捷键、剪贴板和本地控制管道
plugins/clip-snip/   MCP stdio 服务、侧栏 HTML 和插件清单
scripts/            构建、安装和插件源模板
tests/              原生自检、协议测试及桌面集成验证
docs/               安装、架构、测试和隐私说明
.github/workflows/  Windows 构建及自动测试
```

模块说明见 [架构文档](docs/architecture.md)。

## 验证

```powershell
npm test
npm run check
.\scripts\build.ps1
```

无需访问桌面的原生格式自检：

```powershell
$run = Start-Process .\build\native\ClipSnip.exe -ArgumentList '--self-test','--headless' -Wait -PassThru
Get-Content .\build\native\self-test.txt
if ($run.ExitCode -ne 0) { throw '自检失败' }
```

完整自检、真实侧栏按钮验证及其前提见 [测试文档](docs/testing.md)。自动测试不替代聊天框与资源管理器的实际粘贴验收。

## 隐私和已知限制

- 本工具不会自动写入截图文件或主动上传截图，MCP 结果只包含状态和快捷键。
- 会请求 Windows 禁止将截图加入剪贴板历史和云同步；这不替代系统或目标应用的隐私设置。
- 图片属于当前剪贴板内容，复制其他内容会覆盖它；退出截图程序会释放仍由它持有的截图，**请先粘贴再退出**。
- 粘贴目标应用可能自行存储图片。虚拟文件粘贴主要面向 Windows 资源管理器，第三方文件管理器的支持可能不同。
- 不支持锁屏、UAC 安全桌面或受保护的视频画面；混合 DPI 多屏环境建议实际验收。
- 侧栏入口依赖宿主版本；本项目不是输入框工具栏的原生按钮扩展。
- 全局快捷键为当前 Windows 桌面会话服务，插件和原生工具须运行在同一用户下。

完整数据流和本地控制接口范围见 [隐私说明](docs/privacy.md)。

## 许可证

当前仓库未指定开源许可证。公开可见不代表自动授予修改、再分发或商业使用许可。

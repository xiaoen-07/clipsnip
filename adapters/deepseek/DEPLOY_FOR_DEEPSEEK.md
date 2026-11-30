# 给 DeepSeek Harness 的部署任务

用户希望部署本包里的 Windows 快捷键截图助手。请完成以下工作，并报告实际执行结果。

## 目标

在用户的 Windows 桌面运行 ClipSnip，默认 Alt+A 进入框选，松开复制图片；支持在托盘菜单修改快捷键，用户可到 DeepSeek Harness 聊天框按 Ctrl+V 粘贴。截图不自动写入文件。

## 执行步骤

1. 确认你能在用户实际登录的 Windows 10/11 x64 桌面上执行命令。
2. 检查包中的 `ClipSnip.exe`、`Install.ps1`、`Start-ClipSnip.ps1` 和使用说明。`SHA256SUMS.txt` 提供生成包时的文件校验值，可用 `Get-FileHash` 检查。
3. 如果已有 ClipSnip 运行，不要强行结束或清空剪贴板。提示用户先粘贴需要的图片、从托盘退出旧版，然后再继续部署。
4. 在解压目录执行 `./Install.ps1 -Start`。默认装到 `%LOCALAPPDATA%\ClipSnip`；已有本地设置应保留。
5. 确认 ClipSnip 进程持续运行。让用户按当前截图快捷键测试框选，并到聊天框中 Ctrl+V 粘贴。
6. 如果快捷键占用，通过 Windows 托盘菜单“修改快捷键…”设置新组合。不要把进程存在等同于快捷键已经注册成功。
7. 报告安装路径、当前快捷键、设置入口及实际粘贴验收结果。无法访问用户桌面或无法确认图片输入时，应明确指出未完成的部分。

本包无需修改 Harness 模型配置或注册 MCP 服务。不要自动启用开机启动，不要上传截图。若执行环境是 Linux、WSL、容器或远程服务器，请说明需要切换到用户 Windows 桌面，避免宣称该环境中的安装已控制用户电脑。

## 从 GitHub 源码生成部署包

若拿到的是源码仓库，在 Windows 的仓库根目录执行：

```powershell
.\scripts\package-deepseek.ps1
```

输出 `dist/ClipSnip-DeepSeek-Harness-Windows-x64.zip`。解压后再执行安装脚本。源码中的 `adapters/deepseek/` 不包含预编译 EXE，不能直接作为完整部署包使用。

# 架构与维护

## 数据流

```mermaid
sequenceDiagram
    participant User as 用户
    participant UI as Codex 侧栏
    participant MCP as Node MCP 服务
    participant Native as Windows 截图进程
    participant Clipboard as Windows 剪贴板
    User->>UI: 点击框选截图
    UI->>MCP: tools/call capture_region
    MCP->>Native: 同一用户命名管道 capture
    Native->>User: 显示框选窗口
    User->>Native: 拖动并松开
    Native->>Clipboard: OLE 图片与虚拟 PNG
    Native-->>MCP: copied 状态，不含图片
    MCP-->>UI: 更新操作结果
    User->>Clipboard: 在目标应用按 Ctrl+V
```

## Windows 代码

| 文件 | 职责 |
| --- | --- |
| `Native.cs` | Win32、OLE 和全局内存调用 |
| `Settings.cs` | 快捷键、按钮位置和侧栏模式的 XML 持久化 |
| `ImageTransfer.cs` | 内存 PNG、DIB、虚拟文件描述及内容 |
| `FormatEnumerator.cs` | COM 格式枚举 |
| `Selection.cs` | 虚拟桌面覆盖层和框选交互 |
| `HotkeyDialog.cs` | 可修改的快捷键设置窗口 |
| `SnipApp.cs` | 常驻窗口、托盘、快捷键、可见性及本地控制管道 |
| `Program.cs` | STA 入口、DPI 设置、单实例锁和自检入口 |
| `tests/SelfTest.cs` | 剪贴板格式与可选的桌面能力自检 |

保留 .NET Framework 编译目标，使 Windows 构建可以直接使用系统编译器，不依赖额外 .NET SDK 或 NuGet 包。

## 剪贴板

`ImageTransfer` 实现 COM `IDataObject`，提供以下数据：

- `PNG` 和 `CF_DIB`：供支持图片粘贴的应用使用。
- `FileGroupDescriptorW`：一个带 PNG 文件名、属性和大小的虚拟文件描述。
- `FileContents`：索引 0 对应内存 PNG，可通过 `IStream` 或 `HGLOBAL` 读取。
- `Preferred DropEffect`：复制语义。
- 剪贴板历史和云上传标志：请求系统不持久化或同步此项。

截图程序不调用图片文件保存接口将截图落盘。`Bitmap.Save` 仅编码到 `MemoryStream`；资源管理器在用户粘贴时才创建目标文件。

程序不调用 OLE 剪贴板刷新来保留退出后的虚拟文件。退出时，如果该对象仍是当前剪贴板来源，会清空它并释放内存。

## MCP 与侧栏

`plugins/clip-snip/server.mjs` 使用 Node 内置模块实现 stdio JSON-RPC，无外部依赖。服务端诊断不写入 stdout，stdout 只承载协议消息。

| 工具 | 可见性 | 行为 |
| --- | --- | --- |
| `open_screenshot` | 模型、App；全局及对话入口 | 切换侧栏模式，返回状态 |
| `capture_region` | App | 等待用户框选或取消 |
| `configure_hotkey` | App | 打开原生设置，关闭后返回状态 |
| `screenshot_status` | App | 返回快捷键与运行状态 |

资源 URI 为 `ui://clipsnip/sidebar.html`，MIME 类型为 `text/html;profile=mcp-app`。HTML 通过宿主的 MCP Apps 消息桥调用本服务，不访问本地 HTTP 端口，也不使用远程脚本、字体或图片。

模块导入不会自动监听 stdin，可通过导出的 `dispatch`、`serve` 和 `control` 做测试。直接运行脚本才启动 stdio 服务。

## 本地控制协议

管道名：`ClipSnip_Control_v1`。每次连接发送一行 UTF-8 命令，读取一行 JSON 响应后关闭。

命令为 `status`、`sidebar`、`capture`、`settings`。响应含 `hotkey`、`registered`、`sidebar`、`busy` 和 `result`，不含截图数据。管道 ACL 将访问限制为启动进程的 Windows 用户。

UI 操作转发到 STA 窗口线程。框选和设置使用异步完成通知；当前管道实现串行处理请求，打开模态窗口时其他请求可能需要等待。单次交互应在大约三分钟内完成，超时后可取消并重试。

## 已知维护点

- 浮窗用定时检测控制显示，不是注入宿主输入框的原生控件。
- 自动定位依赖宿主的窗口进程名和中文权限按钮名称；宿主改版或其他语言环境可能需要手动调整。
- 固定管道名和互斥锁意味着同一用户只支持一个截图进程。
- 应用级工具可见性由支持 MCP Apps 的宿主落实，本地同用户进程仍可直接调用管道。

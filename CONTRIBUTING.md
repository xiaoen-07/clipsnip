# 维护约定

请先阅读 [架构文档](docs/architecture.md) 和 [测试文档](docs/testing.md)。

- 保持截图只在内存中处理，不加入默认自动保存或图片上传行为。
- 不把截图字节、用户剪贴板、用户名、绝对安装路径或凭据写入协议日志和 Git。
- MCP stdout 仅用于 JSON-RPC；新增诊断请使用 stderr。
- 不取消截图、设置工具的 App 可见性限制。
- 修改 COM 数据格式时验证 `FileContents` 的索引、`IStream` 和 `HGLOBAL` 两种路径。
- 窗口和剪贴板操作保留在 STA UI 线程。
- 更改后运行 `npm test`、`npm run check`、Windows 构建和相关原生自检。

提交说明请写明行为变化、验证结果和仍需手动验收的内容。请勿提交 `build/`、用户设置、截图或测试日志。

当前未指定开源许可证，贡献前请与仓库维护者确认授权安排。

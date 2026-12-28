# 维护指南

- 先阅读 README.md 和相关源码，保持 .NET 8 WinForms、Windows x64 兼容。
- 主界面和设备逻辑主要在 Program.cs，主题和页面控件分别位于 ThemeStyles.cs 与 PageHost.cs。
- 海康 SDK 回调委托必须保持存活。停止预览时释放对应句柄。
- 修改 UI 时检查深浅色、缩放、全屏与空闲计时。
- 使用一键编译 Debug 或 Release 脚本。脚本会结束 HikDoorGuard 进程。
- sdk/win-x64 包含第三方原生库，更新时保持 HCNetSDKCom 目录结构并核对授权。
- 不提交 local-data、设备密码、日志、构建产物或个人配置。
- 无设备环境时只能验证编译，设备连接和视频需要在实际 Windows 环境验证。

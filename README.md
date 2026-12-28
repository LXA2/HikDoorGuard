# HikDoorGuard

基于 .NET 8 WinForms 和海康 HCNetSDK 的 Windows 门禁与录像机控制台。支持设备状态、实时视频、全屏和门禁操作。

## 开发与编译

需要 Windows x64 和 .NET 8 SDK（或支持构建 .NET 8 的更新 SDK）。

- 双击 `一键编译Debug.bat` 生成 `artifacts/debug`。Debug 运行需要 .NET 8 Windows Desktop Runtime。
- 双击 `一键编译Release.bat` 生成 `artifacts/release` 和 `artifacts/HikDoorGuard-win-x64.zip`。发布包内置 .NET 运行时，解压整个包后运行 EXE。
- 两个脚本会先强制结束所有名为 HikDoorGuard 的进程。请先保存正在进行的操作。
- 海康原生 DLL 位于 `sdk/win-x64`，其中 `HCNetSDKCom` 必须保持目录结构。发布时自动复制。请在分发前确认 SDK 的授权与分发条件。

## 项目结构

| 文件 | 用途 |
| --- | --- |
| Program.cs | 主窗体、设备模型、SDK 调用和视频控制 |
| ThemeStyles.cs | 深浅色主题、窗口和按钮样式 |
| PageHost.cs | 页面切换和首页滚动区域 |
| WindowActivity.cs | 活动检测和全屏工具栏隐藏 |
| HoverVisibility.cs | 视频全屏入口悬浮显示与定时隐藏 |
| StreamTraffic.cs | SDK 视频回调数据量统计 |
| sdk/win-x64 | 海康原生运行库 |

## 设备与本机数据

源码包含默认设备名称、地址和端口。程序优先读取 EXE 同目录的 `devices.json`，也支持导入 iVMS CSV。首次运行可在设备管理页面填写账号密码。可选的 `key.txt` 第一行为默认用户名，第二行为密码。

`local-data` 保存整理目录前备份的本机配置，已被 Git 忽略。需要恢复时，将对应 JSON 复制到运行目录。设备配置可能包含明文密码，请勿提交。运行时生成的日志和设置也已忽略。

## 协作维护

提交源码、项目文件、脚本和允许分发的 SDK 文件。不要提交构建产物、日志或本机配置。修改 UI 时同时检查深浅色、窗口缩放和全屏。修改 SDK 调用时注意回调生命周期以及停止预览时释放句柄。编译成功后，需在连接设备的 Windows 环境验证视频和设备操作。

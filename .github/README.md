# 机甲启动台 · UnitLauncher

Windows 桌面启动器，支持登录后播放动画，以及在启动 ChatGPT、Gemini 和 Antigravity 时切换到真实应用窗口。每个目标都可以单独选择动画、倍速和音效。

[下载便携版](https://github.com/dz-ddd/UnitLauncher/releases/latest/download/UnitLauncher-Windows.zip) · [四套动画合集](https://github.com/dz-ddd/UnitLauncher/releases/latest/download/All-animations.mp4) · [所有下载](https://github.com/dz-ddd/UnitLauncher/releases)

## 开始使用

解压 `UnitLauncher-Windows.zip`，在 Windows 10 或 11 上打开 `UnitLauncher.exe`。需要 .NET Framework 4.8。首次使用可以先选「全屏预览」，按 Esc 跳过。登录播放默认关闭，启用后在用户进入桌面时播放。

| Windows 登录 · 初号机 | ChatGPT · 二号机 |
| --- | --- |
| ![装甲解锁](previews/windows.png) | ![神经同步](previews/gpt.png) |
| **Gemini · 零号机** | **Antigravity · Mark.06** |
| ![双星校准](previews/gemini.png) | ![引力反转](previews/antigravity.png) |

ChatGPT 支持配色导入和独立装甲 HUD。可在托盘中单独关闭窗口内装饰。Antigravity 使用蓝金月面机库主题，进入对话时自动调暗壁纸。详见[通用启动台说明](../launcher/README.md)和[界面主题模板](../launcher/Themes/README.md)。

## 从源码构建

在 Windows 上安装 .NET SDK 和 .NET Framework 4.8 开发包，在仓库根目录用 PowerShell 7 运行以下命令。发布包输出到 `dist/UnitLauncher-Windows.zip`。

```powershell
.\launcher\Build.ps1
```

- `launcher/` 包含通用启动台、动画和界面主题，`launcher-checks/` 包含验证工具。
- `src/` 包含原版 ChatGPT 启动器和通用版复用的绘图、桌面交接及音效资源。请保留这个目录。
- `tests/`、`tools/` 和根目录的 `build.ps1` 对应[原版 ChatGPT 启动器](../README.md)。

这是个人定制项目。二号机人物壁纸来源和替换方式见[主题说明](../launcher/Themes/README.md#chatgpt)。公开分享前请确认素材授权。

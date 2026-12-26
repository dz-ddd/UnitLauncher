# ChatGPT · 同期启动

一段受《新世纪福音战士》指挥室界面启发的 Windows 启动动画。约 7.2 秒内，警戒条展开，六段线条拼合，三路指示灯依次锁定，最后淡出到 ChatGPT。同步率与通道状态均为视觉演出，不读取系统性能、会话或模型加载进度。

## 使用

1. 解压到准备长期存放的文件夹，保留两个 EXE 的文件名。直接用工作区版本时，打开 dist 文件夹即可。
2. 双击 **预览与设置.exe**。拖动进度条、点击三个章节或选「全屏预览」。可改片尾主副标题、两位机体编号、仪表颜色、播放时间（3.6–12 秒）和音效。点「保存设置」后生效。调整时长会同步改变音效的速度与音高。
3. 双击 **ChatGPT.EVA.exe** 播放动画并打开本机 ChatGPT。随时单击或按 Esc、空格跳过。应用已打开时优先使用原窗口。切到其他应用会结束动画。
4. 如需桌面入口，在设置中点「创建桌面快捷方式」。它只会新增「ChatGPT · EVA 启动」，已有同名入口会保留。移动程序后需要移除旧的自建快捷方式，再从新位置创建。

原 ChatGPT 图标保持原样，从原图标进入不会触发本动画。启动器不修改官方程序，不注入页面，不监听调试端口，不设置开机自启，也不运行常驻监控。画面结束时 ChatGPT 若还在加载，会继续显示应用自身的启动过程。Windows 可能限制后台进程切换前台窗口。

设置保存在同目录的 sequence.xml，需要有写入权限。恢复默认时请点击「恢复默认」再保存。手动编辑造成配置损坏时，可把文件改名留作备份，重新打开设置。停用时直接使用官方入口，按需移除自建的快捷方式和解压目录。

## 运行与构建

适配当前 Windows 机器上注册为 OpenAI.Codex_2p2nqsd0c76g0!App 的 ChatGPT 桌面应用。播放器使用 .NET Framework 4.8 和系统字体。预览不依赖 ChatGPT。图形与音效内嵌在两个 EXE 中，播放不依赖视频文件或外部网站。

| 启动参数 | 效果 |
| --- | --- |
| --preview | 只播放一次，不启动 ChatGPT |
| --settings | 打开预览与设置窗口 |
| --mute | 这一次静音，保留已存的偏好 |
| --diagnose | 在程序目录写入 playback.log，记录尺寸、帧数、时长与窗口交接状态 |

源码版需安装支持 WPF 的 .NET SDK、.NET Framework 4.8 开发包。在工程目录运行以下 PowerShell 7 命令。

~~~powershell
.\build.ps1
# 需要同步导出默认动画 MP4 时，传入本机含 libx264 的 FFmpeg 路径
.\build.ps1 -FFmpeg 'C:\Tools\ffmpeg.exe'
~~~

脚本编译并检查 433 个时间点、内部跳过事件、设置保存重读和快捷方式防覆盖，再生成 dist 与压缩包。测试不会写实际桌面。视频预览按 1920×1080、60 帧/秒导出，实时动画帧率取决于设备。

## 参考

- [Sonzay666 的 Windows ChatGPT 启动器](https://github.com/Sonzay666/chatgpt-startup-animation) 提供了独立覆盖窗口的思路。
- [mdrbx 的 NERV-UI](https://github.com/mdrbx/nerv-ui) 提供了高对比度仪表、色彩和密排字体的视觉参考。
- [Microsoft 的应用激活接口说明](https://learn.microsoft.com/en-us/windows/win32/api/shobjidl_core/nf-shobjidl_core-iapplicationactivationmanager-activateapplication) 与[前台窗口规则](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setforegroundwindow) 可用于排查启动和窗口切换。

独立的个人定制项目，与 OpenAI 及动画版权方无隶属关系。图形由本项目用 WPF 绘制，机械声与确认音由 Sound 生成并按时间轴剪辑。没有使用动画原片、人物或原声音乐。ChatGPT 名称和标志的权利归 OpenAI 所有。

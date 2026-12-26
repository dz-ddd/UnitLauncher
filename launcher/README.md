# 机甲启动台

在 Windows 10 或 11 上运行 `UnitLauncher.exe`。需要 .NET Framework 4.8，动画和音效已内置。解压后请放在固定目录。启用登录播放或创建快捷方式后，如果要移动程序，先在旧位置关闭登录播放，再到新位置重建入口。

## 第一次使用

1. 在左侧选择 Windows、ChatGPT、Gemini 或 Antigravity。播放键从头试播，拖动可逐帧查看。「全屏预览」只播放动画，结束后回到面板。
2. 在「主题」选择当前目标的动画。每个目标单独保存主题、倍速与机械音效。原版红色画面含有固定的 ChatGPT 字样，因此只对 ChatGPT 开放。
3. 点击「启动」打开真实客户端。也可以点击「创建桌面快捷方式」，以后使用新增的「应用名 · 机甲启动」入口。保留原有图标供直接启动使用。目标已存在时优先复用主窗口。
4. 左下角「Windows 登录时播放」默认关闭。开启后仅在当前用户的启动文件夹创建 `UnitLauncher.Logon.lnk`，下次登录后自动执行。关闭同一开关即可撤销。电脑开机徽标、登录验证和 Explorer 的启动方式保持原样。系统可能先显示桌面，再运行启动项。「模拟登录动画」可以在当前桌面试播。
5. 播放时可按 Esc、空格或单击跳过。全屏画面结束后，已启动的应用继续运行。

| 默认目标 | 动画 | 原速 | 交接 |
| --- | --- | --- | --- |
| Windows | 01 紫绿装甲解锁 | 6.8 秒 | 中线分开，显示桌面 |
| ChatGPT | 02 红色神经同步 | 7.2 秒 | 透明淡出 |
| Gemini | 00 橙白双星校准 | 5.6 秒 | 从光心展开 |
| Antigravity | 06 蓝金引力反转 | 6.4 秒 | 装甲门开启，三组锁爪同步，金色核心展开至应用窗口 |

## ChatGPT 与 Antigravity 的应用界面主题

选择目标后点左侧「应用界面主题」。启动动画、客户端外观和桌面装甲可以分别更换。示例用于对照配色，原生控件和布局由客户端渲染。

在 GPT 主题页点击「开启装甲 HUD」，然后切回 ChatGPT。窗口外沿会出现二号机肩甲、刻度和本地时钟。右侧有足够空间时显示明日香静态侧板，靠右时改到左边。两侧空间都不足时收起人物，最大化时只在顶部中央和窄边显示装甲。可在系统托盘或主题页关闭。

装甲会跟随 ChatGPT 窗口的位置变化。平移时保持侧板宽度和方向，靠近屏幕边缘时可能暂时超出显示范围。松开后会按剩余空间重新安放，窗口缩放或移到不同缩放比例的屏幕时重新对齐。

二号机的窗口内部还有明日香、二号机装甲和定位环。它们是半透明静态装饰，窗口最大化后也会保留。右键单击系统托盘的机甲启动台图标，取消「显示窗口内装饰」就能单独关闭这一层。选择「关闭装甲 HUD」可同时关闭内外两层。

装甲由独立的透明窗口绘制。切换到其他应用时，ChatGPT 露出的部分仍会显示装甲，其他窗口可正常覆盖它。最小化、隐藏或关闭 ChatGPT 时装甲会收起，恢复窗口后重新显示。鼠标操作穿透到原窗口。启动台不读取聊天内容，不修改客户端文件。电脑重启后请打开机甲启动台或使用 ChatGPT 机甲快捷方式来恢复 HUD。没有新增 Windows 登录启动项。

- **ChatGPT 二号机**采用深绯红、朱红和琥珀配色。点击「打开 GPT 设置」，在外观中先复制原主题留存，再回启动台复制深色或浅色主题，到对应模式旁点「导入」并确认。也可以使用 `NativeThemes\unit-02\dark.txt` 或 `light.txt` 中的完整内容。需要支持主题导入的 [ChatGPT 桌面客户端](https://learn.chatgpt.com/docs/app/settings)。
- **Antigravity Mark.06** 配有蓝金色语法高亮和机甲壁纸。首页和聊天有不同的强度。点击「安装深浅主题」，在反重力 Plugins → Installed 中选择「Mark.06 · 月面轨道」，确认插件已启用，在 Themes 下点击 Apply。Settings → Appearance → Preset 可切回 Default。支持 [Antigravity App 2.42 及以上](https://antigravity.google/docs/themes/)。
- 选择「复制为新主题」可生成个人模板。修改 `theme.json` 和可选的 SVG 后刷新即可。详细字段、备份和恢复方法见[模板说明](Themes/README.md)。内置模板和导入文件随程序更新，请将个人改动保存在 `%LOCALAPPDATA%\UnitLauncher\Themes`。

## 窗口和设置

- 启动台在动画开始时激活应用。登录播放只等待桌面任务栏。客户端窗口连续响应约 0.48 秒后，才开始片尾转场。网页数据、账号登录和模型服务可能仍在加载。
- 如果主窗口启动较慢，片尾最多额外等 7 秒。如果 Windows 限制后台程序切换前台，会短暂显示「单击进入」。不点击时自动退场。主动切换到其他程序时会结束动画。
- Gemini 和 Antigravity 优先查找本机常用安装目录，也可用「选择路径」定位 Gemini.exe 或 Antigravity.exe，点击「自动定位」恢复。ChatGPT 使用本机 Microsoft Store 应用标识 `OpenAI.Codex_2p2nqsd0c76g0!App`。
- 设置和诊断记录分别保存在 `%LOCALAPPDATA%\UnitLauncher\profiles.xml` 和同目录的 `playback.log`。诊断只记启动时间、就绪状态、窗口句柄和帧数。通用版独立于原版 ChatGPT.EVA 的 sequence.xml。
- 本地构建目录附带四个启动入口和两个主题面板入口。便携 ZIP 包含程序、运行配置、使用说明、主题模板和客户端导入文件，不含本机绝对路径快捷方式。移动后请使用主程序重新生成桌面快捷方式。
- 停用时关闭登录播放，删除自行创建的机甲启动快捷方式和程序目录即可。若已移动程序，可在当前账户的启动文件夹中移除指向旧位置的 UnitLauncher.Logon.lnk。

## 启动参数与二次开发

```text
UnitLauncher.exe
UnitLauncher.exe --preview windows --mute
UnitLauncher.exe --launch windows
UnitLauncher.exe --launch gpt
UnitLauncher.exe --launch gemini
UnitLauncher.exe --launch antigravity
UnitLauncher.exe --themes gpt
UnitLauncher.exe --themes antigravity
UnitLauncher.exe --hud unit-02
UnitLauncher.exe --hud-off
UnitLauncher.exe --install-antigravity mark-06
```

`--preview` 仅试播，`--launch` 进入目标，`--mute` 仅对本次生效。登录动画和三个应用共用一把会话互斥锁，播放期间重复启动不会叠加。

源码在项目下的 `launcher`，复用 `src/Art`、`src/Desktop.cs`、清单和原有声音资源。以 PowerShell 运行 `.\launcher\Build.ps1` 可生成程序、自动检查和便携包。需要 .NET SDK 与 .NET Framework 4.8 开发包。指定 `-FFmpeg` 和本机 ffmpeg.exe 路径可同时导出四段 1080p60 视频。导出用黑底代替真实桌面，不录屏。

扩展启动动画时，在 `launcher/Art` 增加 Film 分部绘制方法，在 `Catalog.cs` 的 Theme.All 注册动画、编号、时长、代表帧及适用目标，在 `Sounds` 添加同名 48 kHz 单声道 PCM16 WAV。可在 ScreenFilm.Aperture 定制揭幕形状。各动画通过应用标识绘制对应的名称和标志。

本项目的三个新主题采用原创机械仪表、光学装置和轨道动画。原版 ChatGPT 动画沿用本工作区已有内容。

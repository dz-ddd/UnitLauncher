# 从现有模板扩充应用界面主题

## 做一个新主题

1. 在机甲启动台选择 ChatGPT 或 Antigravity，进入「应用界面主题」。选中一个接近目标效果的主题，点「复制为新主题」。
2. 打开的文件夹位于 `%LOCALAPPDATA%\UnitLauncher\Themes`，文件夹名就是新主题的 ID。可以先改成 `solar-flare` 这样的名字。长度不超过 40 位，用小写英文字母开头，后面可以用小写英文字母、数字和单个连字符。名称要与同一应用已有的目录区分开。
3. 用文本编辑器打开 `theme.json`。先改 `name` 和 `description`，再试着把 `dark` 下的 `accent` 改为 `#78D6FF`。保留 `#` 以及后面的 6 位十六进制数。保存为 UTF-8，点面板「刷新」查看效果。出错时点「查看模板问题」检查具体字段。
4. 深浅两种模式都检查一次。GPT 按模式分别复制和导入，反重力一次安装两种模式。改同一个反重力主题时保持目录名不变，更新 `version`，点击「更新深浅主题」。换目录名会生成另一个独立插件。
5. 分享时只需带走这个主题的文件夹。另一台机子将它放在个人主题目录下再刷新即可。内置目录随发布更新，个人目录单独保留。

不需要修改启动动画、重新编译程序或重新创建快捷方式。主题面板显示配色示意。原生客户端决定控件布局、字体回退、渲染效果和当前选中的主题。启动时不会重复改写应用设置。

## 清单格式 1

每个子目录包含一份标准 JSON 文件 `theme.json`。直接复制 [GPT 模板](unit-02/theme.json) 或 [反重力模板](mark-06/theme.json) 可以保留完整字段。JSON 和 SVG 文件上限 512 KB，PNG 和 JPEG 图片每张上限 8 MB，宽高各不超过 4096 像素。

| 字段 | 约定 |
| --- | --- |
| format | 数字 1。其他版本在刷新时会单独报告 |
| target | `gpt` 或 `antigravity` |
| name、description、version | 显示名最多 48 字，说明最多 160 字，版本号例如 `1.1.0` |
| dark、light | 两个完整调色板，色值均用 `#RRGGBB` |
| surface、ink、accent | 主背景、正文、强调色 |
| added、removed、skill | 新增、删除、工具标记。反重力还将它们映射到成功、错误和链接 |
| onAccent、sidebar、panel | 反重力专用的按钮文字、侧栏、卡片底色 |
| line、muted、violet | 反重力专用的分隔线、注释、常量色 |

### ChatGPT

可选的 `hud` 控制外框。`unit` 为 1 到 3 位大写字母或数字，`label` 是顶部铭牌，`armor` 是大块装甲色，`pilot` 是人物名。面板细节使用深色调色板中的 `accent`、`added` 和 `skill`。

侧板优先使用模板目录的 `portrait.png`，没有时读取 `portrait.jpg`，按原比例铺满。人物面部靠近上边时把 `hud.portraitAlign` 设为 `top`，居中用 `center`（默认），靠下用 `bottom`。替换图片后刷新并重新开启 HUD，无需重启 ChatGPT。移走图片可收起人物。旧模板若还包含 `"portrait": "asuka"`，移走图片后会显示旧矢量头像，删除该字段即可取消。

二号机使用 [WallpaperCG 的明日香竖屏壁纸](https://wallpapercg.com/asuka-langley-sohryu-wallpapers)（编号 19952，2160 × 3840），仅用于本地静态界面。对外分享模板前请换成自己有权分发的图片。

将 `hud.interior` 设为 `true` 可启用窗口内装饰。左侧复用人物图，右侧读取 `armor.png`，中间的定位环和两侧刻度跟随装甲配色。装饰作为半透明图层叠在应用上，聊天区仍使用原生底色。托盘菜单的「显示窗口内装饰」可单独切换这一层，偏好记录在 `%LOCALAPPDATA%\UnitLauncher\gpt-interior.txt`。装甲选择记录在同目录下的 `gpt-hud.txt`。

顶层 `codeThemeId` 是代码配色系列，首版使用 `codex`。其他可尝试的系列有 `github`、`one`、`catppuccin`，具体取决于客户端版本。顶层 `codeFont` 和 `uiFont` 可填写已安装的字体名称或用 `null` 交给客户端处理。对比度参数 `contrast` 取整数 0 到 100，`opaqueWindows` 为布尔值。

完整导入串以 `codex-theme-v1:` 开头。建议先在 [ChatGPT 设置](https://learn.chatgpt.com/docs/app/settings) 的外观页复制并保存原主题。导入对应模式后，切换到同一模式查看效果。恢复时导入备份或重新选择内置主题。导入串可参考[格式说明](https://www.dexthemes.com/reference/codex-theme-format)。

### Antigravity

默认使用 `wallpaper.png` 作为首页与对话背景，支持直接换成自己的 PNG。聊天视图会降低图片强度。想使用旧版动态星轨时，从个人副本中移走 PNG 即可。图片替换后点「刷新」再更新主题。

可直接沿用 [首页](mark-06/home.svg) 和 [聊天](mark-06/chat.svg) 的矢量构图，也可以单独替换或移除。编辑 `theme.json` 的调色板后，两张壁纸会一起换色。点击「预览动态壁纸」可离线切换查看首页与聊天。壁纸铺满窗口时可能裁切边缘，建议让中央阅读区域保持清爽。

- 使用基础 SVG 图形、分组、路径和线性或径向渐变。颜色属性可引用调色板，例如 `fill="{{accent}}"`。两个调色板还可以增加同名的自定义颜色供 SVG 引用。
- 在图形或分组上使用预置动画类。`orbit` 顺时针旋转，`retro` 反向旋转，`pulse` 缓慢明暗变化，`drift` 缓慢漂移，`glide` 周期性划过。旋转中心是当前坐标原点，在外层分组上设置定位变换。系统请求减少动态效果时这些动画停止。
- 模板只接受本地矢量图形。外部资源、脚本、自定义样式、事件处理器和外链会使当前模板被跳过。可以在 `Theming/Wallpaper.cs` 查看支持的元素与属性。
- 客户端要求 Antigravity App 2.42 或更高版本。插件目录为 `%USERPROFILE%\.gemini\config\plugins\unit-launcher-<目录名>`。该路径由 [Antigravity 官方主题机制](https://antigravity.google/docs/themes/) 使用。生成内容只包含主题信息、配色、语法高亮和壁纸，附带一份本地文件校验清单。
- 安装后在 Plugins → Installed 中找到插件，确认已启用并在 Themes 下点 Apply。要停用可在 Settings → Appearance → Preset 选 Default。卸载时只移走对应主题插件的目录。
- 启动台仅更新自己生成且文件内容未被改动的插件。要保留手工改过的插件，请先复制模板做成新主题再安装。个人模板、客户端已安装的主题和启动动画分别管理。

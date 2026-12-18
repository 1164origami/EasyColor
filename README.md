# EasyColor

**Navisworks 快速着色插件 · v1.1.0 · 作者 Robin**

在模型、选择树或查找结果里选中管线、阀门等对象，点一下色块即可标记。之后可以按颜色找回整组对象，也可以一次恢复整组原色。

[下载安装包](https://github.com/1164origami/EasyColor/releases/latest/download/EasyColor.zip) · [使用说明](使用说明.txt) · [版本记录](https://github.com/1164origami/EasyColor/releases)

<img src="panel.png" width="360" alt="EasyColor 实测面板，安装进度方案，紫色标为缺料">

## 快速上手

1. 关闭 Navisworks，完整解压安装包，运行 `Install.cmd`。安装目录需要管理员权限时，右键以管理员身份运行。检测到多个版本时按提示选择编号。
2. 启动 Navisworks，在 **附加模块 / Add-Ins → EasyColor** 打开面板。
3. 选中对象，使用红、黄、绿、蓝或自定义 RGB。默认取消高亮，便于看清实际颜色。
4. 第二排左键复用，右键固定或取消固定。左上角有三角标记的色块保持原位，其他位置按最近使用顺序更新。
5. 在下拉框选择色号或“全部已着色”，再点“选中该组”或“恢复该组原色”。只想恢复几个对象时，直接选中它们，点“恢复所选原色”。

## 配色方案与图例

<img src="legend.png" width="320" alt="安装进度图例，按几何体显示已完成、缺料和待整改">

- **另存方案**　点击“默认方案 ▾”或当前方案名，选择“另存为新方案…”。输入名称后，插件会复制当前方案并切换到新方案。之后的修改自动保存。每套方案独立记住最近颜色、固定位置和颜色名称。
- **命名**　给预设色、最近色和模型中已标记的色号填写名称。例如，将红色命名为“待整改”。留空保存可恢复默认名称。名称按 RGB 匹配，切换方案只更新面板和图例，不改变模型。
- **图例**　打开可移动的独立窗口，显示当前模型中 EasyColor 已着色的颜色、名称、色号和几何体数量。可拖到模型旁截图。着色、恢复、撤销和重做后会自动更新。
- **语言**　点右上角 EN / 中文切换界面。自定义名称保留原文。原生选择集仍使用固定名称和色号，便于旧模型继续使用。

## 保存与恢复

- 颜色和分组随 NWD 保存，方案、名称和语言保存在本机的 `%LOCALAPPDATA%\RobinColor\recent.xml`，不会随 NWD 传递。首次升级自动读取 v1.0 的 recent.txt，保留原文件。模型里的计数按几何体统计，一条管线可以包含多个几何体。
- 首次改色前已有的永久颜色会记入原色记录。恢复会覆盖此后其他工具设置的颜色，并保留当前透明度。可以移动整个 EasyColor 文件夹，请保留其内部选择集与原色记录。
- 面板可连续撤销或重做当前会话的着色操作。遇到其他编辑时停止，可改用 Navisworks 自带的撤销功能。
- 卸载前若需还原模型，先恢复全部并保存。关闭程序后移出安装目录的 `Plugins\RobinColor` 文件夹。旧版路径和插件 ID 沿用 RobinColor，以便覆盖升级。

## 兼容性

| Windows 上的 Navisworks Manage / Simulate | 验证情况 |
| --- | --- |
| 2027 | Manage 实机测试通过 |
| 2019–2026 | 已逐版通过 API 编译，未做各版本实机测试 |
| 2017–2018 | 安装脚本支持识别，尚未验证 |

安装脚本调用 Windows 的 .NET Framework 4.x 编译器，引用目标版本自带的 Autodesk.Navisworks.Api.dll。无需 Visual Studio。安装包不分发 Autodesk 程序库或模型。

如果未自动识别安装目录，在解压目录打开 PowerShell，按实际路径运行以下命令。

```powershell
powershell.exe -NoProfile -File .\Install.ps1 -NavisPath "C:\Program Files\Autodesk\Navisworks Manage 2027"
```

## English quick start

<img src="english.png" width="320" alt="EasyColor English panel">

Close Navisworks, extract [EasyColor.zip](https://github.com/1164origami/EasyColor/releases/latest/download/EasyColor.zip) and run `Install.cmd`. Open **Add-Ins → EasyColor** and click **EN**. Select objects and click a color. Right-click a recent color to pin or unpin it.

Use **Default ▾ → Save as new scheme** to copy the palette. **Names** assigns labels to RGB values. **Legend** shows the marked geometry count per color. Schemes and language are saved locally. Switching schemes does not repaint the model. **Restore selected** and **Restore group** revert to the permanent colors recorded before EasyColor first changed them, replacing later color edits.

## 回归测试

在装有 Navisworks Manage 2027 和自带 Construction Worker 01 样例的电脑上，从源码目录运行以下命令。测试启动独立实例，在临时目录保存测试模型、日志和独立的颜色记录。

```powershell
powershell.exe -NoProfile -File .\tests\Test.ps1 -NavisPath "C:\Program Files\Autodesk\Navisworks Manage 2027"
```

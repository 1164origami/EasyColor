# EasyColor

**Navisworks 快速着色插件 · v1.2.0 · 作者 Robin**

在模型、选择树或查找结果里选中管线、阀门等对象，点一下色块即可标记。之后可以按颜色找回整组对象，也可以一次恢复整组原色。

[下载安装包](https://github.com/1164origami/EasyColor/releases/latest/download/EasyColor.zip) · [使用说明](使用说明.txt) · [版本记录](https://github.com/1164origami/EasyColor/releases)

<img src="panel.png" width="360" alt="EasyColor 实测面板，安装进度方案，紫色标为缺料">

## 安装、升级与卸载（Windows）

**请用 Navisworks Manage，不要用 Freedom。** Freedom 不能加载 EasyColor 附加模块，不能靠换安装目录解决；本包不面向 Simulate。

1. 保存正在编辑的模型并退出目标版本的 Manage。下载并完整解压 EasyColor.zip：将里面的 **EasyColor 文件夹** 放到目标 Manage 安装目录。正确结构是 `…\Navisworks Manage 2027\Roamer.exe` 和 `…\Navisworks Manage 2027\EasyColor\Install.cmd`；不要在压缩包里双击，不要只复制脚本，也不要把这个文件夹放进 Plugins。
2. 打开 **EasyColor** 文件夹，双击 **Install.cmd**（扩展名隐藏时显示 Install）。如果提示没有写入权限，右键 Install.cmd → **以管理员身份运行**。脚本使用该版本自带的 API 编译，成功后会显示安装位置 `Plugins\RobinColor`。未显示成功就不要当作装好了。
3. 重新启动刚才的 **Manage**，从 **附加模块 / Add-Ins → EasyColor** 打开面板，选一个对象试色，再用“恢复所选原色”验证。安装多个 Manage 版本时，分别在各自目录执行。升级时关掉目标版本，将新版解压到原 EasyColor 安装包文件夹后再运行 Install.cmd，不必先卸载。
4. 卸载：先保存、关闭目标 Manage，运行同目录 **Uninstall.cmd**，如提示权限不足以管理员身份重试。它只移除本插件的 DLL（插件目录空时一并移除）；其它插件、配色方案及模型文件不动。成功后再开 Manage，确认 EasyColor 入口已消失。卸载不会撤回已保存的模型着色；如要还原，请先在插件里恢复并另存模型。解压出的 EasyColor 文件夹可留作重装。

## 着色与恢复入门

1. 选中对象，使用红、黄、绿、蓝或自定义 RGB。默认取消高亮，便于看清实际颜色。
2. 第二排左键复用，右键固定或取消固定。左上角有三角标记的色块保持原位，其他位置按最近使用顺序更新。
3. 在下拉框选择色号或“全部已着色”，再点“选中该组”或“恢复该组原色”。只想恢复几个对象时，直接选中它们，点“恢复所选原色”。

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
## 版本与兼容性

| 项目 | 证据范围 |
| --- | --- |
| Windows Navisworks Manage 2017、2019、2024、2026、2027 | 用户既有版本实测反馈；不等于本次新版在五个版本逐一回归。 |
| v1.2.0 + Manage 2027 | 实机 API 功能回归和统一着色后的选择／焦点性能对照；其它年份的本版现场表现待复测。 |
| Navisworks Freedom | 不支持加载 EasyColor，安装脚本会拒绝。 |

v1.2.0 避免面板、图例重新获得焦点时逐个重读着色几何体和原色记录，只在颜色集合变化时更新数量。换色、恢复、撤销和重做仍保留完整数据检查。此优化针对插件开着时的停顿，不保证消除宿主图形拾取、高亮或首次大批着色的耗时。

Windows 需要 .NET Framework 4.x 编译器和安装版 Manage 自带的 API；无需 Visual Studio。安装包不分发 Autodesk 程序集或模型。若自定义安装目录未被识别，请确认目录内有 Roamer.exe 和 Autodesk.Navisworks.Api.dll，且属于 Manage。可在解压目录指定目标：

```powershell
.\Install.cmd -NavisPath "C:\Program Files\Autodesk\Navisworks Manage 2027"
.\Uninstall.cmd -NavisPath "C:\Program Files\Autodesk\Navisworks Manage 2027"
```

## English quick start

<img src="english.png" width="320" alt="EasyColor English panel">

Close Navisworks **Manage** (Freedom is not supported), extract [EasyColor.zip](https://github.com/1164origami/EasyColor/releases/latest/download/EasyColor.zip) into a child folder of your Manage installation and run `Install.cmd` there. To uninstall, close Manage and run `Uninstall.cmd` from the same folder. Open **Add-Ins → EasyColor** and click **EN**. Select objects and click a color. Right-click a recent color to pin or unpin it.

Use **Default ▾ → Save as new scheme** to copy the palette. **Names** assigns labels to RGB values. **Legend** shows the marked geometry count per color. Schemes and language are saved locally. Switching schemes does not repaint the model. **Restore selected** and **Restore group** revert to the permanent colors recorded before EasyColor first changed them, replacing later color edits.

## 回归测试

在装有 Navisworks Manage 2027 和自带 Construction Worker 01 样例的电脑上，从源码目录运行以下命令。测试启动独立实例，在临时目录保存测试模型、日志和独立的颜色记录。

```powershell
powershell.exe -NoProfile -File .\tests\Test.ps1 -NavisPath "C:\Program Files\Autodesk\Navisworks Manage 2027"
```

版本 1.2.0 的实机对照：同一模型副本、同色着色 6,000 个几何体，剔除预热后各测 5 次。面板激活回调（含消息泵）中位数从 1,258.90 ms 降至 <0.01 ms，最大值从 1,623.21 ms 降至 0.01 ms。宿主 API 单选一个几何体（含消息泵）中位数为 3.20 / 1.65 ms。此处不是对全厂模型物理鼠标点选至画面重绘的计时。

可用 `Package.ps1` 生成安装包，再用 `tests/TestPackage.ps1 -NavisPath "…"` 验证压缩包内的安装／卸载入口（临时模拟目录，不改在用安装）。用 `tests/Benchmark.ps1 -NavisPath "…" -SamplePath "…\样例.nwd"` 对本地 NWD 副本进行性能对照，原件不保存也不打包。

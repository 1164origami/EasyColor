# EasyColor

**Navisworks 快速着色插件 · v1.3.0 · 作者 Robin**

在模型、选择树或查找结果里选中管线、阀门等对象，点一下色块即可标记。之后可以按颜色找回整组对象，也可以一次恢复整组原色。

[下载安装包](https://github.com/1164origami/EasyColor/releases/latest/download/EasyColor.zip) · [使用说明](使用说明.txt) · [版本记录](https://github.com/1164origami/EasyColor/releases)

<img src="panel.png" width="360" alt="EasyColor 实测面板，安装进度方案，紫色标为缺料">

## 首次安装（Windows · Navisworks Manage）

1. 保存模型，退出目标版本的 Manage。下载发行页附件 EasyColor.zip，完整解压。Freedom 无法加载附加模块，本包不面向 Simulate。
2. 将解压出的 EasyColor 文件夹放在 Roamer.exe 旁边。例如安装目录下应同时有 Roamer.exe 和 EasyColor\Install.cmd。不要放进 Plugins，也不要直接在压缩包内运行。
3. 双击 Install.cmd。若提示没有写入权限，右键以管理员身份运行。看到安装成功后重新打开 Manage，进入“附加模块 / Add-Ins → EasyColor”，确认标题为 EasyColor 1.3，面板有“隐藏该组”和“显示该组”。多版本 Manage 需分别安装。

## 从 1.0、1.1 或 1.2 直接升级

1. 保存模型并关闭 Manage。用新版完整覆盖原来解压的 EasyColor 文件夹，或将旧安装包文件夹改名备份后再解压。不要只替换 Install.cmd。
2. 运行新版 Install.cmd，按首次安装第 3 步检查。无需逐级升级或先卸载。脚本会替换 Plugins\RobinColor\RobinColor.dll。若提示同名文件身份无法确认，请保留文件并核实来源。
3. 保留 %LOCALAPPDATA%\RobinColor 下的个人配置。安装不会改写 NWD 文件。旧模型若缺少集合成员，按下方步骤补齐并另存副本。需要共享带自定义集合名的模型时，先让其他电脑也升级至 1.3。

## 卸载

退出 Manage，运行同目录的 Uninstall.cmd。卸载保留个人设置和模型中的着色记录。

## 整组隐藏与显示

1. 在下拉框选绿色 #00FF00 或其他颜色组，核对数量。需要先看范围时可点“选中该组”。
2. 点“隐藏该组”。命令按下拉框中的整个色组执行，无需先在模型里逐个选择。选“全部已着色”会操作所有已登记的色组。
3. 点“显示该组”可显示整组，包括此前单独隐藏的组内成员。若只想退回刚才的隐藏状态，用“撤销上一步”。父项仍隐藏时需先显示父项。“恢复该组原色”会移除着色记录，不能用于取消隐藏。
4. 若数量明显偏少，先点“补齐集合…”核对扫描结果。补齐只在手动触发时扫描，可能包含原本就同色的对象。

## 着色与恢复入门

1. 选中对象，使用红、黄、绿、蓝或自定义 RGB。默认取消高亮，便于看清实际颜色。
2. 第二排左键复用，右键固定或取消固定。左上角有三角标记的色块保持原位，其他位置按最近使用顺序更新。
3. 在下拉框选择色号或“全部已着色”，再点“选中该组”或“恢复该组原色”。只想恢复几个对象时，直接选中它们，点“恢复所选原色”。

## 补齐和命名集合

选择色组后点“补齐集合…”，扫描全模型中永久色与该色号一致、尚未加入任何 EasyColor 色组的几何体。没有对应色组时，选择“全部已着色”或在空列表下点“补齐集合…”，再选颜色。扫描可能需要几分钟，可取消。核对命中数量后再确认。原生同色和隐藏对象也会计入，临时高亮和视点颜色不计入。只补集合，不重新涂色。加入时的永久色作为恢复色，不能从当前模型推断更早的颜色。只想登记部分对象时，选中它们再点同色按钮。

“命名”保存时同步修改当前模型中对应的集合，例如“已完成 · #00FF00”。留空重置为色号。勾选“同时用本方案覆盖所有色组名称”可一次同步已有方案，未命名的色组会恢复为色号。切换方案本身不改模型。撤销模型改名不回退本机方案。带名称的集合请用 1.3 或更高版本打开。要交给旧版插件继续编辑，请先用无自定义名称的方案覆盖全部色组名称并另存。

## 配色方案与图例

<img src="legend.png" width="320" alt="安装进度图例，按几何体显示已完成、缺料和待整改">

- **另存方案**　点击“默认方案 ▾”或当前方案名，选择“另存为新方案…”。输入名称后，插件会复制当前方案并切换到新方案。之后的修改自动保存。每套方案独立记住最近颜色、固定位置和颜色名称。
- **命名**　给预设色、最近色和模型中已标记的色号填写名称。例如，将红色命名为“待整改”。留空保存可恢复默认名称。名称按 RGB 匹配，切换方案只更新面板和图例，不改变模型。
- **图例**　打开可移动的独立窗口，显示当前模型中 EasyColor 已着色的颜色、名称、色号和几何体数量。可拖到模型旁截图。着色、恢复、撤销和重做后会自动更新。
- **语言**　点右上角 EN / 中文切换界面。自定义名称保留原文。集合名称保留色号以区分同名颜色。

## 保存与恢复

- 颜色、分组及集合名称随 NWD 保存，配色方案和语言保存在本机的 `%LOCALAPPDATA%\RobinColor\recent.xml`，不会随 NWD 传递。首次升级自动读取 v1.0 的 recent.txt，保留原文件。模型里的计数按几何体统计，一条管线可以包含多个几何体。
- 首次改色前已有的永久颜色会记入原色记录。恢复会覆盖此后其他工具设置的颜色，并保留当前透明度。可以移动整个 EasyColor 文件夹，请保留其内部选择集与原色记录。
- 面板可连续撤销或重做当前会话的着色操作。遇到其他编辑时停止，可改用 Navisworks 自带的撤销功能。
## 版本与兼容性

| 项目 | 证据范围 |
| --- | --- |
| Windows Navisworks Manage 2017、2019、2024、2026、2027 | 用户既有版本实测反馈；不等于本次新版在五个版本逐一回归。 |
| v1.3.0 + Manage 2027 | 补齐集合、同色登记、同步改名、选组、撤销及保存重开实测。 |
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

Upgrade directly from v1.0–1.2 by extracting the full package over the old installer folder and running Install.cmd with Manage closed. Choose a color group and click **Hide group** or **Show group**. Use **Undo** to restore prior visibility. **Find missing** can register ungrouped matches before hiding.

Use **Default ▾ → Save as new scheme** to copy the palette. **Names** assigns labels to RGB values. **Legend** shows the marked geometry count per color. Schemes and language are saved locally. Switching schemes does not repaint the model. **Restore selected** and **Restore group** revert to the permanent colors recorded before EasyColor first changed them, replacing later color edits.

## 回归测试

在装有 Navisworks Manage 2027 和自带 Construction Worker 01 样例的电脑上，从源码目录运行以下命令。测试启动独立实例，在临时目录保存测试模型、日志和独立的颜色记录。

```powershell
powershell.exe -NoProfile -File .\tests\Test.ps1 -NavisPath "C:\Program Files\Autodesk\Navisworks Manage 2027"
```

版本 1.2.0 的实机对照：同一模型副本、同色着色 6,000 个几何体，剔除预热后各测 5 次。面板激活回调（含消息泵）中位数从 1,258.90 ms 降至 <0.01 ms，最大值从 1,623.21 ms 降至 0.01 ms。宿主 API 单选一个几何体（含消息泵）中位数为 3.20 / 1.65 ms。此处不是对全厂模型物理鼠标点选至画面重绘的计时。

可用 `Package.ps1` 生成安装包，再用 `tests/TestPackage.ps1 -NavisPath "…"` 验证压缩包内的安装／卸载入口（临时模拟目录，不改在用安装）。用 `tests/Benchmark.ps1 -NavisPath "…" -SamplePath "…\样例.nwd"` 对本地 NWD 副本进行性能对照，原件不保存也不打包。

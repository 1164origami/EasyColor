# EasyColor

**Navisworks 快速着色插件 · 作者 Robin**

在模型、选择树或查找结果里选中管线、阀门等对象，点一下色块即可标记。之后可以按颜色找回整组对象，也可以一次恢复整组原色。

[下载安装包](https://github.com/1164origami/EasyColor/releases/latest/download/EasyColor.zip) · [使用说明](使用说明.txt) · [版本记录](https://github.com/1164origami/EasyColor/releases)

<img src="panel.png" width="360" alt="EasyColor 实测面板，第二排第 2 和第 4 个颜色已固定">

## 快速上手

1. 关闭 Navisworks，完整解压安装包，运行 `Install.cmd`。安装目录需要管理员权限时，右键以管理员身份运行。检测到多个版本时按提示选择编号。
2. 启动 Navisworks，在 **附加模块 / Add-Ins → EasyColor** 打开面板。
3. 选中对象，使用红、黄、绿、蓝或自定义 RGB。默认取消高亮，便于看清实际颜色。
4. 第二排左键复用，右键固定或取消固定。左上角有三角标记的色块保持原位，其他位置按最近使用顺序更新。
5. 在下拉框选择色号或“全部已着色”，再点“选中该组”或“恢复该组原色”。只想恢复几个对象时，直接选中它们，点“恢复所选原色”。

## 保存与恢复

- 颜色和分组随 NWD 保存，最近与固定色保存在当前 Windows 用户的本机设置。模型里的计数按几何体统计，一条管线可以包含多个几何体。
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

## 回归测试

在装有 Navisworks Manage 2027 和自带 Construction Worker 01 样例的电脑上，从源码目录运行以下命令。测试启动独立实例，在临时目录保存测试模型、日志和独立的颜色记录。

```powershell
powershell.exe -NoProfile -File .\tests\Test.ps1 -NavisPath "C:\Program Files\Autodesk\Navisworks Manage 2027"
```

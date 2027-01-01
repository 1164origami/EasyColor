# EasyColor

[![License: GPL v3](https://img.shields.io/badge/License-GPLv3-blue.svg)](LICENSE)
[![Release](https://img.shields.io/github/v/release/1164origami/EasyColor?label=Release&color=2563eb)](https://github.com/1164origami/EasyColor/releases/latest)
[![Navisworks Manage](https://img.shields.io/badge/Navisworks%20Manage-2017--2027-0ea5e9.svg)](#验证与兼容性)
[![Platform](https://img.shields.io/badge/Platform-Windows%20x64-64748b.svg)](#3-步快速安装windows--navisworks-manage-20172027)
[![Privacy](https://img.shields.io/badge/Telemetry-None%20%7C%20100%25%20Local-10b981.svg)](SECURITY.md)

**Navisworks 快速着色与进度标记插件（原生停靠 · 置顶小窗 · 国内直连静默更新 · 纯源码透明编译）· v1.6.1 · 作者 Robin**

在 Navisworks 模型、选择树或 **[EasyFind](https://github.com/1164origami/EasyFind)** 查找结果中选中管线、阀门、支架，点一下色块即可完成标记；随时按颜色整组选中、隐藏、显示或一键恢复原色，并自带跨电脑防丢记录。

[下载最新版安装包](https://github.com/1164origami/EasyColor/releases/latest/download/EasyColor.zip) · [离线图文指南](快速上手.html) · [纯文本说明](使用说明.txt) · [安全与校验声明](SECURITY.md) · [配套插件：EasyFind](https://github.com/1164origami/EasyFind)

> **官方配套双插件**：与 **[EasyFind](https://github.com/1164origami/EasyFind)**（67 万对象全厂 NWD 毫秒级位号查找）深度联动——在 EasyFind 搜出管线/阀门/支架点「全选命中」，再在 EasyColor 点色块一键整批着色；保存模型时双方缓存与记录无缝协同。

<p>
  <img src="panel.png" width="330" alt="EasyColor v1.6.1 主面板">
  <img src="legend.png" width="300" alt="EasyColor v1.6.1 交互式图例">
</p>

## 3 步快速安装（Windows · Navisworks Manage 2017–2027）

1. **保存并关闭** Navisworks Manage（注：Freedom 无法加载附加模块，本插件不面向 Simulate）。
2. 将 `EasyColor.zip` **完整解压到任意目录**（桌面、下载目录或工具目录均可，无需手动搬到 `Roamer.exe` 旁边，也不要直接在压缩包内运行）。
3. 双击 `Install.cmd`：脚本会自动识别本机已安装的 Manage 版本，用目标版本自带 API 编译并校验；若目录需要管理员权限会自动提示确认提权。
4. 重新打开 Manage，点顶部菜单 **附加模块 / Add-Ins → EasyColor**（标题显示 `EasyColor 1.6.1`，支持像 EasyFind 一样停靠侧边栏、合并标签页或自由浮动）。

> **升级与卸载**：从 `v1.0–v1.4` 升级无需先卸载，直接解压新版覆盖并双击 `Install.cmd` 即可，个人配色方案与模型记录完全保留。卸载时关闭 Manage 双击 `Uninstall.cmd`。若自动检测未发现自定义安装路径，可用命令行指定：`.\Install.cmd -NavisPath "C:\Program Files\Autodesk\Navisworks Manage 2027"`。

## 3 步上手使用

1. **选对象**：在 3D 视口、选择树或 **EasyFind** 中选中管线/阀门/支架（面板顶部绿条会实时提示「已选 X 个几何体」）。
2. **点色块**：点击顶部 4 个状态色块（全新安装默认启用「管道安装进度」：`未安装 / 待安装 / 已安装 / 未到货`），或点击第二排自定义色 / `自定义 RGB…`；默认操作后自动取消选中高亮，直观看清真实颜色。
3. **整组管理**：在下方「按颜色整组操作」下拉框选择某个颜色组或「全部已着色」，一键 **选中该组 / 隐藏该组 / 显示该组 / 恢复该组原色**。随时点击面板右上角 **`?`** 查看一屏速查。

## 实用高效功能

- **工程示例与自由方案**：点击蓝色方案胶囊（如 `管道安装进度 ▾`）可在内置 3 套工程方案（`管道安装进度`、`管道试压进度`、`现场问题整改`）及自建方案间切换，并自动同步模型中的颜色集合名（保留 RGB 色号、不改颜色与隐藏状态）。
- **自定义色右键固定**：第二排 4 个自定义色槽支持左键复用、**右键固定/取消固定**（左上角带三角固定标）。
- **原生停靠 + 置顶小窗双模式**：主面板为 Navisworks 原生停靠面板（可停靠左/右侧边栏、与 EasyFind 或选择树叠成标签页、自动隐藏或拖出浮动，卡片随宽窄自适应）；点右上角 **`小窗`** 则自动收起停靠面板并弹出始终置顶的迷你色条（8 个色块 + `恢复所选` / `↶ 撤销` / `展开 ⤢`），点 `展开 ⤢`、双击标题栏或点 `×` 即刻回到原停靠面板。
- **交互式浮动图例**：点 **`图例`** 弹出干净可截图的图例窗口（带合计行）；**单击图例任意行**即可直接选中该颜色组。
- **跨插件联动 EasyFind**：在 EasyFind 搜出某条管线或某类支架点「全选命中」后，在 EasyColor 点一下色块即可整批上色；保存 NWD 时 EasyColor 的着色、隐藏与写内置记录均不会误废 EasyFind 本地索引。
- **国内可用 GitHub 静默检查更新（不弹窗、不强制、强制 SHA-256 校验）**：启动时在后台温和检查更新（6 小时冷却，离线或已是最新时完全静默无任何弹窗）；默认优先直连 GitHub，中国大陆无代理环境下自动切换国内多通道镜像（`jsDelivr` 清单 + `gh-proxy` / `ghfast` / `ghproxy` 等，并支持自定义 HTTPS 加速前缀），所有非官方通道下载均执行**强制 SHA-256 校验**，校验不通过自动放弃并切换下一通道。点击面板右上角 **`?`** 还可直接查看项目 GitHub 图标与蓝色原始仓库链接。

<img src="mini.png" width="330" alt="EasyColor v1.6.1 置顶小窗">

## 跨电脑交接与维护（平时不用管，异常自动提醒）

日常工作只需正常保存 NWD，EasyColor 会自动将着色记录写入模型自带数据库（单文件传递，无需额外文件）。

- 点击卡片右上角 **`交接与维护 ▾`** 可打开：
  - **模型内置记录**：若接收同事发来的 NWD 时发现集合丢失或数量不符，按钮会自动变黄提示 **`⚠ 维护核对 ▾`**。点开即可查看精确差异统计，一键 **恢复集合**（若个别对象被手工改色/变动，支持查看明细并 **仅恢复匹配项**，绝不重新涂色或改动隐藏状态）。
  - **补齐遗漏集合**：针对早期旧版插件留下的未入组同色对象，支持按当前选区或全模型分批扫描、预览数量并确认加入集合。

## English Quick Start

<img src="english.png" width="330" alt="EasyColor v1.6.1 English panel">

Close Navisworks **Manage**, extract `EasyColor.zip` anywhere, and double-click `Install.cmd` (auto-detects Manage and prompts for elevation if needed). Open **Add-Ins → EasyColor**, click **EN**, and click **?** for the 1-screen guide. Select items in the model (or via EasyFind), click any swatch to color, right-click custom swatches to pin, click **Legend** to screenshot or click rows to select groups, or click **Mini** for a topmost strip with Restore/Undo/Expand. Open **Maintenance ▾** for embedded NWD handover records and missing-set scans.

## 验证与兼容性

| 项目 | 验证情况 |
| --- | --- |
| Windows Navisworks Manage 2027 | v1.6.1 实机全量自动化回归 **175 项全部通过**（含 GitHub 直连与国内镜像 `release.json`/SHA-256 校验、零弹窗更新条、`?` 速查窗 GitHub 项目链接卡片、原生停靠面板宽/窄自适应、小窗与停靠互切、重名集合容错、损坏配置自愈、图例单击选组、内置记录明细与安全部分恢复、与 EasyFind v1.4.1 协同保存、安装包 MOTW 隔离安装/升级/卸载/Freedom 拒绝校验）。 |
| Manage 2017–2026 | 安装器自动识别并支持 Manage 2017–2027（API v14–24），使用目标电脑本地 Manage API 编译；已通过最小 Manage 2017（API v14）零警告编译验证，本次完整实机回归宿主机为 Manage 2027。 |
| Navisworks Freedom | 不支持加载附加模块，安装脚本会自动拒绝。 |

源码目录运行回归与打包验证：

```powershell
powershell.exe -NoProfile -File .\tests\Test.ps1 -NavisPath "C:\Program Files\Autodesk\Navisworks Manage 2027"
powershell.exe -NoProfile -File .\Package.ps1
powershell.exe -NoProfile -File .\tests\TestPackage.ps1 -NavisPath "C:\Program Files\Autodesk\Navisworks Manage 2027"
```

## 开源协议与项目保护声明 / License & Legal Notice

- **开源协议（GPL-3.0-only）**：本项目采用 [GNU General Public License v3.0](LICENSE) 开源（Copyright © 2026–2027 Robin / `1164origami`）。
  - 个人与企业可**永久免费**在内部工程项目中使用。
  - **防闭源套壳与强制署名**：任何对外再分发、二次修改、衍生作品、重新打包或商业捆绑，**必须保留原作者与本项目原始出处（见 [NOTICE](NOTICE)）并按 GPL-3.0 协议公开全部完整源代码**。
  - *历史版本说明*：`v1.6.1` 及此前已发布的版本继续遵循其发布时的 MIT 协议；此后所有新提交与后续发布版本均受 `GPL-3.0-only` 保护。
- **官方渠道与源码透明防篡改**：本仓库（`https://github.com/1164origami/EasyColor`）为**唯一官方发布渠道**，不分发任何闭源二进制 DLL（安装脚本在用户本机使用 Windows 自带 `csc.exe` 透明编译）。请核对 Release 页面及 `release.json` 中的 `SHA-256`，切勿运行来源不明的第三方魔改安装包；详见 [SECURITY.md](SECURITY.md)。
- **名称边界与非冒充声明**：GPL-3.0 仅授予代码使用许可，不授予使用「EasyColor」「Robin」名义冒充官方发布或暗示官方背书的权利；第三方修改版对外分发时须明确标明已修改。
- **Autodesk / Navisworks 商标与独立性声明**：`Autodesk®` 与 `Navisworks®` 是 Autodesk, Inc. 及其子公司的注册商标。本项目为独立开源项目，与 Autodesk 官方无任何关联、赞助或背书关系；仓库与安装包均**不包含任何 Autodesk 专有 DLL 或 SDK 文件**。
- **工程免责与零遥测隐私声明**：本软件按「现状（AS IS）」提供，不对任何工程数据损失承担保证责任，**批量修改重要生产 NWD/NWF 模型前请先做好备份**。本插件**零遥测、零模型数据上传**，个人配色仅存本机 `%LOCALAPPDATA%\RobinColor\recent.xml`。

> **English Legal Summary:** EasyColor is free and open-source software licensed under **GPL-3.0-only** (releases `<= v1.6.1` remain under MIT as originally published). Any redistributed modification or repackaging must retain original copyright attribution ([NOTICE](NOTICE)) and release full corresponding source code under GPL-3.0. `Autodesk®` and `Navisworks®` are trademarks of Autodesk, Inc.; this independent project is not affiliated with Autodesk and distributes **zero** Autodesk binaries. Provided "AS IS" with **zero telemetry**; always back up production models before bulk edits. See [SECURITY.md](SECURITY.md) for official SHA-256 verification and vulnerability reporting.

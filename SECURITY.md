# 安全与官方分发声明 / Security & Official Distribution Policy

## 1. 唯一官方发布渠道 / Official Release Channel

**EasyColor** 仅通过以下官方 GitHub 仓库发布源代码与安装包：

- 仓库主页：https://github.com/1164origami/EasyColor
- 官方 Release：https://github.com/1164origami/EasyColor/releases

> **防篡改提醒**：请勿运行来自第三方网盘、非官方下载站或未知群转发的未校验 EXE / 闭源 DLL。官方安装包**不包含任何闭源二进制 DLL**——只含透明可审计的 C# 源码与安装脚本，在你的本机用 Windows 自带 `.NET Framework csc.exe` 与本机已安装的 Navisworks Manage API 现场编译。

## 2. 安装包 SHA-256 校验 / Package Checksum Verification

每个官方 Release 页面正文及仓库根目录 `release.json` 均公布精确的 `SHA-256` 校验码。下载 `EasyColor.zip` 后，可在 PowerShell 中核对：

```powershell
Get-FileHash -Algorithm SHA256 .\EasyColor.zip
```

插件内置的静默自动更新器在通过中国大陆镜像通道下载时，会**强制执行 SHA-256 逐字节校验**；若镜像返回异常内容或校验不匹配，将自动丢弃并切换下一通道，绝不执行未校验文件。

## 3. 隐私与零遥测保证 / Privacy & Zero Telemetry

- **零遥测、零模型上传**：本插件不会收集或上传任何模型文件、几何信息、项目名称、设备/管线位号或用户信息。
- **最小网络访问**：仅在启用自动更新或用户手动点击「检查更新」时，向 GitHub（或只读加速镜像）发送只读 `GET` 请求获取最新版本号与 `SHA-256`。在完全离线环境下自动保持静默，不影响任何功能。
- **纯本地数据**：个人配色方案与语言偏好仅保存在本机 `%LOCALAPPDATA%\RobinColor\recent.xml`。

## 4. 安全漏洞私密反馈 / Reporting a Vulnerability

如发现安全问题（例如更新校验绕过、安装脚本权限风险、恶意配置文件解析问题等），**请勿在公开 Issue 中直接贴出可利用细节**，请通过以下方式私密反馈：

- 使用本仓库的 **GitHub Private Vulnerability Reporting**：前往 [Security Advisories](https://github.com/1164origami/EasyColor/security/advisories/new) 提交私密报告。
- 提交公开 Bug Issue 时，**切勿上传或粘贴涉密工程 NWD 模型、项目名称或完整位号清单**。

## 5. 支持的版本 / Supported Versions

| 版本 | 安全与兼容维护状态 |
| --- | --- |
| 最新 `v1.6.x` | 持续维护（支持 Navisworks Manage 2017–2027） |
| `<= v1.5.x` | 请升级至最新官方 Release |

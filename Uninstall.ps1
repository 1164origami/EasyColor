param([string]$NavisPath)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot\InstallSupport.ps1"

$root = Resolve-EasyColorRoot $NavisPath $PSScriptRoot
if (Invoke-EasyColorElevateIfNeeded $PSCommandPath $root) { return }

$dir = Join-Path $root 'Plugins\RobinColor'
$dll = Join-Path $dir 'RobinColor.dll'
Assert-EasyColorDll $dll
if (!(Test-Path -LiteralPath $dll -PathType Leaf)) {
    Write-Host "未找到已安装的 EasyColor：$dll" -ForegroundColor Yellow
    exit 0
}
try {
    Remove-Item -LiteralPath $dll -ErrorAction Stop
    if (@(Get-ChildItem -LiteralPath $dir -Force).Count -eq 0) { [IO.Directory]::Delete($dir, $false) }
} catch [UnauthorizedAccessException] {
    throw '没有删除权限。请关闭目标 Manage，右键 Uninstall.cmd 选择「以管理员身份运行」并重试。'
}
Write-Host "已卸载 $dll。本机配色方案、模型及解压文件夹均保留。" -ForegroundColor Green

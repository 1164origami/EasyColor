param([string]$NavisPath)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot\InstallSupport.ps1"

Write-Host '==================================================' -ForegroundColor Cyan
Write-Host '  EasyColor v1.6.1 安装程序 (Navisworks Manage 2017–2027)' -ForegroundColor Cyan
Write-Host '==================================================' -ForegroundColor Cyan

$NavisPath = Resolve-EasyColorRoot $NavisPath $PSScriptRoot
if (Invoke-EasyColorElevateIfNeeded $PSCommandPath $NavisPath) { return }

$api = Join-Path $NavisPath 'Autodesk.Navisworks.Api.dll'
$out = Join-Path $NavisPath 'Plugins\RobinColor'
$compiler = "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (!(Test-Path -LiteralPath $compiler)) {
    throw '缺少 Windows .NET Framework 4.x x64 编译器 (csc.exe)，请先修复 .NET Framework。'
}

$dest = Join-Path $out 'RobinColor.dll'
Assert-EasyColorDll $dest
$pending = Join-Path $out ([guid]::NewGuid().ToString() + '.tmp')
$build = Join-Path $env:TEMP ('easycolor-build-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $build | Out-Null
$tmp = Join-Path $build 'RobinColor.dll'

try {
    Write-Host "正在使用目标版本 API 编译 EasyColor v1.6.1..." -ForegroundColor Gray
    & $compiler /nologo /target:library /platform:x64 /optimize+ "/out:$tmp" "/reference:$api" /r:System.IO.Compression.FileSystem.dll `
        "$PSScriptRoot\Paint.cs" "$PSScriptRoot\Records.cs" "$PSScriptRoot\Panel.cs" "$PSScriptRoot\Schemes.cs" "$PSScriptRoot\Dialogs.cs" "$PSScriptRoot\Updater.cs"
    if ($LASTEXITCODE -ne 0) { throw '编译失败，现有安装未做任何改动。' }
    try {
        [IO.Directory]::CreateDirectory($out) | Out-Null
        [IO.File]::Copy($tmp, $pending)
        if ([IO.File]::Exists($dest)) {
            [IO.File]::Replace($pending, $dest, [NullString]::Value)
        } else {
            [IO.File]::Move($pending, $dest)
        }
    } catch [UnauthorizedAccessException] {
        throw '没有写入权限，请关闭 Navisworks，右键 Install.cmd 选择「以管理员身份运行」。'
    } catch [IO.IOException] {
        throw "安装失败，请先关闭 Navisworks 并检查插件目录：$($_.Exception.Message)"
    }
    $sha = [Security.Cryptography.SHA256]::Create()
    try {
        $h1 = [BitConverter]::ToString($sha.ComputeHash([IO.File]::ReadAllBytes($tmp)))
        $h2 = [BitConverter]::ToString($sha.ComputeHash([IO.File]::ReadAllBytes($dest)))
    } finally { $sha.Dispose() }
    if ($h1 -ne $h2) {
        throw '文件写入后 SHA-256 校验不一致，请重试。'
    }
    $ver = (Get-Item -LiteralPath $dest).VersionInfo.FileVersion
    Write-Host ''
    Write-Host "安装成功！EasyColor v$ver 已安装并校验通过。" -ForegroundColor Green
    Write-Host "安装位置：$dest" -ForegroundColor Gray
    Write-Host '下一步：重新打开 Navisworks Manage → 顶部菜单「附加模块 / Add-Ins」→ 点击「EasyColor」。' -ForegroundColor White
    Write-Host '提示：首次使用可点面板右上角「?」或双击解压目录内的「快速上手.html」。' -ForegroundColor Gray
} finally {
    if (Test-Path -LiteralPath $pending) { Remove-Item -LiteralPath $pending -Force -ErrorAction SilentlyContinue }
    if (Test-Path -LiteralPath $tmp) { Remove-Item -LiteralPath $tmp -Force -ErrorAction SilentlyContinue }
    if (Test-Path -LiteralPath $build) { Remove-Item -LiteralPath $build -Recurse -Force -ErrorAction SilentlyContinue }
}

param([string]$NavisPath)
$ErrorActionPreference='Stop'
. "$PSScriptRoot\InstallSupport.ps1"
$NavisPath=Resolve-EasyColorRoot $NavisPath $PSScriptRoot
$api=Join-Path $NavisPath 'Autodesk.Navisworks.Api.dll'
$out=Join-Path $NavisPath 'Plugins\RobinColor'
$compiler="$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if(!(Test-Path -LiteralPath $compiler)){throw "缺少 .NET Framework 4.x 编译器，请先修复或安装 .NET Framework。"}
$dest=Join-Path $out RobinColor.dll
Assert-EasyColorDll $dest
$pending=Join-Path $out ([guid]::NewGuid().ToString()+".tmp")
$build=Join-Path $env:TEMP ([guid]::NewGuid().ToString())
New-Item -ItemType Directory -Path $build | Out-Null
$tmp=Join-Path $build RobinColor.dll
try {
    & $compiler /nologo /target:library /optimize+ "/out:$tmp" "/reference:$api" "$PSScriptRoot\Paint.cs" "$PSScriptRoot\Panel.cs" "$PSScriptRoot\Schemes.cs" "$PSScriptRoot\Dialogs.cs"
    if($LASTEXITCODE -ne 0){throw '此版本编译失败，未安装。'}
    try {
        [IO.Directory]::CreateDirectory($out) | Out-Null
        [IO.File]::Copy($tmp,$pending)
        if([IO.File]::Exists($dest)) {
            [IO.File]::Replace($pending,$dest,[NullString]::Value)
        } else {
            [IO.File]::Move($pending,$dest)
        }
    } catch [UnauthorizedAccessException] {
        throw "没有写入权限，请关闭 Navisworks，右键以管理员身份运行 Install.cmd。"
    } catch [IO.IOException] {
        throw "安装失败，请先关闭 Navisworks 并检查插件目录。$($_.Exception.Message)"
    }
    Write-Host "已安装 EasyColor v1.3.0 到 $out 。下次启动后，在附加模块中打开 EasyColor（作者 Robin）。"
} finally {
    if(Test-Path -LiteralPath $pending){Remove-Item -LiteralPath $pending}
    if(Test-Path $tmp){Remove-Item -LiteralPath $tmp}
    Remove-Item -LiteralPath $build
}

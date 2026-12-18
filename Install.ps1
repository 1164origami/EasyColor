param([string]$NavisPath)
$ErrorActionPreference='Stop'
if (!$NavisPath) {
    $dirs=@(Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\*' |
        Where-Object { $_.DisplayName -match '^Autodesk Navisworks (Manage|Simulate) (201[7-9]|202[0-7])$' -and $_.InstallLocation } |
        ForEach-Object { $_.InstallLocation } |
        Where-Object { Test-Path (Join-Path $_ 'Autodesk.Navisworks.Api.dll') } | Sort-Object -Unique)
    if (!$dirs.Count) {throw "未找到 Navisworks。请用 -NavisPath 指定包含 Roamer.exe 的安装目录。"}
    $choice=1
    if ($dirs.Count -gt 1) {
        for($i=0;$i -lt $dirs.Count;$i++){Write-Host "[$($i+1)] $($dirs[$i])"}
        $choice=Read-Host "请选择要安装的版本编号"
        if($choice -notmatch "^[1-9][0-9]*$" -or [int]$choice -gt $dirs.Count){throw "编号无效，未安装。"}
    }
    $NavisPath=$dirs[([int]$choice-1)]
}
$NavisPath=(Get-Item -LiteralPath $NavisPath).FullName
$api=Join-Path $NavisPath 'Autodesk.Navisworks.Api.dll'
if (!(Test-Path -LiteralPath $api)) {throw "未找到 $api"}
$out=Join-Path $NavisPath 'Plugins\RobinColor'
$compiler="$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if(!(Test-Path -LiteralPath $compiler)){throw "缺少 .NET Framework 4.x 编译器，请先修复或安装 .NET Framework。"}
$dest=Join-Path $out RobinColor.dll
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
    Write-Host "已安装到 $out 。下次启动后，在附加模块中打开 EasyColor（作者 Robin）。"
} finally {
    if(Test-Path -LiteralPath $pending){Remove-Item -LiteralPath $pending}
    if(Test-Path $tmp){Remove-Item -LiteralPath $tmp}
    Remove-Item -LiteralPath $build
}

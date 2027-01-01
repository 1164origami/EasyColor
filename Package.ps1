param(
    [string]$DeliveryCopy = 'D:\codex project\work\ec25\交付\EasyColor-v1.6.1.zip',
    [string]$Version = '1.6.1',
    [string]$Notes = 'v1.6.1：1)「?」速查窗新增 GitHub 图标、项目名称与可点击蓝色原始仓库链接；2) 安装器与检测覆盖 Navisworks Manage 2017–2027；3) 新增中国大陆无代理多通道镜像自动回退更新，非官方通道强制 SHA-256 校验并支持自定义 HTTPS 加速前缀。'
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$files = @(
    'Install.cmd','Uninstall.cmd','Install.ps1','Uninstall.ps1','InstallSupport.ps1',
    'LICENSE','NOTICE','SECURITY.md','Paint.cs','Records.cs','Panel.cs','Schemes.cs','Dialogs.cs','Updater.cs',
    '快速上手.html','使用说明.txt','README.md','panel.png','mini.png','legend.png','english.png'
)
$out = Join-Path $PSScriptRoot 'dist'
[IO.Directory]::CreateDirectory($out) | Out-Null
$target = Join-Path $out 'EasyColor.zip'
$tmp = Join-Path $out ([guid]::NewGuid().ToString() + '.zip')
try {
    $z = [IO.Compression.ZipFile]::Open($tmp, [IO.Compression.ZipArchiveMode]::Create)
    try {
        foreach ($f in $files) {
            $e = $z.CreateEntry(('EasyColor/' + $f), [IO.Compression.CompressionLevel]::Optimal)
            $e.LastWriteTime = [DateTimeOffset]::new(2000,1,1,0,0,0,[TimeSpan]::Zero)
            $stream = $e.Open()
            try {
                $src = [IO.File]::OpenRead((Join-Path $PSScriptRoot $f))
                try { $src.CopyTo($stream) } finally { $src.Dispose() }
            } finally { $stream.Dispose() }
        }
    } finally { $z.Dispose() }
    if ([IO.File]::Exists($target)) { [IO.File]::Replace($tmp, $target, [NullString]::Value) }
    else { [IO.File]::Move($tmp, $target) }
    if ($DeliveryCopy) {
        [IO.Directory]::CreateDirectory((Split-Path -Parent $DeliveryCopy)) | Out-Null
        Copy-Item -LiteralPath $target -Destination $DeliveryCopy -Force
    }
    $sha = [Security.Cryptography.SHA256]::Create()
    try { $hash = [BitConverter]::ToString($sha.ComputeHash([IO.File]::ReadAllBytes($target))).Replace('-','').ToUpperInvariant() }
    finally { $sha.Dispose() }

    $tag = 'v' + $Version
    $manifestObj = [ordered]@{
        tag_name = $tag
        version = $Version
        asset = 'EasyColor.zip'
        sha256 = $hash
        html_url = "https://github.com/1164origami/EasyColor/releases/tag/$tag"
        download_url = "https://github.com/1164origami/EasyColor/releases/download/$tag/EasyColor.zip"
        notes = $Notes
    }
    $manifestJson = ($manifestObj | ConvertTo-Json -Depth 3) + "`r`n"
    [IO.File]::WriteAllText((Join-Path $PSScriptRoot 'release.json'), $manifestJson, (New-Object Text.UTF8Encoding($false)))
    Write-Output ("SHA256=" + $hash + "  Path=" + $target)
} finally {
    if ([IO.File]::Exists($tmp)) { [IO.File]::Delete($tmp) }
}

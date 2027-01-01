param([string]$DeliveryCopy = 'D:\codex project\work\ec25\交付\EasyColor-v1.6.0.zip')
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$files = @(
    'Install.cmd','Uninstall.cmd','Install.ps1','Uninstall.ps1','InstallSupport.ps1',
    'LICENSE','Paint.cs','Records.cs','Panel.cs','Schemes.cs','Dialogs.cs','Updater.cs',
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
    Get-FileHash -Algorithm SHA256 -LiteralPath $target
} finally {
    if ([IO.File]::Exists($tmp)) { [IO.File]::Delete($tmp) }
}

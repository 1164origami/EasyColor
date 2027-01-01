# Common to EasyColor Install and Uninstall. Supports extracting anywhere on Windows.
function Get-EasyColorManageRegistrations {
    $found = New-Object System.Collections.Generic.List[string]
    Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\*' -ErrorAction SilentlyContinue |
        Where-Object { $_.DisplayName -match 'Autodesk Navisworks Manage 20\d\d' -and $_.InstallLocation } |
        ForEach-Object { $found.Add($_.InstallLocation.Trim().TrimEnd('\')) }
    Get-ItemProperty 'HKLM:\SOFTWARE\Autodesk\Navisworks Manage\*', 'HKLM:\SOFTWARE\Autodesk\Navisworks Manage x64\*' -ErrorAction SilentlyContinue |
        ForEach-Object {
            if ($_.Location) { $found.Add($_.Location.Trim().TrimEnd('\')) }
            if ($_.InstallLocation) { $found.Add($_.InstallLocation.Trim().TrimEnd('\')) }
        }
    foreach ($baseDir in @(
        "$env:ProgramFiles\Autodesk",
        'C:\software\Autodesk',
        'D:\Program Files\Autodesk',
        'D:\software\Autodesk',
        'D:\Autodesk',
        'E:\Program Files\Autodesk',
        'E:\Autodesk'
    )) {
        if (Test-Path -LiteralPath $baseDir -PathType Container) {
            Get-ChildItem -LiteralPath $baseDir -Directory -Filter 'Navisworks Manage 20*' -ErrorAction SilentlyContinue |
                ForEach-Object { $found.Add($_.FullName.TrimEnd('\')) }
        }
    }
    return @($found | Where-Object { $_ } | Sort-Object -Unique)
}

function Test-EasyColorManage([string]$Path) {
    if (!$Path -or !(Test-Path -LiteralPath $Path -PathType Container)) { return $false }
    $root = (Get-Item -LiteralPath $Path).FullName.TrimEnd('\')
    if (!(Test-Path -LiteralPath (Join-Path $root 'Roamer.exe') -PathType Leaf) -or
        !(Test-Path -LiteralPath (Join-Path $root 'Autodesk.Navisworks.Api.dll') -PathType Leaf)) { return $false }
    $name = Split-Path -Leaf $root
    $swid = @(Get-ChildItem -LiteralPath $root -Filter '*.swidtag' -File -ErrorAction SilentlyContinue | ForEach-Object Name)
    if ($name -match '(Freedom|Simulate)' -or ($swid -match 'Navisworks[_ -](Freedom|Simulate)')) { return $false }
    $matched = ($swid -match 'Navisworks[_ -]Manage' -or $name -match '^Navisworks Manage 20\d\d$' -or
        [bool](@(Get-EasyColorManageRegistrations | Where-Object { $_ -ieq $root }).Count))
    if (!$matched) { return $false }
    try {
        $v = [Reflection.AssemblyName]::GetAssemblyName((Join-Path $root 'Autodesk.Navisworks.Api.dll')).Version
        # Navisworks 2017 = 14, 2018 = 15, ..., 2027 = 24
        return ($v.Major -ge 14)
    } catch {
        return $false
    }
}

function Test-EasyColorWriteAccess([string]$Dir) {
    try {
        $probeDir = $Dir
        while ($probeDir -and !(Test-Path -LiteralPath $probeDir -PathType Container)) {
            $probeDir = Split-Path -Parent $probeDir
        }
        if (!$probeDir) { return $false }
        $probe = Join-Path $probeDir ('.easycolor_write_test_' + [guid]::NewGuid().ToString('N'))
        [IO.File]::WriteAllText($probe, 'ok')
        Remove-Item -LiteralPath $probe -Force -ErrorAction SilentlyContinue
        return $true
    } catch {
        return $false
    }
}

function Invoke-EasyColorElevateIfNeeded([string]$ScriptPath, [string]$NavisRoot) {
    $pluginsDir = Join-Path $NavisRoot 'Plugins'
    if (Test-EasyColorWriteAccess $pluginsDir) { return $false }
    if ($env:EASYCOLOR_NONINTERACTIVE) {
        throw "没有写入权限：$pluginsDir 。请关闭 Navisworks，右键以管理员身份运行脚本。"
    }
    $id = [Security.Principal.WindowsIdentity]::GetCurrent()
    $principal = New-Object Security.Principal.WindowsPrincipal($id)
    if ($principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) { return $false }
    Write-Host ''
    Write-Host "目标目录需要管理员权限：$pluginsDir" -ForegroundColor Yellow
    $ans = Read-Host '是否立即弹出 UAC 以管理员身份继续？(Y/N，默认 Y)'
    if ($ans -and $ans.Trim() -notmatch '^(y|yes)$') {
        throw '已取消。你也可以右键 Install.cmd / Uninstall.cmd 选择「以管理员身份运行」。'
    }
    $argList = @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', "`"$ScriptPath`"", '-NavisPath', "`"$NavisRoot`"")
    $p = Start-Process -FilePath 'powershell.exe' -Verb RunAs -ArgumentList $argList -Wait -PassThru
    if ($p.ExitCode -ne 0) { throw "管理员子进程返回失败代码：$($p.ExitCode)" }
    return $true
}

function Resolve-EasyColorRoot([string]$NavisPath, [string]$Package) {
    if (!$NavisPath) {
        foreach ($p in @($Package, (Split-Path -Parent $Package))) {
            if (Test-EasyColorManage $p) { $NavisPath = $p; break }
            if ($p -and (Test-Path -LiteralPath (Join-Path $p 'Roamer.exe'))) {
                throw '此目录不是可识别的 Navisworks Manage 2017–2027，未执行。Freedom 无法加载附加模块。'
            }
        }
    }
    if (!$NavisPath) {
        $dirs = @(Get-EasyColorManageRegistrations | Where-Object { Test-EasyColorManage $_ } | Sort-Object -Unique)
        if ($dirs.Count -eq 1) {
            $NavisPath = $dirs[0]
            Write-Host "已自动检测到 Navisworks Manage：$NavisPath" -ForegroundColor Cyan
        } elseif ($dirs.Count -gt 1) {
            Write-Host '检测到多个 Navisworks Manage 版本：' -ForegroundColor Cyan
            for ($i = 0; $i -lt $dirs.Count; $i++) { Write-Host "  [$($i + 1)] $($dirs[$i])" }
            $n = Read-Host '请输入要操作的目标版本序号'
            if ($n -notmatch '^[1-9][0-9]*$' -or [int]$n -gt $dirs.Count) { throw '序号无效，未执行。' }
            $NavisPath = $dirs[([int]$n - 1)]
        } else {
            Write-Host '未自动检测到 Navisworks Manage 安装目录。' -ForegroundColor Yellow
            $NavisPath = (Read-Host '请粘贴 Navisworks Manage 安装目录（Roamer.exe 所在文件夹）').Trim().Trim('"')
        }
    }
    if (!(Test-EasyColorManage $NavisPath)) {
        throw "不是有效的 Navisworks Manage 2017–2027 安装目录：$NavisPath 。Freedom 无法加载附加模块。"
    }
    $root = (Get-Item -LiteralPath $NavisPath).FullName.TrimEnd('\')
    $exe = Join-Path $root 'Roamer.exe'
    if (Get-Process Roamer -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exe }) {
        throw '请先保存工作并关闭正在运行的此版本 Navisworks Manage，再重新运行安装/卸载。'
    }
    foreach ($relative in @('Plugins', 'Plugins\RobinColor', 'Plugins\RobinColor\RobinColor.dll')) {
        $file = Get-Item -LiteralPath (Join-Path $root $relative) -Force -ErrorAction SilentlyContinue
        if ($file -and ($file.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
            throw "检测到链接目录或符号链接，为安全起见未执行：$relative"
        }
    }
    return $root
}

function Assert-EasyColorDll([string]$Dest) {
    if (!(Test-Path -LiteralPath $Dest)) { return }
    $f = Get-Item -LiteralPath $Dest
    if ($f.PSIsContainer -or $f.VersionInfo.ProductName -ne 'EasyColor' -or $f.VersionInfo.CompanyName -ne 'Robin') {
        throw "找到同名文件但无法确认由 EasyColor 安装，已原样保留：$Dest"
    }
}

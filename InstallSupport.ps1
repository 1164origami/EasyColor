# Common to Install and Uninstall. Keep all operations inside the selected Manage installation.
function Test-EasyColorManage([string]$Path) {
    if (!$Path -or !(Test-Path -LiteralPath $Path -PathType Container)){return $false}
    $root=(Get-Item -LiteralPath $Path).FullName.TrimEnd('\')
    if (!(Test-Path -LiteralPath (Join-Path $root 'Roamer.exe') -PathType Leaf) -or
        !(Test-Path -LiteralPath (Join-Path $root 'Autodesk.Navisworks.Api.dll') -PathType Leaf)){return $false}
    $name=Split-Path -Leaf $root
    $swid=@(Get-ChildItem -LiteralPath $root -Filter '*.swidtag' -File -ErrorAction SilentlyContinue | ForEach-Object Name)
    if($name -match '(Freedom|Simulate)' -or ($swid -match 'Navisworks[_ -](Freedom|Simulate)')){return $false}
    if($swid -match 'Navisworks[_ -]Manage' -or $name -match '^Navisworks Manage 20\d\d$'){return $true}
    return [bool](@(Get-ManageRegistrations | Where-Object {$_.InstallLocation.TrimEnd('\') -eq $root}).Count)
}
function Get-ManageRegistrations {
    Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\*' -ErrorAction SilentlyContinue |
        Where-Object {$_.DisplayName -match '^Autodesk Navisworks Manage 20\d\d$' -and $_.InstallLocation}
}
function Resolve-EasyColorRoot([string]$NavisPath,[string]$Package) {
    if(!$NavisPath){
        foreach($p in @($Package, (Split-Path -Parent $Package))){
            if(Test-EasyColorManage $p){$NavisPath=$p;break}
            if($p -and (Test-Path -LiteralPath (Join-Path $p 'Roamer.exe'))){throw '此宿主不是可识别的 Navisworks Manage，未执行。Freedom 不支持此插件。'}
        }
    }
    if(!$NavisPath){
        $dirs=@(Get-ManageRegistrations | ForEach-Object {$_.InstallLocation.TrimEnd('\')} | Where-Object {Test-EasyColorManage $_} | Sort-Object -Unique)
        if($dirs.Count -eq 1){$NavisPath=$dirs[0]}
        elseif($dirs.Count -gt 1){
            for($i=0;$i -lt $dirs.Count;$i++){Write-Host "[$($i+1)] $($dirs[$i])"}
            $n=Read-Host '请选择目标 Manage 版本序号'
            if($n -notmatch '^[1-9][0-9]*$' -or [int]$n -gt $dirs.Count){throw '序号无效，未执行。'}
            $NavisPath=$dirs[([int]$n-1)]
        }else{$NavisPath=(Read-Host '请输入 Navisworks Manage 安装目录（Roamer.exe 所在目录）').Trim().Trim('"')}
    }
    if(!(Test-EasyColorManage $NavisPath)){throw '请指定 Navisworks Manage 安装目录。Freedom 无法加载附加模块。'}
    $root=(Get-Item -LiteralPath $NavisPath).FullName.TrimEnd('\')
    $exe=Join-Path $root 'Roamer.exe'
    if(Get-Process Roamer -ErrorAction SilentlyContinue | Where-Object {$_.Path -eq $exe}){throw "请先保存工作，关闭正在使用此版本的 Navisworks Manage，再重试。"}
    foreach($relative in @('Plugins','Plugins\RobinColor','Plugins\RobinColor\RobinColor.dll')){
        $file=Get-Item -LiteralPath (Join-Path $root $relative) -Force -ErrorAction SilentlyContinue
        if($file -and ($file.Attributes -band [IO.FileAttributes]::ReparsePoint)){throw "遇到链接目录/文件，未执行：$relative"}
    }
    return $root
}
function Assert-EasyColorDll([string]$Dest) {
    if(!(Test-Path -LiteralPath $Dest)){return}
    $f=Get-Item -LiteralPath $Dest
    if($f.PSIsContainer -or $f.VersionInfo.ProductName -ne 'EasyColor' -or $f.VersionInfo.CompanyName -ne 'Robin'){
        throw "找到同名文件但不能确认由 EasyColor 安装，已保留：$Dest"
    }
}

param([Parameter(Mandatory=$true)][string]$NavisPath,[string]$Zip)
$ErrorActionPreference='Stop'
if(!$Zip){$Zip=Join-Path (Split-Path -Parent $PSScriptRoot) 'dist\EasyColor.zip'}
$base=Join-Path ([IO.Path]::GetTempPath()) ('EasyColorPackage_'+[guid]::NewGuid())
$dir=Join-Path $base 'Navisworks Manage 2027'
$standalone=Join-Path $base 'DownloadsExtract'
[IO.Directory]::CreateDirectory($dir)|Out-Null
[IO.Directory]::CreateDirectory($standalone)|Out-Null
$old=$env:EASYCOLOR_NONINTERACTIVE
try{
    $env:EASYCOLOR_NONINTERACTIVE='1'
    Copy-Item -LiteralPath (Join-Path $NavisPath 'Autodesk.Navisworks.Api.dll') -Destination $dir
    [IO.File]::WriteAllText((Join-Path $dir 'Roamer.exe'),'test fixture')
    # Extract to an external folder (not next to Roamer.exe) AND add Mark-of-the-Web (ZoneId=3)
    Expand-Archive -LiteralPath $Zip -DestinationPath $standalone
    $pkg=Join-Path $standalone 'EasyColor'
    foreach($f in @('快速上手.html','使用说明.txt','README.md','Uninstall.cmd','Install.cmd','panel.png','mini.png','legend.png','english.png')) {
        if(!(Test-Path -LiteralPath (Join-Path $pkg $f))){throw "Missing $f"}
    }
    foreach($script in @('Install.cmd','Uninstall.cmd','Install.ps1','Uninstall.ps1','InstallSupport.ps1')) {
        Set-Content -LiteralPath (Join-Path $pkg $script) -Stream 'Zone.Identifier' -Value "[ZoneTransfer]`r`nZoneId=3"
    }
    $dll=Join-Path $dir 'Plugins\RobinColor\RobinColor.dll'
    function Invoke-Package([string]$cmd,[bool]$Success=$true,[string]$PathArg) {
        if($PathArg){& (Join-Path $pkg $cmd) -NavisPath $PathArg}
        else{& (Join-Path $pkg $cmd)}
        if(($LASTEXITCODE -eq 0) -ne $Success){throw "Unexpected exit $LASTEXITCODE : $cmd $PathArg"}
    }
    Invoke-Package 'Install.cmd' $true $dir
    if([Reflection.AssemblyName]::GetAssemblyName($dll).Version.ToString() -ne '1.6.1.0'){throw 'DLL version mismatch'}
    Invoke-Package 'Install.cmd' $true $dir
    $keep=Join-Path $dir 'Plugins\RobinColor\unrelated.txt'
    [IO.File]::WriteAllText($keep,'keep')
    Invoke-Package 'Uninstall.cmd' $true $dir
    if((Test-Path -LiteralPath $dll) -or [IO.File]::ReadAllText($keep) -ne 'keep'){throw 'Uninstall scope failure'}
    Invoke-Package 'Uninstall.cmd' $true $dir
    Remove-Item -LiteralPath $keep
    Invoke-Package 'Install.cmd' $true $dir
    Invoke-Package 'Uninstall.cmd' $true $dir
    if(Test-Path -LiteralPath (Split-Path -Parent $dll)){throw 'Empty plugin directory not removed'}
    [IO.Directory]::CreateDirectory((Split-Path -Parent $dll))|Out-Null
    [IO.File]::WriteAllText($dll,'not our DLL')
    Invoke-Package 'Install.cmd' $false $dir
    Invoke-Package 'Uninstall.cmd' $false $dir
    if([IO.File]::ReadAllText($dll) -ne 'not our DLL'){throw 'Foreign file changed'}
    $other=Join-Path $base 'Navisworks Freedom 2027'
    [IO.Directory]::CreateDirectory($other)|Out-Null
    Copy-Item -LiteralPath (Join-Path $dir 'Roamer.exe'),(Join-Path $dir 'Autodesk.Navisworks.Api.dll') -Destination $other
    Invoke-Package 'Install.cmd' $false $other
    if(Test-Path -LiteralPath (Join-Path $other 'Plugins')){throw 'Freedom install not rejected'}
    Write-Output 'PASS EasyColor packaged entrypoints: MOTW ZoneId=3, standalone extract, install v1.6.1.0, re-install, uninstall, foreign-file retention, Freedom rejection, HTML guide & docs.'
} finally {
    $env:EASYCOLOR_NONINTERACTIVE=$old
    $abs=[IO.Path]::GetFullPath($base)
    if((Split-Path -Parent $abs).TrimEnd('\') -eq ([IO.Path]::GetTempPath()).TrimEnd('\') -and
        (Split-Path -Leaf $abs) -match '^EasyColorPackage_[0-9a-f-]{36}$'){Remove-Item -LiteralPath $abs -Recurse -Force}
}

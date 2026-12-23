param([Parameter(Mandatory=$true)][string]$NavisPath,[string]$Zip)
$ErrorActionPreference='Stop'
if(!$Zip){$Zip=Join-Path (Split-Path -Parent $PSScriptRoot) 'dist\EasyColor.zip'}
$base=Join-Path ([IO.Path]::GetTempPath()) ('EasyColorPackage_'+[guid]::NewGuid())
$dir=Join-Path $base 'Navisworks Manage 2027'
[IO.Directory]::CreateDirectory($dir)|Out-Null
$old=$env:EASYCOLOR_NONINTERACTIVE
try{
    $env:EASYCOLOR_NONINTERACTIVE='1'
    # Only the target API and identifying filenames are needed; this is NOT a live host install.
    Copy-Item -LiteralPath (Join-Path $NavisPath 'Autodesk.Navisworks.Api.dll') -Destination $dir
    [IO.File]::WriteAllText((Join-Path $dir 'Roamer.exe'),'test fixture')
    Expand-Archive -LiteralPath $Zip -DestinationPath $dir
    $pkg=Join-Path $dir 'EasyColor'
    foreach($f in @('使用说明.txt','README.md','Uninstall.cmd','Install.cmd')) {
        if(!(Test-Path -LiteralPath (Join-Path $pkg $f))){throw "Missing $f"}
    }
    $dll=Join-Path $dir 'Plugins\RobinColor\RobinColor.dll'
    function Invoke-Package([string]$cmd,[bool]$Success=$true,[string]$PathArg) {
        if($PathArg){& (Join-Path $pkg $cmd) -NavisPath $PathArg}
        else{& (Join-Path $pkg $cmd)}
        if(($LASTEXITCODE -eq 0) -ne $Success){throw "Unexpected exit $LASTEXITCODE : $cmd $PathArg"}
    }
    Invoke-Package 'Install.cmd'
    if([Reflection.AssemblyName]::GetAssemblyName($dll).Version.ToString() -ne '1.2.0.0'){throw 'DLL version mismatch'}
    Invoke-Package 'Install.cmd'
    $keep=Join-Path $dir 'Plugins\RobinColor\unrelated.txt'
    [IO.File]::WriteAllText($keep,'keep')
    Invoke-Package 'Uninstall.cmd'
    if((Test-Path -LiteralPath $dll) -or [IO.File]::ReadAllText($keep) -ne 'keep'){throw 'Uninstall scope failure'}
    Invoke-Package 'Uninstall.cmd'
    Remove-Item -LiteralPath $keep
    Invoke-Package 'Install.cmd'
    Invoke-Package 'Uninstall.cmd'
    if(Test-Path -LiteralPath (Split-Path -Parent $dll)){throw 'Empty plugin directory not removed'}
    [IO.Directory]::CreateDirectory((Split-Path -Parent $dll))|Out-Null
    [IO.File]::WriteAllText($dll,'not our DLL')
    Invoke-Package 'Install.cmd' $false
    Invoke-Package 'Uninstall.cmd' $false
    if([IO.File]::ReadAllText($dll) -ne 'not our DLL'){throw 'Foreign file changed'}
    $other=Join-Path $base 'Navisworks Freedom 2027'
    [IO.Directory]::CreateDirectory($other)|Out-Null
    Copy-Item -LiteralPath (Join-Path $dir 'Roamer.exe'),(Join-Path $dir 'Autodesk.Navisworks.Api.dll') -Destination $other
    Invoke-Package 'Install.cmd' $false $other
    if(Test-Path -LiteralPath (Join-Path $other 'Plugins')){throw 'Freedom install not rejected'}
    Write-Output 'PASS packaged entrypoints: install, re-install, uninstall, repeat, foreign-file retention, Freedom rejection, version and docs.'
} finally {
    $env:EASYCOLOR_NONINTERACTIVE=$old
    # Never recursively remove an arbitrary argument, only the GUID folder just created above.
    $abs=[IO.Path]::GetFullPath($base)
    if((Split-Path -Parent $abs).TrimEnd('\') -eq ([IO.Path]::GetTempPath()).TrimEnd('\') -and
        (Split-Path -Leaf $abs) -match '^EasyColorPackage_[0-9a-f-]{36}$'){Remove-Item -LiteralPath $abs -Recurse -Force}
}

param([Parameter(Mandatory=$true)][string]$NavisPath,[Parameter(Mandatory=$true)][string]$SamplePath,[string]$SourcePath)
$ErrorActionPreference='Stop'
if(!$SourcePath){$SourcePath=Split-Path -Parent $PSScriptRoot}
$SamplePath=(Get-Item -LiteralPath $SamplePath).FullName
if([IO.Path]::GetExtension($SamplePath) -ne '.nwd'){throw 'Use a standalone NWD.'}
$cc="$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$work=New-Item -ItemType Directory (Join-Path $env:TEMP ("EasyColorBench_"+[guid]::NewGuid()))
Copy-Item -LiteralPath $SamplePath -Destination (Join-Path $work sample.nwd)
Push-Location $work
try {
    Copy-Item "$NavisPath\Autodesk.Navisworks.Automation.dll" .
    & $cc /nologo /r:Autodesk.Navisworks.Automation.dll "$PSScriptRoot\BenchRun.cs"
    if($LASTEXITCODE){throw 'Benchmark runner build failed'}
    & $cc /nologo /t:library /out:Bench.dll "/r:$NavisPath\Autodesk.Navisworks.Api.dll" "$PSScriptRoot\Benchmark.cs" "$SourcePath\Paint.cs" "$SourcePath\Records.cs" "$SourcePath\Panel.cs" "$SourcePath\Schemes.cs" "$SourcePath\Dialogs.cs"
    if($LASTEXITCODE){throw 'Benchmark plugin build failed'}
    .\BenchRun.exe sample.nwd
    Get-Content bench.log
    if($LASTEXITCODE){throw "Benchmark runner failed: $LASTEXITCODE"}
} finally {
    Pop-Location
    $abs=[IO.Path]::GetFullPath($work.FullName)
    if((Split-Path -Parent $abs).TrimEnd('\') -eq ([IO.Path]::GetTempPath()).TrimEnd('\') -and
       (Split-Path -Leaf $abs) -match '^EasyColorBench_[0-9a-f-]{36}$') {
        Remove-Item -LiteralPath $abs -Force -Recurse
    }
}

param([Parameter(Mandatory=$true)][string]$NavisPath)
$ErrorActionPreference="Stop"
$cc="$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$work=New-Item -ItemType Directory (Join-Path $env:TEMP ("EasyColorTest_"+[guid]::NewGuid()))
$sample=Join-Path $NavisPath "avatars\Construction_Worker\Construction Worker 01.nwd"
if(!(Test-Path $sample)){throw "Sample not found: $sample"}
Push-Location $work
try {
    Copy-Item "$NavisPath\Autodesk.Navisworks.Automation.dll" .
    $panel=Get-Content "$PSScriptRoot\..\Panel.cs" -Raw
    $panel=$panel.Replace('[Plugin("RobinColor",','[Plugin("EasyColorTest",').Replace('[Plugin("EasyColorPanel",','[Plugin("EasyColorPanelTest",').Replace('"EasyColorPanel.RBN1"','"EasyColorPanelTest.RBN1"')
    $panel=$panel.Replace('System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"RobinColor","recent.txt")','@"'+$work.FullName+'\recent.txt"')
    if(!$panel.Contains($work.FullName)){throw "History isolation failed"}
    [IO.File]::WriteAllText("$work\Panel.cs",$panel,[Text.Encoding]::UTF8)
    & $cc /nologo /r:Autodesk.Navisworks.Automation.dll "$PSScriptRoot\Run.cs"
    if($LASTEXITCODE){throw "Runner build failed"}
    $env:EASYCOLOR_NO_NET='1'
    & $cc /nologo /t:library /out:Check.dll "/r:$NavisPath\Autodesk.Navisworks.Api.dll" /r:System.IO.Compression.FileSystem.dll "$PSScriptRoot\Check.cs" "$PSScriptRoot\Features.cs" "$PSScriptRoot\..\Paint.cs" "$PSScriptRoot\..\Records.cs" "$PSScriptRoot\..\Dialogs.cs" "$PSScriptRoot\..\Schemes.cs" "$PSScriptRoot\..\Updater.cs" Panel.cs
    if($LASTEXITCODE){throw "Test build failed"}
    .\Run.exe $sample
    Get-Content log.txt -Encoding UTF8
    Write-Output "WORK_DIR=$($work.FullName)"
    if($LASTEXITCODE){throw "Test failed in $work"}
} finally {Pop-Location}

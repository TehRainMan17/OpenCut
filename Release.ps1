param([switch]$Test)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$env:DOTNET_CLI_HOME=Join-Path $PSScriptRoot '.cli'
$release=Join-Path $PSScriptRoot 'bin/Release'
if(Get-Process -Name OpenCut -ErrorAction SilentlyContinue){
    throw 'Close OpenCut and run Release.ps1 again. No build files were changed.'
}
dotnet publish OpenCut.csproj -c Release -r win-x64 --self-contained true -p:OutputPath=bin/Release/ -p:AppendTargetFrameworkToOutputPath=false -p:AppendRuntimeIdentifierToOutputPath=false -o $release
if($LASTEXITCODE){throw 'Release publish failed. Close OpenCut before rebuilding.'}
Copy-Item -LiteralPath 'Start here.txt','Artwork-import.md' -Destination $release
if($Test){
    dotnet "$release/OpenCut.dll" --test
    if($LASTEXITCODE){throw 'Tests failed'}
}
tar.exe -a -cf OpenCut-Release-x64.zip --exclude=net9.0-windows -C $release .
if($LASTEXITCODE){throw 'Could not package the release'}
Write-Output "$release/OpenCut.exe"

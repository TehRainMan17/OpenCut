param([switch]$Test, [ValidatePattern('^[0-9]+\.[0-9]+\.[0-9]+$')][string]$Version='0.1.0')
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$env:DOTNET_CLI_HOME=Join-Path $PSScriptRoot '.cli'
$release=Join-Path $PSScriptRoot 'bin/Release'
if(Get-Process -Name OpenCut -ErrorAction SilentlyContinue){
    throw 'Close OpenCut before publishing.'
}
if(Test-Path '.cli/sdk10/dotnet.exe'){
    $env:PATH="$PSScriptRoot\.cli\sdk10;$env:PATH"
}
dotnet publish OpenCut.csproj -c Release -r win-x64 --self-contained true -p:OutputPath=bin/Release/ -p:AppendTargetFrameworkToOutputPath=false -p:AppendRuntimeIdentifierToOutputPath=false -p:Version=$Version -p:DebugType=None -o $release
if($LASTEXITCODE){throw 'Release publish failed. Close OpenCut before rebuilding.'}
Copy-Item -LiteralPath 'docs/Start here.txt','docs/Artwork-import.md' -Destination $release
if($Test){
    & "$release/OpenCut.exe" --test | Out-Host
    if($LASTEXITCODE){throw 'Tests failed'}
}
if((Get-Item "$release/Assets/Graphics.bin").Length -lt 1024){throw 'Run git lfs pull first'}
$zip="OpenCut-Release-x64.zip"
$manifest=Join-Path $PSScriptRoot 'obj/release-files.txt'
$files=@(Get-Content $manifest) + @('Start here.txt','Artwork-import.md')
($files -replace '\\','/') | Sort-Object -Unique | Set-Content $manifest -Encoding ascii
tar.exe -a -cf $zip -C $release -T $manifest
if($LASTEXITCODE){throw 'Could not package the release'}
"$((Get-FileHash $zip).Hash.ToLowerInvariant())  $zip" | Set-Content "$zip.sha256" -Encoding ascii
Write-Output "$release/OpenCut.exe"

$ErrorActionPreference = 'Stop'
$workspace = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$output = Join-Path $workspace 'Temp/BrainValidation'
New-Item -ItemType Directory -Force $output | Out-Null
$sdkLine = @(& dotnet --list-sdks)[-1]
if ($sdkLine -notmatch '^([^ ]+) \[(.+)\]$') { throw 'A .NET SDK is required.' }
$sdkVersion = $Matches[1]
$sdkRoot = $Matches[2]
$compiler = Join-Path $sdkRoot "$sdkVersion/Roslyn/bincore/csc.dll"
$packsRoot = Join-Path $sdkRoot '../packs/Microsoft.NETCore.App.Ref'
$pack = Get-ChildItem $packsRoot -Directory | Sort-Object { [version]$_.Name } -Descending | Select-Object -First 1
$framework = Get-ChildItem (Join-Path $pack.FullName 'ref') -Directory | Select-Object -First 1
$response = @('/nologo', '/target:exe', '/langversion:9.0', '/nostdlib+', ('/out:"' + (Join-Path $output 'SelectorTests.dll') + '"'))
$response += Get-ChildItem $framework.FullName -Filter *.dll | ForEach-Object { '/reference:"' + $_.FullName + '"' }
$response += Get-ChildItem $PSScriptRoot -Filter *.cs | ForEach-Object { '"' + $_.FullName + '"' }
foreach ($folder in @('Brain', 'Input', 'Runtime')) {
    $response += Get-ChildItem (Join-Path $workspace "Assets/Script/BrainSystem/$folder") -Filter *.cs -Recurse | ForEach-Object { '"' + $_.FullName + '"' }
}
$responseFile = Join-Path $output 'selector-tests.rsp'
[System.IO.File]::WriteAllLines($responseFile, [string[]]$response)
$config = @{ runtimeOptions = @{ tfm = $framework.Name; framework = @{ name = 'Microsoft.NETCore.App'; version = $pack.Name } } } | ConvertTo-Json -Depth 5
[System.IO.File]::WriteAllText((Join-Path $output 'SelectorTests.runtimeconfig.json'), $config)
& dotnet $compiler "@$responseFile"
if ($LASTEXITCODE -ne 0) { throw 'Test compilation failed.' }
& dotnet (Join-Path $output 'SelectorTests.dll')
if ($LASTEXITCODE -ne 0) { throw 'Selector tests failed.' }
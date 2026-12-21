param([Parameter(Mandatory=$true)][string]$Game,[string]$ReferenceData)
$ErrorActionPreference='Stop'
$managed=(Resolve-Path "$Game/OxygenNotIncluded_Data/Managed").Path
$build="$PSScriptRoot/build"
New-Item -ItemType Directory -Path $build -Force | Out-Null
$dotnet="$env:LOCALAPPDATA/Microsoft/dotnet/dotnet.exe"
if(!(Test-Path $dotnet)){$dotnet=(Get-Command dotnet).Source}
$compiler=(Get-ChildItem "$(Split-Path $dotnet)/sdk/*/Roslyn/bincore/csc.dll"|Sort-Object -Property FullName -Descending|Select-Object -First 1).FullName
$refs=@('mscorlib','System','System.Core','System.Runtime','netstandard','Assembly-CSharp','Assembly-CSharp-firstpass','0Harmony','UnityEngine','UnityEngine.CoreModule') | ForEach-Object {"/r:$managed/$_.dll"}
& $dotnet $compiler -nologo -nostdlib+ -langversion:latest @refs "-out:$build/TitaniumTerrainTests.exe" "$PSScriptRoot/src/Worldgen/TitaniumTerrain.cs" "$PSScriptRoot/src/Worldgen/TitaniumOreBudget.cs" "$PSScriptRoot/tests/Game/TitaniumTerrainTests.cs"
if($LASTEXITCODE){throw 'Titanium test compilation failed'}
[IO.File]::WriteAllText("$build/TitaniumTerrainTests.runtimeconfig.json",'{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"},"rollForward":"LatestMajor"}}')
$extra=@()
if($ReferenceData){$extra+=((Resolve-Path $ReferenceData).Path)}
& $dotnet "$build/TitaniumTerrainTests.exe" $managed @extra
if($LASTEXITCODE){throw 'Titanium tests failed'}

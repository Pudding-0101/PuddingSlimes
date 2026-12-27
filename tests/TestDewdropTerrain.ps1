param([Parameter(Mandatory=$true)][string]$Game)
$ErrorActionPreference='Stop'
Set-Location (Join-Path $PSScriptRoot "..")
$m=(Resolve-Path "$Game/OxygenNotIncluded_Data/Managed").Path
$d=Join-Path (Get-Location) "build"
New-Item -ItemType Directory -Force $d|Out-Null
$dotnet="$env:LOCALAPPDATA/Microsoft/dotnet/dotnet.exe";if(!(Test-Path $dotnet)){$dotnet=(Get-Command dotnet).Source};$compiler=Get-ChildItem -Path "$(Split-Path $dotnet)/sdk/*/Roslyn/bincore/csc.dll"|Sort-Object LastWriteTime -Descending|Select-Object -First 1;$managed=$m
$refs=@('mscorlib','System','System.Core','System.Runtime','netstandard','Assembly-CSharp','Assembly-CSharp-firstpass','0Harmony','UnityEngine','UnityEngine.CoreModule') | ForEach-Object {"/r:$managed\$_.dll"}
& $dotnet $compiler.FullName -nologo -nostdlib+ -langversion:latest @refs "-out:$d/DewdropTerrainChecks.exe" src/Worldgen/ValeSoil.cs src/Vale/ValeRules.cs src/Worldgen/Dewdrop.cs src/Worldgen/TitanEscape.cs src/Worldgen/DewdropBiomes.cs src/Worldgen/DewdropTerrain.cs src/Worldgen/SulfurBasins.cs src/Core/Rules.cs src/Space/SlimeFields.cs src/Space/FieldCurios.cs tests/Game/MapTestEntry.cs src/Core/SlimeText.cs tests/Game/DewdropTerrainChecks.cs
if(!$LASTEXITCODE){[IO.File]::WriteAllText("$d/DewdropTerrainChecks.runtimeconfig.json",'{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"},"configProperties":{"System.Runtime.Serialization.EnableUnsafeBinaryFormatterSerialization":true}}}');& $dotnet "$d/DewdropTerrainChecks.exe" $m}
if($LASTEXITCODE){throw 'Test failed'}


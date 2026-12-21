param([string]$Game='D:/SteamLibrary/steamapps/common/OxygenNotIncluded')
$ErrorActionPreference='Stop'
$m=(Resolve-Path "$Game/OxygenNotIncluded_Data/Managed").Path
$d="$PSScriptRoot/build"
New-Item -ItemType Directory -Force $d|Out-Null
$dotnet="$env:LOCALAPPDATA/Microsoft/dotnet/dotnet.exe"
if(!(Test-Path $dotnet)){$dotnet=(Get-Command dotnet).Source}
$compiler=Get-ChildItem "$(Split-Path $dotnet)/sdk/*/Roslyn/bincore/csc.dll"|Sort-Object LastWriteTime -Descending|Select-Object -First 1
$refs=@('mscorlib','System','System.Core','System.Runtime','netstandard','Assembly-CSharp','Assembly-CSharp-firstpass','0Harmony','UnityEngine','UnityEngine.CoreModule')|ForEach-Object {"/r:$m/$_.dll"}
& $dotnet $compiler.FullName -nologo -nostdlib+ -langversion:latest @refs "-out:$d/StartFaunaTests.exe" "$PSScriptRoot/src/Worldgen/StartFauna.cs" "$PSScriptRoot/src/Core/Rules.cs" "$PSScriptRoot/src/Core/SlimeText.cs" "$PSScriptRoot/tests/Game/StartFaunaTests.cs"
if($LASTEXITCODE){throw 'Compilation failed'}
[IO.File]::WriteAllText("$d/StartFaunaTests.runtimeconfig.json",'{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"},"rollForward":"LatestMajor"}}')
& $dotnet "$d/StartFaunaTests.exe" $m "$PSScriptRoot/tests/Data/StartWorlds.txt"
if($LASTEXITCODE){throw 'Tests failed'}

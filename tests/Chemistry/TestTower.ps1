param(
 [string]$Managed='D:/SteamLibrary/steamapps/common/OxygenNotIncluded/OxygenNotIncluded_Data/Managed',
 [string]$Chemistry="$PSScriptRoot/../../src/Chemistry",
 [switch]$Full
)
$ErrorActionPreference='Stop'
$base=(Resolve-Path "$PSScriptRoot/../..").Path
$src="$base/src/Chemistry"
if(Test-Path -LiteralPath "$src/ChemProcess.cs"){$Chemistry=$src}
$out=(New-Item -ItemType Directory -Path "$base/build/tower" -Force).FullName
$dotnet="$env:LOCALAPPDATA/Microsoft/dotnet/dotnet.exe"
$sdk=& $dotnet --version
$compiler="$env:LOCALAPPDATA/Microsoft/dotnet/sdk/$sdk/Roslyn/bincore/csc.dll"
$opts=@($compiler,'-nologo','-nostdlib+','-langversion:latest','-optimize+','-deterministic','-utf8output')
$refs=@('mscorlib','System','System.Core','System.Runtime','netstandard','Assembly-CSharp','Assembly-CSharp-firstpass','0Harmony','UnityEngine','UnityEngine.CoreModule','UnityEngine.InputLegacyModule','UnityEngine.Physics2DModule','UnityEngine.UI','Unity.TextMeshPro','UnityEngine.UIModule','UnityEngine.VideoModule','UnityEngine.AudioModule','UnityEngine.ImageConversionModule','System.Memory','FMODUnity') | ForEach-Object {"/r:$Managed/$_.dll"}
$source=@('ChemBatch.cs','ChemPorts.cs','ChemInventory.cs','ChemProcess.cs','ChemLayouts.cs') | ForEach-Object {(Resolve-Path "$Chemistry/$_").Path}
$source+=@("$src/TowerConstruction.cs","$src/TowerMotion.cs","$src/Extraction.cs","$src/ExtractorBatch.cs","$src/EssenceFlow.cs")
$source+=@("$src/EssenceFractionation.cs","$src/TowerHeat.cs")
& $dotnet @opts -target:library "-out:$out/Tower.dll" @refs @source
if($LASTEXITCODE){throw 'Tower runtime compilation'}
"PASS game assembly compilation"
& $dotnet @opts -target:exe "-out:$out/TowerChecks.exe" @refs @source "$PSScriptRoot/TowerChecks.cs" "$PSScriptRoot/EssenceChecks.cs" "$PSScriptRoot/FractionChecks.cs"
if($LASTEXITCODE){throw 'Tower check compilation'}
$cfg='{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"},"rollForward":"LatestMajor"}}'
[IO.File]::WriteAllText("$out/TowerChecks.runtimeconfig.json",$cfg)
& $dotnet "$out/TowerChecks.exe" $Managed "$PSScriptRoot/tower-clips.tsv"
if($LASTEXITCODE){throw 'Tower checks'}
if($Full){
  $all=@(Get-ChildItem -LiteralPath (Resolve-Path "$Chemistry/..").Path -Recurse -File -Filter '*.cs' |
     Where-Object {$_.Name -notin 'TowerMotion.cs','TowerConstruction.cs'} | Select-Object -ExpandProperty FullName)
  $all+=@("$src/TowerConstruction.cs","$src/TowerMotion.cs")
  & $dotnet @opts -target:library "-out:$out/TowerFull.dll" @refs @all
  if($LASTEXITCODE){throw 'Tower full build'}
  "PASS full source compilation with $($all.Count) source files"
}


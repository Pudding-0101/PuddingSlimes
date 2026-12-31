param([string]$CoreRoot,[string]$OutDir,[string]$Source="$PSScriptRoot/../../src/Chemistry")
$ErrorActionPreference='Stop'
$dir=(New-Item -ItemType Directory -Path $OutDir -Force).FullName
$stub=(Get-Content "$CoreRoot/tests/Chemistry/PortHarness.cs" -Raw -Encoding UTF8).Split([string[]]@('static class PortChecks'),[System.StringSplitOptions]::None)[0]
$stub=$stub.Replace('Vacuum,Water,Oil,Concentrate,Feed','Vacuum,Water,Oil,Concentrate,Feed,Steam,Diluted,Floc,Mud,Ethanol,EthanolGas,AlcoholFeed,AlcoholGel,Sulfur')
# Distinct phase points for the nutrient (105 C), rich liquid (135 C) and water.
$stub=$stub.Replace('public float Mass,Temperature,highTemp=373.15f,specificHeatCapacity=4;',
    'public float Mass,Temperature,specificHeatCapacity=4; public float highTemp=>ElementID==SimHashes.AlcoholFeed?357.15f:ElementID==SimHashes.Ethanol?351.5f:ElementID==SimHashes.Feed?378.15f:ElementID==SimHashes.Concentrate?408.15f:373.15f;')
$stub=$stub.Replace('public bool HasTag','public GameObject transform=>this; public int GetPosition()=>0; public void SetPosition(int i){} public void SetActive(bool b){} public bool HasTag')
$stub=$stub.Replace('public GameObject gameObject;','public GameObject gameObject; public GameObject transform=>gameObject;')
$stub=$stub.Replace('public float Mass,Temperature','public float Units {get=>Mass;set=>Mass=value;} public void AddDisease(byte a,int n,string why){DiseaseCount+=n;} public float lowTemp=273;public float Mass,Temperature')
$stub=$stub.Replace('public float capacityKg,dropped;', 'public void Store(GameObject go,bool a,bool b,bool c)=>items.Add(go);public void ConsumeIgnoringDisease(GameObject go){if(!items.Remove(go))throw new System.Exception("duplicate removal");consumed++;}public int consumed;public float capacityKg,dropped;')
$stub=$stub.Replace('public static int OffsetCell','public enum SceneLayer {Ore} public static int OffsetCell')
$stub=$stub.Replace('public void Tick(){foreach(var a in actions)a(1);}', 'public int missing=-1;public bool HasConduit(int c)=>c!=missing;public bool IsConduitFull(int c)=>GetContents(c).mass>=10;public void Tick(float dt=1){foreach(var a in actions)a(dt);}')
$stub=$stub.Replace('e.Mass+=kg;e.Temperature=k;', 'e.Temperature=(e.Mass*e.Temperature+kg*k)/(e.Mass+kg);e.Mass+=kg;')
$stub=$stub.Replace('enum PlayMode{Once}', 'enum PlayMode{Once,Loop}').Replace('DropAll(bool vent_gas,bool dump_liquid,','DropAll(bool vent_gas=false,bool dump_liquid=false,')
$stub=$stub.Replace('enum ConduitType{None,Liquid}', 'enum ConduitType{None,Liquid,Gas}').Replace('public bool IsGas=>false;', 'public bool IsGas=>ElementID==Pudding.Slimes.Chemistry.AmmoniaMatter.Vapor;').Replace('public bool IsLiquid=>true;', 'public bool IsLiquid=>!IsGas;')
$stub=$stub.Replace('public class Game{','public class Game{ public ConduitFlow gasConduitFlow=new ConduitFlow(); public FlowUtilityNetwork gasConduitSystem=new FlowUtilityNetwork();')
[IO.File]::WriteAllText("$dir/Harness.cs",$stub)
$dotnet="$env:LOCALAPPDATA/Microsoft/dotnet/dotnet.exe"
$c=(Get-ChildItem "$env:LOCALAPPDATA/Microsoft/dotnet/sdk/*/Roslyn/bincore/csc.dll"|Sort-Object LastWriteTime -Descending|Select-Object -First 1).FullName
$fx=Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319'
# Only the controller sources use the simulated storage and network interfaces.
$files=@('ChemBatch','ChemInventory','ChemLayouts','ChemPorts','ChemProcess') | ForEach-Object { "$CoreRoot/src/Chemistry/$_.cs" }
$sep=(Get-Content "$Source/WetSeparation.cs" -Raw -Encoding UTF8)
[IO.File]::WriteAllText("$dir/Controller.cs","using Tag=SimHashes;using Element=PrimaryElement;"+$sep)
$files+=@("$Source/IndustrialRecovery.cs","$Source/Seawater.cs","$Source/SettlingMedia.cs")
# Run the production stack veto against both ground and stored mock pickupables.
$filter=Get-Content "$Source/FiberFilter.cs" -Raw -Encoding UTF8
$guard=$filter.Substring($filter.IndexOf('internal static class FilterStackGuard'))
$guard=$guard.Substring(0,$guard.IndexOf('internal static class FiberFilter'))
[IO.File]::WriteAllText("$dir/Stack.cs","namespace Pudding.Slimes.Chemistry {"+$guard+"}")
$files+="$dir/Stack.cs"
# Include the real port, extraction and migration logic, excluding building registration.
$ext=Get-Content "$Source/LocalExtractor.cs" -Raw -Encoding UTF8
$part=$ext.Substring($ext.IndexOf('internal readonly partial struct ExtractOrder'))
$part=$part.Substring(0,$part.IndexOf('internal static partial class ValeMatter'))
$ret=$ext.Substring($ext.IndexOf('public sealed partial class ChemPorts'))
$ret=$ret.Substring(0,$ret.IndexOf('public sealed class EssenceExtractorConfig'))
$extractor=$ext.Substring($ext.IndexOf('[SerializationConfig('))
# The simulated storage uses hash IDs instead of Klei tags.
$extractor=$extractor.Replace('fetch.RequestedItemTag=v.Catalyst??Extraction.Crystal(false,1);','fetch.RequestedItemTag=WetIds.HashOf(v.Catalyst??Extraction.Crystal(false,1));')
[IO.File]::WriteAllText("$dir/Order.cs","using System;using UnityEngine;using KSerialization;using static Pudding.Slimes.SlimeText;using static Pudding.Slimes.Chemistry.ChemLayouts;namespace Pudding.Slimes.Chemistry {"+$part+$ret+$extractor)
$files+=@("$Source/ExtractorBatch.cs","$Source/TowerMotion.cs","$PSScriptRoot/StreamChecks.cs")
$files+=@("$Source/Extraction.cs","$Source/EssenceFlow.cs","$Source/LocalStill.cs","$Source/ContinuousStill.cs","$dir/Order.cs","$PSScriptRoot/StillChecks.cs")
& $dotnet $c -nologo -nostdlib+ -langversion:latest -target:exe "-out:$dir/Check.exe" "/r:$fx/mscorlib.dll" "/r:$fx/System.dll" "/r:$fx/System.Core.dll" @files "$dir/Harness.cs" "$dir/Controller.cs" "$PSScriptRoot/WetChecks.cs"
if($LASTEXITCODE){throw 'test compiler failed'}
& "$dir/Check.exe"
if($LASTEXITCODE){throw 'controller test failed'}

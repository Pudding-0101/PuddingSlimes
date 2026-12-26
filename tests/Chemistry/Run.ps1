param(
    [string]$Managed='D:/SteamLibrary/steamapps/common/OxygenNotIncluded/OxygenNotIncluded_Data/Managed',
    [string]$Dotnet="$env:LOCALAPPDATA/Microsoft/dotnet/dotnet.exe",
    [string]$OutDir=(Join-Path ([IO.Path]::GetTempPath()) ('ChemChecks-'+[Guid]::NewGuid().ToString('N')))
)
$ErrorActionPreference='Stop'
if(!(Test-Path -LiteralPath $Dotnet)){ $Dotnet=(Get-Command dotnet -CommandType Application | Select-Object -First 1).Source }
$compiler=Get-ChildItem -Path "$(Split-Path $Dotnet)/sdk/*/Roslyn/bincore/csc.dll" |
    Sort-Object LastWriteTime -Descending | Select-Object -First 1
if(!$compiler){throw 'The .NET SDK is required.'}
$Managed=(Resolve-Path -LiteralPath $Managed).Path
$src=(Resolve-Path -LiteralPath "$PSScriptRoot/../../src/Chemistry").Path
$out=(New-Item -ItemType Directory -Path $OutDir -Force).FullName
$opts=@($compiler.FullName,'-nologo','-nostdlib+','-langversion:latest','-optimize+','-deterministic','-utf8output','-target:exe')
$cfg='{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"},"rollForward":"LatestMajor"}}'
foreach($name in 'CoreChecks','PortHarness'){
    $refs=@('mscorlib','System','System.Core','Assembly-CSharp-firstpass','netstandard','System.Runtime')
    if($name -eq 'CoreChecks'){
        $refs+=@('UnityEngine','UnityEngine.CoreModule','Assembly-CSharp')
        $sources=@("$src/ChemBatch.cs")
    }else{
        # Only the simulated host replaces Unity behaviours. KSerialization remains real.
        # ChemistryResearch is a database patch, outside the simulated network.
        $sources=@('-nowarn:0436')+@('ChemBatch','ChemInventory','ChemLayouts','ChemPorts','ChemProcess' | ForEach-Object { "$src/$_.cs" })
        $sources+=@("$src/Extraction.cs","$src/EssenceFlow.cs")
    }
    $argsRef=@($refs | ForEach-Object {"/r:$Managed/$_.dll"})
    & $Dotnet @opts "-out:$out/$name.exe" @argsRef @sources "$PSScriptRoot/$name.cs"
    if($LASTEXITCODE){throw "$name compile failed"}
    [IO.File]::WriteAllText("$out/$name.runtimeconfig.json",$cfg)
    & $Dotnet "$out/$name.exe" $Managed
    if($LASTEXITCODE){throw "$name failed"}
}

param(
  [string]$Game='D:\SteamLibrary\steamapps\common\OxygenNotIncluded',
  [string]$Art=$(if(Test-Path -LiteralPath "$PSScriptRoot/delivery/anim/assets"){"$PSScriptRoot/delivery"}else{"$HOME\ONI-BlueSlime\delivery"}),
  [switch]$CodeOnly,
  [switch]$OfflineChecks,
  [string]$CiReport=''
)
$ErrorActionPreference='Stop'
if ($OfflineChecks -and $CodeOnly) { throw 'Choose either OfflineChecks or CodeOnly.' }
# A stale startup marker invalidates every game test, even if the menu loads.
$modInfo=Get-Content -LiteralPath "$PSScriptRoot/mod/mod_info.yaml" -Raw -Encoding utf8
$entrySource=Get-Content -LiteralPath "$PSScriptRoot/src/Core/Entities.cs" -Raw -Encoding utf8
$modVersion=[regex]::Match($modInfo,'(?m)^version:\s*(\S+)').Groups[1].Value
if (!$modVersion -or !$entrySource.Contains("Debug.Log(`"[PuddingSlimes] $modVersion loaded`");")) {
  throw "Startup version in src/Core/Entities.cs must match mod/mod_info.yaml ($modVersion)."
}
$dotnet=Join-Path $env:LOCALAPPDATA 'Microsoft\dotnet\dotnet.exe'
if (!(Test-Path -LiteralPath $dotnet)) { $dotnet=(Get-Command dotnet).Source }
$sdkVersion=(& $dotnet --version).Trim()
if ($LASTEXITCODE -ne 0) { throw 'Unable to query the selected .NET SDK.' }
$compiler=Get-Item -LiteralPath (Join-Path (Split-Path $dotnet) "sdk\$sdkVersion\Roslyn\bincore\csc.dll") -ErrorAction SilentlyContinue
if (!$compiler) { throw "Install a .NET SDK with Roslyn ($sdkVersion)." }
Write-Output "Using .NET SDK $sdkVersion ($dotnet)"
Write-Output "Using Roslyn compiler $($compiler.FullName)"
$base=Join-Path $PSScriptRoot 'build'
if ($OfflineChecks) { $base=Join-Path $base 'offline' }
if ($OfflineChecks -and !$CiReport) { $CiReport=Join-Path $base 'ci-report.json' }
New-Item -ItemType Directory -Path $base -Force | Out-Null
$target=Join-Path $base 'PuddingSlimes'
New-Item -ItemType Directory -Path $target -Force | Out-Null
$opts=@($compiler.FullName,'-nologo','-nostdlib+','-langversion:latest','-optimize+','-deterministic','-utf8output')
$fx=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'

$script:ciTests=New-Object System.Collections.Generic.List[object]
$script:ciResources=[ordered]@{}
$script:ciStarted=Get-Date
function Save-CiReport {
  if (!$OfflineChecks -or !$CiReport) { return }
  $report=[ordered]@{
    sdkVersion=$sdkVersion
    dotnetPath=$dotnet
    compilerPath=$compiler.FullName
    elapsedSeconds=[math]::Round(((Get-Date)-$script:ciStarted).TotalSeconds,2)
    tests=$script:ciTests.ToArray()
    resources=$script:ciResources
  }
  $dir=Split-Path -Parent $CiReport
  if ($dir -and !(Test-Path -LiteralPath $dir)) { New-Item -ItemType Directory -Path $dir -Force | Out-Null }
  [IO.File]::WriteAllText($CiReport,($report|ConvertTo-Json -Depth 8),[Text.UTF8Encoding]::new($false))
}
function Invoke-OfflineTest([string]$name,[scriptblock]$action) {
  $sw=[Diagnostics.Stopwatch]::StartNew()
  try {
    & $action
    if ($LASTEXITCODE -ne 0) { throw "$name failed (exit code $LASTEXITCODE)." }
    $sw.Stop()
    $script:ciTests.Add([pscustomobject][ordered]@{name=$name;passed=$true;seconds=[math]::Round($sw.Elapsed.TotalSeconds,2);detail=''})
  } catch {
    $sw.Stop()
    $script:ciTests.Add([pscustomobject][ordered]@{name=$name;passed=$false;seconds=[math]::Round($sw.Elapsed.TotalSeconds,2);detail=$_.Exception.Message})
    Save-CiReport
    throw
  }
  Save-CiReport
}
$catalog=Join-Path $PSScriptRoot 'tools/Localization/sources.po'
$translationDir=Join-Path $PSScriptRoot 'mod/translations'
$translationTool=Join-Path $base 'translation-tools'
Invoke-OfflineTest 'Translation templates and runtime' {
  Push-Location $PSScriptRoot
  try {
    & $dotnet build tools/Localization/Translations.csproj --artifacts-path $translationTool -c Release --nologo -v quiet
    if ($LASTEXITCODE) { throw 'Translation exporter compilation failed.' }
    $exporter=Join-Path $translationTool 'bin/Translations/release/Translations.dll'
    & $dotnet $exporter export
    if ($LASTEXITCODE) { throw 'Translation extraction failed.' }
    & $dotnet $exporter check tools/Localization/ko.example.po
    if ($LASTEXITCODE) { throw 'Korean example failed validation.' }
    $languageTest=Join-Path $base 'TranslationTests.exe'
    & $dotnet @opts -target:exe "-out:$languageTest" "/resource:$catalog,PuddingSlimes.sources.po" "/r:$fx/mscorlib.dll" "/r:$fx/System.dll" "/r:$fx/System.Core.dll" src/Core/SlimeText.cs src/Core/SlimePo.cs src/Core/SlimeLanguage.cs tests/Localization/TranslationTests.cs
    if ($LASTEXITCODE) { throw 'Translation tests failed to compile.' }
    & $languageTest "$translationDir/template.pot" "$PSScriptRoot/tools/Localization/ko.example.po"
    if ($LASTEXITCODE) { throw 'Translation tests failed.' }
  } finally { Pop-Location }
}
$packText=Join-Path $target 'translations'
New-Item -ItemType Directory -Force -Path $packText | Out-Null
$packFiles=Get-ChildItem -LiteralPath $translationDir -File | Where-Object { $_.Name -in 'README.md','template.pot' -or $_.Extension -eq '.po' }
foreach ($p in $packFiles) { Copy-Item -LiteralPath $p.FullName -Destination $packText -Force }
# A stale bundled pack can silently override the next release. Keep unknown files safe.
foreach ($p in Get-ChildItem -LiteralPath $packText -File -Filter '*.po') {
  if ($p.Name -notin $packFiles.Name) { throw "Untracked translation in staging directory $($p.FullName)" }
}
$test=Join-Path $base 'RulesTests.exe'
Invoke-OfflineTest 'Rules and balance' {
& $dotnet @opts -target:exe "-out:$test" "/r:$fx\mscorlib.dll" "/r:$fx\System.dll" "/r:$fx\System.Core.dll" "$PSScriptRoot\src\Core\Rules.cs" "$PSScriptRoot\src\Content\PopTrial.cs" "$PSScriptRoot\tests\Core\RulesTests.cs" "$PSScriptRoot\tests\Core\BalanceTests.cs" "$PSScriptRoot/src/Core/SlimeText.cs"
  if ($LASTEXITCODE) { throw 'Rules test build failed.' }
  & $test
  if ($LASTEXITCODE) { throw 'Tests failed.' }
}
$simRefs=@("/r:$fx\mscorlib.dll","/r:$fx\System.dll","/r:$fx\System.Core.dll")
$blastTest=Join-Path $base 'BlastTests.exe'
Invoke-OfflineTest 'Blast energy and crystal conversion' {
  & $dotnet @opts -target:exe "-out:$blastTest" @simRefs "$PSScriptRoot/src/Content/PopTrial.cs" "$PSScriptRoot/src/Content/BlastRules.cs" "$PSScriptRoot/tests/Core/BlastTests.cs"
  if ($LASTEXITCODE) { throw 'Blast test build failed.' }
  & $blastTest
  if ($LASTEXITCODE) { throw 'Blast tests failed.' }
}
$reactorTest=Join-Path $base 'ReactorTests.exe'
Invoke-OfflineTest 'Gas reactor' {
  & $dotnet @opts -target:exe "-out:$reactorTest" @simRefs "$PSScriptRoot/src/Chemistry/ReactorCycle.cs" "$PSScriptRoot/tests/Chemistry/ReactorTests.cs"
  if ($LASTEXITCODE) { throw 'Reactor test compilation failed.' }
  & $reactorTest
  if ($LASTEXITCODE) { throw 'Reactor tests failed.' }
}
$cycle=Join-Path $base 'BionicCycle.exe'
$cycleFiles='BionicRules','BionicSchedule','BionicRange','BionicDoors','BionicReturn','BionicLeash','BionicPilot','BionicQueue','BionicPathMap','BionicPortion','BionicSweep','BionicDeliveries','BionicJobs','BionicSkillAccess' | ForEach-Object { Join-Path $PSScriptRoot "src/Bionic/$_.cs" }
Invoke-OfflineTest 'Bionic cycle' {
& $dotnet @opts -target:exe "-out:$cycle" @simRefs @cycleFiles "$PSScriptRoot/tests/Bionic/BionicCycle.cs"
  if ($LASTEXITCODE) { throw 'Bionic cycle test compilation failed.' }
  & $cycle
  if ($LASTEXITCODE) { throw 'Bionic cycle failed.' }
}

$surfaceTest=Join-Path $base 'SurfaceTests.exe'
Invoke-OfflineTest 'Surface and liquid' {
& $dotnet @opts -target:exe "-out:$surfaceTest" @simRefs "$PSScriptRoot/tests/Slime/SurfaceTests.cs" "$PSScriptRoot/tests/Slime/WideSurfaceTests.cs" "$PSScriptRoot/src/Core/Rules.cs" "$PSScriptRoot/src/Slime/Moisture.cs" "$PSScriptRoot/src/Slime/SlimeSurface.cs" "$PSScriptRoot/src/Slime/LiquidFeed.cs" "$PSScriptRoot/src/Slime/SearchRoute.cs" "$PSScriptRoot/src/Royal/RoyalGift.cs" "$PSScriptRoot/src/Royal/RoyalGiftEating.cs" "$PSScriptRoot/src/Core/SlimeText.cs"
  if ($LASTEXITCODE) {throw 'Surface test build failed.'}
  & $surfaceTest
  if ($LASTEXITCODE) {throw 'Surface tests failed.'}
}
$comfortTest=Join-Path $base 'ComfortTests.exe'
Invoke-OfflineTest 'Comfort conversion' {
& $dotnet @opts -target:exe "-out:$comfortTest" @simRefs "$PSScriptRoot/tests/Slime/ComfortTests.cs" "$PSScriptRoot/src/Core/Rules.cs" "$PSScriptRoot/src/Slime/CoreConversion.cs" "$PSScriptRoot/src/Royal/RoyalComfort.cs" "$PSScriptRoot/src/Core/SlimeText.cs"
  if ($LASTEXITCODE) {throw 'Comfort test build failed.'}
  & $comfortTest
  if ($LASTEXITCODE) {throw 'Comfort tests failed.'}
}
$lightningTest=Join-Path $base 'LightningTests.exe'
Invoke-OfflineTest 'Lightning priorities and rod' {
  & $dotnet @opts -target:exe "-out:$lightningTest" @simRefs "$PSScriptRoot/tests/Slime/LightningTests.cs" "$PSScriptRoot/src/Content/LightningRod.cs" "$PSScriptRoot/src/Slime/StaticCharge.cs" "$PSScriptRoot/src/Slime/LightningLife.cs" "$PSScriptRoot/src/Slime/SearchRoute.cs" "$PSScriptRoot/src/Slime/SlimeRanch.cs" "$PSScriptRoot/src/Slime/PopCharge.cs" "$PSScriptRoot/src/Core/Rules.cs" "$PSScriptRoot/src/Core/SlimeText.cs"
  if ($LASTEXITCODE) {throw 'Lightning test build failed.'}
  & $lightningTest
  if ($LASTEXITCODE) {throw 'Lightning tests failed.'}
}
$forgeTest=Join-Path $base 'ForgeTests.exe'
Invoke-OfflineTest 'Forge' {
& $dotnet @opts -target:exe "-out:$forgeTest" @simRefs "$PSScriptRoot/tests/Slime/ForgeTests.cs" "$PSScriptRoot/src/Slime/SlimeForge.cs" "$PSScriptRoot/src/Slime/SlimeRanch.cs" "$PSScriptRoot/src/Core/SlimeText.cs"
  if ($LASTEXITCODE) {throw 'Smelting test build failed.'}
  & $forgeTest
  if ($LASTEXITCODE) {throw 'Smelting tests failed.'}
}
$hugTest=Join-Path $base 'HugTests.exe'
Invoke-OfflineTest 'Hug' {
& $dotnet @opts -target:exe "-out:$hugTest" @simRefs "$PSScriptRoot/tests/Slime/HugTests.cs" "$PSScriptRoot/src/Slime/SlimeHug.cs" "$PSScriptRoot/src/Core/SlimeText.cs"
  if ($LASTEXITCODE) {throw 'Hug test build failed.'}
  & $hugTest
  if ($LASTEXITCODE) {throw 'Hug tests failed.'}
}
$codexTest=Join-Path $base 'RoyalCodexTests.exe'
Invoke-OfflineTest 'Royal codex' {
& $dotnet @opts -target:exe "-out:$codexTest" @simRefs "$PSScriptRoot/tests/Royal/RoyalCodexTests.cs" "$PSScriptRoot/src/Royal/RoyalCodex.cs" "$PSScriptRoot/src/Core/SlimeText.cs"
  if ($LASTEXITCODE) {throw 'Royal codex test build failed.'}
  & $codexTest
  if ($LASTEXITCODE) {throw 'Royal codex tests failed.'}
}
$rocketTest=Join-Path $base 'RocketTests.exe'
Invoke-OfflineTest 'Rocket specs' {
& $dotnet @opts -target:exe "-out:$rocketTest" "/r:$fx\mscorlib.dll" "/r:$fx\System.dll" "/r:$fx\System.Core.dll" "$PSScriptRoot\src\Space\RocketSpecs.cs" "$PSScriptRoot\tests\Space\RocketTests.cs" "$PSScriptRoot/src/Core/SlimeText.cs"
  if ($LASTEXITCODE) {throw 'Rocket tests failed to build.'}
  & $rocketTest
  if ($LASTEXITCODE) {throw 'Rocket tests failed.'}
}
$clockTest=Join-Path $base 'StoryTests.exe'
Invoke-OfflineTest 'Story timing' {
& $dotnet @opts -target:exe "-out:$clockTest" "/r:$fx\mscorlib.dll" "/r:$fx\System.dll" "/r:$fx\System.Core.dll" "$PSScriptRoot\src\Royal\PrincessTrigger.cs" "$PSScriptRoot\tests\Royal\StoryTests.cs" "$PSScriptRoot/src/Core/SlimeText.cs"
  if ($LASTEXITCODE) {throw 'Story test build failed.'}
  & $clockTest
  if ($LASTEXITCODE) {throw 'Story timing tests failed.'}
}
Invoke-OfflineTest 'Chip specs' {
& $dotnet @opts -target:exe "-out:$base/ChipSpecTests.exe" "/r:$fx/mscorlib.dll" "/r:$fx/System.dll" "/r:$fx/System.Core.dll" "$PSScriptRoot/src/Bionic/BiochipRules.cs" "$PSScriptRoot/tests/Bionic/ChipSpecTests.cs"
  if ($LASTEXITCODE) {throw 'Chip tests failed to compile'}
  & "$base/ChipSpecTests.exe"
  if ($LASTEXITCODE) {throw 'Chip tests failed'}
}
if (!$OfflineChecks) {
$managed=Join-Path $Game 'OxygenNotIncluded_Data\Managed'
$refs=@('mscorlib','System','System.Core','System.Runtime','netstandard','Assembly-CSharp','Assembly-CSharp-firstpass','0Harmony','UnityEngine','UnityEngine.CoreModule','UnityEngine.InputLegacyModule','UnityEngine.Physics2DModule','UnityEngine.UI','Unity.TextMeshPro','UnityEngine.UIModule','UnityEngine.VideoModule','UnityEngine.AudioModule','UnityEngine.ImageConversionModule','System.Memory','FMODUnity') | ForEach-Object {"/r:$managed\$_.dll"}
$source=@(Get-ChildItem -LiteralPath "$PSScriptRoot\src" -Filter '*.cs' -Recurse | Sort-Object Name,FullName | Select-Object -ExpandProperty FullName)
$sourceList=Join-Path $base 'compile-sources.rsp'
[IO.File]::WriteAllLines($sourceList,[string[]]($source | ForEach-Object { '"'+$_+'"' }),[Text.UTF8Encoding]::new($false))
$dll=Join-Path $target 'PuddingSlimes.dll'
& $dotnet @opts "-define:PUDDING_LEMON_CULTIVATION,PUDDING_VALE_STATUE,PUDDING_VALE_LOCAL" -target:library "/resource:$catalog,PuddingSlimes.sources.po" "-out:$dll" @refs "@$sourceList"
if ($LASTEXITCODE) {throw 'Mod build failed.'}
}
Copy-Item -LiteralPath "$PSScriptRoot\mod\mod.yaml","$PSScriptRoot\mod\mod_info.yaml" -Destination $target -Force
Copy-Item -LiteralPath "$PSScriptRoot/mod/PuddingDrinks.yaml" -Destination $target -Force
$coast=Join-Path $target 'templates/poi/pudding'
New-Item -ItemType Directory -Path $coast -Force | Out-Null
foreach ($site in 'sulfur_spring','sea_vent_steam','sea_vent_chlorine_gas','sea_vent_methane','sea_vent_hot_hydrogen') {
    Copy-Item -LiteralPath "$PSScriptRoot/mod/templates/poi/pudding/$site.yaml" -Destination $coast -Force
}
$rooms=Join-Path $target 'templates/interiors'
New-Item -ItemType Directory -Path $rooms -Force | Out-Null
Copy-Item -LiteralPath "$PSScriptRoot/mod/templates/interiors/pudding_rocket_habitat.yaml" -Destination $rooms -Force
$bases=Join-Path $target 'templates/bases'
New-Item -ItemType Directory -Path $bases -Force | Out-Null
foreach ($pod in 'pudding_vale','pudding_vale_classic') {
    Copy-Item -LiteralPath "$PSScriptRoot/mod/templates/bases/$pod.yaml" -Destination $bases -Force
}
$movies=Join-Path $target 'movies'
New-Item -ItemType Directory $movies -Force | Out-Null
$movieNames=@('Anomaly.webm','Anomaly_loop.webm','Anomaly.frames','Anomaly.wav','Anomaly_en.webm','Anomaly_loop_en.webm','Anomaly_en.frames')
foreach ($movie in $movieNames) {
    $moviePath=Join-Path $movies $movie
    if (!$OfflineChecks) {
        Copy-Item -LiteralPath "$PSScriptRoot/mod/movies/$movie" -Destination $movies -Force
    } elseif (Test-Path -LiteralPath $moviePath -PathType Leaf) {
        # Keep prior outputs outside the checked package. Leave unexpected files for verification.
        $backup=Join-Path $base 'prior-movies'
        New-Item -ItemType Directory -Path $backup -Force | Out-Null
        Move-Item -LiteralPath $moviePath -Destination (Join-Path $backup ([guid]::NewGuid().ToString()+'-'+$movie))
    }
}
Copy-Item -LiteralPath "$PSScriptRoot/mod/INSTALL.txt" -Destination $target -Force
Copy-Item -LiteralPath "$PSScriptRoot/mod/SlimeVale.bc1","$PSScriptRoot/mod/Gelstone.png","$PSScriptRoot/mod/FrostRock.png","$PSScriptRoot/mod/Fluorite.png","$PSScriptRoot/mod/NitrogenIce.png" -Destination $target -Force
Copy-Item -LiteralPath "$PSScriptRoot/mod/PuddingReunion.png","$PSScriptRoot/mod/DewdropVista.png" -Destination $target -Force
$icons=Join-Path $target 'icons'
New-Item -ItemType Directory -Path $icons -Force | Out-Null

if(!(Test-Path -LiteralPath "$PSScriptRoot/mod/icons/PuddingNightglowSpice.png" -PathType Leaf)){throw "Missing Nightglow Spice icon"}
Copy-Item -Path "$PSScriptRoot/mod/icons/*.png" -Destination $icons -Force
$portraits=Join-Path $target 'portraits'
New-Item -ItemType Directory -Path $portraits -Force | Out-Null
Copy-Item -Path "$PSScriptRoot/mod/portraits/*.png" -Destination $portraits -Force
if (!$OfflineChecks) {
Write-Output "Built $dll"
$api=Join-Path $base 'ApiTests.exe'
& $dotnet @opts -target:exe "-out:$api" "/r:$fx\mscorlib.dll" "/r:$fx\System.dll" "/r:$fx\System.Core.dll" "$PSScriptRoot\tests\Game\ApiTests.cs"
if ($LASTEXITCODE) { throw 'API test build failed.' }
[IO.File]::WriteAllText("$base\ApiTests.runtimeconfig.json",'{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"},"rollForward":"LatestMajor"}}')
& $dotnet $api $managed $dll
if ($LASTEXITCODE) { throw 'API tests failed.' }
& $dotnet $api $managed $dll en
if($LASTEXITCODE) { throw 'English localization test failed.' }
if($CodeOnly){return}
}
$inputDir=Join-Path $Art 'anim\assets'
$flatDir=Join-Path $Art 'flat-jump\anim\assets'
if (!(Test-Path -LiteralPath "$inputDir\pudding_blue_slime_baby")) {throw "No animation delivery under $inputDir"}
$dest=Join-Path $target 'anim\assets'
New-Item -ItemType Directory -Path $dest -Force | Out-Null
$artNames=@("pudding_princess_slime","pudding_queen_slime","pudding_family_hug")
foreach($species in @('blue','bubble','lightning','verdant','mud','frost','amber','tidal','mossy','smooth','firefly','resin','blazingsteel','pop','pop_charged','gamma','pudding','starlight','experiment')){
    foreach ($suffix in @('','_baby','_crystal')) { $artNames += "pudding_${species}_slime$suffix" }
}
foreach($item in @('core','jelly','berry','gummy','rainbow','custard','caramel','caramelgel')) { $artNames+="pudding_item_$item" }
$stations=@('pudding_bionic_charger','pudding_bionic_station','pudding_slime_workbench','pudding_slime_assembler','pudding_dish','pudding_advanced_dish','pudding_nursery','pudding_royal_lab','pudding_interstellar_phone')
$stations+='pudding_titanium_nitrogen_vent'
$stations+='pudding_tin_volcano'
$stations+=@('pudding_star_gate','pudding_star_freight','pudding_algae_reactor')
$stations+=@('pudding_dewdrop_telepad','pudding_dewdrop_minipod')
$artNames+=$stations
$artNames+=@('pudding_super_wire','pudding_super_bridge','pudding_super_transformer')
$artNames+=@('pudding_bionic_slime_1','pudding_bionic_slime_2','pudding_bionic_slime_3','pudding_bionic_slime_4')
$rockets=@('solid','liquid','gas','orbital','drill','stardust','habitat','solid_oxidizer','battery','nosecone') | ForEach-Object {"pudding_rocket_$_"}
$artNames+=$rockets
$materials=@(Get-ChildItem -LiteralPath "$PSScriptRoot/mod/anim/assets" -Directory -Filter 'pudding_item_*' | Where-Object { $_.Name -notin @('pudding_item_gel','pudding_item_nitricacid') } | Select-Object -ExpandProperty Name)
if($materials.Count -eq 0){throw "No item animation sets found under mod/anim/assets"}
$artNames+=$materials
$artNames+='pudding_hungry_face'
$artNames+='pudding_pod_vapor'
$artNames+='pudding_tnt_blast'
$artNames+='pudding_nitrogen'
$artNames+=@('pudding_frostrock','pudding_fluorite','pudding_gelstone')
$artNames+=@('pudding_titanium_moon','pudding_dewdrop_moonlet','pudding_dewdrop_classic')
$artNames+=@('pudding_dewdrop_shard','pudding_frost_ridge')
$artNames+=@('pudding_remnant_archive','pudding_archive_reveal')
foreach($metal in 'TinOre','TitaniumOre','Tin','Titanium'){
    $artNames+='pudding_'+$metal.ToLowerInvariant()
    Copy-Item -LiteralPath "$PSScriptRoot/mod/Pudding$metal.png" -Destination $target -Force
}
$artNames+='pudding_lightning_grumpy'
$artNames+=@('pudding_cat_slime','pudding_cat_slime_baby','pudding_cat_slime_crystal','pudding_glowcap','pudding_glowcap_seed','pudding_big_button','pudding_fossil_locker','pudding_gel_ore_field','pudding_glow_ore_field','pudding_molten_ore_field','pudding_titanium_ore_field','pudding_mixed_ore_field')
Copy-Item -LiteralPath "$PSScriptRoot/mod/PuddingGelSoil.png" -Destination $target -Force
Copy-Item -LiteralPath "$PSScriptRoot/mod/PuddingSlimeGel.png" -Destination $target -Force
Copy-Item -LiteralPath "$PSScriptRoot/mod/PuddingFrozenBasicNutrient.png" -Destination $target -Force
Copy-Item -LiteralPath "$PSScriptRoot/mod/PuddingFrozenConcentratedNutrient.png" -Destination $target -Force
Copy-Item -LiteralPath "$PSScriptRoot/mod/PuddingFrozenDilutedGel.png" -Destination $target -Force
Copy-Item -LiteralPath "$PSScriptRoot/mod/PuddingFrozenDirtyGel.png" -Destination $target -Force
Copy-Item -LiteralPath "$PSScriptRoot/mod/PuddingSulfurSeaIce.png" -Destination $target -Force
Copy-Item -LiteralPath "$PSScriptRoot/mod/PuddingIndustrialSludge.png" -Destination $target -Force
Copy-Item -Path "$PSScriptRoot/mod/PuddingFrozenWine*.png" -Destination $target -Force
$valeBanks=Get-Content -LiteralPath "$PSScriptRoot/tools/vale-banks.txt" -Encoding ASCII
foreach($bank in $valeBanks) { if($bank -notin $artNames) { $artNames+=$bank } }
# Keep retired source art available to the artists. Move only these legacy
# outputs outside the staged package for incremental builds, never the install.
foreach($relative in @('SlimeVale.png','anim/assets/pudding_item_gel','anim/assets/pudding_item_nitricacid','anim/assets/pudding_pop_dish','icons/PuddingPopDish.png')) {
    $old=Join-Path $target $relative
    if(Test-Path -LiteralPath $old) {
        $packageRoot=[IO.Path]::GetFullPath($target).TrimEnd('\','/')+[IO.Path]::DirectorySeparatorChar
        $full=[IO.Path]::GetFullPath($old)
        if(!$full.StartsWith($packageRoot,[StringComparison]::OrdinalIgnoreCase)){throw "Unexpected retired path $full"}
        $ancestor=$full
        while($ancestor.Length -ge $packageRoot.Length-1) {
            if((Get-Item -Force -LiteralPath $ancestor).Attributes -band [IO.FileAttributes]::ReparsePoint){throw "Linked staging path $ancestor"}
            $ancestor=Split-Path -Parent $ancestor
        }
        $prior=Join-Path $base 'prior-art'
        New-Item -ItemType Directory -Path $prior -Force | Out-Null
        if((Get-Item -LiteralPath $prior).Attributes -band [IO.FileAttributes]::ReparsePoint){throw "Linked staging path $prior"}
        Move-Item -LiteralPath $full -Destination (Join-Path $prior ([guid]::NewGuid().ToString()+'-'+(Split-Path $full -Leaf)))
    }
}
foreach($artName in $artNames) {
    $root=if($artName -in $stations -or $artName -in $materials -or $artName -in $rockets){Join-Path $PSScriptRoot 'mod/anim/assets'}elseif($artName -eq 'pudding_family_hug'){Join-Path $PSScriptRoot 'mod/family'}elseif($artName -match '^pudding_item_(custard|caramel|caramelgel)$'){Join-Path $PSScriptRoot 'mod/desserts'}else{$inputDir}
    # The live delivery holds the 17 adult replacements separately. Source
    # bundles contain the same validated files already merged into anim/assets.
    if($artName.EndsWith('_slime') -and (Test-Path -LiteralPath $flatDir)){ $root=$flatDir }
    $facilityDir=Join-Path $Art 'facilities/anim/assets'
    if($artName -in @('pudding_experiment_slime','pudding_queen_slime') -and (Test-Path -LiteralPath (Join-Path $facilityDir $artName))){ $root=$facilityDir }
    # Locally integrated banks include aligned hugs, feeding, forging and facility actions.
    $localAssets=Join-Path $PSScriptRoot 'mod/anim/assets'
    if(Test-Path -LiteralPath (Join-Path $localAssets $artName) -PathType Container){ $root=$localAssets }
    $folder=Get-Item -LiteralPath (Join-Path $root $artName)
    $files=Get-ChildItem -LiteralPath $folder.FullName -File | Where-Object {$_.Name -match '(_anim\.bytes|_build\.bytes|\.png)$'}
    if (($files.Count -lt 3) -or !($files.Name -match '_anim\.bytes$') -or !($files.Name -match '_build\.bytes$')){throw "Incomplete $folder"}
    $out=Join-Path $dest $folder.Name
    New-Item -ItemType Directory -Path $out -Force | Out-Null
    Copy-Item -LiteralPath $files.FullName -Destination $out -Force
    if ($OfflineChecks) {
        # Offline checks leave content hashing to verify-offline.ps1, which does
        # one authoritative source<->package SHA-256 pass; just confirm lengths.
        foreach($file in $files){
            $copied=Get-Item -LiteralPath (Join-Path $out $file.Name) -ErrorAction SilentlyContinue
            if (!$copied -or $copied.Length -ne $file.Length) {throw "Copy length mismatch $file"}
        }
    } else {
        # Full builds do not run verify-offline; keep their original copy hash.
        foreach($file in $files){
            if((Get-FileHash -LiteralPath $file.FullName).Hash -ne (Get-FileHash -LiteralPath (Join-Path $out $file.Name)).Hash) {throw "Copy mismatch $file"}
        }
    }
}
$assetsTest=Join-Path $base 'ArtTests.exe'
Invoke-OfflineTest 'Art assets' {
& $dotnet @opts -target:exe "-out:$assetsTest" "/r:$fx\System.Drawing.dll" "/r:$fx\mscorlib.dll" "/r:$fx\System.dll" "/r:$fx\System.Core.dll" "$PSScriptRoot\src\Core\Rules.cs" "$PSScriptRoot\src\Royal\RoyalGift.cs" "$PSScriptRoot\tests\Assets\ArtTests.cs" "$PSScriptRoot/src/Core/SlimeText.cs"
  if ($LASTEXITCODE) {throw 'Art test build failed'}
  & $assetsTest $dest "$PSScriptRoot/tools/vale-banks.txt" | ForEach-Object {
    $line="$($_)"
    Write-Output $line
    if ($line -match 'PASS: (\d+) KAnim sets, (\d+) clips, (\d+) frames') {
      $script:ciResources['kanimSets']=[int]$Matches[1]
      $script:ciResources['clips']=[int]$Matches[2]
      $script:ciResources['frames']=[int]$Matches[3]
    }
  }
  if ($LASTEXITCODE) {throw 'Art test failed'}
}
$script:ciResources['packageFiles']=@(Get-ChildItem -LiteralPath $target -Recurse -File -Force).Count
$script:ciResources['kanimSets']=@(Get-ChildItem -LiteralPath $dest -Directory).Count
$script:ciResources['icons']=@(Get-ChildItem -LiteralPath $icons -File -Filter '*.png').Count
$script:ciResources['portraits']=@(Get-ChildItem -LiteralPath $portraits -File -Filter '*.png').Count
$script:ciResources['movies']=@(Get-ChildItem -LiteralPath (Join-Path $target 'movies') -File).Count
$script:ciResources['movieSources']=@(Get-ChildItem -LiteralPath "$PSScriptRoot/mod/movies" -File).Count
Save-CiReport
if ($OfflineChecks) {
  Invoke-OfflineTest 'Offline package integrity' {
    & (Join-Path $PSScriptRoot 'tools\verify-offline.ps1') -Package $target -SourceRoot $PSScriptRoot -Art $Art -SkipMovies
  }
  Write-Output "Offline checks passed. No game API checks or mod compilation."
}
else { Write-Output "Package directory $target" }

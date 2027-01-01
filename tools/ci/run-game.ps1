param(
  [Parameter(Mandatory)][string]$Game,
  [Parameter(Mandatory)][string]$Moono,
  [Parameter(Mandatory)][string]$LegacySave,
  [Parameter(Mandatory)][string]$Results,
  [string]$Profile=(Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'Klei/OxygenNotIncluded'),
  [switch]$WorkshopOnly
)
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/../..").Path
if(Get-Process -Name OxygenNotIncluded,OniMoono -ErrorAction SilentlyContinue){throw 'A game is already running'}
if(Test-Path -LiteralPath $Results){throw 'Choose a new results directory outside the repository'}
$Results=[IO.Path]::GetFullPath($Results)
if($Results.StartsWith($root+'\',[StringComparison]::OrdinalIgnoreCase)){throw 'Keep saves and logs outside the repository'}
$null=New-Item -ItemType Directory -Path $Results
$run="$PSScriptRoot/run_runtime.py"
$base=@('--profile',$Profile,'--game',$Game)
if($WorkshopOnly) {
  python -u $run @base --workshop --out "$Results/workshop"
  if($LASTEXITCODE){throw 'Workshop cold boot failed'}
  return
}
if(!(Test-Path -LiteralPath $Moono -PathType Leaf) -or !(Test-Path -LiteralPath $LegacySave -PathType Leaf)){
  throw 'Configure Moono and a local test save before running'
}
$mods=(Get-Content -LiteralPath "$Profile/mods/mods.json" -Raw -Encoding utf8|ConvertFrom-Json).mods
$extra=@($mods|Where-Object {
  $_.enabledForDlc -contains 'EXPANSION1_ID' -and $_.staticID -ne 'Pudding.Slimes' -and
  $_.label.id -notin ('PuddingSlimes','3860300081','PuddingSlimesCI','SlimeSmokeDriver')
}|ForEach-Object {$_.label.id})
if(!$extra.Count){throw 'No comparison mod configuration found'}
Push-Location $root
try {
  python tools/validate_yaml.py --report "$Results/yaml.json"
  if($LASTEXITCODE){throw 'YAML validation failed'}
  & ./build.ps1 -Game $Game
  if($LASTEXITCODE){throw 'Game build or API tests failed'}
  $driver=Join-Path $Results 'driver'
  $null=New-Item -ItemType Directory -Path $driver
  $managed=Join-Path $Game 'OxygenNotIncluded_Data/Managed'
  $dotnet=Join-Path $env:LOCALAPPDATA 'Microsoft\dotnet\dotnet.exe'
  if(!(Test-Path $dotnet)){$dotnet=(Get-Command dotnet).Source}
  $sdk=(& $dotnet --version).Trim()
  $csc=Join-Path (Split-Path $dotnet) "sdk/$sdk/Roslyn/bincore/csc.dll"
  $refs=@('mscorlib','System','System.Core','System.Runtime','netstandard','Assembly-CSharp','Assembly-CSharp-firstpass',
         '0Harmony','UnityEngine','UnityEngine.CoreModule','UnityEngine.UI','UnityEngine.UIModule')|
         ForEach-Object {"/r:$managed/$_.dll"}
  & $dotnet $csc /nologo /nostdlib+ /langversion:latest /target:library "/out:$driver/SlimeSmokeDriver.dll" @refs "$PSScriptRoot/SmokeDriver.cs"
  if($LASTEXITCODE){throw 'Test driver compilation failed'}
  [IO.File]::WriteAllLines("$driver/mod.yaml",@('title: SlimeSmokeDriver','description: Local runtime tests only','staticID: SlimeSmokeDriver'))
  Copy-Item -LiteralPath mod/mod_info.yaml -Destination $driver
  $base+='--package',"$root/build/PuddingSlimes",'--driver',$driver
  $cases=[ordered]@{
    'oni-clean'=@()
    'oni-all'=@('--all-dlc')
    'oni-new'=@('--mode','new','--timeout','720')
    'oni-full-load'=@('--mode','load','--timeout','720','--all-dlc','--save',$LegacySave,'--extra')+$extra
    'moono-all-mods'=@('--timeout','720','--moono',$Moono,'--all-dlc','--extra')+$extra
  }
  $failed=@()
  foreach($key in $cases.Keys){
    $flags=$cases[$key]
    python -u $run @base --out "$Results/$key" @flags
    if($LASTEXITCODE){$failed+=$key}
    if(!(Test-Path "$Results/$key/backup/restored")){throw "Check local backup in $Results/$key before continuing"}
  }
  if($failed.Count){throw "Failed game checks $($failed -join ', ')"}
  python tools/ci/receipt.py --results $Results
  if($LASTEXITCODE){throw 'Missing or invalid game evidence'}
} finally { Pop-Location }

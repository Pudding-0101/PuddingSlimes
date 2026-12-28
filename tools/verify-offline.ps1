param(
  [Parameter(Mandatory=$true)][string]$Package,
  [Parameter(Mandatory=$true)][string]$SourceRoot,
  [string]$Art='',
  # Skip the packaged movies (build.ps1 -OfflineChecks does not copy them).
  # The source movie list and files are still validated below; without this
  # switch the package must contain every movie and match it by SHA-256.
  [switch]$SkipMovies
)

$ErrorActionPreference='Stop'

function Fail([string]$message) {
  throw "Offline package verification failed: $message"
}

$Package=[IO.Path]::GetFullPath($Package)
$SourceRoot=[IO.Path]::GetFullPath($SourceRoot)
if (!$Art) { $Art=Join-Path $SourceRoot 'delivery' }
$Art=[IO.Path]::GetFullPath($Art)
$mod=Join-Path $SourceRoot 'mod'

if (![IO.Directory]::Exists($Package)) { Fail "package directory not found: $Package" }
if (![IO.Directory]::Exists($mod)) { Fail "source mod directory not found: $mod" }

function Get-ModMeta([string]$path) {
  $meta=@{}
  foreach ($line in Get-Content -LiteralPath $path -Encoding UTF8) {
    if ($line -match '^([A-Za-z0-9_]+):\s*(.*)$') {
      $key=$Matches[1]
      $value=$Matches[2].Trim()
      if ($value.Length -ge 2 -and (($value.StartsWith('"') -and $value.EndsWith('"')) -or ($value.StartsWith("'") -and $value.EndsWith("'")))) {
        $value=$value.Substring(1,$value.Length-2)
      }
      $meta[$key]=$value
    }
  }
  return $meta
}

$manifest=Get-ModMeta (Join-Path $Package 'mod.yaml')
if ($manifest['staticID'] -cne 'Pudding.Slimes') {
  Fail "mod.yaml staticID must be 'Pudding.Slimes', got '$($manifest['staticID'])'"
}
if ([string]::IsNullOrWhiteSpace($manifest['title'])) { Fail 'mod.yaml title is missing or empty' }
if ([string]::IsNullOrWhiteSpace($manifest['description'])) { Fail 'mod.yaml description is missing or empty' }

$modInfo=@{}
$dlcIds=@()
$inDlcList=$false
foreach ($line in Get-Content -LiteralPath (Join-Path $Package 'mod_info.yaml') -Encoding UTF8) {
  if ($line -match '^([A-Za-z0-9_]+):\s*(.*)$') {
    $inDlcList=$false
    $key=$Matches[1]
    $value=$Matches[2].Trim()
    if ($key -ceq 'requiredDlcIds') {
      if ($value.StartsWith('[')) {
        foreach ($item in ($value.Trim('[',']') -split ',')) {
          $item=$item.Trim().Trim('"',"'")
          if ($item) { $dlcIds+=$item }
        }
      } else {
        $inDlcList=$true
      }
    } else {
      $modInfo[$key]=$value
    }
  } elseif ($inDlcList -and $line -match '^\s*-\s*(\S+)\s*$') {
    $dlcIds+=$Matches[1].Trim('"',"'")
  } elseif ($line -match '^\S') {
    $inDlcList=$false
  }
}
if ($dlcIds -notcontains 'EXPANSION1_ID') { Fail "mod_info.yaml requiredDlcIds must contain EXPANSION1_ID" }
if (!$modInfo.ContainsKey('minimumSupportedBuild') -or $modInfo['minimumSupportedBuild'] -notmatch '^\d+$' -or [int64]$modInfo['minimumSupportedBuild'] -le 0) {
  Fail "mod_info.yaml minimumSupportedBuild must be a positive integer"
}
if (!$modInfo.ContainsKey('version') -or $modInfo['version'] -notmatch '^\d+\.\d+\.\d+(?:[.+-][0-9A-Za-z.-]+)?$') {
  Fail "mod_info.yaml version must be a semantic version string"
}
if (!$modInfo.ContainsKey('APIVersion') -or $modInfo['APIVersion'] -notmatch '^\d+$' -or [int]$modInfo['APIVersion'] -le 0) {
  Fail "mod_info.yaml APIVersion must be a positive integer"
}

$expected=[ordered]@{}
function Add-Expected([string]$relative,[string]$source) {
  $relative=$relative -replace '\\','/'
  if ($expected.Contains($relative)) { Fail "duplicate expected resource '$relative'" }
  $expected.Add($relative,$source)
}

foreach ($file in Get-ChildItem -LiteralPath $mod -File) {
  if ($file.Name -eq 'SlimeVale.png') { continue } # Runtime terrain uses SlimeVale.bc1.
  Add-Expected $file.Name $file.FullName
}

$textRoot=Join-Path $mod 'translations'
foreach ($leaf in 'template.pot','README.md') {
  $path=Join-Path $textRoot $leaf
  if (!(Test-Path -LiteralPath $path -PathType Leaf)) { Fail "missing translation resource $leaf" }
  Add-Expected "translations/$leaf" $path
}
foreach ($file in Get-ChildItem -LiteralPath $textRoot -File -Filter '*.po') {
  Add-Expected "translations/$($file.Name)" $file.FullName
}

$groups=@('icons','portraits')
foreach ($group in $groups) {
  $dir=Join-Path $mod $group
  $files=@(Get-ChildItem -LiteralPath $dir -File -ErrorAction SilentlyContinue)
  if ($files.Count -eq 0) { Fail "required resource group '$group' is empty or missing: $dir" }
  foreach ($file in $files) {
    if ($file.Extension -ne '.png') { continue }
    Add-Expected "$group/$($file.Name)" $file.FullName
  }
}

# Keep this list in sync with the movie copy list in build.ps1. Full builds
# package every movie; -OfflineChecks skips the copy, so -SkipMovies only
# checks that the source movie set is complete and non-empty instead of
# requiring those files (and hashing ~107 MB twice) inside the package.
$movieNames=@('Anomaly.webm','Anomaly_loop.webm','Anomaly.frames','Anomaly.wav','Anomaly_en.webm','Anomaly_loop_en.webm','Anomaly_en.frames')
$movieDir=Join-Path $mod 'movies'
$movieFiles=@(Get-ChildItem -LiteralPath $movieDir -File -ErrorAction SilentlyContinue)
if ($movieFiles.Count -eq 0) { Fail "required resource group 'movies' is empty or missing: $movieDir" }
$absentMovies=@($movieNames | Where-Object { $_ -notin $movieFiles.Name })
$extraMovies=@($movieFiles.Name | Where-Object { $_ -notin $movieNames } | Sort-Object)
if ($absentMovies.Count -gt 0 -or $extraMovies.Count -gt 0) {
  Fail ("source movie set mismatch: missing [{0}], unexpected [{1}]" -f ($absentMovies -join ', '), ($extraMovies -join ', '))
}
foreach ($name in $movieNames) {
  $path=Join-Path $movieDir $name
  if (!(Test-Path -LiteralPath $path -PathType Leaf)) { Fail "required source movie is missing: movies/$name" }
  if ((Get-Item -LiteralPath $path).Length -le 0) { Fail "required source movie is empty: movies/$name" }
  if (!$SkipMovies) { Add-Expected "movies/$name" $path }
}

$templates=Join-Path $mod 'templates'
$templateFiles=@(Get-ChildItem -LiteralPath $templates -Recurse -File -Filter '*.yaml' -ErrorAction SilentlyContinue)
if ($templateFiles.Count -eq 0) { Fail "required interior templates are missing: $templates" }
foreach ($file in $templateFiles) {
  $rel=$file.FullName.Substring($templates.Length).TrimStart('\','/') -replace '\\','/'
  Add-Expected "templates/$rel" $file.FullName
}

$setNames=New-Object System.Collections.Generic.HashSet[string]
$animRoots=@(
  (Join-Path $mod 'anim\assets'),
  (Join-Path $mod 'family'),
  (Join-Path $mod 'desserts')
)
if ([IO.Directory]::Exists($Art)) {
  $animRoots+=(Join-Path $Art 'anim\assets')
  $animRoots+=(Join-Path $Art 'flat-jump\anim\assets')
  $animRoots+=(Join-Path $Art 'facilities\anim\assets')
}
foreach ($root in $animRoots) {
  if (![IO.Directory]::Exists($root)) { continue }
  foreach ($dir in Get-ChildItem -LiteralPath $root -Directory) {
    if ($dir.Name -ne 'pudding_item_gel') { [void]$setNames.Add($dir.Name) }
  }
}
if ($setNames.Count -eq 0) { Fail 'no KAnim source sets found' }

function Resolve-AnimSource([string]$name) {
  $local=Join-Path $mod "anim\assets\$name"
  if (Test-Path -LiteralPath $local -PathType Container) { return $local }
  if ($name -eq 'pudding_family_hug' -and (Test-Path -LiteralPath (Join-Path $mod "family\$name") -PathType Container)) { return Join-Path $mod "family\$name" }
  if ($name -match '^pudding_item_(custard|caramel|caramelgel)$' -and (Test-Path -LiteralPath (Join-Path $mod "desserts\$name") -PathType Container)) { return Join-Path $mod "desserts\$name" }
  if ($name.EndsWith('_slime') -and (Test-Path -LiteralPath (Join-Path $Art "flat-jump\anim\assets\$name") -PathType Container)) { return Join-Path $Art "flat-jump\anim\assets\$name" }
  if (($name -eq 'pudding_experiment_slime' -or $name -eq 'pudding_queen_slime') -and (Test-Path -LiteralPath (Join-Path $Art "facilities\anim\assets\$name") -PathType Container)) { return Join-Path $Art "facilities\anim\assets\$name" }
  return Join-Path $Art "anim\assets\$name"
}

foreach ($set in ($setNames | Sort-Object)) {
  $dir=Resolve-AnimSource $set
  if (![IO.Directory]::Exists($dir)) { Fail "KAnim set '$set' source directory not found: $dir" }
  $files=@(Get-ChildItem -LiteralPath $dir -File | Where-Object { $_.Name -match '(_anim\.bytes|_build\.bytes|\.png)$' })
  if (!($files | Where-Object { $_.Name -match '_anim\.bytes$' }) -or !($files | Where-Object { $_.Name -match '_build\.bytes$' }) -or !($files | Where-Object { $_.Name -match '\.png$' })) {
    Fail "KAnim set '$set' is missing required files under $dir"
  }
  foreach ($file in $files) {
    Add-Expected "anim/assets/$set/$($file.Name)" $file.FullName
  }
}

$actual=@{}
$packageRoot=$Package.TrimEnd('\','/')
foreach ($file in Get-ChildItem -LiteralPath $Package -Recurse -File -Force) {
  $rel=$file.FullName.Substring($packageRoot.Length).TrimStart('\','/') -replace '\\','/'
  $actual[$rel]=$file.FullName
}

$missing=@($expected.Keys | Where-Object { !$actual.ContainsKey($_) } | Sort-Object)
if ($missing.Count -gt 0) {
  Fail ("missing packaged resources: " + (($missing | Select-Object -First 15) -join ', '))
}

$unexpected=@($actual.Keys | Where-Object { !$expected.Contains($_) } | Sort-Object)
if ($unexpected.Count -gt 0) {
  Fail ("unexpected packaged files: " + (($unexpected | Select-Object -First 15) -join ', '))
}

# The single authoritative source↔package content check. Offline builds verify
# only lengths after copying (full builds keep their original copy hash); do not
# add another full hash pass to the offline path.
foreach ($rel in $expected.Keys) {
  $sourceHash=(Get-FileHash -LiteralPath $expected[$rel] -Algorithm SHA256).Hash
  $packageHash=(Get-FileHash -LiteralPath $actual[$rel] -Algorithm SHA256).Hash
  if ($sourceHash -ne $packageHash) { Fail "resource content mismatch: $rel" }
}

$packageSets=@(Get-ChildItem -LiteralPath (Join-Path $Package 'anim\assets') -Directory | ForEach-Object { $_.Name } | Sort-Object)
$sourceSets=@($setNames | Sort-Object)
if (Compare-Object $sourceSets $packageSets) {
  Fail 'packaged KAnim set list does not match the source set list'
}

$kanimReferences=New-Object System.Collections.Generic.HashSet[string]
$kanimReferencePattern=[regex]'pudding_[A-Za-z0-9_]+_kanim'
foreach ($file in Get-ChildItem -LiteralPath (Join-Path $SourceRoot 'src') -Recurse -File -Filter '*.cs') {
  # Read each source once with the same UTF-8 encoding as the build; the
  # pattern is shared across files instead of being rebuilt by regex::Matches.
  $text=[IO.File]::ReadAllText($file.FullName,[Text.Encoding]::UTF8)
  foreach ($match in $kanimReferencePattern.Matches($text)) {
    [void]$kanimReferences.Add($match.Value)
  }
}
$missingReferences=@()
foreach ($reference in $kanimReferences) {
  $bank=$reference -replace '_kanim$',''
  if (!$setNames.Contains($bank)) { $missingReferences+=$reference }
}
if ($missingReferences.Count -gt 0) {
  Fail ("source references missing packaged KAnim sets: " + (($missingReferences | Sort-Object) -join ', '))
}

$movieNote=if ($SkipMovies){'; movies=source-only (not packaged)'}else{''}
Write-Output ("Offline package verified: staticID={0}, version={1}, DLC={2}; KAnim sets={3}, resource files={4}, source KAnim references={5}{6}" -f $manifest['staticID'],$modInfo['version'],'EXPANSION1_ID',$sourceSets.Count,$expected.Count,$kanimReferences.Count,$movieNote)

$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/../..").Path
Push-Location $root
try{
    $dotnet="$env:LOCALAPPDATA/Microsoft/dotnet/dotnet.exe"
    if(!(Test-Path -LiteralPath $dotnet)){$dotnet=(Get-Command dotnet).Source}
    $version=(& $dotnet --version).Trim()
    $compiler=Join-Path (Split-Path $dotnet) "sdk/$version/Roslyn/bincore/csc.dll"
    $fx="$env:WINDIR/Microsoft.NET/Framework64/v4.0.30319"
    $opts=@($compiler,'-nologo','-nostdlib+','-langversion:latest','-deterministic','-utf8output',"/r:$fx/mscorlib.dll","/r:$fx/System.dll","/r:$fx/System.Core.dll")
    $dir=(New-Item -ItemType Directory -Path "$root/build/vale-checks" -Force).FullName
    function Invoke-ValeChecks([string]$name,[string[]]$files){
        & $dotnet @opts -target:exe "-out:$dir/$name.exe" @files
        if($LASTEXITCODE){throw "Compilation failed for $name"}
        & "$dir/$name.exe"
        if($LASTEXITCODE){throw "Test failed for $name"}
    }
    Invoke-ValeChecks 'Extraction' @('src/Chemistry/Extraction.cs','tests/Chemistry/ExtractionTests.cs')
    Invoke-ValeChecks 'Plants' @('src/Vale/ValeRules.cs','tests/Chemistry/ValeChecks.cs')
    foreach($name in 'Checks','BedTests'){
        $sources=@(Get-ChildItem 'src/Chemistry/CrystalBed*.cs','tests/CrystalBed/*.cs'|Select-Object -ExpandProperty FullName)
        Invoke-ValeChecks $name (@("-main:$name")+$sources)
    }
    & "$root/tests/Chemistry/Run.ps1" -OutDir "$dir/core"
    & "$root/tests/WetEquipment/Run.ps1" -CoreRoot $root -OutDir "$dir/controllers"
    & "$root/tests/Chemistry/TestTower.ps1"
} finally{Pop-Location}

param([string]$Encoder=$env:FFMPEG)
$ErrorActionPreference='Stop'
if(!$Encoder){$Encoder='ffmpeg'}
$env:FFMPEG=$Encoder
$env:PUDDING_LANGUAGE='en'
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    node movie/short.cjs
    if($LASTEXITCODE){throw 'English master'}
    $opts=@('-c:v','libvpx','-b:v','5800k','-crf','9','-deadline','realtime','-cpu-used','3','-g','48','-threads','6')
    & $Encoder -v error -y -i ../master-en.mp4 -i mod/movies/Anomaly.wav @opts -c:a libvorbis -q:a 5 mod/movies/Anomaly_en.webm
    if($LASTEXITCODE){throw 'English intro'}
    & $Encoder -v error -y -ss 14.4 -i ../master-en.mp4 -an @opts mod/movies/Anomaly_loop_en.webm
    if($LASTEXITCODE){throw 'English loop'}
    & $Encoder -v error -y -i ../master-en.mp4 -vf scale=1280:720 -an -q:v 5 -f image2pipe -c:v mjpeg ../anomaly-en.mjpg
    if($LASTEXITCODE){throw 'English JPEG stream'}
    node movie/pack-en.cjs
    if($LASTEXITCODE){throw 'English frames'}
} finally {Pop-Location}

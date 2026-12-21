param([string]$Python="python",[string]$Encoder="ffmpeg",[string]$Preview="../Princess.mp4")
$ErrorActionPreference="Stop"
& $Python movie/score.py
if($LASTEXITCODE){throw 'Audio failed'}
& $Encoder -v error -y -i ../master.mp4 -i ../cue.wav -c:v copy -c:a aac -b:a 192k -movflags +faststart $Preview
if($LASTEXITCODE){throw 'Preview failed'}
& $Encoder -v error -y -i ../master.mp4 -i ../cue.wav -c:v libvpx -b:v 5800k -crf 9 -deadline realtime -cpu-used 3 -g 48 -threads 6 -c:a libvorbis -q:a 5 mod/movies/Anomaly.webm
if($LASTEXITCODE){throw 'Intro failed'}
& $Encoder -v error -y -ss 14.4 -i ../master.mp4 -an -c:v libvpx -b:v 5800k -crf 9 -deadline realtime -cpu-used 3 -g 48 -threads 6 mod/movies/Anomaly_loop.webm
if($LASTEXITCODE){throw 'Loop failed'}

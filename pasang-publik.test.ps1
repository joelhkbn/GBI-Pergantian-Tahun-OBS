# SPDX-License-Identifier: MIT
# Uji pemasang publik dengan fixture OBS tiruan berlabel (tidak menyentuh
# OBS produksi). Semua fixture dan hasil uji di folder uji sementara.
param([string]$Rilis=(Join-Path (Split-Path $PSScriptRoot -Parent) 'Rilis'),
      [string]$Bangun=(Join-Path (Split-Path $PSScriptRoot -Parent) 'Bangun'))
$ErrorActionPreference='Stop'
$exe=Join-Path $Rilis 'Pasang-GBI-Publik.exe'
$zip=Join-Path $Rilis 'GBI-Pergantian-Tahun-2026-2027-Publik.zip'
$obsv64="$env:ProgramFiles\obs-studio\bin\64bit\obs64.exe"
$obsdll="$env:ProgramFiles\obs-studio\bin\64bit\obs.dll"
foreach($f in @($exe,$zip,$obsv64,$obsdll)){if(!(Test-Path $f)){throw "Hilang: $f"}}
$uji=Join-Path $Bangun ('Uji '+[guid]::NewGuid().ToString('N').Substring(0,6))
New-Item -ItemType Directory -Path $uji | Out-Null
Copy-Item $exe (Join-Path $uji 'Pasang-GBI-Publik.exe')
$exe=Join-Path $uji 'Pasang-GBI-Publik.exe'
$hasil=@()
function OK($nama){$script:hasil+="LULUS  $nama"}
function Gagal($nama){$script:hasil+="GAGAL  $nama";throw "Uji gagal: $nama"}
function Jalankan([string]$root,[string]$argumen,[string]$program){
  $p=Start-Process -WindowStyle Hidden -Wait -PassThru -FilePath $program -ArgumentList ('--quiet --portable --obs-root "'+$root+'"'+$argumen)
  return $p.ExitCode
}
function Pabrik([string]$root){
  New-Item -ItemType Directory -Path "$root\bin\64bit","$root\obs-plugins\64bit","$root\config\obs-studio\basic\scenes" -Force | Out-Null
  Copy-Item $obsv64 "$root\bin\64bit\obs64.exe"
  Copy-Item $obsdll "$root\bin\64bit\obs.dll"
}
function Koleksi([string]$root){
  $p=Join-Path $root 'config\obs-studio\basic\scenes\GBI_Pergantian_Tahun_2026_2027.json'
  @{Json=(Get-Content $p -Raw|ConvertFrom-Json);Path=$p}
}

# --- T1 instalasi portabel via EXE mandiri ---
$r1=Join-Path $uji 'T1'
Pabrik $r1
if((Jalankan $r1 '' $exe) -ne 0){Gagal 'T1 instalasi portabel'}
$k1=Koleksi $r1
if(($k1.Json.sources|Where-Object id -eq 'scene').Count -ne 8){Gagal 'T1 delapan scene'}
$t1=($k1.Json.transitions|ForEach-Object id) -join ','
if($t1 -ne 'fade_transition,fade_transition,fade_transition,fade_transition'){Gagal "T1 transisi: $t1"}
$uuid=@{}
foreach($s in (@($k1.Json.sources)+@($k1.Json.groups))){$uuid[$s.uuid]=1}
foreach($sc in ($k1.Json.sources|Where-Object id -eq 'scene')){
  foreach($it in $sc.settings.items){
    if($it.source_uuid -and -not $uuid[$it.source_uuid]){Gagal 'T1 integritas item scene'}}}
$med=Join-Path $r1 'GBI\Pergantian-Tahun-2026-2027\Media'
foreach($f in @('lower.html','placeholder.png','transparent.png')){
  if(!(Test-Path (Join-Path $med $f))){Gagal "T1 berkas media inti hilang: $f"}}
foreach($s in $k1.Json.sources){
  $f=$s.settings.local_file
  if(!$f){$f=$s.settings.file}
  if($f -and !(Test-Path $f)){Gagal "T1 sumber hilang: $($s.name)"}}
OK 'T1 instalasi portabel: 8 scene, 4 transisi Fade, integritas item & media inti'

# --- T2/T3 fixture OBS berlabel versi 99 (PE x64 sah diterima, PE x86 ditolak) ---
$fx=Join-Path $uji 'Fixture'
$src=Join-Path $fx 'F.cs'
New-Item -ItemType Directory -Path $fx -Force | Out-Null
[IO.File]::WriteAllText($src,'using System.Reflection;[assembly:AssemblyVersion("99.0.0.0")][assembly:AssemblyFileVersion("99.0.207.0")]class F{static int Main(){return 0;}}')
$csc="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
& $csc /nologo /platform:x64 /target:exe "/out:$fx\OBS-Fixture-x64-v99.exe" $src | Out-Null
if($LASTEXITCODE){throw 'fixture x64 gagal dibangun'}
& $csc /nologo /platform:x86 /target:exe "/out:$fx\OBS-Fixture-x86-v99.exe" $src | Out-Null
if($LASTEXITCODE){throw 'fixture x86 gagal dibangun'}
$r2=Join-Path $uji 'T2'
Pabrik $r2
Copy-Item "$fx\OBS-Fixture-x64-v99.exe" "$r2\bin\64bit\obs64.exe" -Force
if((Jalankan $r2 '' $exe) -ne 0){Gagal 'T2 fixture versi 99 diterima'}
OK 'T2 fixture berlabel versi 99.0 (PE x64 sah) diterima'
$r3=Join-Path $uji 'T3'
Pabrik $r3
Copy-Item "$fx\OBS-Fixture-x86-v99.exe" "$r3\bin\64bit\obs64.exe" -Force
if((Jalankan $r3 '' $exe) -eq 0){Gagal 'T3 PE 32-bit harus ditolak'}
OK 'T3 fixture PE 32-bit ditolak'

# --- T4 entry point ZIP (Pasang.cmd) identik dengan EXE ---
$zd=Join-Path $uji 'ZIP'
New-Item -ItemType Directory $zd -Force | Out-Null
C:/Windows/System32/tar.exe -xf $zip -C $zd
$cmd=Join-Path $zd 'Pasang.cmd'
if(!(Test-Path $cmd)){Gagal 'T4 Pasang.cmd hilang dari ZIP'}
$r4=Join-Path $uji 'T4'
Pabrik $r4
if((Jalankan $r4 '' $cmd) -ne 0){Gagal 'T4 entry point ZIP'}
if((($k4=Koleksi $r4).Json.sources|Where-Object id -eq 'scene').Count -ne 8){Gagal 'T4 delapan scene via ZIP'}
OK 'T4 entry point ZIP (Pasang.cmd) identik dengan EXE'

# --- T5 whitelist media ---
$media=Join-Path $uji 'Media'
New-Item -ItemType Directory $media -Force | Out-Null
Set-Content (Join-Path $media 'standby.mp4') 'media pengguna'
Set-Content (Join-Path $media 'hybrid.html') 'media pengguna'
Set-Content (Join-Path $media 'penyusup.txt') 'tidak boleh tersalin'
$r5=Join-Path $uji 'T5'
Pabrik $r5
# Folder final yang sudah ada (hasil pasang sebelumnya) disiapkan lebih dulu.
$r5s=Join-Path $uji 'T5-siap'
Pabrik $r5s
if((Jalankan $r5s '' $exe) -ne 0){Gagal 'T5 persiapan'}
$m5=Join-Path $r5 'GBI\Pergantian-Tahun-2026-2027\Media'
New-Item -ItemType Directory $m5 -Force | Out-Null
Copy-Item "$r5s\GBI\Pergantian-Tahun-2026-2027\*" (Join-Path $r5 'GBI\Pergantian-Tahun-2026-2027') -Recurse -Force
Set-Content (Join-Path $m5 'standby.mp4') 'core, tidak boleh ditimpa'
if((Jalankan $r5 (' --media-root "'+$media+'"') $exe) -ne 0){Gagal 'T5 pasang dengan media'}
if((Get-Content (Join-Path $m5 'standby.mp4') -Raw) -ne "core, tidak boleh ditimpa`r`n"){Gagal 'T5 berkas core ditimpa'}
if(Test-Path (Join-Path $m5 'penyusup.txt')){Gagal 'T5 berkas tak dikenal tersalin'}
if(!(Test-Path (Join-Path $m5 'hybrid.html'))){Gagal 'T5 media whitelist tidak tersalin'}
OK 'T5 whitelist: penyusup ditolak, whitelist tersalin, berkas inti utuh'

# --- T6 --check tanpa AppData dan tanpa tulis ---
$r6=Join-Path $uji 'T6'
Pabrik $r6
if((Jalankan $r6 ' --check' $exe) -ne 0){Gagal 'T6 --check pada root sah'}
if(Test-Path (Join-Path $r6 'config\obs-studio\basic\scenes\GBI_Pergantian_Tahun_2026_2027.json')){Gagal 'T6 --check menulis'}
if((Jalankan (Join-Path $uji 'T6-kosong') ' --check' $exe) -eq 0){Gagal 'T6 --check harus gagal pada root tak sah'}
$log6=Get-Content (Join-Path $uji 'Pasang-Publik.log') -Raw
if($log6.Contains($env:APPDATA)){Gagal 'T6 log --check memuat jalur AppData'}
OK 'T6 --check: lulus di root sah, gagal di root tak sah, tanpa menulis, tanpa AppData'

# --- T7 argumen tak dikenal ditolak ---
if((Jalankan (Join-Path $uji 'T7') ' --tidak-ada' $exe) -eq 0){Gagal 'T7 argumen aneh harus ditolak'}
OK 'T7 argumen tak dikenal ditolak'

# --- T8 audit ZIP ---
Add-Type -AssemblyName System.IO.Compression.FileSystem
$arsip=[IO.Compression.ZipFile]::OpenRead($zip)
$nama=$arsip.Entries.FullName
$arsip.Dispose()
foreach($n in $nama){
  if($n -match '\.(mp4|mkv|webm|wav|mp3|ogg|m4a|flac|webp|jpe?g|dll)$'){
    Gagal "T8 ZIP memuat berkas terlarang: $n"}
  if($n -match '\.png$' -and $n -ne 'Pasang.exe'){
    Gagal "T8 ZIP memuat PNG lepas: $n"}}
OK ('T8 audit ZIP bersih ('+$nama.Count+' entri): '+(($nama|Sort-Object) -join ', '))

# --- T9 audit EXE: tanpa magic video/audio di biner ---
$bytes=[IO.File]::ReadAllBytes($exe)
$teks=[Text.Encoding]::ASCII.GetString($bytes)
foreach($magic in @('ftyp','moov','mdat','OggS','fLaC','WEBP','WAVE')){
  if($teks.Contains($magic)){Gagal "T9 EXE memuat magic media $magic"}}
OK ('T9 audit EXE bebas magic media; ukuran '+$bytes.Length+' byte')

"OK Uji publik: $($hasil.Count) kasus lulus. Folder uji: $uji"
$hasil

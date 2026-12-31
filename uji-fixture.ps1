# SPDX-License-Identifier: MIT
# Uji installer final pada salinan terisolasi fixture OBS resmi 28.1.2 & 33.1.0.
# Fixture hanya berisi obs64.exe + obs.dll + struktur folder (bukan OBS lengkap).
param([string]$Rilis=(Join-Path (Split-Path $PSScriptRoot -Parent) 'Rilis'),
      [string]$Bangun=(Join-Path (Split-Path $PSScriptRoot -Parent) 'Bangun'))
$ErrorActionPreference='Stop'
$exe=Join-Path $Rilis 'Pasang-GBI-Publik.exe'
$fx=Join-Path $Bangun 'RealObsFixtures'
$uji=Join-Path $Bangun ('Uji-Fixture '+[guid]::NewGuid().ToString('N').Substring(0,6))
New-Item -ItemType Directory -Path $uji -Force | Out-Null
Copy-Item $exe (Join-Path $uji 'Pasang-GBI-Publik.exe')
$exe=Join-Path $uji 'Pasang-GBI-Publik.exe'
$hasil=@()
foreach($versi in '28.1.2','33.1.0'){
  $asal=Join-Path $fx $versi
  if(!(Test-Path "$asal\bin\64bit\obs64.exe")){throw "Fixture hilang: $asal"}
  $root=Join-Path $uji $versi
  Copy-Item $asal $root -Recurse -Force
  $p=Start-Process -WindowStyle Hidden -Wait -PassThru -FilePath $exe -ArgumentList ('--quiet --portable --obs-root "'+$root+'"')
  if($p.ExitCode -ne 0){throw "Uji ${versi}: installer keluar $($p.ExitCode)"}
  $json=Join-Path $root 'config\obs-studio\basic\scenes\GBI_Pergantian_Tahun_2026_2027.json'
  if(!(Test-Path $json)){throw "Uji ${versi}: JSON koleksi tidak ada"}
  $j=Get-Content $json -Raw | ConvertFrom-Json
  $scene=@($j.sources|Where-Object id -eq 'scene')
  $trans=@($j.transitions|Where-Object id -eq 'fade_transition')
  $grup=@($j.groups).Count
  $uuid=@{}
  foreach($s in (@($j.sources)+@($j.groups))){$uuid[$s.uuid]=1}
  $itemRusak=0
  foreach($sc in $scene){foreach($it in $sc.settings.items){
    if($it.source_uuid -and -not $uuid[$it.source_uuid]){$itemRusak++}}}
  $pathHilang=@()
  foreach($s in $j.sources){
    $f=$s.settings.local_file
    if(!$f){$f=$s.settings.file}
    if($f -and !(Test-Path $f)){$pathHilang+=$f}
  }
  $gambar=@($j.sources|Where-Object {$_.id -eq 'image_source'}).Count
  $browser=@($j.sources|Where-Object {$_.id -eq 'browser_source'}).Count
  $ok=($scene.Count -eq 8 -and $trans.Count -eq 4 -and $grup -eq 2 -and $itemRusak -eq 0 -and $pathHilang.Count -eq 0)
  $hasil+=[string]::Format('{0} {1}: {2} scene, {3} grup, {4} transisi Fade, {5} image_source, {6} browser_source, item rusak {7}, path hilang {8}',
    ($(if($ok){'LULUS'}else{'GAGAL'})),$versi,$scene.Count,$grup,$trans.Count,$gambar,$browser,$itemRusak,$pathHilang.Count)
  if(!$ok){throw "Uji ${versi} gagal: $($hasil[-1])"}
}
"OK Uji fixture: $($hasil.Count) versi lulus. Folder uji: $uji"
$hasil

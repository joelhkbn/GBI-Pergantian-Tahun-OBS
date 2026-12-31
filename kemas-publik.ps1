# SPDX-License-Identifier: MIT
# Kemas pemasang publik GBI Pergantian Tahun (source-only, tanpa media/DLL).
# Placeholder gambar dibuat oleh skrip ini saat build; repo tidak memuat PNG.
param([string]$Rilis=(Join-Path (Split-Path $PSScriptRoot -Parent) 'Rilis'),
      [string]$Bangun=(Join-Path (Split-Path $PSScriptRoot -Parent) 'Bangun'))
$ErrorActionPreference='Stop'
$env:Path='C:\Windows\System32;'+$env:Path
$csc="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"

Add-Type -AssemblyName System.Drawing
New-Item -ItemType Directory -Path "$Bangun\Media" -Force | Out-Null
$ps=New-Object System.Drawing.Bitmap 1920,1080
$g=[System.Drawing.Graphics]::FromImage($ps)
$g.Clear([System.Drawing.Color]::FromArgb(10,29,51))
$f=New-Object System.Drawing.Font('Segoe UI',64,[System.Drawing.FontStyle]::Bold)
$sf=New-Object System.Drawing.StringFormat
$sf.Alignment='Center';$sf.LineAlignment='Center'
$g.DrawString('MEDIA BELUM DIPASANG',$f,[System.Drawing.Brushes]::White,(New-Object System.Drawing.RectangleF(0,420,1920,240)),$sf)
$g.Dispose()
$ps.Save("$Bangun\Media\placeholder.png",[System.Drawing.Imaging.ImageFormat]::Png)
$ps.Dispose()
$tr=New-Object System.Drawing.Bitmap 8,8
$tr.Save("$Bangun\Media\transparent.png",[System.Drawing.Imaging.ImageFormat]::Png)
$tr.Dispose()

foreach($f in 'Koleksi.template','Pasang-Publik.cs','Pasang.cmd','Media\lower.html'){
  if(!(Test-Path "$PSScriptRoot\$f")){throw "Sumber hilang: $f"}
}
$biner=Get-ChildItem $PSScriptRoot -Recurse -File | Where-Object {$_.Name -match '\.(dll|mp4|webp|wav|mp3|jpg|jpeg|aac|flac|m4a)$'}
if($biner){$biner | ForEach-Object {throw "Berkas biner terlarang di repo sumber: $($_.FullName)"}}

New-Item -ItemType Directory -Path $Rilis,$Bangun -Force | Out-Null
$items=@(
  @{Rel='Koleksi.template';Lokasi="$PSScriptRoot\Koleksi.template"},
  @{Rel='Media\placeholder.png';Lokasi="$Bangun\Media\placeholder.png"},
  @{Rel='Media\transparent.png';Lokasi="$Bangun\Media\transparent.png"},
  @{Rel='Media\lower.html';Lokasi="$PSScriptRoot\Media\lower.html"})
$list=@();$res=@()
foreach($item in $items){
  $key="f$($list.Count)"
  $hash=(Get-FileHash $item.Lokasi -Algorithm SHA256).Hash
  $list+="$hash|$key|$($item.Rel)"
  $res+="/resource:$($item.Lokasi),$key"
}
[IO.File]::WriteAllLines("$Bangun\Manifest-Publik.txt",$list)
$flag=@('/nologo','/target:winexe','/platform:x64','/optimize+','/codepage:65001',
        '/r:System.Windows.Forms.dll','/r:System.Web.Extensions.dll',
        "/resource:$Bangun\Manifest-Publik.txt,manifest")
& $csc @flag @res "/out:$Rilis\Pasang-GBI-Publik.exe" "$PSScriptRoot\Pasang-Publik.cs"
if($LASTEXITCODE){throw 'EXE mandiri gagal'}
& $csc @flag @res "/out:$Bangun\Pasang.exe" "$PSScriptRoot\Pasang-Publik.cs"
if($LASTEXITCODE){throw 'EXE paket gagal'}
Copy-Item "$PSScriptRoot\Pasang.cmd","$PSScriptRoot\PANDUAN-PUBLIK.txt" "$Bangun" -Force
New-Item -ItemType Directory -Path "$Bangun\Sumber-Plugin" -Force | Out-Null
Copy-Item "$PSScriptRoot\Sumber-Plugin\*" "$Bangun\Sumber-Plugin" -Force
tar.exe -a -cf "$Rilis\GBI-Pergantian-Tahun-2026-2027-Publik.zip" -C $Bangun @('Pasang.cmd','Pasang.exe','PANDUAN-PUBLIK.txt','Sumber-Plugin')
if($LASTEXITCODE){throw 'ZIP gagal'}
Remove-Item "$Bangun\Pasang.exe"
$manifest=@()
foreach($f in (Get-ChildItem $Rilis -File)){
  $manifest+='{0}  {1}' -f (Get-FileHash $f.FullName -Algorithm SHA256).Hash,$f.Name
}
[IO.File]::WriteAllLines("$Rilis\SHA256SUMS.txt",$manifest)
Get-ChildItem $Rilis -File | Select-Object Name,Length

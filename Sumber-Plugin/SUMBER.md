# GBI Gerak

Gerak adalah plugin transisi OBS Studio Windows x64. Versi yang diuji menggunakan OBS 32.1.2, mode SDR dan kanvas 1920 × 1080. Kode plugin dibagikan dengan lisensi GPL-2.0-or-later. Lihat COPYING. Hak atas logo dan media jemaat tetap pada pemiliknya.

## Membangun plugin

Gunakan x64 Developer PowerShell Visual Studio 2022 dengan C++ Build Tools dan Windows SDK. Ekstrak [sumber resmi OBS Studio 32.1.2](https://github.com/obsproject/obs-studio/releases/tag/32.1.2) dan gunakan instalasi Windows x64 dengan versi sama. Dari folder ini jalankan

```powershell
.\Build.ps1 -ObsSource D:\SDK\obs-studio-32.1.2 -ObsRoot "C:\Program Files\obs-studio" -Out D:\Build\Gerak
```

Build.ps1 membuat pustaka impor dari obs.dll, menjalankan tes geometri dan menghasilkan gbi-gerak.dll. Satu berkas DLL memuat shader dan keempat transisi. Tidak dibutuhkan plugin Move.

## Antarmuka

- gerak.hpp mendefinisikan Rect dan move_panel. Koordinat memakai piksel kanvas dan waktu berjalan dari 0 sampai 1.
- gerak.cpp mendaftarkan gbi_geser, gbi_lengkung, gbi_pita dan gbi_iris. Parameter accent bernilai 0 sampai 1. Nama sumber bersama, ukuran dan perilaku cadangan dijelaskan dalam PANDUAN.txt di folder induk.
- koleksi.mjs menyediakan varian(koleksi) tanpa mengubah masukan. Dengan Node.js 22 jalankan `node --test koleksi.test.mjs`. Perintah `node siapkan.mjs masukan.json keluaran.json "D:\Siaran\GBI Gerak\Media"` menulis berkas baru. Argumen tambahan berupa folder gambar 02.jpg dan 05.jpg hanya untuk simulasi perangkat.
- pasang.test.ps1 menguji pemasangan pada folder OBS uji yang kosong. Jangan gunakan profil siaran untuk tes.
- cek-gerak.py, ukur-gerak.py dan integrasi.test.mjs adalah tes laboratorium dengan jalur lingkungan pengembangan. cek-gerak.py memerlukan profil QA terisolasi, tujuh adegan simulasi, WebSocket berautentikasi pada loopback dan direktori rekaman QA. Tes ini membuat rekaman lokal. ukur-gerak.py membaca rekaman H.264 tanpa audio dan menguji gerakan di tengah perpindahan dengan Pillow dan FFmpeg. Hasil pengukuran ada di bukti.json. Sumber simulasi tidak terikat di koleksi gereja.

## Batas pengujian

Dua gambar simulasi menggantikan kamera dan HDMI. Delapan perpindahan dijalankan melalui perintah Studio Mode. Pemeriksaan nama, durasi, identitas transisi dan penyimpanan empat Quick Transitions dilakukan pada koleksi yang disimpan kembali oleh OBS. Uji ulang perangkat keras dan jalur audio di lokasi.

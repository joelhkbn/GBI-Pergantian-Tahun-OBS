# GBI Pergantian Tahun 2026–2027 — pemasang OBS publik (source-only)

Pemasang koleksi delapan scene OBS Studio Windows x64 untuk GBI Jemaat
Anggur Baru Bitung, **tanpa media jemaat dan tanpa plugin DLL**.

Repo ini hanya berisi sumber. Biner rilis (EXE pemasang kecil + ZIP)
dipublikasikan sebagai GitHub Release dan dibangun ulang oleh
`kemas-publik.ps1`.

## Isi repo

| Berkas | Fungsi |
| --- | --- |
| `Pasang-Publik.cs` | Pemasang C# 5 tanpa dependensi luar. Memeriksa struktur OBS x64 lewat header PE, mengganti sumber media yang hilang dengan `image_source` sah, mengganti transisi plugin ke Fade berdurasi senada, menyalin media eksternal hanya dari whitelist, `--check` tanpa AppData, log `pasang-publik.log` |
| `Pasang.cmd` | Peluncur pemasang |
| `Koleksi.template` | Templat koleksi OBS (8 scene, 2 grup lower third, token `__GBI_MEDIA__`) |
| `Media/lower.html` | Overlay lower third (kode, disertakan) |
| `Sumber-Plugin/` | Sumber plugin Gerak GPL-2.0-or-later (`gerak.cpp`, `COPYING`, `SUMBER.md`, `Build.ps1`) — tanpa biner, untuk bangun manual |
| `PANDUAN-PUBLIK.txt` | Panduan operator |
| `kemas-publik.ps1` | Build: membuat `placeholder.png` & `transparent.png` saat build (tidak ada PNG di repo), kompilasi EXE mandiri + ZIP + `SHA256SUMS.txt` |
| `pasang-publik.test.ps1` | 9 kasus uji pada fixture OBS tiruan (tanpa menyentuh OBS produksi) |
| `uji-fixture.ps1` | Uji pada salinan terisolasi fixture resmi OBS 28.1.2 & 33.1.0 |

## Membangun ulang

Windows x64 + .NET Framework 4.8 (`csc.exe`) + PowerShell 5 + `tar.exe`.

```powershell
powershell -ExecutionPolicy Bypass -File .\kemas-publik.ps1
```

Hasil di folder `Rilis\`: `Pasang-GBI-Publik.exe` (±94 KB),
`GBI-Pergantian-Tahun-2026-2027-Publik.zip` (±40 KB, isi: `Pasang.cmd`,
`Pasang.exe`, `PANDUAN-PUBLIK.txt`, `Sumber-Plugin/`), `SHA256SUMS.txt`.
Tidak ada video, audio, logo, PNG, atau DLL di kedua berkas rilis.

## Uji

```powershell
powershell -ExecutionPolicy Bypass -File .\pasang-publik.test.ps1
powershell -ExecutionPolicy Bypass -File .\uji-fixture.ps1
```

`pasang-publik.test.ps1` membuat fixture OBS tiruan di folder sementara
(tidak menyentuh OBS produksi, AppData, atau profil siaran): instalasi
portabel 8 scene, integritas item scene & semua path media, fixture PE
x64 versi 99 berlabel fixture diterima, fixture PE 32-bit ditolak, entry
point ZIP (`Pasang.cmd`) identik dengan EXE, whitelist media tanpa
menimpa berkas inti, `--check` tanpa menulis dan tanpa AppData, argumen
tak dikenal ditolak, audit ZIP dan EXE bebas media.

`uji-fixture.ps1` memakai fixture resmi 28.1.2 & 33.1.0 (hanya
`obs64.exe` + `obs.dll` + struktur folder, bukan OBS lengkap) bila
tersedia di `Bangun\RealObsFixtures`. Uji ini memverifikasi JSON koleksi
dan path, bukan UI/runtime OBS.

## Keputusan desain

- **Tanpa DLL**: plugin `gbi-gerak` tidak dibundel dan tidak dipasang
  otomatis. Keempat transisi cepat selalu memakai Fade bawaan OBS
  (Geser 650, Lengkung 820, Pita Emas 920, Iris 860 ms) sehingga tidak
  ada risiko ABI antar versi OBS.
- **Media opsional**: sumber video yang berkasnya tidak ada diganti
  `image_source` sah (`id`/`versioned_id`/`settings.file`) dengan
  `placeholder.png`; logo (`browser_source`) memakai `transparent.png`.
  `uuid`, nama sumber, dan referensi item scene tidak berubah.
- **Whitelist**: hanya `Ibadah-Tutup-Tahun-2026.mp4`,
  `Ibadah-Tahun-Baru-2027.mp4`, `standby.mp4`,
  `Selamat-Tahun-Baru-2027.mp4`, `firman.mp4`, `hybrid.html`,
  `hybrid.webp` yang disalin dari `--media-root`/folder `Media`; berkas
  yang sudah ada tidak ditimpa; nama lain diabaikan.
- **Path JSON aman**: semua `local_file`/`file` dihasilkan dari folder
  media final (atau staging saat portabel) dan diverifikasi ada.
- **Struktur bukan nomor versi**: pemasang menerima OBS Windows x64
  dengan `bin\64bit\obs64.exe` PE x64, pustaka inti x64, dan
  `obs-plugins\64bit`. Bukan klaim dukungan semua versi: hanya fixture
  instalasi 28.1.2 & 33.1.0 dan OBS 32.1.2 yang diuji.
- Tidak menyentuh profil, stream key, koleksi lain, atau OBS berjalan.

## Lisensi

Kode pemasang & skrip: MIT (lihat `LICENSE`). Sumber plugin di
`Sumber-Plugin/`: GPL-2.0-or-later (lihat `Sumber-Plugin/COPYING`).

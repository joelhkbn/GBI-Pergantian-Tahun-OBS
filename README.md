# GBI Pergantian Tahun 2026–2027 — Pemasang OBS

Pemasang untuk menambahkan koleksi 8 scene OBS Studio Windows x64 bertema Pergantian Tahun 2026–2027 milik GBI Jemaat Anggur Baru Bitung. Paket publik ini **tidak berisi media jemaat dan tidak berisi plugin DLL**.

Untuk siapa: operator OBS di GBI Jemaat Anggur Baru Bitung yang menyiapkan ibadah Pergantian Tahun. Repo ini hanya berisi sumber; file siap pakai ada di GitHub Releases.

**Unduh:** [GitHub Releases resmi](https://github.com/joelhkbn/GBI-Pergantian-Tahun-OBS/releases/latest) — `Pasang-GBI-Publik.exe` (mandiri), `GBI-Pergantian-Tahun-2026-2027-Publik.zip`, dan `SHA256SUMS.txt`.

## Cara pasang

1. Pastikan **OBS Studio Windows x64** sudah terpasang. Pemasang memeriksa struktur folder OBS, bukan nomor versi.
2. Buka OBS sekali, lalu tutup sepenuhnya.
3. Jalankan `Pasang-GBI-Publik.exe` (atau `Pasang.cmd`) dan konfirmasi.
4. Kalau punya media jemaat, siapkan file dengan nama yang tepat di folder `Media` sebelah pemasang, atau jalankan `Pasang.cmd --media-root "D:\MediaSaya"`. File yang belum ada tetap memakai placeholder.
5. Buka OBS, lalu pilih koleksi scene **GBI Pergantian Tahun 2026–2027**.

Panduan operator lengkap: [PANDUAN-PUBLIK.txt](PANDUAN-PUBLIK.txt).

## Yang perlu diketahui

- **Tanpa media dan tanpa DLL.** Video, audio, logo, dan data jemaat tidak ada di ZIP maupun EXE. Sumber yang belum punya file diganti placeholder (`placeholder.png` / `transparent.png`).
- **Tanpa plugin `gbi-gerak`.** Keempat transisi cepat memakai Fade bawaan OBS (Geser 650, Lengkung 820, Pita Emas 920, Iris 860 ms). Sumber plugin GPL-2.0-or-later ada di `Sumber-Plugin/` (tanpa biner) untuk dibangun manual.
- Pemasang tidak mengubah profil, stream key, koleksi lain, atau OBS yang sedang berjalan. Pasang ulang tidak menimpa koleksi, media, atau berkas inti bernama sama.
- Media yang dikenali (nama harus persis): `Ibadah-Tutup-Tahun-2026.mp4`, `Ibadah-Tahun-Baru-2027.mp4`, `standby.mp4`, `Selamat-Tahun-Baru-2027.mp4`, `firman.mp4`, `hybrid.html`, `hybrid.webp`.
- Diuji pada fixture resmi OBS 28.1.2 dan 33.1.0; OBS 32.1.2 dipakai untuk build plugin. UI/runtime OBS penuh dan perangkat keras (kamera, HDMI, mixer) tetap perlu diuji di PC tujuan sebelum siaran.

<details>
<summary>Build ulang, uji, dan lisensi</summary>

Isi repo: `Pasang-Publik.cs` dan `Pasang.cmd` (pemasang), `Koleksi.template` (8 scene + 2 grup lower third), `Media/lower.html` (overlay), `Sumber-Plugin/` (sumber plugin Gerak GPL-2.0-or-later, tanpa biner), `kemas-publik.ps1` (build EXE + ZIP + `SHA256SUMS.txt`), `pasang-publik.test.ps1` dan `uji-fixture.ps1` (uji).

Build ulang di Windows x64 dengan .NET Framework 4.8 (`csc.exe`), PowerShell 5, dan `tar.exe`:

```powershell
powershell -ExecutionPolicy Bypass -File .\kemas-publik.ps1
```

Hasil di `Rilis\`: `Pasang-GBI-Publik.exe` (±94 KB) dan `GBI-Pergantian-Tahun-2026-2027-Publik.zip` (±40 KB), tanpa video, audio, logo, PNG, atau DLL. Uji: `powershell -ExecutionPolicy Bypass -File .\pasang-publik.test.ps1` dan `.\uji-fixture.ps1` (fixture OBS tiruan dan salinan fixture resmi 28.1.2 & 33.1.0; memeriksa JSON koleksi dan path, bukan UI/runtime OBS).

Lisensi: kode pemasang & skrip MIT (`LICENSE`); sumber plugin di `Sumber-Plugin/` GPL-2.0-or-later (`Sumber-Plugin/COPYING`).

</details>

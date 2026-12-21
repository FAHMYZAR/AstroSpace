# Astro Space

Penjelajah luar angkasa interaktif berbahasa Indonesia, dibangun ulang sebagai aplikasi Unity native dari referensi HTML Astro-Space v1.1.1. Pilih Matahari, planet, Bulan, bintang, dan galaksi; baca ringkasannya; pindah antar skala tata surya, bintang, dan galaksi.

## Tampilan aplikasi

| Beranda | Mode 3D | Katalog |
|---|---|---|
| ![Layar beranda Astro Space: pratinjau Bumi dan Bulan, judul “Jelajahi alam semesta,” tombol 3D/AR](Docs/README/landing.png) | ![Mode Visualisasi 3D: Bumi diperbesar dengan label, kartu info, dan kontrol bawah](Docs/README/explorer.png) | ![Katalog objek dengan tab tata surya, bintang, dan galaksi](Docs/README/catalog.png) |

Tangkapan di atas diambil dari Play Mode Editor pada ukuran 452×687. Pratinjau beranda tampilkan Bumi–Bulan sebagai pemanasan visual; eksplorasi penuh dimulai dari tombol **Visualisasi 3D**.

> Referensi HTML asli hanya acuan baca-saja. Perbandingan langsung tersedia di [`Docs/Parity/`](Docs/Parity/).

## Bisa apa saja

- Beranda dengan pratinjau Bumi–Bulan, ajakan masuk 3D/AR, kontrol tema, dan atribusi.
- Mode **Visualisasi 3D**: seret untuk melihat sekeliling, cubit/scroll untuk zoom, ketuk objek untuk memilih.
- **Katalog 24 objek**: 10 tata surya, 6 bintang, 8 galaksi — semua bisa dipilih dan didekati dari daftar.
- **Kartu info** tiap objek: nama, kategori, deskripsi, dan metrik ringkas.
- **Tiga skala eksplorasi**: Tata Surya, Bima Sakti, Galaksi Lain, plus preset zoom.
- Tema terang/gelap, audio hud prosedural, indikator status, toast, dan kontrol jangkar portal.

## Menjalankan

Butuh Unity **6000.6.11f1** (versi ini dikunci untuk proyek ini).

1. Buka folder ini sebagai proyek Unity.
2. Buka scene `Assets/AstroSpace/Scenes/AstroSpace.unity`.
3. Tekan Play: mulai dari beranda, lalu pilih **Visualisasi 3D**.

## Struktur

- `Assets/AstroSpace/` — kode runtime, UI Toolkit, shader, scene, dan aset.
- `Packages/` — manifest dan lockfile paket Unity.
- `ProjectSettings/` — konfigurasi proyek.
- `Tools/` — skrip impor/audit sumber referensi.
- `Docs/` — arsitektur, audit, bukti uji, dan gambar perbandingan.
- `Docs/Parity/` — tangkapan HTML vs Unity dan data pengukuran.
- `Docs/README/` — gambar yang dipakai README ini.
- `Docs/Android/` — tangkapan uji di perangkat Android nyata.

## Status dan batasan

Paritas penuh belum diklaim. Bukti Play Mode Editor mencakup tata letak beranda, 24/24 objek dapat dipilih dari katalog, preset zoom, label, jeda/lanjut animasi, tema, audio, dan kontrol portal.

Uji perangkat Android (debug APK, **realme RMX3301 · Android 15**): beranda tampil saat cold launch, **Mode AR** menampilkan kamera belakang dengan overlay tata surya setelah izin kamera diberikan, dan sensor rotasi/gyro aktif selama AR lalu dilepas saat kembali ke Mode Simulasi.

![Mode AR di HP: kamera belakang menampilkan meja dan keyboard, dengan tata surya dan label sebagai overlay](Docs/Android/android-03-ar-passthrough.png)

Belum diverifikasi: paritas visual penuh, build rilis/AAB bertanda tangan, serta perangkat lain. AR di sini adalah orientasi + kamera passthrough (3DoF), bukan SLAM. Detail bukti ada di [`Docs/SCENE_BAKE_AND_TEST_EVIDENCE.md`](Docs/SCENE_BAKE_AND_TEST_EVIDENCE.md).

## Atribusi

Peta planet, Bulan, cincin Saturnus, dan latar langit diadaptasi dari [Solar System Scope](https://www.solarsystemscope.com/textures/) (© Solar System Scope) melalui [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Peta Bumi memadukan data geografis dan citra NASA Blue Marble. Resolusi, warna, dan kanal tekstur disesuaikan untuk proyek ini.

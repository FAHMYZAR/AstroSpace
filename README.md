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

### Unduh APK rilis

APK rilis bertanda tangan **Astro Space v1.1.2** (package `com.astro.space`, versionCode 3, arm64-v8a, minSdk 26, targetSdk 36) tersedia di [GitHub Releases](https://github.com/FAHMYZAR/AstroSpace/releases/latest) (`AstroSpace-v1.1.2-release.apk`, ±32,9 MB). Di perangkat Android 8.0+, pasang APK lalu izinkan kamera saat pertama memakai **Mode AR**. Keystore dan kata sandinya sengaja tidak disimpan di repositori.

### Dari Unity

Butuh Unity **6000.6.11f1** (versi ini dikunci untuk proyek ini).

1. Buka folder ini sebagai proyek Unity.
2. Buka scene `Assets/AstroSpace/Scenes/AstroSpace.unity`.
3. Tekan Play: mulai dari beranda, lalu pilih **Visualisasi 3D**.

Untuk build Android rilis, sediakan keystore sendiri lalu isi `Player Settings → Publishing Settings` (custom keystore `Keystore/icbearspace-release.jks` dengan alias `icbearspace` tidak ikut di-commit).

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

Uji perangkat Android (debug APK, **realme RMX3301 · Android 15**): beranda tampil saat cold launch. Pada pemasangan baru, sekali ketuk **Mode AR** lalu izinkan kamera langsung menyalakan AR dan gyro tanpa perlu masuk **Visualisasi 3D** lebih dulu; setelah kembali dari latar belakang, AR tersambung ulang. Pratinjau kamera passthrough tegak di portrait, lanskap kiri, dan lanskap kanan (`android-12`/`android-13`). Menolak izin kamera menampilkan pesan berbahasa Indonesia dan tombol **Mode AR** bisa dicoba lagi. Sensor rotasi/gyro aktif selama AR dan dilepas saat kembali ke Mode Simulasi. Kalibrasi gyro ditunda sampai `Input.gyro.attitude` memberi kuaternion valid (bacaan pertama setelah gyro dinyalakan bisa `0,0,0,0`); setelah itu rotasi kamera virtual mengikuti arah kamera belakang HP dan objek dunia tetap di tempatnya saat HP diputar (tidak menempel di layar). UI menghitung skala kepadatan layar saat runtime (`dpi/160`; di HP ini 2,63 → area logis 411×919) lalu memakai tata letak ringkas: teks dan tombol terbaca, bilah atas ikon-saja, tab bawah penuh, kartu info dan sheet tidak bertumpuk.

| Beranda di HP | Katalog di HP |
|---|---|
| ![Beranda Astro Space di HP: pratinjau Bumi–Bulan, judul, tombol Visualisasi 3D dan Mode AR](Docs/Android/android-02-landing.png) | ![Katalog di HP dengan tab Tata Surya, Bintang, Galaksi dan daftar objek](Docs/Android/android-06-catalog.png) |

![Mode AR di HP: kamera belakang menampilkan meja dan keyboard, dengan tata surya dan label sebagai overlay](Docs/Android/android-03-ar-passthrough.png)

**Rilis v1.1.1 (APK bertanda tangan):** package diganti menjadi `com.astro.space` (versi 1.1.1, versionCode 2) agar tidak bentrok dengan pemasangan debug lama. Ikon launcher adaptif dibuat dari mark orbit yang sama dengan logo di bilah atas aplikasi: latar gradien biru merek, foreground mark orbit putih; seluruh 6 densitas adaptive icon (81–432 px) diisi dan skrip pembuatnya ada di `Tools/make_app_icon.py` (pratinjau: `Docs/Android/android-release-launcher-icon-preview.png`). APK ditandatangani dengan keystore dari proyek AgentKasir (alias `icbearspace`, sha256 sertifikat `369e4f27…348a483`) dan lolos `apksigner verify`; `aapt` mengonfirmasi package `com.astro.space`, versionName `1.1.1`, versionCode `2`, label `Astro Space`, ikon adaptif, serta tanpa flag `DEBUGGABLE`.

Uji APK rilis di perangkat nyata (**realme RMX3301 · Android 15**, 22 Des 2026): `adb install -r` berhasil; cold launch menampilkan beranda dengan footer v1.1.1 (`android-17`); ikon launcher baru tampil di laci aplikasi dan cocok dengan logo bilah atas (`android-20`); ketuk **Mode AR** memunculkan dialog izin kamera sistem (`android-18`), dan setelah **While using the app** kamera passthrough serta overlay AR langsung aktif (`android-19`). Uji 3D/katalog/rotasi gyro pada APK rilis belum diulang setelah perangkat terputus; bukti fungsi tersebut berasal dari build debug commit `9cda4d6` (kode runtime sama, hanya pengaturan paket/ikon/tanda tangan yang berubah).

**Rilis v1.1.2 (penempatan jangkar AR sesuai referensi):** setelah membaca ulang `D:\ProjectUnity\Refrence\Astro-Space-v1.1.1.html`, perilaku jangkar disamakan dengan referensi: (1) posisi kamera (astronot) selalu digerakkan ke titik asal ruangan atau mendekati objek terpilih — di Visualisasi 3D **dan** di AR; (2) kamera AR memakai sikap perangkat secara langsung tanpa offset kalibrasi, sehingga dunia aplikasi sama dengan ruangan fisik: "langit-langit" adalah atas sungguhan dan jangkar yang ditempel tetap di titik fisik yang sama walau AR keluar-masuk; (3) **Tempel di sini** menaruh portal 58 satuan dari titik asal searah bidikan dengan bidang tegak lurus, tanpa menulis ulang arah pandang; (4) **Atas 90°** mengunci jangkar ke atas tanpa mengubah yaw; (5) tombol panah pada kartu panduan kini hanya mengarahkan pandangan (78°), dan kartu panduan muncul di 3D juga saat tidak menghadap portal.

Bukti v1.1.2: kompilasi bersih dan uji Play Mode Editor tanpa error; **Tempel di sini** memberi `portal = fwd × 58` dengan error 0,00000 dan normal bidang `dot = 1,0000`; setelah pin saat astronot sedang di dekat Bumi, kamera kembali ke `(0,0,0)` tanpa mengubah arah pandang; terbang ke Bumi menghasilkan `lookDot = 1,0000`; `ApproachPosition()` untuk Matahari dan Sirius cocok rumus referensi (error 0,00000); `ResetView` mengembalikan zoom 54 dan pilihan kosong. Di perangkat nyata, pengguna menguji build sebelumnya (kode runtime identik, hanya label versi dan versionCode yang berbeda) dan melaporkan jangkar sudah tepat; pengujian otomatis APK v1.1.2 oleh saya terhalang layar HP yang terkunci. `apksigner verify` → `Verifies` (v2), `aapt`: package `com.astro.space`, versionName `1.1.2`, versionCode `3`, ikon adaptif, tanpa `DEBUGGABLE`.

Belum diverifikasi: paritas visual penuh, AAB untuk Play Store, perangkat lain, tablet dan kepadatan layar lain, serta uji otomatis ulang di perangkat untuk APK v1.1.2 (terhalang layar terkunci). AR di sini adalah orientasi + kamera passthrough (3DoF), bukan SLAM, jadi geseran/translasi HP tidak dikompensasi. Detail bukti ada di [`Docs/SCENE_BAKE_AND_TEST_EVIDENCE.md`](Docs/SCENE_BAKE_AND_TEST_EVIDENCE.md).

## Atribusi

Peta planet, Bulan, cincin Saturnus, dan latar langit diadaptasi dari [Solar System Scope](https://www.solarsystemscope.com/textures/) (© Solar System Scope) melalui [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Peta Bumi memadukan data geografis dan citra NASA Blue Marble. Resolusi, warna, dan kanal tekstur disesuaikan untuk proyek ini.

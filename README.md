# Astro Space

Penjelajah luar angkasa interaktif berbahasa Indonesia, dibangun ulang sebagai aplikasi Unity native dari referensi HTML Astro-Space v1.1.1. Pilih Matahari, planet, Bulan, bintang, dan galaksi; baca ringkasannya; pindah antar scale tata surya, bintang, dan galaksi.

## Tampilan aplikasi

| Beranda | Mode 3D | Katalog |
|---|---|---|
| ![Layar beranda Astro Space: pratinjau Bumi dan Bulan, judul “Jelajahi alam semesta,” tombol 3D/AR](Docs/README/landing.png) | ![Mode Visualisasi 3D: Bumi diperbesar dengan label, kartu info, dan kontrol bawah](Docs/README/explorer.png) | ![Katalog objek dengan tab tata surya, bintang, dan galaksi](Docs/README/catalog.png) |

Screenshot di atas diambil dari Play Mode Editor pada ukuran 452×687. Preview di landing screen menampilkan Bumi–Bulan sebagai pemanasan visual; eksplorasi penuh dimulai dari tombol **Visualisasi 3D**.

> Referensi HTML asli hanya acuan baca-saja. Perbandingan langsung tersedia di [`Docs/Parity/`](Docs/Parity/).

## Fitur

- **Landing screen** dengan preview Bumi–Bulan, CTA masuk 3D/AR, theme toggle, dan atribusi.
- **Visualisasi 3D**: drag untuk look around, pinch/scroll untuk zoom, tap objek untuk select.
- **Katalog 24 objek**: 10 solar system, 6 stars, 8 galaxies — semuanya bisa di-select dan di-approach dari daftar.
- **Info card** per objek: nama, kategori, deskripsi, dan metrics ringkas.
- **Tiga scale**: Tata Surya, Bima Sakti, Galaksi Lain, plus zoom preset.
- **Mode AR**: camera passthrough + gyro 3DoF; portal anchor berada di world space, bukan menempel di layar.
- Theme terang/gelap, procedural HUD audio, status indicator, toast, dan kontrol **portal anchor** (**Tempel di sini** untuk pin anchor ke arah aim, **Atas 90°** untuk reset anchor ke zenith).

## Menjalankan

### Download release APK

Signed release APK **Astro Space v1.1.2** (package `com.astro.space`, versionCode 3, arm64-v8a, minSdk 26, targetSdk 36) tersedia di [GitHub Releases](https://github.com/FAHMYZAR/AstroSpace/releases/latest) (`AstroSpace-v1.1.2-release.apk`, ±32,9 MB). Di Android 8.0+, install APK lalu grant camera permission saat pertama kali membuka **Mode AR**. Keystore dan password-nya sengaja tidak di-commit.

### Dari Unity

Butuh Unity **6000.6.11f1** (versi ini dikunci untuk proyek ini).

1. Buka folder ini sebagai proyek Unity.
2. Buka scene `Assets/AstroSpace/Scenes/AstroSpace.unity`.
3. Tekan Play: mulai dari landing screen, lalu pilih **Visualisasi 3D**.

Untuk Android release build, siapkan keystore sendiri lalu isi `Player Settings → Publishing Settings` (contoh: custom keystore `Keystore/icbearspace-release.jks`, alias `icbearspace` — file keystore tidak ikut di-commit).

## Struktur

- `Assets/AstroSpace/` — runtime code, UI Toolkit, shader, scene, dan aset.
- `Packages/` — manifest dan lockfile paket Unity.
- `ProjectSettings/` — konfigurasi proyek.
- `Tools/` — skrip impor/audit sumber referensi dan generator adaptive icon (`make_app_icon.py`).
- `Docs/` — arsitektur, audit, bukti uji, dan gambar perbandingan.
- `Docs/Parity/` — screenshot HTML vs Unity dan data pengukuran.
- `Docs/README/` — gambar yang dipakai README ini.
- `Docs/Android/` — screenshot uji di perangkat Android nyata.

## Status dan batasan

Full parity belum diklaim. Bukti Play Mode Editor mencakup layout landing, 24/24 objek bisa di-select dari katalog, zoom preset, label, pause/resume animasi, theme, audio, dan kontrol portal.

**Device test (debug APK, realme RMX3301 · Android 15):** landing screen tampil saat cold launch. Pada fresh install, sekali tap **Mode AR** lalu grant camera permission langsung menyalakan AR + gyro tanpa perlu masuk **Visualisasi 3D** dulu; setelah kembali dari background, AR reconnect. Preview camera passthrough tegak di portrait, landscape left, dan landscape right (`android-12`/`android-13`). Menolak permission menampilkan pesan berbahasa Indonesia dan tombol **Mode AR** tetap bisa di-retry. Sensor rotation/gyro hanya aktif selama AR dan di-release saat kembali ke Visualisasi 3D. Sample attitude yang tidak valid (mis. quaternion `(0,0,0,0)` sesaat setelah gyro dinyalakan) di-reject oleh `TryGetAttitude`, jadi kamera tidak pernah mengambil rotasi bogus; sejak v1.1.2 kamera AR memakai device attitude langsung tanpa calibration offset, sehingga world frame sama dengan physical room. UI menghitung density scale saat runtime (`dpi/160`; di HP ini 2,63 → logical area 411×919) lalu memakai layout ringkas: teks dan tombol terbaca, top bar icon-only, bottom tab penuh, info card dan sheet tidak overlap.

| Beranda di HP | Katalog di HP |
|---|---|
| ![Beranda Astro Space di HP: pratinjau Bumi–Bulan, judul, tombol Visualisasi 3D dan Mode AR](Docs/Android/android-02-landing.png) | ![Katalog di HP dengan tab Tata Surya, Bintang, Galaksi dan daftar objek](Docs/Android/android-06-catalog.png) |

![Mode AR di HP: kamera belakang menampilkan meja dan keyboard, dengan tata surya dan label sebagai overlay](Docs/Android/android-03-ar-passthrough.png)

**Release v1.1.1 (signed APK):** package name diganti dari `com.fahmyzzar.astrospace` ke `com.astro.space` (versionName 1.1.1, versionCode 2). Adaptive launcher icon dibuat dari orbit mark yang sama dengan logo di top bar aplikasi: background gradient biru brand, foreground orbit mark putih; keenam density slot (81–432 px) terisi dan generator-nya ada di `Tools/make_app_icon.py` (preview: `Docs/Android/android-release-launcher-icon-preview.png`). APK di-sign dengan release keystore (alias `icbearspace`) dan lolos `apksigner verify`; `aapt` mengonfirmasi package `com.astro.space`, versionName `1.1.1`, versionCode `2`, label `Astro Space`, adaptive icon, dan tanpa flag `DEBUGGABLE`.

Uji APK v1.1.1 di perangkat nyata (**realme RMX3301 · Android 15**, 22 Des 2026): `adb install -r` berhasil; cold launch menampilkan landing screen dengan footer v1.1.1 (`android-17`); icon baru tampil di app drawer dan cocok dengan logo top bar (`android-20`); tap **Mode AR** memunculkan system permission dialog (`android-18`), dan setelah **While using the app** camera passthrough serta AR overlay langsung aktif (`android-19`). Uji 3D/katalog/rotasi gyro pada APK itu tidak diulang setelah perangkat terputus; bukti fungsi tersebut berasal dari debug build commit `9cda4d6` (runtime code sama, hanya package/icon/signing yang berubah).

**Release v1.1.2 (AR anchor placement sesuai referensi):** setelah membaca ulang `D:\ProjectUnity\Refrence\Astro-Space-v1.1.1.html`, perilaku anchor disamakan dengan referensi: (1) posisi kamera selalu digerakkan ke room origin atau mendekati objek yang di-select — di Visualisasi 3D **dan** di AR; (2) kamera AR memakai device attitude langsung tanpa calibration offset, sehingga world frame sama dengan physical room: "ceiling" adalah atas sungguhan dan anchor yang di-pin tetap di posisi fisik yang sama walau AR keluar-masuk; (3) **Tempel di sini** menaruh portal 58 unit dari room origin searah aim dengan portal plane tegak lurus, tanpa menulis ulang look direction; (4) **Atas 90°** me-reset anchor ke zenith tanpa mengubah yaw; (5) tombol panah pada guide card kini hanya mengubah view (pitch 78°), dan guide card muncul di 3D juga saat portal tidak sedang dilihat.

Bukti v1.1.2: kompilasi bersih dan Play Mode Editor tanpa error; **Tempel di sini** menghasilkan `portal = fwd × 58` dengan error 0,00000 dan plane normal `dot = 1,0000`; setelah pin saat kamera sedang di dekat Bumi, kamera kembali ke `(0,0,0)` tanpa mengubah look direction; select Bumi menghasilkan `lookDot = 1,0000`; `ApproachPosition()` untuk Matahari dan Sirius cocok dengan rumus referensi (error 0,00000); `ResetView` mengembalikan zoom 54 dan selection kosong. Di perangkat nyata, pengguna menguji build sebelumnya (runtime code identik, hanya version label dan versionCode yang berbeda) dan melaporkan anchor sudah tepat; automated test APK v1.1.2 terhalang layar HP yang terkunci. `apksigner verify` → `Verifies` (v2), `aapt`: package `com.astro.space`, versionName `1.1.2`, versionCode `3`, adaptive icon, tanpa `DEBUGGABLE`.

Belum diverifikasi: full visual parity, AAB build untuk Play Store, perangkat lain, tablet dan density layar lain, serta automated device test untuk APK v1.1.2 (terhalang layar terkunci). AR di sini adalah device orientation + camera passthrough (3DoF), bukan SLAM, jadi translasi HP tidak dikompensasi. Detail bukti ada di [`Docs/SCENE_BAKE_AND_TEST_EVIDENCE.md`](Docs/SCENE_BAKE_AND_TEST_EVIDENCE.md).

## Atribusi

Peta planet, Bulan, cincin Saturnus, dan latar langit diadaptasi dari [Solar System Scope](https://www.solarsystemscope.com/textures/) (© Solar System Scope) melalui [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Peta Bumi memadukan data geografis dan citra NASA Blue Marble. Resolusi, warna, dan kanal tekstur disesuaikan untuk proyek ini.

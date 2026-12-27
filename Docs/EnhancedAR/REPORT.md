# Pengujian Astro Space 1.1.3

## Lingkungan dan cara mengulang

Unity 6000.6.11f1, URP 17.6.0, target Android ARM64, AR Foundation dan ARCore XR Plugin 6.6.2. Buka scene `AstroSpace.unity`, masuk Play Mode, lalu pilih **Astro Space → Test Enhanced AR (Play Mode)**. Pertahankan Game View terbuka. `EnhancedARChecks` menulis hasil serta screenshot ke `Logs/EnhancedAR`. Ukuran Game View diubah sementara dengan API internal Editor versi ini; preset kustom dapat tetap muncul di daftar Game View.

## Editor

| v1.1.2 | v1.1.3 |
|---|---|
| ![Inspeksi awal](before.png) | ![Kamera inspeksi](after.png) |

Pada 1022×694, kartu dan kontrol sebelumnya menutupi Matahari. Kamera overlay memusatkan visual pada area di antara kartu, toolbar, dan tombol zoom. Zoom pengguna dapat sengaja membuat objek melampaui area. **Lihat Utuh** mengembalikan ukuran awal.

| Portrait 1080×1920 | Landscape 2412×1080 | Tablet 1600×1200 |
|---|---|---|
| ![Bumi](portrait.jpg) | ![Saturnus](landscape.jpg) | ![Bima Sakti](tablet.jpg) |

Pengujian otomatis memeriksa jumlah dan visibilitas renderer, proyeksi vertex mesh yang dapat dibaca, pusat, drag melampaui kutub, zoom, reset, serta pemulihan posisi portal, skala, kamera dan playback. Uji 24 objek memakai 1080×2412 dengan density 2,63; ukuran lain memakai objek perwakilan. Event sentuh UI Toolkit sintetis memeriksa pinch. World runtime diuji terpisah untuk jumlah objek, topologi orbit dan shader Matahari.

## Simulasi kamera

| Input hitam | Input putih |
|---|---|
| ![Hitam](dark.jpg) | ![Putih](bright.jpg) |

Texture konstan melewati pengukuran dan shader feed. Simulasi juga mencakup penyimpanan preferensi, izin ditolak, pause/resume, tiga sesi berulang, restart gagal dan fallback Editor tanpa ARCore. Uji ini tidak mengukur latensi sensor, akurasi optik atau stabilitas anchor fisik.

## Profil Editor

- Baseline, satu sampel MCP `get_frame_timing`, Matahari 1022×694: CPU frame 16,20 ms; main thread 1,92 ms; GPU 4,11 ms.
- Inspeksi Matahari pada ukuran sama, Unity Profiler aktif: 37 draw calls, 15 batches, 26.716 triangle pada satu sampel. `FrameTimingManager`: 120 pembacaan, 117 timestamp unik. Median / P95 CPU frame 16,64 / 18,72 ms; main thread 1,91 / 3,76 ms; GPU 3,42 / 5,10 ms. Satu nilai GPU nol, satu lonjakan CPU frame 1.236 ms pada awal pencatatan; penyebab lonjakan belum terisolasi. Data mentah: [timing.csv](timing.csv) (timestamp, CPU frame ms, main thread ms, GPU ms).
- Sampel Editor tidak dapat dipakai untuk menyimpulkan perubahan FPS Android. Target runtime 60 FPS dan penurunan ke 30 setelah beban tinggi berkelanjutan pada jalur non-XR. AR Permukaan mengikuti ritme sesi kamera.

## Perangkat nyata (realme RMX3301, Android 15, 1080×2412)

APK 1.1.3 (versionCode 5) adalah build final yang sama kodenya dengan build 1.2.0 (versionCode 4) yang dipasang sebagai pembaruan dari 1.1.2 (`adb install -r`, sertifikat sama dengan v1.1.2, izin kamera tetap granted). Bukti berikut dari sesi ADB interaktif; screenshot perangkat terpilih disalin ke `Docs/EnhancedAR/UI/device-*.jpg`, sisanya di `Logs/Phone120` (tidak di-commit).

- Beranda menampilkan tiga pilihan mode dan footer v1.1.3 (tangkapan perangkat dari build 1.2.0 yang kodenya sama). Menu **⋮** memuat AR Langit, AR Permukaan, redup otomatis (checkbox + slider), suara, Tempel di sini, Atas 90°, dan tema.
- AR Langit: kamera belakang terhubung (Camera ID 0, PID aplikasi), passthrough tampil, gyro terdaftar di `sensorservice` (Rotation Vector + gyroscope), orbit ribbon dan label terlihat. Home → kembali membuka aplikasi: feed tersambung ulang dan mode tetap AR Langit.
- Inspeksi Bumi dari AR Langit membuka kamera overlay: Bumi terpusat di area bebas dengan kartu **Lihat Utuh/Kembali**, latar kamera tetap di belakang.
- AR Permukaan: sesi ARCore mulai (log `ARCore-ContextUtils`, pose VIO pertama diterima), reticle dan panel penempatan tampil. HP diam mengarah ke dinding vertikal melalui cerminan layar (scrcpy), sehingga tidak ada bidang horizontal di hadapan kamera: **deteksi bidang, konfirmasi anchor, dan kepatuhan posisi belum terverifikasi secara fisik**. Pengujian di Editor untuk jalur ini hanya sebatas fallback saat ARCore tidak tersedia.
- Pause/resume AR Permukaan sempat gagal pada build pertama (langsung jatuh ke Visualisasi 3D), diperbaiki dengan tenggat frame 12 detik untuk status `Unsupported` sementara dan jeda pelepasan kamera sebelum fallback. APK yang diperbaiki dipasang ulang dan diuji: Home → kembali tetap di AR Permukaan, kamera tersambung ulang, VIO menerima pose pertama lagi.
- Performa permukaan (SurfaceFlinger latency, jendela 125 frame): AR Langit dan AR Permukaan sama-sama 60,1 fps dengan median 16,63 ms. Memori AR Langit: PSS ±340 MB (±510 MB RSS) pada sampel singkat; PSS beranda ±250 MB. Angka ini dari satu perangkat dan jendela singkat, bukan klaim untuk perangkat lain.
- Rotasi landscape fisik tidak diuji: HP diam dan rotasi sistem yang dipaksakan lewat `settings` tidak mengubah orientasi aktivitas. Layout landscape terverifikasi di Editor (2412×1080).

## Build Android

- `AstroSpace-v1.1.3-release.apk`: 36.873.594 byte, SHA-256 `45e9a050eca3de0ad82701af4f785383951b4b6708da53bb4b30fa49ff946cda`, `apksigner verify` v2, sertifikat sama dengan v1.1.2, hanya `arm64-v8a`, minSdk 26, targetSdk 36, tanpa flag debuggable, metadata `com.google.ar.core = optional`.
- `AstroSpace-v1.1.3-release.aab`: 36.749.315 byte, SHA-256 `264cfe921be240d23eb25a95e3dd7d76e1bb44d483ddc27fba14316ee7a93ad0`. `jarsigner -verify` lolos dan sertifikat keytool cocok dengan APK v1.1.2; hanya berisi `arm64-v8a`.

## Keterbatasan rancangan

- AR Langit memakai orientasi, tanpa kompensasi translasi. Referensi yaw dapat bergeser. FOV Camera2 merupakan perkiraan; kamera logis multi-lensa dan crop internal perangkat bisa berbeda.
- AR Permukaan menggunakan satu anchor per sesi. Tidak ada penyimpanan lokasi antar-sesi, depth occlusion, atau pemindaian dinding. Cahaya minim, bidang polos, dan objek bergerak dapat mengganggu tracking.
- Ukuran inspeksi memakai bola pembatas konservatif. Galaksi tidak beraturan dan cincin yang dilihat dari samping dapat menyisakan ruang lebih besar. Tekstur detail Matahari dan Bulan memakai peta tertinggi yang tersedia, 1024×512.

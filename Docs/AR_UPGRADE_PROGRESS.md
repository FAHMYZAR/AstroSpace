# Astro Space 1.1.3 — Enhanced AR Experience

Branch `feature/enhanced-ar`, baseline `ec789d5`. Commit lokal saja. Jangan sentuh `_Recovery`.

- [x] Audit awal: Unity 6000.6.11f1 Android, URP 17.6, 3 root, 70 renderer, 30 map, 24 target. Ada aset simulasi XR lama tanpa loader Android aktif. ADB kosong.
- [x] Baseline Play Mode, screenshot, profiler (`EnhancedAR/before.png`, 1022×694).
- [x] AR Foundation + ARCore 6.6.2 optional, URP renderer, XR lifecycle. Validasi perangkat terpisah.
- [x] Inspection, gesture, framing, UI dan pemulihan overview.
- [x] Orbit, Matahari, atmosfer, bintang dan galaksi; jalur baked dan generated.
- [x] Luminance, gyro, preview, arah, kontrol, fallback.
- [x] Test Play Mode (50 pemeriksaan, 0 gagal), screenshot before/after, profiler Editor, ADB terhubung (RMX3301). Batas: penempatan anchor AR Permukaan dan rotasi landscape fisik belum terverifikasi karena HP diam mengarah ke dinding vertikal; lihat `Docs/EnhancedAR/REPORT.md`.
- [x] Android 1.1.3 (5), APK dan AAB signed ARM64, verifikasi signing, dokumentasi lengkap dengan screenshot UI/UX dan Editor. Rilis v1.1.3 diterbitkan ke GitHub atas permintaan pengguna (1.2.0/code 4 tidak pernah dirilis publik).

## Keputusan dan berkas

- `Packages`, `Assets/XR`, `ProjectSettings`, `AstroRenderer.asset`: ARCore optional, loader Android manual. OpenGL ES 3 untuk mempertahankan API 26; validasi ARCore 6.6 mensyaratkan API 29 untuk Vulkan. URP AR Background aktif hanya jika kamera AR Foundation mengirim frame.
- `Camera/SurfaceSession.cs`: XR Origin dan kamera terpisah; hit pada poligon horizontal menghadap atas, satu anchor, tinggi visual 5,5 cm di atas hit. Radius referensi 30 cm pada preset Tata Surya. Posisi mengikuti pose anchor; hilangnya tracking menyembunyikan konten.
- `Camera/OrientationCamera.cs`, `FeedExposure.cs`, `CameraFeed.shader`, `BackgroundDim.shader`: pengukuran 12×8 setiap 320 ms, GPU async atau fallback sinkron lebih jarang, sampel bidang Y untuk ARCore. Reduksi kontinu 8–41%. FOV AR Langit memakai perkiraan Camera2, dengan fallback horizontal 66°.
- `Core/AstroController.cs`, `Inspection.cs`, `UI/AstroUI.*`: kamera overlay URP dengan layer 30, posisi dan proyeksi sendiri. Bounding sphere mencakup radius cincin, glow atau bintang terluar. Diameter target 68% area bebas; kamera overview tidak ikut zoom. Gesture diproses hanya dari viewport.
- `Astronomy/CosmosWorld*.cs`, `Resources/AstroSpace/{Solar,Corona,Orbit}.shader`, `CosmosSurface.shader`: inisialisasi bersama setelah restore/generate, sphere detail 128×80 dan map asli, ribbon orbit, cache renderer dan satu pembaruan pencahayaan.
- `Editor/EnhancedARChecks.cs`: pengujian Play Mode dengan input dan feed sintetis. Hasil lokal di `Logs/EnhancedAR/`.

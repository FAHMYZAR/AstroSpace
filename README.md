# Astro Space

Penjelajah luar angkasa interaktif berbahasa Indonesia, dibangun ulang sebagai aplikasi Android native berbasis **Unity 6000.6.11f1 + URP 17.6.0 + UI Toolkit**. Pilih Matahari, planet, Bulan, bintang, dan galaksi; baca ringkasannya; pindah antar skala Tata Surya, Bima Sakti, dan Galaksi Lain — dalam Visualisasi 3D, **AR Langit** (kamera + orientasi HP), atau **AR Permukaan** (ARCore, sistem ditaruh di meja/lantai).

**v1.1.3 — Enhanced AR Experience** (package `com.astro.space`, versionCode 5, ARM64, minSdk 26).

| Beranda | Tata Surya | AR Langit di perangkat |
|---|---|---|
| ![Beranda](Docs/EnhancedAR/UI/01-home.jpg) | ![Overview Tata Surya](Docs/EnhancedAR/UI/03-overview-surya.jpg) | ![AR Langit dengan latar ruangan](Docs/EnhancedAR/UI/device-ar-langit.jpg) |

Tangkapan Play Mode Editor (1080×1920, density 2,63) kecuali yang bertanda “di perangkat”. [Riwayat perubahan](CHANGELOG.md) · [Rilis](https://github.com/FAHMYZAR/AstroSpace/releases/latest)

---

## Fitur per layar (UI/UX)

### 1. Beranda — pilih cara menjelajah

![Beranda](Docs/EnhancedAR/UI/01-home.jpg)

Pratinjau Bumi–Bulan dirender langsung oleh kamera preview terpisah (bukan gambar statis). Tiga tombol masuk: **Visualisasi 3D** (tanpa kamera), **AR Langit**, dan **AR Permukaan** (ARCore). Pojok kanan atas mengganti tema terang/gelap; footer menampilkan versi dan atribusi.

![Beranda saat kredit dibuka](Docs/EnhancedAR/UI/02-home-kredit.jpg)

Bagian **Kredit visual** dapat dibuka untuk membaca atribusi tekstur (Solar System Scope CC BY 4.0 dan peta Bumi NASA Blue Marble) beserta tautannya.

### 2. Visualisasi 3D — overview tiga skala

![Overview Tata Surya](Docs/EnhancedAR/UI/03-overview-surya.jpg)

Seret untuk melihat sekeliling, cubit/scroll untuk zoom. Bar atas menampilkan status mode dan skala; grup tombol kanan untuk zoom masuk/keluar, layar penuh, dan reset. Panel bawah berisi tab skala (**Tata Surya / Bima Sakti / Galaksi Lain**) serta tombol cepat animasi, label, orbit, dan pengembang kontrol. Nama objek melayang di atas objeknya dan disembunyikan bila bertabrakan.

![Panel bawah terbuka dengan slider](Docs/EnhancedAR/UI/04-sheet-terbuka.jpg)

Tombol chevron membuka slider **Jarak pandang** (zoom) dan **Sudut pandang** (pitch manual). Slider sudut disembunyikan otomatis saat gyro aktif.

![Skala Bima Sakti](Docs/EnhancedAR/UI/05-skala-bimasakti.jpg)

Tab Bima Sakti menampilkan 6 bintang terdekat (Proxima Centauri, Sirius, Vega, Polaris, Betelgeuse, Rigel) di sekitar piringan galaksi.

![Skala Galaksi Lain](Docs/EnhancedAR/UI/06-skala-galaksi.jpg)

Tab Galaksi Lain menampilkan 7 galaksi di luar Bima Sakti (LMC, Andromeda, Triangulum, Pinwheel, Whirlpool, Sombrero, M87) beserta medan bintangnya.

### 3. Katalog 24 objek

![Katalog Tata Surya](Docs/EnhancedAR/UI/07-katalog-surya.jpg)
![Katalog Bintang](Docs/EnhancedAR/UI/08-katalog-bintang.jpg)
![Katalog Galaksi](Docs/EnhancedAR/UI/09-katalog-galaksi.jpg)

Tombol **Katalog** membuka daftar tiga tab sesuai kelompok objek (10 Tata Surya, 6 bintang, 8 galaksi termasuk Bima Sakti). Ketuk baris untuk memilih sekaligus menutup katalog dan membuka kartu info.

### 4. Kartu info objek

![Info Bumi terbuka](Docs/EnhancedAR/UI/10-info-bumi.jpg)
![Info Bumi diciutkan](Docs/EnhancedAR/UI/11-info-ciut.jpg)

Kartu berisi nama, kategori, deskripsi, dan metrik (jarak, diameter, massa, suhu, tipe spektrum, dsb.). Kartu dapat digulir, diciutkan dengan chevron, dan ditutup dengan ×. Tombol **Lihat Utuh** membingkai ulang objek di area bebas; **Kembali** memulihkan zoom, posisi portal, dan status animasi sebelum inspeksi.

### 5. Inspeksi objek — kamera khusus terpisah dari kamera utama

![Inspeksi Saturnus](Docs/EnhancedAR/UI/12-inspeksi-saturnus.jpg)
![Inspeksi Galaksi Bima Sakti](Docs/EnhancedAR/UI/13-inspeksi-bimasakti.jpg)

Bagian terpenting v1.1.3: saat objek dipilih, visualnya disalin ke kamera overlay sendiri (layer terpisah, proyeksi digeser ke area bebas di antara topbar, kartu info, dan tombol zoom). Seret untuk memutar 360° termasuk melewati kutub (arcball quaternion), cubit untuk zoom visual nyata, ketuk dua kali untuk reset. Gerakan kamera/gyro tidak ikut memutar objek, dan auto-rotation berhenti saat disentuh. Seluruh hierarchy ikut: cincin Saturnus/Uranus, atmosfer Bumi, korona Matahari, glow bintang, tekstur + medan bintang galaksi.

![Tema terang](Docs/EnhancedAR/UI/14-terang.jpg)

Tema dapat diganti kapan saja dari beranda atau menu **⋮**; pilihan tersimpan.

### 6. AR Langit — passthrough kamera + orientasi perangkat (3DoF)

![Panduan portal di luar layar](Docs/EnhancedAR/UI/15-ar-guide.jpg)

Portal awal berada di zenit. Bila portal tidak terlihat, kartu panduan menampilkan panah yang berotasi mengikuti arah portal sebenarnya, tombol arahkan-ke-portal, dan tombol tempel.

![Menu AR](Docs/EnhancedAR/UI/16-menu-ar.jpg)

Menu **⋮** saat AR: pindah mode ke AR Langit/AR Permukaan, **Redup otomatis** (checkbox) dengan slider manual bila dimatikan, Suara, **Tempel di sini**, **Atas 90°** (kembalikan anchor ke zenit), dan tema.

![Penempatan portal AR Langit](Docs/EnhancedAR/UI/17-penempatan.jpg)

**Tempel di sini** membuka pratinjau: reticle di tengah layar mengikuti pose kamera yang sama dengan portal, tombol **Tempatkan** aktif hanya saat orientasi stabil. Preview memakai pose yang sama persis dengan hasil konfirmasi — tanpa lompatan.

![AR Langit terpasang di perangkat](Docs/EnhancedAR/UI/device-ar-penempatan.jpg)

Di perangkat, suasana yang sama dengan latar ruangan asli: passthrough kamera di belakang orbit dan label.

### 7. AR Permukaan — ARCore di meja/lantai

![AR Permukaan di perangkat](Docs/EnhancedAR/UI/device-ar-permukaan.jpg)

AR Foundation + ARCore mendeteksi bidang horizontal (meja/lantai). Reticle berubah warna saat hit valid; **Tempatkan** mengikat satu anchor fisik sehingga seluruh sistem mengikuti permukaan. Menu kemudian menjadi **Pindah posisi** dan **Reset permukaan**. Bila ARCore tidak tersedia, aplikasi jatuh ke AR Langit; bila kamera tidak tersedia, ke Visualisasi 3D — kamera passthrough dan kamera ARCore tidak pernah aktif bersamaan.

![Inspeksi Bumi di atas latar ruangan](Docs/EnhancedAR/UI/device-inspeksi-ar.jpg)
![Menu AR di perangkat](Docs/EnhancedAR/UI/device-menu-ar.jpg)

Inspeksi dan menu berjalan di atas feed apa pun (WebCamTexture maupun ARCore) tanpa mengubah pose kamera AR.

---

## Cara memakai

1. **Mulai:** pilih Visualisasi 3D, AR Langit, atau AR Permukaan di beranda. Izin kamera diminta hanya saat mode AR dipilih; penolakan menampilkan pesan dan tetap bisa lanjut ke 3D.
2. **Pilih objek:** ketuk objek/labelnya atau lewat **Katalog**. Periksa dengan seret + cubit; **Kembali** untuk pulang.
3. **Pindah skala:** tab Tata Surya / Bima Sakti / Galaksi Lain di panel bawah, atau slider jarak.
4. **AR Langit:** dongakkan HP mengikuti panah panduan, atau **Tempel di sini** → arahkan reticle → **Tempatkan**. **Atas 90°** mengembalikan ke zenit.
5. **AR Permukaan:** arahkan kamera ke meja/lantai bercorak dengan cahaya cukup, gerakkan perlahan sampai reticle berubah warna, lalu **Tempatkan**. Arahkan kembali kamera ke area yang sama bila tracking hilang.
6. **Redup kamera:** menu **⋮** → Redup otomatis. Sistem mengukur kecerahan feed dan meredupkan hanya latar kamera (objek virtual tidak ikut redup).

Ukuran, jarak, periode, dan efek cahaya disederhanakan untuk pembelajaran. Detail keterbatasan ada di [bagian Pengujian](#pengujian--bukti).

---

## Teknik yang dipakai

| Subsistem | Teknik | Berkas utama |
|---|---|---|
| UI | UI Toolkit (UXML/USS), panel scale dari DPI (`dpi/160`), safe-area portrait & landscape, label terproyeksi dengan deteksi tabrakan + offset mengikuti radius objek, kartu/botol-sheet responsif | `UI/AstroUI.cs`, `UI/AstroUI.uxml`, `UI/AstroUI.uss` |
| Inspeksi | Kamera overlay URP pada layer khusus dengan proyeksi offset ke area bebas; arcball quaternion (bisa melewati kutub), inertia, pinch → zoom berbasis rasio, double-tap reset; framing dari bounding sphere (termasuk cincin/glow/medan bintang) target 68% sisi terpendek area bebas; state overview disimpan dan dipulihkan | `Core/Inspection.cs`, `Core/AstroController.cs`, `Astronomy/CosmosWorld.Detail.cs` |
| AR Langit | `WebCamTexture` pada quad shader `CameraFeed`; attitude gyro divalidasi (norm), priming 3 sampel stabil, smoothing adaptif berbasis besar error sudut; FOV dari metadata Camera2 (fallback 66°); `didUpdateThisFrame` menahan pose antar-frame kamera | `Camera/OrientationCamera.cs`, `Shaders/CameraFeed.shader` |
| Redup otomatis | Metering 12×8 dari sumber piksel asli: `AsyncGPUReadback` (fallback baca sinkron lebih jarang) untuk WebCam, sampel bidang Y `XRCpuImage` untuk ARCore; respons kontinu 8–41% dengan smoothing anti-flicker; manual slider + `PlayerPrefs` | `Camera/FeedExposure.cs`, `Resources/AstroSpace/BackgroundDim.shader` |
| AR Permukaan | AR Foundation 6.6.2 + ARCore XR Plugin 6.6.2: `XR Origin` + `TrackedPoseDriver`, `ARCameraManager`/`ARCameraBackground`, deteksi bidang horizontal saja, `ARRaycastManager` dari titik tengah layar, satu `ARAnchor`; loader XR manual (hanya saat mode ini dipilih) agar mode lain tidak menginisialisasi AR; OpenGL ES 3 agar tetap kompatibel API 26 | `Camera/SurfaceSession.cs`, `Assets/XR/`, `Settings/AstroRenderer.asset` |
| Orbit | Ribbon segitiga screen-space (diexpand di vertex shader, lebar ±1,5–2 px pada 1080p, anti-aliasing via `fwidth`), outline gelap + inti putih kebiruan, Bumi sedikit lebih tebal, depth-test benar, terpisah dari bingkai ruangan | `Resources/AstroSpace/Orbit.shader`, `Astronomy/CosmosWorld.Detail.cs` |
| Matahari | Shader khusus: tekstur fotosfer resolusi tinggi, granulation/plasma multi-sampel hanya saat detail, sunspot, limb darkening `mu`, korona billboard perspektif-benar dengan streamer dan busur prominences | `Resources/AstroSpace/Solar.shader`, `Resources/AstroSpace/Corona.shader` |
| Planet & Bulan | Awan bergeser + bayangan, lampu malam, specular laut, atmosfer fresnel; Bulan relief kawah dari offset tekstur; terminator lembut; mesh detail 128×80 khusus inspeksi | `Shaders/CosmosSurface.shader`, `Shaders/CosmosEffects.shader` |
| Galaksi & bintang | Disk tekstur dengan alpha coverage, medan bintang sebagai point-sprite berukuran layar, glow billboard eksponensial; bintang memakai tekstur Matahari asli saat detail | `Shaders/CosmosEffects.shader`, `Astronomy/CosmosWorld.DeepSky.cs` |
| Dunia | Satu jalur inisialisasi untuk scene baked **dan** generated: katalog JSON 24 objek, cache komponen renderer (tanpa `Find`/`GetComponent` berulang per frame), satu `MaterialPropertyBlock` per pembaruan pencahayaan | `Astronomy/CosmosWorld*.cs` |
| Audio | Ambient drone + nada HUD dibuat prosedural sebagai `AudioClip` runtime (tanpa berkas audio) | `Core/AstroController.cs` |
| Performa | Varian tekstur kecil/besar, target 60 FPS dengan penurunan otomatis ke 30 setelah beban tinggi berkelanjutan (jalur non-XR), tanpa alokasi per-frame pada jalur panas | `Core/AstroController.cs`, `Docs/EnhancedAR/REPORT.md` |

## Pekerjaan di Unity Editor

![Scene dan Inspector Unity](Docs/EnhancedAR/unity-editor.jpg)

Scene utama `AstroSpace.unity`: root `AstroSpace Runtime` (CosmosWorld + AstroController + OrientationCamera), `Main Camera`, dan `Astro Space UI`. Inspector menampilkan referensi antar-komponen; bola hijau adalah gizmo Portal/bingkai langit-langit.

![Kode inti AstroController](Docs/EnhancedAR/unity-kode.jpg)

`AstroController.cs` — state mode (3D/AR Langit/AR Permukaan), inspeksi, gesture, dan styling.

![Kode sesi ARCore](Docs/EnhancedAR/unity-kode-ar.jpg)

`SurfaceSession.cs` — sesi AR Foundation/ARCore: loader manual, origin terpisah, plane + raycast + anchor.

Alat editor `Astro Space → Test Enhanced AR (Play Mode)` menjalankan 50 pemeriksaan otomatis (seluruh objek, gesture, layout, lifecycle kamera dengan feed sintetis) dan `Astro Space → Capture README UI (Play Mode)` menghasilkan tangkapan di atas. Lihat `Assets/AstroSpace/Editor/EnhancedARChecks.cs`.

---

## Aset & konten

- **24 objek:** 10 Tata Surya (Matahari, Merkurius, Venus, Bumi, Bulan, Mars, Jupiter, Saturnus, Uranus, Neptunus), 6 bintang, 8 galaksi (termasuk Bima Sakti) — definisi, metrik, dan posisi di `Resources/AstroSpace/Catalog.json`.
- **30 tekstur peta** di `Resources/AstroSpace/Maps/`: permukaan planet (versi kecil untuk overview, penuh untuk inspeksi), kanal `earth_layers` (awan/kota/limpasan air), cincin Saturnus, langit, Matahari, dan 8 tekstur galaksi.
- **8 shader kustom:** `CameraFeed`, `BackgroundDim`, `CosmosSurface`, `CosmosEffects`, `SkyboxPanorama`, `Solar`, `Corona`, `Orbit`.
- **13 skrip runtime** di `Scripts/` (Core, Camera, Astronomy, UI) + skrip editor untuk bake scene dan pengujian.
- Ikon aplikasi adaptif (6 density) dari generator `Tools/make_app_icon.py`; ikon UI berupa glyph SVG.
- Peta planet, Bulan, cincin, dan langit diadaptasi dari [Solar System Scope](https://www.solarsystemscope.com/textures/) (CC BY 4.0); peta Bumi memadukan data geografis dan NASA Blue Marble. Resolusi, warna, dan kanal disesuaikan untuk layar.

## Menjalankan & build

Butuh **Unity 6000.6.11f1** (terkunci untuk proyek ini) dengan modul Android. Paket terpasang otomatis dari `Packages/` (URP 17.6.0, AR Foundation/ARCore 6.6.2, Input System 1.20.1).

1. Buka proyek ini di Unity, buka `Assets/AstroSpace/Scenes/AstroSpace.unity`, tekan **Play**, lalu pilih Visualisasi 3D.
2. Build Android: target `com.astro.space`, ARM64, API minimum 26, OpenGL ES 3, ARCore **opsional** (perangkat tanpa ARCore tetap dapat memasang aplikasi dan memakai AR Langit/3D).
3. Untuk rilis signed, isi keystore sendiri di Player Settings → Publishing Settings; kredensial tidak pernah di-commit.

Struktur: `Assets/AstroSpace/` (runtime, UI, shader, scene, aset), `Assets/XR/` (konfigurasi ARCore), `Packages/`, `ProjectSettings/`, `Tools/`, `Docs/`.

## Pengujian & bukti

- **Editor:** 50/50 pemeriksaan otomatis lulus (24/24 objek: hierarchy, framing, rotasi, zoom, reset, pemulihan overview; pinch UI Toolkit; penempatan portal; izin ditolak → 3D; pause/resume dan restart kamera dengan feed sintetis; world generated). Play Mode tanpa error baru; tidak ada shader pink.
- **Perangkat nyata (realme RMX3301, Android 15):** AR Langit + gyro aktif, inspeksi di atas passthrough, menu AR, dan pause/resume AR Permukaan terverifikasi (60,1 fps pada SurfaceFlinger). **Belum terverifikasi fisik:** konfirmasi anchor AR Permukaan pada bidang nyata dan rotasi landscape perangkat — pengujian perangkat dilakukan dengan HP diam mengarah ke dinding vertikal. Rincian lengkap: [Docs/EnhancedAR/REPORT.md](Docs/EnhancedAR/REPORT.md), checklist: [Docs/AR_UPGRADE_PROGRESS.md](Docs/AR_UPGRADE_PROGRESS.md).
- **Profil Editor:** median CPU frame 16,6 ms (P95 18,7 ms) pada inspeksi Matahari 1022×694; angka perangkat disebut terpisah di laporan — tidak ada klaim FPS lintas perangkat.
- AR Langit adalah orientasi 3DoF (tanpa kompensasi translasi); AR Permukaan memakai satu anchor per sesi tanpa penyimpanan antar-sesi. Ukuran inspeksi memakai bola pembatas yang konservatif sehingga galaksi tak beraturan dapat menyisakan ruang lebih.

## Atribusi

Peta planet, Bulan, cincin Saturnus, dan latar langit diadaptasi dari Solar System Scope (© Solar System Scope) melalui CC BY 4.0. Peta Bumi memadukan data geografis dan citra NASA Blue Marble. Di dalam aplikasi, atribusi yang sama tampil di beranda (**Kredit visual**).

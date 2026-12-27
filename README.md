# Astro Space

Jelajahi 10 objek Tata Surya, 6 bintang, dan 8 galaksi dalam bahasa Indonesia. Astro Space adalah aplikasi Android native berbasis Unity, URP, dan UI Toolkit. Versi **1.2.0 — Enhanced AR Experience** menambahkan penempatan di permukaan serta tampilan inspeksi untuk semua objek.

| Beranda | Tata Surya | Inspeksi Bumi |
|---|---|---|
| ![Pilihan mode](Docs/EnhancedAR/home.jpg) | ![Orbit dan nama objek](Docs/EnhancedAR/overview.jpg) | ![Bumi dan kartu informasi](Docs/EnhancedAR/portrait.jpg) |

Tampilan dari Unity Play Mode. [Riwayat perubahan](CHANGELOG.md) · [Rilis publik](https://github.com/FAHMYZAR/AstroSpace/releases/latest)

## Pilih cara menjelajah

- **Visualisasi 3D** bekerja tanpa kamera. Seret untuk melihat sekeliling. Pilih Tata Surya, Bima Sakti, atau Galaksi Lain untuk mengubah skala.
- **AR Langit** memadukan kamera dan orientasi HP. Ikuti panah menuju portal, atau buka menu **⋮ → Tempel di sini**, arahkan lingkaran, lalu pilih **Tempatkan**. **Atas 90°** mengembalikan portal ke zenit. Mode ini mengikuti rotasi (3DoF); saat berjalan, posisi HP tidak diukur.
- **AR Permukaan** membutuhkan perangkat yang mendukung ARCore dan Google Play Services for AR. Arahkan kamera ke meja atau lantai bercorak dengan pencahayaan cukup, lalu gerakkan HP perlahan. Saat lingkaran berubah warna, konfirmasi dengan **Tempatkan**. Seluruh sistem mengikuti satu anchor selama sesi. Gunakan **Pindah posisi** untuk memindahkan sistem atau **Reset permukaan** untuk memindai ulang dengan skala awal.

Jika tracking terputus, arahkan kembali kamera ke area yang sudah dipindai. Bila ARCore tidak tersedia, aplikasi mencoba AR Langit. Jika kamera tidak bisa digunakan, eksplorasi berlanjut dalam Visualisasi 3D. Pilihan **Redup otomatis** di menu AR menyesuaikan latar kamera. Matikan untuk mengatur tingkat redup dengan slider.

## Periksa objek

Ketuk objek, label, atau entri **Katalog**. Seret untuk memutar sampai melewati kutub. Cubit untuk memperbesar atau memperkecil. Ketuk dua kali atau pilih **Lihat Utuh** untuk mengembalikan pembingkaian. Bentangkan kartu untuk membaca deskripsi dan data. **Kembali** memulihkan tampilan sebelumnya.

![Inspeksi Matahari](Docs/EnhancedAR/after.png)

Tombol di panel bawah mengatur animasi, nama objek, dan orbit secara terpisah. Tema serta suara tersedia di menu **⋮**. Ukuran, jarak, periode, dan efek cahaya disederhanakan untuk pembelajaran.

## Proyek Unity

1. Buka proyek dengan **Unity 6000.6.11f1** dan modul Android. Paket dikunci di `Packages/`, termasuk URP 17.6.0, AR Foundation dan ARCore 6.6.2.
2. Buka `Assets/AstroSpace/Scenes/AstroSpace.unity` dan tekan Play. Pilih Visualisasi 3D untuk menjelajah di Editor.
3. Target Android: `com.astro.space`, ARM64, minimum Android 8.0 (API 26), OpenGL ES 3. ARCore bersifat opsional.

Kode, UI, shader, dan aset berada di `Assets/AstroSpace/`. `Tools/` memuat alat impor dan pembuatan ikon. [Catatan implementasi](Docs/AR_UPGRADE_PROGRESS.md) dan [hasil pengujian](Docs/EnhancedAR/REPORT.md) menjelaskan cakupan bukti dan keterbatasan. Dokumentasi migrasi dari referensi HTML v1.1.1 ada di [Docs/Parity](Docs/Parity/) dan [catatan versi awal](Docs/SCENE_BAKE_AND_TEST_EVIDENCE.md).

## Atribusi

Peta planet, Bulan, cincin Saturnus, dan latar langit diadaptasi dari [Solar System Scope](https://www.solarsystemscope.com/textures/) (© Solar System Scope) melalui [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Peta Bumi memadukan data geografis dan citra NASA Blue Marble. Resolusi, warna, dan kanal tekstur disesuaikan untuk proyek ini.

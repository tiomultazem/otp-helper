# OTP Helper (v1.1.0)

Aplikasi desktop Windows ringan untuk menyimpan OTP mu secara offline.

## Kelebihan

- **Satu file ringan tanpa instalasi:** Dibangun sebagai aplikasi tunggal native Windows.
- **Offline penuh & vault lokal terenkripsi:** Tanpa koneksi server atau sinkronisasi cloud. Setiap secret dienkripsi lokal di `data/vault.json`.
- **Salin username & OTP sekali klik:** Klik username untuk menyalin nama akun, atau klik kode/tombol untuk menyalin OTP dengan pembersihan clipboard otomatis setelah 30 detik.
- **Ringkas di system tray:** Minimalkan ke system tray dengan opsi kunci otomatis setelah 5 menit tidak aktif atau terkunci saat aplikasi ditutup.

## Cara Pakai & Kompilasi

1. Unduh aplikasi `OTP-Helper.exe` siap pakai di halaman [Releases](https://github.com/tiomultazem/otp-helper/releases) (atau kompilasi mandiri dengan menjalankan `build_native.bat`).
2. Jalankan `OTP-Helper.exe`.
3. Buat Master Password (minimal 6 karakter) pada penggunaan pertama.
4. Gunakan bilah atas:
   - `☰`: Menu **Impor...** (Manual / 1 URI, Daftar URI, Pindai QR), **Ekspor...** (dilindungi Master Password), **Ganti Password...**, dan **Tentang...**.
   - `🔒`: Kunci brankas seketika.

## Cara Ekstrak & Simpan Secret (via Aegis)

Gunakan **Aegis Authenticator** (atau aplikasi open-source sejenis seperti 2FAS/Ente Auth) untuk mengekspor secret ke JSON, karena Google Authenticator hanya mendukung ekspor QR dan Microsoft Authenticator tidak mendukung ekspor secret maupun QR.

1. **Google Authenticator:** Buka menu *Transfer akun* > *Ekspor akun* (tampilkan kode QR).
2. **Aegis Authenticator:** Scan kode QR tersebut menggunakan Aegis.
3. **Ekspor Encrypted (WAJIB Terenkripsi):**
   - Buka menu titik tiga (`⋮`) > **Settings** > **Import & Export** > **Export**.
   - Pilih format **Aegis JSON** dan **pastikan opsi Encrypt aktif**, lalu masukkan password.
   - **JANGAN pernah ekspor Plaintext**, agar secret tidak bocor selama proses pemindahan.
4. **Dekripsi Brankas di PC:**
   - **Tanpa instal Python (Rekomendasi):** Jalankan `decryptor.bat` (double-click atau *drag & drop* file `.json` ke `decryptor.bat`), lalu masukkan password Aegis. Daftar secret hanya ditampilkan di layar terminal tanpa menulis file polos ke disk.
   - **Jika memakai Python:** `pip install cryptography` lalu jalankan `python decrypt.py --input file-ekspor.json`.
5. **Simpan ke OTP Helper:** Klik `+ Tambah`, isi `Nama Akun` dan `Issuer`, salin nilai `Secret` ke kolom `Secret Key (Base32)`, lalu klik `Simpan`.

> [!CAUTION]
> **PERINGATAN KEAMANAN:** Jangan menyimpan secret atau daftar URI dalam bentuk teks polos di disk. Segera tutup jendela `decryptor.bat` dan bersihkan riwayat clipboard Windows (`Win + V` > Clear all) setelah pemindahan selesai.

## Atribusi

<a href="https://www.flaticon.com/free-icons/secret" title="secret icons">Secret icons created by IwitoStudio - Flaticon</a>

---

2026 made with ❤️, Tio Multazem

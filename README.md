# OTP Helper (v1.1.0)

Aplikasi desktop Windows ringan untuk menyimpan secret, mengimpor/mengekspor vault, dan menghasilkan kode 2FA (TOTP) secara offline.

## Kelebihan

- **Satu file standalone:** Dibangun sebagai aplikasi native Windows (.NET Framework) yang menyematkan aset ikon dan `zxing.dll` dalam satu file `OTP-Helper.exe`.
- **Offline penuh & vault terenkripsi:** Tanpa server atau sinkronisasi cloud. Vault disimpan lokal di `data/vault.json` dengan PBKDF2-HMAC-SHA256 (100.000 iterasi) + AES-256-CBC.
- **Menu Impor & Ekspor terpadu (`☰`):** Mendukung input manual / 1 URI, impor massal URI `otpauth://` / `otpauth-migration://`, pindai QR langsung via webcam atau file gambar, serta ekspor QR Batch, QR Per Akun, maupun Encrypted JSON (format Aegis v1).
- **Salin akun & OTP sekali klik:** Klik nama akun untuk menyalin username, atau klik kode/tombol salin OTP dengan pembersihan clipboard otomatis setelah 30 detik.
- **Ringkas di system tray:** Mendukung minimize ke tray, kunci manual (`🔒`), dan kunci otomatis setelah 5 menit tidak aktif.

## Cara Pakai & Kompilasi

1. Unduh `OTP-Helper.exe` siap pakai dari [GitHub Releases](https://github.com/tiomultazem/otp-helper/releases) (langsung jalan tanpa perlu file tambahan), atau kompilasi sendiri via CMD:
   - Unduh paket NuGet `ZXing.Net` (`0.16.10`) lalu ekstrak `lib\net40\zxing.dll` ke folder proyek.
   - Jalankan `compile.bat` (menggunakan `csc.exe` bawaan Windows .NET Framework 4.x).
2. Jalankan `OTP-Helper.exe`.
3. Buat Master Password (minimal 6 karakter) pada penggunaan pertama.
4. Gunakan bilah atas:
   - `☰`: Menu **Impor...** (Manual / 1 URI, Daftar URI, Pindai QR), **Ekspor...** (dilindungi Master Password), **Ganti Password...**, dan **Tentang...**.
   - `🔒`: Kunci brankas seketika.

## Impor & Pindai QR (`☰ -> Impor...`)

Dialog **Impor Vault** menyediakan tiga mode dalam satu jendela:

1. **Tambah Manual / 1 URI:** Isi Nama Akun, Secret Key (Base32), Issuer, Digits, Period, dan Algoritma secara manual, atau tempel satu URI `otpauth://` agar seluruh kolom terisi otomatis, lalu klik **Simpan Akun**.
2. **Daftar URI (`otpauth://` / `migration` / `.txt`):** Tempel baris `otpauth://` atau `otpauth-migration://` (misalnya hasil `decryptor.bat` / `decrypt.py`), atau buka file `.txt`, lalu klik **Impor URI**. Baris `[SKIP]` (seperti HOTP) dilewati otomatis.
3. **Pindai QR (Kamera / Upload):** Pilih kamera webcam Windows (DirectShow) atau klik **Upload QR...** (`.png`, `.jpg`, `.bmp`, `.gif`). Mendukung pemindaian beruntun multi-QR (seperti QR batch Google Authenticator `otpauth-migration://`) ke antrean sebelum klik **Simpan (... Akun)**.

> [!NOTE]
> Jika webcam gagal terbuka, pastikan izin akses kamera di **Windows Privacy Settings** (`ms-settings:privacy-webcam`) aktif dan kamera tidak sedang dipakai aplikasi lain.

## Ekspor Vault (`☰ -> Ekspor...`)

Setiap akses menu **Ekspor...** meminta verifikasi Master Password, lalu menyediakan tiga format:

1. **QR Batch (Google Auth / Aegis):** Menghasilkan QR `otpauth-migration://` (maksimal 5 akun per QR; periode non-30 detik dinormalisasi ke 30 detik).
2. **QR Per Akun (Aegis / Standar):** Menampilkan QR `otpauth://` per akun dengan tombol **Salin URI** dinonaktifkan demi keamanan.
3. **Encrypted JSON (Aegis / `decrypt.py`):** Mengekspor seluruh akun menjadi JSON terenkripsi Scrypt (`N=32768, r=8, p=1`) + AES-256-GCM (`bcrypt.dll`) menggunakan Master Password saat ini atau password khusus. Kompatibel dengan Aegis Authenticator, `decrypt.py`, dan `decryptor.bat`.

## Cara Ekstrak Secret dari Aegis (`decryptor.bat` / `decrypt.py`)

Gunakan **Aegis Authenticator** (atau aplikasi sejenis) jika bermigrasi dari Google Authenticator:

1. **Google Authenticator:** Buka *Transfer akun* > *Ekspor akun* (QR tersebut juga bisa dipindai langsung lewat `☰ -> Impor... -> Pindai QR`).
2. **Aegis Authenticator:** Buka menu `⋮` > **Settings** > **Import & Export** > **Export**, pilih format **Aegis JSON** dengan opsi **Encrypt aktif** (jangan ekspor Plaintext).
3. **Dekripsi di PC menjadi URI siap impor:**
   - **Tanpa instal Python (Rekomendasi):** Jalankan `decryptor.bat` (double-click atau *drag & drop* file `.json` ke `decryptor.bat`), lalu masukkan password Aegis. Output URI `otpauth://` hanya tampil di layar tanpa menulis file polos ke disk.
   - **Memakai Python:** `pip install cryptography`, lalu jalankan `python decrypt.py --input file-ekspor.json` (mendukung `--format uri|json` dan `--output`).
4. **Impor ke OTP Helper:** Salin seluruh baris `otpauth://` ke menu `☰ -> Impor... -> Daftar URI`.

> [!CAUTION]
> **PERINGATAN KEAMANAN:** Jangan menyimpan secret atau daftar URI dalam bentuk teks polos di disk. Segera tutup jendela `decryptor.bat` dan bersihkan riwayat clipboard Windows (`Win + V` > Clear all) setelah pemindahan selesai.

## Atribusi

<a href="https://www.flaticon.com/free-icons/secret" title="secret icons">Secret icons created by IwitoStudio - Flaticon</a>

---

2026 made with ❤️, Tio Multazem © BPS Kabupaten Tabalong

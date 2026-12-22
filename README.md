# Nyawang Sunda AR

Repo Unity 6 LTS (`6000.3.10f1` dan Vuforia Engine) untuk aplikasi mobile AR kartu budaya Sunda kelompok kita.
Targetnya 12 objek budaya Sunda (Senjata Pusaka, Batik Sunda, Rumah Adat). Desain utama ada di [Figma Nyawang Sunda](https://www.figma.com/design/YVyTlaiu7Cif7jVtML12Kn/Untitled?node-id=270-14811) dan checklist nama aset UI ada di [PANDUAN_UPLOAD_UI.md](./PANDUAN_UPLOAD_UI.md).

## Pembagian Folder Tim

Taruh file sesuai bagian masing-masing:

| Nama | Bagian | Folder di Repo |
| :-- | :-- | :-- |
| Ahmad Nabil Zain | Programmer dan Unity | `Assets/Scripts/`, `Assets/Editor/`, `Assets/Scenes/`, `Assets/Tests/`, `Assets/Materials/`, `NativePlugins/` |
| Faiz At Thariq | UI/UX Designer | `Assets/UI/Sprites/` (`00_Shared/` sampai `08_Credit/`) dan `Assets/UI/Fonts/` |
| Radithya Fauzi Subagja | Asset Card | `Assets/Markers_Printable/` (12 file `Marker_*.png`) dan `Assets/UI/Sprites/04_Koleksi/` |
| Mochammad Rashka Putra Nurjaman | 3D Artist | `Assets/Models/Replacement_FBX/` (`Senjata/`, `Batik/`, `RumahAdat/`) |

## Cara Upload dan Push

### 1. Lewat Web GitHub (paling gampang, tanpa install)
1. Buka folder bagianmu di GitHub (misalnya `Assets/UI/Sprites/04_Koleksi/Cards_Unlocked/Senjata` atau `Assets/Models/Replacement_FBX/Senjata`).
2. Klik tombol **Add file** di kanan atas, lalu pilih **Upload files**.
3. Tarik file ke kotak upload.
4. Tulis keterangan singkat di bawah (contoh: `add model 3d kujang`), lalu klik **Commit changes**.

### 2. Lewat GitHub Desktop (kalau sering update banyak file)
1. Install GitHub Desktop, login, lalu clone repo `nyawang-sunda-unity`.
2. Klik **Fetch origin** atau **Pull origin** dulu sebelum mulai biar file terbaru keambil.
3. Masukkan atau ganti file di folder bagianmu.
4. Tulis keterangan singkat, klik **Commit to main**, lalu klik **Push origin**.

## Aturan File Penting

1. **Penamaan file:** Jangan pakai spasi, tanda kurung `(1)`, atau simbol aneh. Gunakan PascalCase atau underscore (contoh: `Card_Senjata_Kujang_Unlocked.png`, `Marker_01_kujang.png`, `Kujang_Model.fbx`). Daftar lengkap aset UI ada di `PANDUAN_UPLOAD_UI.md`.
2. **Ekspor UI dari Figma:** Ekspor format **PNG transparan skala 3x** (ukuran frame Figma `412 x 917 px`). Matikan background frame untuk tombol atau kartu yang sudutnya melengkung.
3. **Kartu dan Model 3D:** Kartu marker taruh di `Assets/Markers_Printable/` (PNG resolusi tinggi). Model 3D taruh di `Assets/Models/Replacement_FBX/` sesuai folder kategorinya (format `.fbx`), tekstur tambahan seperti batik masuk ke `Batik/Textures/`. Setting import sudah diatur otomatis di Unity.
4. **Buka proyek di Unity:** Pakai Unity **6000.3.10f1**. Setelah clone, klik **Add** lalu **Add project from disk** di Unity Hub, buka `Assets/Scenes/MainApp.unity`, lalu tunggu Unity membangun folder `Library/` di awal.
5. **Jangan sentuh file tim lain:** Biarkan file `.gitkeep` dan `.meta` tetap ada. Jangan ubah `Scenes/`, `Scripts/`, `Editor/`, atau `ProjectSettings/` tanpa info di grup biar tidak bentrok. Biarkan `VuforiaConfiguration.asset` tetap kosong di GitHub, License Key Vuforia cukup isi lokal lewat menu **Nyawang Sunda** lalu **Pengaturan Vuforia & Marker AR** di Unity.

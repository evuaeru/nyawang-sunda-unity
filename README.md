# Nyawang Sunda AR

Repo Unity 6 LTS (`6000.3.10f1` + Vuforia Engine) untuk proyek aplikasi mobile AR kartu budaya Sunda kelompok kita.
Target: 12 objek budaya Sunda (Senjata Pusaka, Batik Sunda, Rumah Adat), desain UI ada di [Figma Nyawang Sunda](https://www.figma.com/design/YVyTlaiu7Cif7jVtML12Kn/Untitled?node-id=270-14811).

## Folder Aset Tim

Taruh file sesuai bagian masing-masing:

| Nama | Bagian | Folder di Repo |
| :-- | :-- | :-- |
| Faiz | UI/UX Designer | `Assets/UI/Sprites/` (`00_Shared/` sampai `08_Credit/`) dan `Assets/UI/Fonts/` |
| Radit | Asset Card | `Assets/Markers_Printable/` (`Marker_*.png`) dan `Assets/UI/Sprites/04_Koleksi/` |
| Rashka | 3D Artist | `Assets/Models/Replacement_FBX/` (`Senjata/`, `Batik/`, `RumahAdat/`) |
| Nabil | Programmer & Unity | `Assets/Scripts/`, `Assets/Editor/`, `Assets/Scenes/`, `Assets/Tests/`, `NativePlugins/` |

## Cara Upload Aset

### 1. Lewat Web GitHub (paling gampang, tanpa install)
1. Buka folder bagianmu di atas (misalnya `Assets/UI/Sprites/04_Koleksi/Cards_Unlocked/Senjata` atau `Assets/Models/Replacement_FBX/Senjata`).
2. Klik tombol **Add file** di kanan atas, lalu pilih **Upload files**.
3. Tarik file kamu ke kotak upload.
4. Tulis keterangan singkat di bawah (contoh: `add model 3d kujang`), lalu klik **Commit changes**.

### 2. Lewat GitHub Desktop (kalau sering update)
1. Install GitHub Desktop, login, lalu clone repo `nyawang-sunda-unity`.
2. Klik **Fetch origin** atau **Pull origin** dulu sebelum mulai.
3. Masukin file ke folder bagianmu.
4. Tulis keterangan singkat, klik **Commit to main**, lalu klik **Push origin**.

## Aturan Penamaan & File

1. Penamaan file tanpa spasi dan tanpa simbol aneh, pakai huruf besar di awal kata atau underscore (contoh: `Card_Senjata_Kujang_Unlocked.png`, `Marker_01_kujang.png`, `Kujang_Model.fbx`). Daftar lengkap aset UI ada di [PANDUAN_UPLOAD_UI.md](./PANDUAN_UPLOAD_UI.md).
2. Aset UI dari Figma ekspor PNG transparan skala 3x (ukuran frame Figma `412 x 917 px`), kartu marker taruh di `Assets/Markers_Printable/`, dan model 3D pakai `.fbx` di `Assets/Models/Replacement_FBX/` (tekstur batik masuk ke `Batik/Textures/`). Setting import otomatis diatur di Unity, sisanya biar dirapikan oleh Nabil.
3. Kalau mau buka proyek di Unity, pakai versi `6000.3.10f1` (`Add` lalu `Add project from disk` di Unity Hub, buka `Assets/Scenes/MainApp.unity`). Biarkan `Assets/Resources/VuforiaConfiguration.asset` tetap kosong di GitHub, License Key Vuforia cukup isi lokal lewat menu `Nyawang Sunda` lalu `Pengaturan Vuforia & Marker AR`.
4. Jangan hapus file `.gitkeep` atau `.meta`, dan jangan ubah isi folder `Scenes/`, `Scripts/`, `Editor/`, atau `ProjectSettings/` tanpa info dulu di grup biar tidak bentrok.

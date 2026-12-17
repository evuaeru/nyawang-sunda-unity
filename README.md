# Nyawang Sunda AR — Unity UI Assets Repository

Repositori terstruktur untuk menyimpan seluruh aset UI/UX aplikasi mobile **Augmented Reality (AR) "Nyawang Sunda"** agar siap langsung digunakan di **Unity** (`Assets/UI/`).

- **Desain Figma (Master Layout):** [Buka Desain Figma Nyawang Sunda](https://www.figma.com/design/YVyTlaiu7Cif7jVtML12Kn/Untitled?node-id=270-14811)
- **Panduan Export & Upload untuk UI/UX Designer:** Baca lengkap di [**PANDUAN_UPLOAD_UI.md**](./PANDUAN_UPLOAD_UI.md)

---

## Struktur Folder Aset UI (`Assets/UI/`)

Setiap folder sudah disiapkan berdasarkan *page* dan komponen yang ada di Figma (dengan `.gitkeep` agar seluruh struktur folder langsung muncul di GitHub dan aman di-import ke Unity):

```text
Assets/
└── UI/
    ├── Fonts/                              # File font .ttf/.otf dari Figma (untuk TextMeshPro)
    └── Sprites/
        ├── 00_Shared/
        │   ├── Taskbar/                    # BG taskbar, ikon Beranda/Koleksi/Scan/Panduan/Credit & badge notif
        │   ├── Buttons/                    # Btn_Back, Btn_Close, NotifBar
        │   ├── Ornaments/                  # BG ornamen Sunda, ornamen header atas, ornamen sudut splash
        │   └── Loading/                    # Animasi spinner loading (5 frame)
        ├── 01_Splash/                      # Logo Nyawang Sunda, badge AR, tombol Masuk ke Beranda
        ├── 02_Home/
        │   ├── Banner/                     # Hero banner pegunungan melengkung & pill badge info
        │   ├── MenuCards/                  # Card CTA Mulai Scan AR, Koleksi Budaya, Cara Pakai, ikon bintang
        │   └── Sorotan/                    # Banner Sorotan Budaya (Locked + 12 objek budaya)
        ├── 03_Tutorial/                    # Tooltip, panah pointer, & overlay panduan 7 langkah
        ├── 04_Koleksi/
        │   ├── Header_And_Tabs/            # Header Koleksi Budaya & tab Senjata / Batik / Rumah Adat
        │   ├── Cards_Locked/               # Template & 12 kartu versi terkunci (sebelum scan)
        │   └── Cards_Unlocked/
        │       ├── Senjata/                # Kujang, Bedog, Patik, Ani-ani
        │       ├── Batik/                  # Mega Mendung, Merak Ngibing, Kujang Rusa, Ganasan
        │       └── RumahAdat/              # Badak Heuay, Jolopong, Julang Ngapak, Tagog Anjing
        ├── 05_CameraAR/                    # Reticle bidikan kamera AR, tombol shutter scan, tombol utilitas
        ├── 06_ARResult/
        │   ├── Panel_Base/                 # Komponen 9-slice bottom sheet, handle bar, tag Definisi/Bentuk/Sejarah
        │   └── Definisi_Full/              # (Opsional) PNG panel definisi utuh untuk 12 objek
        ├── 07_CaraPakai_Modal/             # Popup modal Cara Pakai Scan AR & ikon langkah 1-2-3
        └── 08_Credit/                      # Banner & dekorasi halaman Credit
```

---

## Tim Pengembang (Credit)

Sesuai rancangan halaman Credit di Figma:

| Peran | Nama |
| :--- | :--- |
| **Programmer** | Ahmad Nabil Zain |
| **Asset Card** | Radithya Fauzi Subagja |
| **UI/UX Designer** | Faiz At Thariq |
| **3D Artist** | Mochammad Rashka Putra Nurjaman |

---

## Catatan Setup Cepat di Unity

1. **Resolusi & Skala Export Figma:** Frame Figma menggunakan ukuran **412 × 917 px** (`1x`). Export semua sprite dalam format **PNG** dengan skala **`@3x`** (setara ~1236 × 2751 px) agar tajam di layar smartphone modern.
2. **Import Sprite di Unity:** Setelah `git pull` ke folder proyek Unity, pilih seluruh file `.png` di `Assets/UI/Sprites/` melalui jendela **Project**, lalu ubah di **Inspector**:
   - **Texture Type:** `Sprite (2D and UI)`
   - Klik **Apply**
3. **Canvas Scaler (UI Canvas):**
   - **UI Scale Mode:** `Scale With Screen Size`
   - **Reference Resolution:** `412 × 917` (jika langsung memakai ukuran 1x Figma) atau `1080 × 2400` (disesuaikan rasio layout)
   - **Screen Match Mode:** `Match Width Or Height` (`Match = 0.5`)
4. **Kebersihan Folder `Assets/`:** Jangan menaruh file `.txt` atau panduan di dalam folder `Assets/` karena Unity akan membuat file `.meta` tambahan. Gunakan hanya file `.png`, font (`.ttf`/`.otf`), dan `.gitkeep`.

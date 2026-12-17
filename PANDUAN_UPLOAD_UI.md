# Panduan Export & Upload Aset UI Figma ke GitHub -> Unity (Nyawang Sunda)

Panduan ini disusun khusus untuk **UI/UX Designer** agar seluruh aset dari desain Figma ([Nyawang Sunda UI](https://www.figma.com/design/YVyTlaiu7Cif7jVtML12Kn/Untitled?node-id=270-14811)) bisa masuk ke GitHub secara rapi per halaman (*page*), bebas *typo*, dan langsung siap pakai di **Unity** tanpa perlu memindah-mindah folder lagi.

---

## Bagian 1: Aturan Export Figma untuk Unity

Sebelum menekan tombol **Export** di Figma, pastikan pengaturan berikut selalu dipakai:

1. **Format & Skala:**
   - Format: **`PNG`**
   - Scale: **`3x`** *(wajib — karena frame desain Figma berukuran `412 × 917 px` adalah `1x`, jadi `3x` menghasilkan resolusi setara `1236 × 2751 px` agar tetap tajam di layar HP Full HD / QHD)*.
2. **Background Transparan:**
   - Untuk elemen tombol, ikon, ornamen, logo, dan card yang punya sudut melengkung, **matikan centang `Show in exports` / background frame** agar tidak ikut kotak putih/abu-abu di luar garisnya.
3. **Aturan Penamaan File (Wajib):**
   - **Tanpa spasi**, gunakan *underscore* (`_`) dan huruf besar di awal kata (*PascalCase*), format:
     `Prefix_NamaObjek_State.png`
     *(Contoh: `Card_Senjata_Kujang_Unlocked.png` atau `Icon_Beranda_Active.png`)*
   - Hindari spasi, tanda kurung `(1)`, atau *typo* nama dari layer Figma (seperti `merak ngiblig` -> tulis `MerakNgibing`, `tangog anjing` -> `TagogAnjing`, `batik mega mendiung` -> `MegaMendung`, `julak ngapak` -> `JulangNgapak`).
4. **Tips Efisiensi Unity (TextMeshPro vs PNG Utuh):**
   - Untuk teks yang panjang atau berubah-ubah (seperti teks Definisi/Sejarah atau angka badge notif), di Unity jauh lebih ringan dan tajam jika memakai komponen **`TextMeshPro`** di atas panel `9-slice` (`Panel_Base`).
   - Namun jika tim butuh versi cepat (*prototyping*), folder `06_ARResult/Definisi_Full/` juga sudah disediakan kalau ingin meng-upload panel definisi dalam bentuk PNG utuh.

---

## Bagian 2: Cara Upload Aset Langsung di Web GitHub (Tanpa Install Git)

Teman tidak perlu menginstall Git atau lewat terminal. Semua bisa langsung di-upload lewat browser GitHub:

1. **Buka repositori GitHub** proyek (`nyawang-sunda-unity`) di browser. *(Pastikan sudah di-invite sebagai Collaborator).*
2. **Masuk ke folder tujuan** di dalam `Assets/UI/Sprites/...` (atau `Assets/UI/Fonts/`) sesuai tabel checklist di **Bagian 3**.
3. Di pojok kanan atas daftar file, klik **`Add file`** → pilih **`Upload files`**.
4. **Drag & drop** file PNG hasil export dari Figma ke area upload.
   - *Catatan:* Di dalam setiap folder ada file kosong bernama `.gitkeep`. **Biarkan saja file `.gitkeep` itu** (jangan dihapus manual, karena fungsinya menjaga agar folder tetap muncul di GitHub sebelum terisi).
5. Di bagian bawah halaman (**Commit changes**):
   - Tulis pesan singkat yang jelas, misalnya: `add: upload aset UI 01_Splash dan 02_Home`
   - Pilih **Commit directly to the `main` branch** → klik tombol hijau **`Commit changes`**.

> **Catatan untuk Master / Pemilik Repo:**
> Supaya UI/UX Designer bisa langsung upload ke GitHub, jangan lupa undang akun GitHub teman lewat tab **Settings** → **Collaborators** → **Add people** di halaman repositori GitHub.

---

## Bagian 3: Checklist Lengkap Penamaan File per Page (Sesuai Figma)

Gunakan tabel di bawah ini sebagai panduan lokasi folder dan nama file saat meng-export setiap halaman dari Figma.

### A. Fonts (`Assets/UI/Fonts/`)

| Folder | Nama File (Rekomendasi) | Referensi Figma | Catatan Unity |
| :--- | :--- | :--- | :--- |
| `Assets/UI/Fonts/` | `<NamaFont>_Regular.ttf` / `.otf` | Semua font teks yang dipakai di Figma (judul, body, Aksara Sunda) | Letakkan file `.ttf` / `.otf` di sini agar di Unity tinggal dibuat **TextMeshPro Font Asset** |

---

### B. `00_Shared/` (Komponen yang Dipakai di Banyak Halaman)

#### 1. Taskbar (`Assets/UI/Sprites/00_Shared/Taskbar/`)
| Folder | Nama File (Rekomendasi) | Referensi Layer/Frame Figma | Catatan Unity |
| :--- | :--- | :--- | :--- |
| `00_Shared/Taskbar/` | `BG_Taskbar.png` | `Taskbar` → `Rectangle 40` (`412×71`) | Latar bawah navigasi; bisa diatur *9-slice* / *Stretch* |
| `00_Shared/Taskbar/` | `Icon_Beranda_Default.png` | `Group 75` (state normal) | Ikon tab Beranda |
| `00_Shared/Taskbar/` | `Icon_Beranda_Active.png` | `Group 75` (state aktif) | Ikon tab Beranda saat dipilih |
| `00_Shared/Taskbar/` | `Icon_Koleksi_Default.png` | `Group 76` (state normal) | Ikon tab Koleksi |
| `00_Shared/Taskbar/` | `Icon_Koleksi_Active.png` | `Group 76` (state aktif) | Ikon tab Koleksi saat dipilih |
| `00_Shared/Taskbar/` | `Btn_Scan_Center.png` | `Group 87` / `Group 83`–`86` (`65×65`) | Tombol bulat tengah untuk membuka Kamera AR |
| `00_Shared/Taskbar/` | `Icon_Panduan_Default.png` | `Group 77` (state normal) | Ikon tab Panduan |
| `00_Shared/Taskbar/` | `Icon_Panduan_Active.png` | `Group 77` (state aktif) | Ikon tab Panduan saat dipilih |
| `00_Shared/Taskbar/` | `Icon_Credit_Default.png` | `Group 78` (state normal) | Ikon tab Credit |
| `00_Shared/Taskbar/` | `Icon_Credit_Active.png` | `Group 78` (state aktif) | Ikon tab Credit saat dipilih |
| `00_Shared/Taskbar/` | `Badge_Notif_Red.png` | `contoh notip` / `Group 48` (`19×21`, tanpa angka) | Export lingkarannya saja tanpa angka; angka diisi `TextMeshPro` di Unity |

#### 2. Buttons (`Assets/UI/Sprites/00_Shared/Buttons/`)
| Folder | Nama File (Rekomendasi) | Referensi Layer/Frame Figma | Catatan Unity |
| :--- | :--- | :--- | :--- |
| `00_Shared/Buttons/` | `Btn_Back.png` | `back` / `Group 47` (`31×31`) | Tombol kembali di Kamera AR & Hasil Scan |
| `00_Shared/Buttons/` | `Btn_Close.png` | `Group 38` (`31×31`) | Tombol tutup (`X`) di modal Cara Pakai & Credit |
| `00_Shared/Buttons/` | `NotifBar_Unlocked.png` | `Notif Bar` (`245:625`) / `Group 42` (`136×38`) | Banner notifikasi saat kartu baru terbuka |

#### 3. Ornaments (`Assets/UI/Sprites/00_Shared/Ornaments/`)
| Folder | Nama File (Rekomendasi) | Referensi Layer/Frame Figma | Catatan Unity |
| :--- | :--- | :--- | :--- |
| `00_Shared/Ornaments/` | `BG_Ornamen_Sunda.png` | `ornamen` (`447×320`) di Home & `Group 96` Koleksi | Export 1 modul pola saja; bisa di-tile di Unity |
| `00_Shared/Ornaments/` | `Ornamen_Header_Top.png` | `ornamen 3` (`78×35`) di `bar atas` | Aksen ornamen sudut kanan/atas |
| `00_Shared/Ornaments/` | `Ornamen_Splash_Bottom.png` | `Group 100` (`531×258`) di Splash Screen | Ornamen daun/batik bagian bawah Splash |

#### 4. Loading (`Assets/UI/Sprites/00_Shared/Loading/`)
| Folder | Nama File (Rekomendasi) | Referensi Layer/Frame Figma | Catatan Unity |
| :--- | :--- | :--- | :--- |
| `00_Shared/Loading/` | `Loading_Spinner_01.png` | Page `componen` → `Loading` (`Default`, `50×50`) | Frame 1 animasi loading |
| `00_Shared/Loading/` | `Loading_Spinner_02.png` | Page `componen` → `Loading` (`Variant2`, `50×50`) | Frame 2 animasi loading |
| `00_Shared/Loading/` | `Loading_Spinner_03.png` | Page `componen` → `Loading` (`Variant3`, `50×50`) | Frame 3 animasi loading |
| `00_Shared/Loading/` | `Loading_Spinner_04.png` | Page `componen` → `Loading` (`Variant4`, `50×50`) | Frame 4 animasi loading |
| `00_Shared/Loading/` | `Loading_Spinner_05.png` | Page `componen` → `Loading` (`Variant5`, `50×50`) | Frame 5 animasi loading |

---

### C. `01_Splash/` (Halaman `1` & `loadng`)

| Folder | Nama File (Rekomendasi) | Referensi Layer/Frame Figma | Catatan Unity |
| :--- | :--- | :--- | :--- |
| `01_Splash/` | `Logo_NyawangSunda_Emblem.png` | `Group 103` / `utama logo` (emblem tengah Splash) | Emblem utama Nyawang Sunda (transparan) |
| `01_Splash/` | `Logo_NyawangSunda_Text.png` | `Group 21` / `Logo` (section `aset` `240:335`) | Tipografi judul *Nyawang Sunda* |
| `01_Splash/` | `Badge_AugmentedReality.png` | `Group 22` (`182×17`, badge `AUGMENTED REALITY`) | Bisa pakai PNG utuh atau teks TMP |
| `01_Splash/` | `Btn_MasukBeranda_Default.png` | Page `componen` → `beranda` (`Default`, `206×37`) | Tombol `Masuk ke Beranda` kondisi normal |
| `01_Splash/` | `Btn_MasukBeranda_Hover.png` | Page `componen` → `beranda` (`Variant2`, `206×37`) | Tombol `Masuk ke Beranda` kondisi ditekan/hover |

---

### D. `02_Home/` (Halaman `homescreen`)

#### 1. Banner (`Assets/UI/Sprites/02_Home/Banner/`)
| Folder | Nama File (Rekomendasi) | Referensi Layer/Frame Figma | Catatan Unity |
| :--- | :--- | :--- | :--- |
| `02_Home/Banner/` | `Hero_Banner_BG.png` | `Rectangle 29` + `image 1` (`412×278`, pegunungan melengkung) | Export latar banner tanpa teks agar teks *Wilujeng Sumping* tetap tajam |
| `02_Home/Banner/` | `Pill_Badge_BG.png` | `Rectangle 47` / `48` / `49` (dasar pill badge) | Gunakan 9-slice di Unity untuk 3 badge (`12 Koleksi Budaya`, `3D Realtime`, `AR Card`) |

#### 2. MenuCards (`Assets/UI/Sprites/02_Home/MenuCards/`)
| Folder | Nama File (Rekomendasi) | Referensi Layer/Frame Figma | Catatan Unity |
| :--- | :--- | :--- | :--- |
| `02_Home/MenuCards/` | `Card_CTA_MulaiScan.png` | `Rectangle 30` + `Group 24` (`378×137`, CTA Scan AR) | Bisa export kartu dasar + ikon kamera `Group 24`, teks di TMP (atau utuh) |
| `02_Home/MenuCards/` | `Card_Menu_Koleksi.png` | `Group 26` / `Group 108` (`182×129`, tombol Koleksi Budaya) | Kartu menu Koleksi Budaya di Beranda |
| `02_Home/MenuCards/` | `Card_Menu_CaraPakai.png` | `Group 27` / `Group 106` (`182×129`, tombol Cara Pakai) | Kartu menu Cara Pakai di Beranda |
| `02_Home/MenuCards/` | `Icon_Star_Sorotan.png` | `Star 1` (`17×17` di samping `Sorotan Budaya`) | Ikon bintang bagian Sorotan Budaya |

#### 3. Sorotan (`Assets/UI/Sprites/02_Home/Sorotan/`)
| Folder | Nama File (Rekomendasi) | Referensi Layer/Frame Figma | Catatan Unity |
| :--- | :--- | :--- | :--- |
| `02_Home/Sorotan/` | `Sorotan_Locked.png` | `Group 28` versi belum terbuka di `homescreen` (`378×178`) | Tampilan banner Sorotan saat belum ada kartu terbuka |
| `02_Home/Sorotan/` | `Sorotan_01_Kujang.png` | Section `Aset Ar setelah discan` → `sorotan 1` (`378×178`) | Sorotan Kujang |
| `02_Home/Sorotan/` | `Sorotan_02_Bedog.png` | `sorotan 2` (`378×178`) | Sorotan Bedog |
| `02_Home/Sorotan/` | `Sorotan_03_Patik.png` | `sorotan 3` (`378×178`) | Sorotan Patik |
| `02_Home/Sorotan/` | `Sorotan_04_AniAni.png` | `sorotan 4` (`378×178`) | Sorotan Ani-ani |
| `02_Home/Sorotan/` | `Sorotan_05_MegaMendung.png` | `sorotan 5` (`378×178`) | Sorotan Batik Mega Mendung |
| `02_Home/Sorotan/` | `Sorotan_06_MerakNgibing.png` | `sorotan 6` (`378×178`) | Sorotan Batik Merak Ngibing |
| `02_Home/Sorotan/` | `Sorotan_07_KujangRusa.png` | `sorotan 7` (`378×178`) | Sorotan Batik Kujang Rusa |
| `02_Home/Sorotan/` | `Sorotan_08_Ganasan.png` | `sorotan 8` (`378×178`) | Sorotan Batik Ganasan |
| `02_Home/Sorotan/` | `Sorotan_09_BadakHeuay.png` | `sorotan 9` (`378×178`) | Sorotan Rumah Adat Badak Heuay |
| `02_Home/Sorotan/` | `Sorotan_10_Jolopong.png` | `sorotan 10` (`378×178`) | Sorotan Rumah Adat Jolopong |
| `02_Home/Sorotan/` | `Sorotan_11_JulangNgapak.png` | `sorotan 11` (`378×178`) | Sorotan Rumah Adat Julang Ngapak |
| `02_Home/Sorotan/` | `Sorotan_12_TagogAnjing.png` | `sorotan 12` (`378×178`) | Sorotan Rumah Adat Tagog Anjing |

---

### E. `03_Tutorial/` (Page `tutorial` — 7 Langkah)

| Folder | Nama File (Rekomendasi) | Referensi Layer/Frame Figma | Catatan Unity |
| :--- | :--- | :--- | :--- |
| `03_Tutorial/` | `Tutorial_Tooltip_BG.png` | `Group 110` (`Rectangle 82` + `Rectangle 81`, kotak balon tooltip) | Panel kotak teks tutorial (9-slice); teks tiap langkah memakai TextMeshPro |
| `03_Tutorial/` | `Tutorial_Next_Icon.png` | `Group 109` di dalam `Group 110` | Ikon panah lanjut tutorial |
| `03_Tutorial/` | `Tutorial_Overlay_01_Welcome.png` | `homescreen` (`270:9168`) → `Rectangle 80` / spotlight | *(Opsional jika pakai overlay cutout utuh)* Langkah 1: Selamat datang |
| `03_Tutorial/` | `Tutorial_Overlay_02_ScanBtn.png` | `homescreen 2` (`270:10228`) → `Group 111` (`Subtract`) | *(Opsional)* Langkah 2: Sorot tombol kamera scan |
| `03_Tutorial/` | `Tutorial_Overlay_03_Koleksi.png` | `homescreen 3` (`270:10649`) / spotlight Koleksi | *(Opsional)* Langkah 3: Sorot menu Koleksi Budaya |
| `03_Tutorial/` | `Tutorial_Overlay_04_CaraPakai.png` | `homescreen 4` (`270:10995`) → `Subtract` | *(Opsional)* Langkah 4: Sorot menu Cara Pakai |
| `03_Tutorial/` | `Tutorial_Overlay_05_Camera.png` | `CAMERA tutor` (`270:10579`) | *(Opsional)* Langkah 5: Arahkan kamera ke kartu |
| `03_Tutorial/` | `Tutorial_Overlay_06_SudahScan.png` | `sudah scan 2` (`270:10605`) | *(Opsional)* Langkah 6: Scroll deskripsi setelah 3D muncul |
| `03_Tutorial/` | `Tutorial_Overlay_07_Selesai.png` | `homescreen 5` (`270:11341`) → `Rectangle 80` | *(Opsional)* Langkah 7: Tutorial selesai |

---

### F. `04_Koleksi/` (Halaman `koleksi`, `koleksi 2`, `koleksi 3` & `aset kartu yang kebuka`)

#### 1. Header & Tabs (`Assets/UI/Sprites/04_Koleksi/Header_And_Tabs/`)
| Folder | Nama File (Rekomendasi) | Referensi Layer/Frame Figma | Catatan Unity |
| :--- | :--- | :--- | :--- |
| `04_Koleksi/Header_And_Tabs/` | `Header_Koleksi_BG.png` | `bar atas` → `Group 57` (`Rectangle 60`, `414×203`) | Header atas melengkung halaman Koleksi |
| `04_Koleksi/Header_And_Tabs/` | `Tab_Senjata_Default.png` | Page `componen` → `BTN SENJATA` (`btn senjata pustaka`) | Tab Senjata kondisi tidak dipilih |
| `04_Koleksi/Header_And_Tabs/` | `Tab_Senjata_Active.png` | Page `componen` → `BTN SENJATA` (`hover`) | Tab Senjata kondisi aktif |
| `04_Koleksi/Header_And_Tabs/` | `Tab_Batik_Default.png` | Page `componen` → `BTN BATIK` (`btn batik sunda`) | Tab Batik kondisi tidak dipilih |
| `04_Koleksi/Header_And_Tabs/` | `Tab_Batik_Active.png` | Page `componen` → `BTN BATIK` (`hover`) | Tab Batik kondisi aktif |
| `04_Koleksi/Header_And_Tabs/` | `Tab_Rumah_Default.png` | Page `componen` → `BTN RUMAH` (`btn rumah adat`) | Tab Rumah Adat kondisi tidak dipilih |
| `04_Koleksi/Header_And_Tabs/` | `Tab_Rumah_Active.png` | Page `componen` → `BTN RUMAH` (`hover`) | Tab Rumah Adat kondisi aktif |

#### 2. Kartu Terkunci (`Assets/UI/Sprites/04_Koleksi/Cards_Locked/`)
*(Ukuran di Figma: `179 × 244 px` — export masing-masing kartu dalam kondisi terkunci dari layar `koleksi`)*

| Folder | Nama File (Rekomendasi) | Referensi Layer/Frame Figma | Catatan Unity |
| :--- | :--- | :--- | :--- |
| `04_Koleksi/Cards_Locked/` | `Card_Locked_Base.png` | Template dasar kartu terkunci (jika ingin 1 template reusable) | Opsional jika teks nama kartu di Unity pakai TextMeshPro |
| `04_Koleksi/Cards_Locked/` | `Card_Locked_Kujang.png` | `koleksi` → kartu `Kujang` (`179×244`) | Versi terkunci (siluet/gembok) |
| `04_Koleksi/Cards_Locked/` | `Card_Locked_Bedog.png` | `koleksi` → kartu `Bedog` (`179×244`) | Versi terkunci |
| `04_Koleksi/Cards_Locked/` | `Card_Locked_Patik.png` | `koleksi` → kartu `Patik` (`179×244`) | Versi terkunci |
| `04_Koleksi/Cards_Locked/` | `Card_Locked_AniAni.png` | `koleksi` → kartu `aniani` (`179×244`) | Versi terkunci |
| `04_Koleksi/Cards_Locked/` | `Card_Locked_MegaMendung.png` | `koleksi` → `batik mega mendung` (`179×244`) | Versi terkunci |
| `04_Koleksi/Cards_Locked/` | `Card_Locked_MerakNgibing.png` | `koleksi` → `merak ngibling` (`179×244`) | Versi terkunci *(koreksi typo layer)* |
| `04_Koleksi/Cards_Locked/` | `Card_Locked_KujangRusa.png` | `koleksi` → `kujang rusa` (`179×244`) | Versi terkunci |
| `04_Koleksi/Cards_Locked/` | `Card_Locked_Ganasan.png` | `koleksi` → `ganasan` (`179×244`) | Versi terkunci |
| `04_Koleksi/Cards_Locked/` | `Card_Locked_BadakHeuay.png` | `koleksi` → `badak heuay` (`179×244`) | Versi terkunci |
| `04_Koleksi/Cards_Locked/` | `Card_Locked_Jolopong.png` | `koleksi` → `jolopong` (`179×244`) | Versi terkunci |
| `04_Koleksi/Cards_Locked/` | `Card_Locked_JulangNgapak.png` | `koleksi` → `julak ngapak` (`179×244`) | Versi terkunci *(koreksi typo layer)* |
| `04_Koleksi/Cards_Locked/` | `Card_Locked_TagogAnjing.png` | `koleksi` → `tangog anjing` (`179×244`) | Versi terkunci *(koreksi typo layer)* |

#### 3. Kartu Terbuka — Senjata Pusaka (`Assets/UI/Sprites/04_Koleksi/Cards_Unlocked/Senjata/`)
*(Ambil dari section `Aset Ar setelah discan` di page `aset kartu yang kebuka`, ukuran `179 × 244 px`)*

| Folder | Nama File (Rekomendasi) | Referensi Layer/Frame Figma | Catatan Unity |
| :--- | :--- | :--- | :--- |
| `04_Koleksi/Cards_Unlocked/Senjata/` | `Card_Senjata_Kujang.png` | `Kujang card` (`179×244`) | Kartu Kujang versi terbuka |
| `04_Koleksi/Cards_Unlocked/Senjata/` | `Card_Senjata_Bedog.png` | `Bedog card` (`179×244`) | Kartu Bedog versi terbuka |
| `04_Koleksi/Cards_Unlocked/Senjata/` | `Card_Senjata_Patik.png` | `patik card` (`179×244`) | Kartu Patik versi terbuka |
| `04_Koleksi/Cards_Unlocked/Senjata/` | `Card_Senjata_AniAni.png` | `ani-ani card` (`179×244`) | Kartu Ani-ani versi terbuka |

#### 4. Kartu Terbuka — Batik Sunda (`Assets/UI/Sprites/04_Koleksi/Cards_Unlocked/Batik/`)
| Folder | Nama File (Rekomendasi) | Referensi Layer/Frame Figma | Catatan Unity |
| :--- | :--- | :--- | :--- |
| `04_Koleksi/Cards_Unlocked/Batik/` | `Card_Batik_MegaMendung.png` | `batik mega mendiung card` (`179×244`) | Koreksi typo `mendiung` → `MegaMendung` |
| `04_Koleksi/Cards_Unlocked/Batik/` | `Card_Batik_MerakNgibing.png` | `batik merak ngibligcard` (`179×244`) | Koreksi typo `ngiblig` → `MerakNgibing` |
| `04_Koleksi/Cards_Unlocked/Batik/` | `Card_Batik_KujangRusa.png` | `kujang rusa card` (`179×244`) | Kartu Batik Kujang Rusa versi terbuka |
| `04_Koleksi/Cards_Unlocked/Batik/` | `Card_Batik_Ganasan.png` | `ganasan card` (`179×244`) | Kartu Batik Ganasan versi terbuka |

#### 5. Kartu Terbuka — Rumah Adat (`Assets/UI/Sprites/04_Koleksi/Cards_Unlocked/RumahAdat/`)
| Folder | Nama File (Rekomendasi) | Referensi Layer/Frame Figma | Catatan Unity |
| :--- | :--- | :--- | :--- |
| `04_Koleksi/Cards_Unlocked/RumahAdat/` | `Card_Rumah_BadakHeuay.png` | `badak heuay card` (`179×244`) | Kartu Rumah Badak Heuay terbuka |
| `04_Koleksi/Cards_Unlocked/RumahAdat/` | `Card_Rumah_Jolopong.png` | `jolopong card` (`179×244`) | Kartu Rumah Jolopong terbuka |
| `04_Koleksi/Cards_Unlocked/RumahAdat/` | `Card_Rumah_JulangNgapak.png` | `julang ngapak card` (`179×244`) | Kartu Rumah Julang Ngapak terbuka |
| `04_Koleksi/Cards_Unlocked/RumahAdat/` | `Card_Rumah_TagogAnjing.png` | `tangog anjing card` (`179×244`) | Koreksi typo `tangog` → `TagogAnjing` |

---

### G. `05_CameraAR/` (Halaman `CAMERA`)

| Folder | Nama File (Rekomendasi) | Referensi Layer/Frame Figma | Catatan Unity |
| :--- | :--- | :--- | :--- |
| `05_CameraAR/` | `Reticle_ScanFrame.png` | `CAMERA` → `Group 35` (`262×229`, 4 sudut bingkai emas) | Export sudut bingkai transparan tanpa latar hitam kamera |
| `05_CameraAR/` | `Btn_Camera_Shutter.png` | `CAMERA` → `Group 82` (`65×65`) | Tombol utama untuk potret/scan kartu |
| `05_CameraAR/` | `Btn_Camera_Utility.png` | `CAMERA` → `Group 81` (`36×36`) | Tombol bantu di pojok kanan bawah kamera |

---

### H. `06_ARResult/` (Halaman `sudah scan` & `Aset Ar setelah discan`)

#### 1. Panel Base (`Assets/UI/Sprites/06_ARResult/Panel_Base/`) — *Disarankan untuk Unity*
| Folder | Nama File (Rekomendasi) | Referensi Layer/Frame Figma | Catatan Unity |
| :--- | :--- | :--- | :--- |
| `06_ARResult/Panel_Base/` | `BottomSheet_BG.png` | `Frame 4` → `Rectangle 57` (`412×632`) | Latar bottom sheet putih/krem (atur **9-slice** di Sprite Editor) |
| `06_ARResult/Panel_Base/` | `BottomSheet_Header_Pill.png` | `Frame 4` → `Rectangle 54` | Bagian bar atas bottom sheet saat terlipat |
| `06_ARResult/Panel_Base/` | `Handle_DragBar.png` | `Rectangle 55` (`60×4`) / `Rectangle 58` | Garis pegangan geser panel di atas |
| `06_ARResult/Panel_Base/` | `Icon_Arrow_LihatInfo.png` | `Vector 1` di samping teks `Lihat Info` | Ikon panah buka/tutup bottom sheet |
| `06_ARResult/Panel_Base/` | `Tag_Definisi.png` | `Rectangle 56` / label pill `Definisi` | Pill badge bagian Definisi |
| `06_ARResult/Panel_Base/` | `Tag_Bentuk.png` | `Group 42` / `43` label `Bentuk Fisik` | Pill badge bagian Bentuk |
| `06_ARResult/Panel_Base/` | `Tag_Sejarah.png` | `Group 44` label `Sejarah` | Pill badge bagian Sejarah |

#### 2. Definisi Full (`Assets/UI/Sprites/06_ARResult/Definisi_Full/`) — *Opsional*
*(Hanya diisi jika ingin memakai gambar panel definisi utuh `412 × 704 px` dari section `Aset Ar setelah discan` tanpa mengetik ulang teks di Unity)*

| Folder | Nama File (Rekomendasi) | Referensi Layer/Frame Figma | Catatan Unity |
| :--- | :--- | :--- | :--- |
| `06_ARResult/Definisi_Full/` | `Def_01_Kujang.png` | `Kujang definisi` (`412×704`) | Panel info utuh Kujang |
| `06_ARResult/Definisi_Full/` | `Def_02_Bedog.png` | `Bedog definisi` (`412×704`) | Panel info utuh Bedog |
| `06_ARResult/Definisi_Full/` | `Def_03_Patik.png` | `Patik definisi` (`412×704`) | Panel info utuh Patik |
| `06_ARResult/Definisi_Full/` | `Def_04_AniAni.png` | `Ani ani definisi` (`412×704`) | Panel info utuh Ani-ani |
| `06_ARResult/Definisi_Full/` | `Def_05_MegaMendung.png` | `Batik mega mendungdefinisi` (`412×704`) | Panel info utuh Batik Mega Mendung |
| `06_ARResult/Definisi_Full/` | `Def_06_MerakNgibing.png` | `merak ngiblig definisi` (`412×704`) | Panel info utuh Batik Merak Ngibing |
| `06_ARResult/Definisi_Full/` | `Def_07_KujangRusa.png` | `Kujang rusa definisi` (`412×704`) | Panel info utuh Batik Kujang Rusa |
| `06_ARResult/Definisi_Full/` | `Def_08_Ganasan.png` | `ganasan definisi` (`412×704`) | Panel info utuh Batik Ganasan |
| `06_ARResult/Definisi_Full/` | `Def_09_BadakHeuay.png` | `Badak heuay definisi` (`412×704`) | Panel info utuh Badak Heuay |
| `06_ARResult/Definisi_Full/` | `Def_10_Jolopong.png` | `Jolopong definisi` (`412×704`) | Panel info utuh Jolopong |
| `06_ARResult/Definisi_Full/` | `Def_11_JulangNgapak.png` | `Julang ngapak definisi` (`412×704`) | Panel info utuh Julang Ngapak |
| `06_ARResult/Definisi_Full/` | `Def_12_TagogAnjing.png` | `tangog anjingdefinisi` (`412×704`) | Panel info utuh Tagog Anjing |

---

### I. `07_CaraPakai_Modal/` (Halaman `cara pake`)

| Folder | Nama File (Rekomendasi) | Referensi Layer/Frame Figma | Catatan Unity |
| :--- | :--- | :--- | :--- |
| `07_CaraPakai_Modal/` | `Modal_CaraPakai_BG.png` | `cara pake` → `Group 68` → `Rectangle 71` (`379×624`) | Latar kotak popup Panduan Scan AR (tanpa overlay gelap belakang) |
| `07_CaraPakai_Modal/` | `Modal_Step_01.png` | `Group 67` bagian langkah 1 | Ikon / ilustrasi langkah 1 cara scan |
| `07_CaraPakai_Modal/` | `Modal_Step_02.png` | `Group 67` bagian langkah 2 | Ikon / ilustrasi langkah 2 cara scan |
| `07_CaraPakai_Modal/` | `Modal_Step_03.png` | `Group 67` bagian langkah 3 | Ikon / ilustrasi langkah 3 cara scan |

*(Alternatif cepat: export `Group 68` utuh sebagai `Modal_CaraPakai_Full.png` jika tidak ingin memisah teks di Unity, namun tetap lepas tombol close `Btn_Close.png` ke `00_Shared/Buttons/`).*

---

### J. `08_Credit/` (Halaman `Android Compact - 3`)

| Folder | Nama File (Rekomendasi) | Referensi Layer/Frame Figma | Catatan Unity |
| :--- | :--- | :--- | :--- |
| `08_Credit/` | `Credit_Banner_Placeholder.png` | `Android Compact - 3` → `Rectangle 75` (`412×239`) | Banner foto/ilustrasi tim di bagian atas halaman Credit |
| `08_Credit/` | `Credit_Decor.png` | Elemen hias tambahan Credit (jika ditambahkan) | Daftar nama tim (`Programmer`, `Asset Card`, `UI/UX Designer`, `3D Artist`) dibuat langsung dengan **TextMeshPro** di Unity |

---

## Bagian 4: Tips Masuk ke Unity (Untuk Master / Programmer)

Setelah UI/UX Designer selesai meng-upload PNG ke GitHub:

1. **Pull atau Clone ke Proyek Unity:**
   - Jika folder ini menjadi repo proyek Unity utama, cukup jalankan `git pull origin main`.
   - Jika aset UI digabungkan ke proyek Unity yang sudah ada, salin folder `Assets/UI/` ke dalam direktori `Assets/` proyek Unity (atau tarik melalui `git pull`).
2. **Ubah Semua PNG Menjadi UI Sprite Sekaligus:**
   - Di Unity Editor jendela **Project**, ketik `t:Texture2D` pada kolom pencarian di dalam folder `Assets/UI/Sprites/`.
   - Tekan **`Ctrl + A`** untuk memilih semua file PNG.
   - Di jendela **Inspector**, ubah:
     - **Texture Type:** `Sprite (2D and UI)`
     - **Compression:** `Normal Quality` (atau `High Quality` untuk kartu detail)
   - Klik **`Apply`**.
3. **Konfigurasi Canvas UI (`412 × 917`):**
   - Pada GameObject **Canvas**, atur komponen **Canvas Scaler**:
     - **UI Scale Mode:** `Scale With Screen Size`
     - **Reference Resolution:** `X = 412`, `Y = 917` *(atau `1080 × 2400`)*
     - **Screen Match Mode:** `Match Width Or Height`
     - **Match:** `0.5`
4. **Atur 9-Slice pada Background Panel / Tombol:**
   - Untuk sprite seperti `BottomSheet_BG.png`, `Modal_CaraPakai_BG.png`, `Tutorial_Tooltip_BG.png`, dan `Pill_Badge_BG.png`, buka **Sprite Editor** di Inspector lalu tarik garis hijau (*Border*) di keempat sudutnya agar tidak melar saat ukurannya diubah di Unity.

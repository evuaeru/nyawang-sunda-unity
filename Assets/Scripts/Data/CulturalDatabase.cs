using System.Collections.Generic;

namespace NyawangSunda.Data
{
    public static class CulturalDatabase
    {
        public struct ItemSeed
        {
            public string Id;
            public CulturalCategory Category;
            public string Title;
            public string Subtitle;
            public string LockedSpriteRelativePath;
            public string UnlockedSpriteRelativePath;
            public string ModelAssetPath;
            public string MarkerAssetPath;
            public string DetailTextureAssetPath;
            public string Definisi;
            public string CiriKhas;
            public string Sejarah;
        }

        public static string GetCategoryLabel(CulturalCategory category)
        {
            switch (category)
            {
                case CulturalCategory.Senjata:
                    return "SENJATA PUSAKA";
                case CulturalCategory.Batik:
                    return "BATIK SUNDA";
                case CulturalCategory.RumahAdat:
                    return "RUMAH ADAT";
                default:
                    return "BUDAYA SUNDA";
            }
        }

        public static readonly ItemSeed[] Seeds =
        {
            new ItemSeed
            {
                Id = "kujang",
                Category = CulturalCategory.Senjata,
                Title = "Kujang",
                Subtitle = "Senjata Pusaka Sunda",
                LockedSpriteRelativePath = "04_Koleksi/Cards_Locked/Card_Locked_Kujang.png",
                UnlockedSpriteRelativePath = "04_Koleksi/Cards_Unlocked/Senjata/Card_Senjata_Kujang.png",
                ModelAssetPath = "Assets/Models/Replacement_FBX/Senjata/Kujang_Replacement_Dagger2.fbx",
                MarkerAssetPath = "Assets/Markers_Printable/Marker_01_kujang.png",
                Definisi = "Kujang merupakan senjata tradisional khas masyarakat Sunda yang juga memiliki fungsi sebagai perkakas pertanian dan benda pusaka. Kujang dikenal sebagai salah satu simbol identitas dan kebudayaan Sunda.",
                CiriKhas = "Memiliki bilah logam dengan bentuk melengkung dan tidak simetris. Bagian-bagiannya meliputi papatuk (ujung bilah), eluk (lekukan), tadah, dan mata (lubang pada bilah). Bentuknya memiliki beragam variasi, seperti Kujang Ciung, Kuntul, dan Naga.",
                Sejarah = "Pada awalnya, kujang digunakan sebagai perkakas pertanian. Seiring perkembangan masyarakat Sunda, fungsinya berkembang menjadi senjata, benda pusaka, dan simbol kebesaran. Keberadaannya tercatat dalam naskah Sunda kuno Sanghyang Siksa Kanda Ng Karesian tahun 1518."
            },
            new ItemSeed
            {
                Id = "bedog",
                Category = CulturalCategory.Senjata,
                Title = "Bedog",
                Subtitle = "Golok Tradisional Sunda",
                LockedSpriteRelativePath = "04_Koleksi/Cards_Locked/Card_Locked_Bedog.png",
                UnlockedSpriteRelativePath = "04_Koleksi/Cards_Unlocked/Senjata/Card_Senjata_Bedog.png",
                ModelAssetPath = "Assets/Models/Replacement_FBX/Senjata/Bedog_Replacement_Sword.fbx",
                MarkerAssetPath = "Assets/Markers_Printable/Marker_02_bedog.png",
                Definisi = "Bedog merupakan senjata tajam tradisional masyarakat Sunda yang berbentuk golok dan digunakan untuk memotong, menebas, serta membantu berbagai pekerjaan sehari-hari.",
                CiriKhas = "Memiliki satu mata pisau yang tajam, bilah relatif lebar, dan gagang yang umumnya terbuat dari kayu. Ukuran dan bentuk bilah dapat berbeda sesuai dengan kegunaannya.",
                Sejarah = "Bedog telah lama menjadi bagian dari kehidupan masyarakat Sunda, terutama dalam kegiatan pertanian, perkebunan, dan pekerjaan rumah tangga. Selain sebagai perkakas, bedog juga dikenal dalam tradisi cerita dan pertunjukan Sunda sebagai senjata yang digunakan oleh tokoh jawara."
            },
            new ItemSeed
            {
                Id = "patik",
                Category = CulturalCategory.Senjata,
                Title = "Patik",
                Subtitle = "Kapak Tradisional Sunda",
                LockedSpriteRelativePath = "04_Koleksi/Cards_Locked/Card_Locked_Patik.png",
                UnlockedSpriteRelativePath = "04_Koleksi/Cards_Unlocked/Senjata/Card_Senjata_Patik.png",
                ModelAssetPath = "Assets/Models/Replacement_FBX/Senjata/Patik_Replacement_AxeSmall.fbx",
                MarkerAssetPath = "Assets/Markers_Printable/Marker_03_patik.png",
                Definisi = "Patik merupakan perkakas tradisional masyarakat Sunda yang menyerupai kapak dan digunakan untuk menebang pohon besar serta mengolah kayu.",
                CiriKhas = "Memiliki bilah logam yang relatif tebal dan berat dengan bagian mata kapak yang tajam. Bilah tersebut dipasang pada gagang kayu untuk memberikan tenaga saat digunakan.",
                Sejarah = "Patik merupakan bagian dari perkakas pertanian masyarakat Sunda sejak zaman dahulu. Keberadaannya disebutkan dalam naskah kuno Sanghyang Siksa Kanda Ng Karesian tahun 1518 sebagai salah satu perlengkapan yang digunakan oleh kaum tani dalam kegiatan berladang."
            },
            new ItemSeed
            {
                Id = "aniani",
                Category = CulturalCategory.Senjata,
                Title = "Ani-Ani",
                Subtitle = "Etém Panen Padi",
                LockedSpriteRelativePath = "04_Koleksi/Cards_Locked/Card_Locked_AniAni.png",
                UnlockedSpriteRelativePath = "04_Koleksi/Cards_Unlocked/Senjata/Card_Senjata_AniAni.png",
                ModelAssetPath = "Assets/Models/Replacement_FBX/Senjata/AniAni_Replacement_Scythe.fbx",
                MarkerAssetPath = "Assets/Markers_Printable/Marker_04_aniani.png",
                Definisi = "Ani-ani atau dalam penyebutan Sunda dikenal sebagai étém merupakan alat pertanian tradisional yang digunakan untuk memotong tangkai padi secara manual saat panen.",
                CiriKhas = "Berukuran kecil dan dapat digenggam menggunakan satu tangan. Terdiri dari bilah pisau kecil yang tajam dan pegangan, sehingga petani dapat memotong tangkai padi satu per satu.",
                Sejarah = "Ani-ani telah digunakan sejak masa pertanian tradisional sebelum berkembangnya alat panen modern. Penggunaannya berkaitan erat dengan budaya agraris masyarakat, terutama dalam proses pemanenan padi secara manual. Alat ini juga dikenal sebagai bagian dari tradisi pertanian di berbagai daerah Indonesia."
            },
            new ItemSeed
            {
                Id = "megamendung",
                Category = CulturalCategory.Batik,
                Title = "Batik Mega Mendung",
                Subtitle = "Batik Khas Cirebon",
                LockedSpriteRelativePath = "04_Koleksi/Cards_Locked/Card_Locked_MegaMendung.png",
                UnlockedSpriteRelativePath = "04_Koleksi/Cards_Unlocked/Batik/Card_Batik_MegaMendung.png",
                ModelAssetPath = "Assets/Models/Replacement_FBX/Batik/Batik_Replacement_Scroll.fbx",
                MarkerAssetPath = "Assets/Markers_Printable/Marker_05_megamendung.png",
                DetailTextureAssetPath = "Assets/Models/Replacement_FBX/Batik/Textures/Batik_Tex_MegaMendung.png",
                Definisi = "Batik Mega Mendung merupakan motif batik khas Cirebon, Jawa Barat, yang terinspirasi dari bentuk awan mendung. Motif ini melambangkan keteduhan, kesabaran, dan kemampuan mengendalikan emosi.",
                CiriKhas = "Memiliki pola awan bergelombang yang tersusun berlapis-lapis dengan garis lengkung yang tegas. Warna yang umum digunakan adalah biru, merah, putih, dan ungu.",
                Sejarah = "Motif Mega Mendung berkembang melalui akulturasi budaya Cirebon dan Tiongkok. Pengaruh tersebut berkaitan dengan kedatangan pedagang Tiongkok serta hubungan budaya melalui Keraton Cirebon, termasuk kisah Putri Ong Tien dan Sunan Gunung Jati."
            },
            new ItemSeed
            {
                Id = "merak",
                Category = CulturalCategory.Batik,
                Title = "Batik Merak Ngibing",
                Subtitle = "Batik Khas Priangan",
                LockedSpriteRelativePath = "04_Koleksi/Cards_Locked/Card_Locked_MerakNgibing.png",
                UnlockedSpriteRelativePath = "04_Koleksi/Cards_Unlocked/Batik/Card_Batik_MerakNgibing.png",
                ModelAssetPath = "Assets/Models/Replacement_FBX/Batik/Batik_Replacement_Scroll.fbx",
                MarkerAssetPath = "Assets/Markers_Printable/Marker_06_merak.png",
                DetailTextureAssetPath = "Assets/Models/Replacement_FBX/Batik/Textures/Batik_Tex_MerakNgibing.png",
                Definisi = "Batik Merak Ngibing merupakan motif batik khas Priangan, khususnya Garut dan Tasikmalaya, yang menggambarkan sepasang burung merak sedang menari.",
                CiriKhas = "Menampilkan dua ekor burung merak yang saling berhadapan dengan bulu ekor yang mengembang. Motifnya sering dipadukan dengan ornamen flora dan pola geometris serta warna khas batik Priangan.",
                Sejarah = "Motif ini berkembang dalam tradisi batik Priangan dan menjadi salah satu identitas batik Garutan. Nama Merak Ngibing berasal dari gambaran burung merak yang sedang menari. Motifnya juga dimaknai sebagai simbol kerukunan, kedamaian, keindahan, dan kegembiraan masyarakat Sunda."
            },
            new ItemSeed
            {
                Id = "kujangrusa",
                Category = CulturalCategory.Batik,
                Title = "Batik Kujang Rusa",
                Subtitle = "Batik Khas Bogor",
                LockedSpriteRelativePath = "04_Koleksi/Cards_Locked/Card_Locked_KujangRusa.png",
                UnlockedSpriteRelativePath = "04_Koleksi/Cards_Unlocked/Batik/Card_Batik_KujangRusa.png",
                ModelAssetPath = "Assets/Models/Replacement_FBX/Batik/Batik_Replacement_Scroll.fbx",
                MarkerAssetPath = "Assets/Markers_Printable/Marker_07_kujangrusa.png",
                DetailTextureAssetPath = "Assets/Models/Replacement_FBX/Batik/Textures/Batik_Tex_KujangRusa.png",
                Definisi = "Batik Kujang Rusa atau lebih dikenal sebagai Kujang Kijang merupakan motif batik khas Bogor yang menggabungkan dua ikon daerah, yaitu senjata tradisional kujang dan hewan kijang atau rusa.",
                CiriKhas = "Menampilkan bentuk kujang yang dipadukan dengan kepala atau tanduk kijang. Perpaduan kedua objek tersebut menjadi identitas visual yang menggambarkan kekayaan budaya dan alam Kota Bogor.",
                Sejarah = "Motif ini lahir dari pengembangan Batik Bogor Tradisiku yang diperkenalkan pada tahun 2009. Motifnya diciptakan untuk merepresentasikan identitas Kota Bogor melalui ikon lokal, seperti kujang, kijang, bunga bangkai, dan rintik hujan."
            },
            new ItemSeed
            {
                Id = "ganasan",
                Category = CulturalCategory.Batik,
                Title = "Batik Ganasan",
                Subtitle = "Batik Khas Subang",
                LockedSpriteRelativePath = "04_Koleksi/Cards_Locked/Card_Locked_Ganasan.png",
                UnlockedSpriteRelativePath = "04_Koleksi/Cards_Unlocked/Batik/Card_Batik_Ganasan.png",
                ModelAssetPath = "Assets/Models/Replacement_FBX/Batik/Batik_Replacement_Scroll.fbx",
                MarkerAssetPath = "Assets/Markers_Printable/Marker_08_ganasan.png",
                DetailTextureAssetPath = "Assets/Models/Replacement_FBX/Batik/Textures/Batik_Tex_Ganasan.png",
                Definisi = "Batik Ganasan merupakan batik khas Kabupaten Subang, Jawa Barat, yang terinspirasi dari buah nanas sebagai salah satu hasil pertanian dan ikon daerah Subang.",
                CiriKhas = "Didominasi oleh ornamen buah nanas beserta daun dan tumbuhannya. Motif ini juga memiliki variasi tambahan seperti guci dan sisingaan yang menggambarkan potensi alam serta kebudayaan lokal Subang.",
                Sejarah = "Batik Ganasan dikembangkan oleh para perajin lokal sebagai upaya mengangkat potensi daerah dan memperkenalkan identitas Kabupaten Subang melalui seni batik. Nama Ganasan berasal dari kata ganas, yang dalam konteks penamaan ini merujuk pada nanas."
            },
            new ItemSeed
            {
                Id = "badak",
                Category = CulturalCategory.RumahAdat,
                Title = "Badak Heuay",
                Subtitle = "Rumah Adat Sunda",
                LockedSpriteRelativePath = "04_Koleksi/Cards_Locked/Card_Locked_BadakHeuay.png",
                UnlockedSpriteRelativePath = "04_Koleksi/Cards_Unlocked/RumahAdat/Card_Rumah_BadakHeuay.png",
                ModelAssetPath = "Assets/Models/Replacement_FBX/RumahAdat/Rumah_Badak_Replacement_SmallBarn.fbx",
                MarkerAssetPath = "Assets/Markers_Printable/Marker_09_badak.png",
                Definisi = "Badak Heuay merupakan bentuk rumah tradisional Sunda yang memiliki desain atap menyerupai badak yang sedang menguap. Nama Badak Heuay berasal dari bahasa Sunda, yaitu badak (badak) dan heuay (menguap).",
                CiriKhas = "Memiliki bentuk atap yang menyerupai Tagog Anjing, tetapi bagian atap belakangnya memanjang melewati garis bubungan sehingga tampak seperti mulut badak yang terbuka. Umumnya menggunakan struktur rumah panggung.",
                Sejarah = "Bentuk Badak Heuay berkembang dalam tradisi arsitektur masyarakat Sunda di Jawa Barat. Penamaannya berasal dari pengamatan masyarakat terhadap bentuk atap yang menyerupai perilaku hewan di lingkungan sekitar."
            },
            new ItemSeed
            {
                Id = "jolopong",
                Category = CulturalCategory.RumahAdat,
                Title = "Jolopong",
                Subtitle = "Rumah Adat Sunda",
                LockedSpriteRelativePath = "04_Koleksi/Cards_Locked/Card_Locked_Jolopong.png",
                UnlockedSpriteRelativePath = "04_Koleksi/Cards_Unlocked/RumahAdat/Card_Rumah_Jolopong.png",
                ModelAssetPath = "Assets/Models/Replacement_FBX/RumahAdat/Rumah_Jolopong_Replacement_House1.fbx",
                MarkerAssetPath = "Assets/Markers_Printable/Marker_10_jolopong.png",
                Definisi = "Jolopong merupakan salah satu bentuk rumah tradisional Sunda dengan desain atap sederhana yang memanjang dan memiliki dua bidang miring. Dalam bahasa Sunda, jolopong berarti tergolek atau terbujur lurus.",
                CiriKhas = "Memiliki atap berbentuk pelana dengan dua sisi miring yang sama panjang dan bertemu pada bagian bubungan. Desainnya sederhana, tidak memiliki banyak lekukan, serta relatif mudah dibangun.",
                Sejarah = "Jolopong dikenal sebagai salah satu bentuk atap tertua dalam arsitektur tradisional Sunda. Bentuknya juga ditemukan pada bangunan sederhana seperti saung atau tempat beristirahat di area persawahan dan perladangan."
            },
            new ItemSeed
            {
                Id = "julang",
                Category = CulturalCategory.RumahAdat,
                Title = "Julang Ngapak",
                Subtitle = "Rumah Adat Sunda",
                LockedSpriteRelativePath = "04_Koleksi/Cards_Locked/Card_Locked_JulangNgapak.png",
                UnlockedSpriteRelativePath = "04_Koleksi/Cards_Unlocked/RumahAdat/Card_Rumah_JulangNgapak.png",
                ModelAssetPath = "Assets/Models/Replacement_FBX/RumahAdat/Rumah_Julang_Replacement_Temple.fbx",
                MarkerAssetPath = "Assets/Markers_Printable/Marker_11_julang.png",
                Definisi = "Julang Ngapak merupakan bentuk rumah tradisional Sunda yang terinspirasi dari burung julang yang sedang mengepakkan sayapnya. Nama tersebut berasal dari bahasa Sunda, yaitu julang (nama burung) dan ngapak (mengepakkan sayap).",
                CiriKhas = "Memiliki bentuk atap yang melebar ke sisi kiri dan kanan menyerupai sayap burung yang sedang terbang. Pada bagian tepi atap biasanya terdapat tambahan struktur yang disebut sorondoy untuk melindungi bangunan dari panas dan hujan.",
                Sejarah = "Julang Ngapak berkembang dalam tradisi arsitektur masyarakat Sunda dan banyak ditemukan di wilayah Jawa Barat, termasuk kawasan Garut dan Kuningan. Bentuknya mencerminkan kreativitas masyarakat Sunda dalam mengadaptasi bentuk alam ke dalam arsitektur rumah."
            },
            new ItemSeed
            {
                Id = "tagog",
                Category = CulturalCategory.RumahAdat,
                Title = "Tagog Anjing",
                Subtitle = "Rumah Adat Sunda",
                LockedSpriteRelativePath = "04_Koleksi/Cards_Locked/Card_Locked_TagogAnjing.png",
                UnlockedSpriteRelativePath = "04_Koleksi/Cards_Unlocked/RumahAdat/Card_Rumah_TagogAnjing.png",
                ModelAssetPath = "Assets/Models/Replacement_FBX/RumahAdat/Rumah_Tagog_Replacement_MedievalHouse.fbx",
                MarkerAssetPath = "Assets/Markers_Printable/Marker_12_tagog.png",
                Definisi = "Tagog Anjing merupakan bentuk rumah tradisional Sunda yang desain atapnya menyerupai posisi anjing yang sedang duduk atau jongkok. Nama tersebut berasal dari bahasa Sunda, yaitu tagog (duduk) dan anjing (anjing).",
                CiriKhas = "Memiliki dua bidang atap dengan ukuran berbeda. Atap utama berukuran lebih besar untuk menutupi ruang bangunan, sedangkan bagian atap lainnya lebih kecil dan menjorok ke depan menyerupai posisi anjing yang sedang duduk.",
                Sejarah = "Tagog Anjing merupakan salah satu bentuk atap dalam perkembangan arsitektur tradisional Sunda. Penamaannya menggunakan perumpamaan bentuk dan posisi hewan yang dekat dengan kehidupan masyarakat pada masa dahulu."
            }
        };

        public static int TotalCount => Seeds.Length;

        public static List<CulturalItemData> CreateAll()
        {
            List<CulturalItemData> list = new List<CulturalItemData>(Seeds.Length);
            for (int i = 0; i < Seeds.Length; i++)
            {
                ItemSeed seed = Seeds[i];
                list.Add(new CulturalItemData
                {
                    id = seed.Id,
                    category = seed.Category,
                    categoryLabel = GetCategoryLabel(seed.Category),
                    title = seed.Title,
                    subtitle = seed.Subtitle,
                    definisi = seed.Definisi,
                    ciriKhas = seed.CiriKhas,
                    sejarah = seed.Sejarah
                });
            }
            return list;
        }
    }
}

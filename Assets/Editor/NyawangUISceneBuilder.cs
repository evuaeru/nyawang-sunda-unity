using System;
using System.Collections.Generic;
using System.IO;
using NyawangSunda.Data;
using NyawangSunda.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NyawangSunda.Editor
{
    public static class NyawangUISceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/MainApp.unity";
        private const string SpriteRoot = "Assets/UI/Sprites/";
        private const string MaterialsDir = "Assets/Materials";
        private const string RenderTexturesDir = "Assets/RenderTextures";
        private const string FontsDir = "Assets/UI/Fonts";

        private static readonly Color CreamBg = new Color32(0xF7, 0xF0, 0xE7, 0xFF);
        private static readonly Color WarmSurface = new Color32(0xF5, 0xEB, 0xE1, 0xFF);
        private static readonly Color SheetBg = new Color32(0xF0, 0xEA, 0xE2, 0xFF);
        private static readonly Color Terracotta = new Color32(0xA4, 0x42, 0x2A, 0xFF);
        private static readonly Color DeepMaroon = new Color32(0x5B, 0x24, 0x17, 0xFF);
        private static readonly Color HeroTerracotta = new Color32(0x87, 0x31, 0x1D, 0xFF);
        private static readonly Color GoldAccent = new Color32(0xCD, 0xA9, 0x35, 0xFF);
        private static readonly Color PillSand = new Color32(0xEC, 0xDF, 0xC1, 0xFF);
        private static readonly Color BrownSub = new Color32(0x7D, 0x4C, 0x3C, 0xFF);
        private static readonly Color BrownHeader = new Color32(0x85, 0x39, 0x27, 0xFF);
        private static readonly Color BrownDark = new Color32(0x35, 0x13, 0x0B, 0xFF);
        private static readonly Color BodyCharcoal = new Color32(0x35, 0x35, 0x35, 0xFF);
        private static readonly Color MutedGrey = new Color32(0x73, 0x73, 0x73, 0xFF);

        private static TMP_FontAsset _fontRegular;
        private static Sprite _uiSprite;

        [MenuItem("Nyawang Sunda/Build MainApp UI Scene")]
        public static void BuildMainAppScene()
        {
            EnsureDirectories();
            EnsureTmpResources();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            _fontRegular = ResolveTmpFont();
            _uiSprite = TryLoadBuiltinUISprite();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Main Camera (UI renders via ScreenSpace-Overlay)
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera mainCam = camGo.AddComponent<Camera>();
            mainCam.clearFlags = CameraClearFlags.SolidColor;
            mainCam.backgroundColor = new Color32(0x1C, 0x14, 0x11, 0xFF);
            mainCam.cullingMask = 0;
            camGo.AddComponent<AudioListener>();

            // 2. EventSystem
            GameObject esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<StandaloneInputModule>();

            // 3. Directional Light & 3D Preview Stage
            RenderTexture stageRt = CreateOrLoadRenderTexture();
            BuildARPreviewStage(stageRt, out Transform modelSpinRoot, out GameObject senjataModel, out GameObject batikModel, out GameObject rumahModel);

            // 4. Root Canvas
            GameObject canvasGo = new GameObject("NyawangCanvas");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 0;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(412f, 917f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            scaler.referencePixelsPerUnit = 100f;

            canvasGo.AddComponent<GraphicRaycaster>();

            // Desktop outer frame backdrop (hidden on portrait)
            GameObject desktopBackdrop = CreatePanel("DesktopOuterBackdrop", canvasGo.transform, new Color32(0x19, 0x12, 0x10, 0xFF));
            StretchFull(desktopBackdrop.GetComponent<RectTransform>());
            GameObject hintOutside = CreateText("DesktopHint", desktopBackdrop.transform, "Nyawang Sunda AR • Pratinjau Mode Potret (412×917)", 12, FontStyles.Normal, new Color(1f, 1f, 1f, 0.35f), TextAlignmentOptions.Bottom);
            RectTransform hintRt = hintOutside.GetComponent<RectTransform>();
            hintRt.anchorMin = new Vector2(0f, 0f);
            hintRt.anchorMax = new Vector2(1f, 0f);
            hintRt.pivot = new Vector2(0.5f, 0f);
            hintRt.anchoredPosition = new Vector2(0f, 12f);
            hintRt.sizeDelta = new Vector2(0f, 24f);

            // Clipped 412x917 Phone Viewport
            GameObject phoneViewport = new GameObject("PhoneViewport", typeof(RectTransform), typeof(RectMask2D));
            phoneViewport.transform.SetParent(canvasGo.transform, false);
            RectTransform viewportRt = phoneViewport.GetComponent<RectTransform>();
            StretchFull(viewportRt);

            ResponsiveViewportFitter viewportFitter = canvasGo.AddComponent<ResponsiveViewportFitter>();
            viewportFitter.Configure(viewportRt, desktopBackdrop);

            // 5. Build Screens inside PhoneViewport
            SplashScreenController splashCtrl = BuildSplashScreen(phoneViewport.transform);
            HomeScreenController homeCtrl = BuildHomeScreen(phoneViewport.transform);
            CatalogScreenController catalogCtrl = BuildCatalogScreen(phoneViewport.transform);
            CameraARController cameraCtrl = BuildCameraARScreen(phoneViewport.transform);
            ARResultController resultCtrl = BuildARResultScreen(phoneViewport.transform, stageRt, modelSpinRoot, senjataModel, batikModel, rumahModel);
            CreditScreenController creditCtrl = BuildCreditScreen(phoneViewport.transform);

            // 6. Shared Overlays & Taskbar (above screens)
            CaraPakaiModalController caraPakaiCtrl = BuildCaraPakaiModal(phoneViewport.transform);
            TaskbarController taskbarCtrl = BuildTaskbar(phoneViewport.transform);
            TutorialOverlayController tutorialCtrl = BuildTutorialOverlay(phoneViewport.transform);

            // Keep Taskbar crisp over CaraPakai Backdrop? Wait: in Figma `cara pake`, modal slides right above Taskbar and Taskbar stays visible!
            // Keep CaraPakai modal below Taskbar in hierarchy so Taskbar stays interactive to toggle/switch tabs!
            int taskbarIndex = taskbarCtrl.transform.GetSiblingIndex();
            caraPakaiCtrl.transform.SetSiblingIndex(taskbarIndex);
            tutorialCtrl.transform.SetAsLastSibling();

            // 7. Coordinator & Cultural Database
            GameObject appRoot = new GameObject("NyawangAppController");
            CollectionProgressService progressService = appRoot.AddComponent<CollectionProgressService>();
            NyawangUIManager uiManager = appRoot.AddComponent<NyawangUIManager>();

            List<CulturalItemData> items = BuildCulturalItemList();
            uiManager.Configure(
                items,
                progressService,
                splashCtrl,
                homeCtrl,
                catalogCtrl,
                cameraCtrl,
                resultCtrl,
                creditCtrl,
                caraPakaiCtrl,
                tutorialCtrl,
                taskbarCtrl);

            // Default initial visibility
            splashCtrl.gameObject.SetActive(true);
            homeCtrl.gameObject.SetActive(false);
            catalogCtrl.gameObject.SetActive(false);
            cameraCtrl.gameObject.SetActive(false);
            resultCtrl.gameObject.SetActive(false);
            creditCtrl.gameObject.SetActive(false);
            caraPakaiCtrl.gameObject.SetActive(false);
            tutorialCtrl.gameObject.SetActive(false);
            taskbarCtrl.gameObject.SetActive(false);

            EditorUtility.SetDirty(uiManager);
            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
            if (!saved)
            {
                throw new InvalidOperationException("Failed to save scene at " + ScenePath);
            }

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[NyawangUISceneBuilder] Built and saved MainApp scene with " + items.Count + " cultural items.");
        }

        private static List<CulturalItemData> BuildCulturalItemList()
        {
            List<CulturalItemData> list = new List<CulturalItemData>(CulturalDatabase.Seeds.Length);
            for (int i = 0; i < CulturalDatabase.Seeds.Length; i++)
            {
                CulturalDatabase.ItemSeed seed = CulturalDatabase.Seeds[i];
                list.Add(new CulturalItemData
                {
                    id = seed.Id,
                    category = seed.Category,
                    categoryLabel = CulturalDatabase.GetCategoryLabel(seed.Category),
                    title = seed.Title,
                    subtitle = seed.Subtitle,
                    definisi = seed.Definisi,
                    ciriKhas = seed.CiriKhas,
                    sejarah = seed.Sejarah,
                    lockedSprite = LoadSprite(seed.LockedSpriteRelativePath),
                    unlockedSprite = LoadSprite(seed.UnlockedSpriteRelativePath)
                });
            }
            return list;
        }

        // ------------------------------------------------------------------
        // SCREEN 1: SPLASH / LOADING
        // ------------------------------------------------------------------
        private static SplashScreenController BuildSplashScreen(Transform parent)
        {
            GameObject root = CreatePanel("Screen_Splash", parent, CreamBg);
            StretchFull(root.GetComponent<RectTransform>());
            SplashScreenController ctrl = root.AddComponent<SplashScreenController>();

            GameObject bottomOrn = CreateSpriteImage("Ornamen_Splash_Bottom", root.transform, "00_Shared/Ornaments/Ornamen_Splash_Bottom.png", true);
            RectTransform ornRt = bottomOrn.GetComponent<RectTransform>();
            ornRt.anchorMin = new Vector2(0f, 0f);
            ornRt.anchorMax = new Vector2(1f, 0f);
            ornRt.pivot = new Vector2(0.5f, 0f);
            ornRt.anchoredPosition = Vector2.zero;
            ornRt.sizeDelta = new Vector2(0f, 258f);

            GameObject emblem = CreateSpriteImage("Logo_Emblem", root.transform, "01_Splash/Logo_NyawangSunda_Emblem.png", true);
            SetTopCenterRect(emblem.GetComponent<RectTransform>(), 0f, 188f, 305f, 215f);

            GameObject logoText = CreateSpriteImage("Logo_Text", root.transform, "01_Splash/Logo_NyawangSunda_Text.png", true);
            SetTopCenterRect(logoText.GetComponent<RectTransform>(), 0f, 398f, 331f, 49f);

            GameObject badge = CreateSpriteImage("Badge_AR", root.transform, "01_Splash/Badge_AugmentedReality.png", true);
            SetTopCenterRect(badge.GetComponent<RectTransform>(), 0f, 456f, 182f, 17f);

            Sprite[] frames =
            {
                LoadSprite("00_Shared/Loading/Loading_Spinner_01.png"),
                LoadSprite("00_Shared/Loading/Loading_Spinner_02.png"),
                LoadSprite("00_Shared/Loading/Loading_Spinner_03.png"),
                LoadSprite("00_Shared/Loading/Loading_Spinner_04.png"),
                LoadSprite("00_Shared/Loading/Loading_Spinner_05.png")
            };

            GameObject spinnerGo = CreateSpriteImage("Loading_Spinner", root.transform, "00_Shared/Loading/Loading_Spinner_01.png", true);
            SetTopCenterRect(spinnerGo.GetComponent<RectTransform>(), 0f, 540f, 48f, 48f);

            Sprite sprEnterDef = LoadSprite("01_Splash/Btn_MasukBeranda_Default.png");
            Sprite sprEnterHov = LoadSprite("01_Splash/Btn_MasukBeranda_Hover.png");
            Button enterBtn = CreateMaskedSpriteButton("Btn_MasukBeranda", root.transform, sprEnterDef, "00_Shared/Shapes/Mask_Capsule.png", true, out RectTransform enterRt, out _);
            SetTopCenterRect(enterRt, 0f, 616f, 206f, 37f);
            enterBtn.transition = Selectable.Transition.SpriteSwap;
            enterBtn.spriteState = new SpriteState
            {
                highlightedSprite = sprEnterHov,
                pressedSprite = sprEnterHov,
                selectedSprite = sprEnterHov
            };

            GameObject footer = CreateText("FooterVersion", root.transform, "Warisan Budaya Sunda dalam Genggaman", 11, FontStyles.Normal, BrownSub, TextAlignmentOptions.Center);
            SetBottomCenterRect(footer.GetComponent<RectTransform>(), 0f, 28f, 320f, 20f);

            ctrl.Configure(spinnerGo.GetComponent<Image>(), frames, enterBtn);
            return ctrl;
        }

        // ------------------------------------------------------------------
        // SCREEN 2: HOME
        // ------------------------------------------------------------------
        private static HomeScreenController BuildHomeScreen(Transform parent)
        {
            GameObject root = CreatePanel("Screen_Home", parent, CreamBg);
            StretchFull(root.GetComponent<RectTransform>());
            HomeScreenController ctrl = root.AddComponent<HomeScreenController>();

            // Vertical ScrollRect leaving room for bottom taskbar (bottom 76px)
            ScrollRect scroll = CreateVerticalScrollArea("HomeScroll", root.transform, 0f, 74f, out RectTransform content);
            VerticalLayoutGroup vlg = content.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(0, 0, 0, 24);
            vlg.spacing = 14f;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            ContentSizeFitter csf = content.gameObject.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // --- Hero Banner (278px tall) ---
            GameObject heroGo = CreatePanel("HeroBanner", content, HeroTerracotta);
            AddLayoutElement(heroGo, 278f);
            heroGo.AddComponent<RectMask2D>();

            GameObject heroOrnBg = CreateSpriteImage("HeroOrnamenBG", heroGo.transform, "00_Shared/Ornaments/BG_Ornamen_Sunda.png", true);
            StretchFull(heroOrnBg.GetComponent<RectTransform>());
            Image heroOrnImg = heroOrnBg.GetComponent<Image>();
            heroOrnImg.color = new Color(1f, 1f, 1f, 0.20f);

            GameObject heroBottomTint = CreatePanel("HeroBottomShade", heroGo.transform, new Color32(0x4E, 0x18, 0x0B, 0xAA));
            RectTransform shadeRt = heroBottomTint.GetComponent<RectTransform>();
            shadeRt.anchorMin = new Vector2(0f, 0f);
            shadeRt.anchorMax = new Vector2(1f, 0.45f);
            shadeRt.offsetMin = Vector2.zero;
            shadeRt.offsetMax = Vector2.zero;

            GameObject topCenterOrn = CreateSpriteImage("Ornamen_Header_Top", heroGo.transform, "00_Shared/Ornaments/Ornamen_Header_Top.png", true);
            SetTopCenterRect(topCenterOrn.GetComponent<RectTransform>(), 0f, 18f, 79f, 39f);

            // Top-left status pill
            GameObject statusPillGo = CreateRoundedPanel("Pill_Status", heroGo.transform, Color.white);
            SetTopLeftRect(statusPillGo.GetComponent<RectTransform>(), 17f, 40f, 118f, 24f);
            GameObject pillTxtGo = CreateText("Pill_Status_Text", statusPillGo.transform, "Scan Kartu AR", 10, FontStyles.Bold, Terracotta, TextAlignmentOptions.Center);
            StretchFull(pillTxtGo.GetComponent<RectTransform>());

            // Top-right Tutorial pill button
            Button tutorialBtn = CreateRoundedButton("Btn_Tutorial", heroGo.transform, "Tutorial", 10, Color.white, new Color32(0x4B, 0x19, 0x0E, 0xDC));
            SetTopRightRect(tutorialBtn.GetComponent<RectTransform>(), 17f, 40f, 70f, 24f);

            GameObject welcomeLbl = CreateText("Hero_SubtitleTop", heroGo.transform, "Selamat Datang di", 13, FontStyles.Bold, GoldAccent, TextAlignmentOptions.Left);
            SetTopLeftRect(welcomeLbl.GetComponent<RectTransform>(), 20f, 108f, 240f, 22f);

            GameObject brandTitle = CreateText("Hero_Title", heroGo.transform, "Nyawang Sunda", 31, FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
            SetTopLeftRect(brandTitle.GetComponent<RectTransform>(), 20f, 130f, 370f, 44f);

            GameObject heroDesc = CreateText("Hero_Desc", heroGo.transform, "Jelajahi kekayaan budaya Sunda dari senjata pusaka, motif batik, hingga arsitektur rumah adat melalui Augmented Reality.", 11, FontStyles.Normal, WarmSurface, TextAlignmentOptions.TopLeft);
            SetTopLeftRect(heroDesc.GetComponent<RectTransform>(), 20f, 182f, 360f, 54f);
            heroDesc.GetComponent<TMP_Text>().textWrappingMode = TextWrappingModes.Normal;

            // --- Primary CTA: Mulai Scan Kartu AR ---
            GameObject ctaRow = CreateHorizontalRow("CTA_Container", content, 17, 17, 137f);
            Button btnMulaiScan = CreateSpriteButton("Card_CTA_MulaiScan", ctaRow.transform, LoadSprite("02_Home/MenuCards/Card_CTA_MulaiScan_BG.png"), false);
            AddFlexibleLayout(btnMulaiScan.gameObject, 1f, 137f);

            CreateMaskedSpriteImage("Icon_Camera_CTA", btnMulaiScan.transform, "02_Home/MenuCards/Icon_Camera_CTA.png", "00_Shared/Shapes/Mask_RoundedSquare36.png", true, out GameObject camIconWrap);
            SetTopCenterRect(camIconWrap.GetComponent<RectTransform>(), 0f, 16f, 48f, 48f);

            GameObject ctaTitle = CreateText("CTA_Title", btnMulaiScan.transform, "MULAI SCAN KARTU AR", 16, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            SetTopCenterRect(ctaTitle.GetComponent<RectTransform>(), 0f, 70f, 320f, 24f);

            GameObject ctaSub = CreateText("CTA_Subtitle", btnMulaiScan.transform, "Arahkan kamera ke kartu budaya untuk melihat 3D", 11, FontStyles.Normal, WarmSurface, TextAlignmentOptions.Center);
            SetTopCenterRect(ctaSub.GetComponent<RectTransform>(), 0f, 98f, 320f, 22f);

            // --- Two Menu Cards: Koleksi Budaya & Cara Pakai ---
            GameObject menuRow = CreateHorizontalRow("MenuCards_Row", content, 12, 12, 145f);
            HorizontalLayoutGroup menuHlg = menuRow.GetComponent<HorizontalLayoutGroup>();
            menuHlg.spacing = 6f;

            Button btnKoleksi = CreateSpriteButton("Card_Menu_Koleksi", menuRow.transform, LoadSprite("02_Home/MenuCards/Card_Menu_Koleksi.png"), true);
            AddFlexibleLayout(btnKoleksi.gameObject, 1f, 145f);

            Button btnCaraPakai = CreateSpriteButton("Card_Menu_CaraPakai", menuRow.transform, LoadSprite("02_Home/MenuCards/Card_Menu_CaraPakai.png"), true);
            AddFlexibleLayout(btnCaraPakai.gameObject, 1f, 145f);

            // --- Sorotan Budaya Header ---
            GameObject sorotanHdr = CreateHorizontalRow("Sorotan_Header", content, 18, 18, 24f);
            HorizontalLayoutGroup sHlg = sorotanHdr.GetComponent<HorizontalLayoutGroup>();
            sHlg.spacing = 8f;
            sHlg.childControlWidth = false;
            sHlg.childForceExpandWidth = false;
            sHlg.childAlignment = TextAnchor.MiddleLeft;

            GameObject starIcon = CreateSpriteImage("Icon_Star", sorotanHdr.transform, "02_Home/MenuCards/Icon_Star_Sorotan.png", true);
            AddLayoutElement(starIcon, 16f, 16f);

            GameObject sorotanHeaderTxt = CreateText("Sorotan_Title", sorotanHdr.transform, "Sorotan Budaya", 15, FontStyles.Bold, DeepMaroon, TextAlignmentOptions.Left);
            AddLayoutElement(sorotanHeaderTxt, 24f, 220f);

            // --- Sorotan Budaya Card (Locked Sprite / Unlocked Dynamic Preview) ---
            GameObject sorotanContainer = CreateHorizontalRow("Sorotan_CardRow", content, 10, 10, 194f);
            Button btnSorotan = CreateButtonContainer("Btn_SorotanCard", sorotanContainer.transform, Color.clear);
            AddFlexibleLayout(btnSorotan.gameObject, 1f, 194f);

            GameObject sorotanLocked = CreateSpriteImage("Sorotan_Locked", btnSorotan.transform, "02_Home/Sorotan/Sorotan_Locked.png", true);
            StretchFull(sorotanLocked.GetComponent<RectTransform>());

            // Unlocked dynamic state inside Sorotan card
            GameObject sorotanUnlocked = CreateRoundedPanel("Sorotan_Unlocked", btnSorotan.transform, Color.white);
            RectTransform unlRt = sorotanUnlocked.GetComponent<RectTransform>();
            StretchFull(unlRt, 8f, 8f, 8f, 10f);

            GameObject unlThumb = CreateSpriteImage("Sorotan_Thumb", sorotanUnlocked.transform, "04_Koleksi/Cards_Unlocked/Senjata/Card_Senjata_Kujang.png", true);
            RectTransform thumbRt = unlThumb.GetComponent<RectTransform>();
            thumbRt.anchorMin = new Vector2(0f, 0.5f);
            thumbRt.anchorMax = new Vector2(0f, 0.5f);
            thumbRt.pivot = new Vector2(0f, 0.5f);
            thumbRt.anchoredPosition = new Vector2(12f, 0f);
            thumbRt.sizeDelta = new Vector2(114f, 152f);

            GameObject unlCat = CreateText("Sorotan_Cat", sorotanUnlocked.transform, "SENJATA PUSAKA", 10, FontStyles.Bold, Terracotta, TextAlignmentOptions.Left);
            SetTopLeftRect(unlCat.GetComponent<RectTransform>(), 140f, 20f, 220f, 18f);

            GameObject unlTitle = CreateText("Sorotan_ItemTitle", sorotanUnlocked.transform, "Kujang", 20, FontStyles.Bold, DeepMaroon, TextAlignmentOptions.Left);
            SetTopLeftRect(unlTitle.GetComponent<RectTransform>(), 140f, 40f, 220f, 28f);

            GameObject unlDesc = CreateText("Sorotan_Desc", sorotanUnlocked.transform, "Deskripsi budaya...", 11, FontStyles.Normal, BodyCharcoal, TextAlignmentOptions.TopLeft);
            SetTopLeftRect(unlDesc.GetComponent<RectTransform>(), 140f, 72f, 220f, 70f);
            unlDesc.GetComponent<TMP_Text>().textWrappingMode = TextWrappingModes.Normal;

            GameObject unlCta = CreateText("Sorotan_ActionHint", sorotanUnlocked.transform, "Ketuk untuk melihat 3D & Info ›", 11, FontStyles.Bold, Terracotta, TextAlignmentOptions.Left);
            SetTopLeftRect(unlCta.GetComponent<RectTransform>(), 140f, 146f, 220f, 20f);

            sorotanUnlocked.SetActive(false);

            ctrl.Configure(
                btnMulaiScan,
                btnKoleksi,
                btnCaraPakai,
                tutorialBtn,
                pillTxtGo.GetComponent<TMP_Text>(),
                sorotanLocked.GetComponent<Image>(),
                sorotanUnlocked,
                unlThumb.GetComponent<Image>(),
                unlCat.GetComponent<TMP_Text>(),
                unlTitle.GetComponent<TMP_Text>(),
                unlDesc.GetComponent<TMP_Text>(),
                btnSorotan);

            return ctrl;
        }

        // ------------------------------------------------------------------
        // SCREEN 3: KOLEKSI BUDAYA (CATALOG)
        // ------------------------------------------------------------------
        private static CatalogScreenController BuildCatalogScreen(Transform parent)
        {
            GameObject root = CreatePanel("Screen_Catalog", parent, CreamBg);
            StretchFull(root.GetComponent<RectTransform>());
            CatalogScreenController ctrl = root.AddComponent<CatalogScreenController>();

            // Header Container (209px tall)
            GameObject headerBg = CreateSpriteImage("Header_Koleksi", root.transform, "04_Koleksi/Header_And_Tabs/Header_Koleksi_BG.png", false);
            RectTransform hdrRt = headerBg.GetComponent<RectTransform>();
            hdrRt.anchorMin = new Vector2(0f, 1f);
            hdrRt.anchorMax = new Vector2(1f, 1f);
            hdrRt.pivot = new Vector2(0.5f, 1f);
            hdrRt.anchoredPosition = Vector2.zero;
            hdrRt.sizeDelta = new Vector2(0f, 209f);

            Button btnBack = CreateMaskedSpriteButton("Btn_Back_Catalog", headerBg.transform, LoadSprite("00_Shared/Buttons/Btn_Back.png"), "00_Shared/Shapes/Mask_Circle.png", true, out RectTransform backCatRt, out _);
            SetTopLeftRect(backCatRt, 18f, 52f, 31f, 31f);

            GameObject titleGo = CreateText("Catalog_Title", headerBg.transform, "Koleksi Budaya", 26, FontStyles.Bold, Terracotta, TextAlignmentOptions.Left);
            SetTopLeftRect(titleGo.GetComponent<RectTransform>(), 62f, 48f, 250f, 36f);

            GameObject progressGo = CreateText("Catalog_Progress", headerBg.transform, "0/12 Kartu Terkoleksi", 12, FontStyles.Bold, BrownSub, TextAlignmentOptions.Left);
            SetTopLeftRect(progressGo.GetComponent<RectTransform>(), 62f, 88f, 230f, 20f);

            Button demoBtn = CreateRoundedButton("Btn_DemoToggle", headerBg.transform, "Buka Demo", 10, Terracotta, PillSand);
            SetTopRightRect(demoBtn.GetComponent<RectTransform>(), 16f, 56f, 78f, 26f);
            TMP_Text demoLbl = demoBtn.GetComponentInChildren<TMP_Text>();

            // 3 Category Filter Tabs
            GameObject tabRow = new GameObject("Tabs_Row", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            tabRow.transform.SetParent(headerBg.transform, false);
            RectTransform tabRowRt = tabRow.GetComponent<RectTransform>();
            tabRowRt.anchorMin = new Vector2(0f, 0f);
            tabRowRt.anchorMax = new Vector2(1f, 0f);
            tabRowRt.pivot = new Vector2(0.5f, 0f);
            tabRowRt.anchoredPosition = new Vector2(0f, 18f);
            tabRowRt.sizeDelta = new Vector2(0f, 32f);

            HorizontalLayoutGroup tHlg = tabRow.GetComponent<HorizontalLayoutGroup>();
            tHlg.padding = new RectOffset(14, 14, 0, 0);
            tHlg.spacing = 6f;
            tHlg.childAlignment = TextAnchor.MiddleCenter;
            tHlg.childControlWidth = true;
            tHlg.childControlHeight = true;
            tHlg.childForceExpandWidth = true;

            Sprite sprSenDef = LoadSprite("04_Koleksi/Header_And_Tabs/Tab_Senjata_Default.png");
            Sprite sprSenAct = LoadSprite("04_Koleksi/Header_And_Tabs/Tab_Senjata_Active.png");
            Sprite sprBatDef = LoadSprite("04_Koleksi/Header_And_Tabs/Tab_Batik_Default.png");
            Sprite sprBatAct = LoadSprite("04_Koleksi/Header_And_Tabs/Tab_Batik_Active.png");
            Sprite sprRumDef = LoadSprite("04_Koleksi/Header_And_Tabs/Tab_Rumah_Default.png");
            Sprite sprRumAct = LoadSprite("04_Koleksi/Header_And_Tabs/Tab_Rumah_Active.png");

            Button btnTabSen = CreateMaskedSpriteButton("Tab_Senjata", tabRow.transform, sprSenAct, "00_Shared/Shapes/Mask_Capsule.png", true, out _, out Image imgTabSen);
            Button btnTabBat = CreateMaskedSpriteButton("Tab_Batik", tabRow.transform, sprBatDef, "00_Shared/Shapes/Mask_Capsule.png", true, out _, out Image imgTabBat);
            Button btnTabRum = CreateMaskedSpriteButton("Tab_Rumah", tabRow.transform, sprRumDef, "00_Shared/Shapes/Mask_Capsule.png", true, out _, out Image imgTabRum);

            // Grid Scroll Area
            ScrollRect gridScroll = CreateVerticalScrollArea("CatalogGridScroll", root.transform, 209f, 76f, out RectTransform gridContent);
            GridLayoutGroup grid = gridContent.gameObject.AddComponent<GridLayoutGroup>();
            grid.padding = new RectOffset(17, 17, 16, 28);
            grid.cellSize = new Vector2(179f, 241f);
            grid.spacing = new Vector2(20f, 22f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            grid.childAlignment = TextAnchor.UpperCenter;

            ContentSizeFitter gridCsf = gridContent.gameObject.AddComponent<ContentSizeFitter>();
            gridCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            CatalogItemCardView[] cardViews = new CatalogItemCardView[4];
            for (int i = 0; i < cardViews.Length; i++)
            {
                GameObject cardGo = CreateButtonContainer("CatalogCard_" + i, gridContent, Color.clear).gameObject;
                Button cBtn = cardGo.GetComponent<Button>();
                Image cImg = cardGo.GetComponent<Image>();
                cImg.preserveAspect = true;

                CatalogItemCardView view = cardGo.AddComponent<CatalogItemCardView>();
                view.Configure(cBtn, cImg, null, null);
                cardViews[i] = view;
            }

            // Locked Toast Banner
            GameObject toastGo = CreateRoundedPanel("LockedToast", root.transform, new Color32(0x35, 0x13, 0x0B, 0xEB));
            RectTransform toastRt = toastGo.GetComponent<RectTransform>();
            toastRt.anchorMin = new Vector2(0f, 0f);
            toastRt.anchorMax = new Vector2(1f, 0f);
            toastRt.pivot = new Vector2(0.5f, 0f);
            toastRt.anchoredPosition = new Vector2(0f, 92f);
            toastRt.sizeDelta = new Vector2(-32f, 56f);

            GameObject toastTxtGo = CreateText("ToastMessage", toastGo.transform, "Kartu terkunci.", 11, FontStyles.Normal, Color.white, TextAlignmentOptions.Left);
            RectTransform tTxtRt = toastTxtGo.GetComponent<RectTransform>();
            tTxtRt.anchorMin = new Vector2(0f, 0f);
            tTxtRt.anchorMax = new Vector2(1f, 1f);
            tTxtRt.offsetMin = new Vector2(14f, 6f);
            tTxtRt.offsetMax = new Vector2(-94f, -6f);
            toastTxtGo.GetComponent<TMP_Text>().textWrappingMode = TextWrappingModes.Normal;

            Button toastScanBtn = CreateRoundedButton("Btn_ToastScan", toastGo.transform, "Scan", 11, Color.white, Terracotta);
            RectTransform tsRt = toastScanBtn.GetComponent<RectTransform>();
            tsRt.anchorMin = new Vector2(1f, 0.5f);
            tsRt.anchorMax = new Vector2(1f, 0.5f);
            tsRt.pivot = new Vector2(1f, 0.5f);
            tsRt.anchoredPosition = new Vector2(-10f, 0f);
            tsRt.sizeDelta = new Vector2(72f, 32f);

            toastGo.SetActive(false);

            ctrl.Configure(
                btnBack,
                progressGo.GetComponent<TMP_Text>(),
                btnTabSen, imgTabSen, sprSenDef, sprSenAct,
                btnTabBat, imgTabBat, sprBatDef, sprBatAct,
                btnTabRum, imgTabRum, sprRumDef, sprRumAct,
                cardViews,
                gridScroll,
                toastGo, toastTxtGo.GetComponent<TMP_Text>(), toastScanBtn,
                demoBtn, demoLbl);

            return ctrl;
        }

        // ------------------------------------------------------------------
        // SCREEN 4: CAMERA AR
        // ------------------------------------------------------------------
        private static CameraARController BuildCameraARScreen(Transform parent)
        {
            GameObject root = CreatePanel("Screen_CameraAR", parent, Color.black);
            StretchFull(root.GetComponent<RectTransform>());
            CameraARController ctrl = root.AddComponent<CameraARController>();

            // Gradient dark fallback backdrop
            GameObject fallbackBg = CreatePanel("FallbackBackdrop", root.transform, new Color32(0x1E, 0x1D, 0x1B, 0xFF));
            StretchFull(fallbackBg.GetComponent<RectTransform>());

            GameObject upperTint = CreatePanel("UpperAmbientTint", fallbackBg.transform, new Color32(0x82, 0x82, 0x7F, 0x55));
            RectTransform uRt = upperTint.GetComponent<RectTransform>();
            uRt.anchorMin = new Vector2(0f, 0.35f);
            uRt.anchorMax = new Vector2(1f, 1f);
            uRt.offsetMin = Vector2.zero;
            uRt.offsetMax = Vector2.zero;

            // Live WebCam RawImage
            GameObject rawCamGo = new GameObject("WebCamPreview", typeof(RectTransform), typeof(RawImage));
            rawCamGo.transform.SetParent(root.transform, false);
            StretchFull(rawCamGo.GetComponent<RectTransform>());
            rawCamGo.SetActive(false);

            // Reticle Scan Frame
            GameObject reticleGo = CreateSpriteImage("Reticle_ScanFrame", root.transform, "05_CameraAR/Reticle_ScanFrame.png", true);
            SetTopCenterRect(reticleGo.GetComponent<RectTransform>(), 0f, 304f, 264f, 231f);

            // Top Status Hint Pill
            GameObject hintPill = CreateRoundedPanel("HintStatusPill", root.transform, new Color32(0x00, 0x00, 0x00, 0x99));
            SetTopCenterRect(hintPill.GetComponent<RectTransform>(), 0f, 108f, 324f, 44f);
            GameObject hintTxtGo = CreateText("HintStatusText", hintPill.transform, "Arahkan kamera ke kartu budaya", 11, FontStyles.Normal, Color.white, TextAlignmentOptions.Center);
            RectTransform hTxtRt = hintTxtGo.GetComponent<RectTransform>();
            StretchFull(hTxtRt, 12f, 12f, 4f, 4f);
            hintTxtGo.GetComponent<TMP_Text>().textWrappingMode = TextWrappingModes.Normal;

            // Back Button
            Button btnBack = CreateMaskedSpriteButton("Btn_Back_Camera", root.transform, LoadSprite("00_Shared/Buttons/Btn_Back.png"), "00_Shared/Shapes/Mask_Circle.png", true, out RectTransform backCamRt, out _);
            SetTopLeftRect(backCamRt, 16f, 46f, 31f, 31f);

            // Shutter Button (bottom center 65x65)
            Button btnShutter = CreateMaskedSpriteButton("Btn_Camera_Shutter", root.transform, LoadSprite("05_CameraAR/Btn_Camera_Shutter.png"), "00_Shared/Shapes/Mask_Circle.png", true, out RectTransform shutterRt, out _);
            SetBottomCenterRect(shutterRt, 0f, 39f, 65f, 65f);

            // Utility Button (bottom right 36x36)
            Button btnUtility = CreateMaskedSpriteButton("Btn_Camera_Utility", root.transform, LoadSprite("05_CameraAR/Btn_Camera_Utility.png"), "00_Shared/Shapes/Mask_Circle.png", true, out RectTransform utilRt, out _);
            SetBottomRightRect(utilRt, 26f, 53f, 36f, 36f);

            // Simulasi Pilih Kartu Drawer (toggled via Btn_Camera_Utility)
            GameObject simDrawer = CreateRoundedPanel("SimDrawer", root.transform, new Color32(0x1D, 0x16, 0x13, 0xF2));
            RectTransform drawerRt = simDrawer.GetComponent<RectTransform>();
            drawerRt.anchorMin = new Vector2(0f, 0f);
            drawerRt.anchorMax = new Vector2(1f, 0f);
            drawerRt.pivot = new Vector2(0.5f, 0f);
            drawerRt.anchoredPosition = new Vector2(0f, 114f);
            drawerRt.sizeDelta = new Vector2(-32f, 420f);

            GameObject drawerHeader = CreateText("SimDrawerTitle", simDrawer.transform, "Simulasi Scan Kartu (Editor / Demo)", 13, FontStyles.Bold, GoldAccent, TextAlignmentOptions.Left);
            SetTopLeftRect(drawerHeader.GetComponent<RectTransform>(), 16f, 14f, 270f, 24f);

            Button btnCloseDrawer = CreateMaskedSpriteButton("Btn_CloseSimDrawer", simDrawer.transform, LoadSprite("00_Shared/Buttons/Btn_Close.png"), "00_Shared/Shapes/Mask_Circle.png", true, out RectTransform closeDrwRt, out _);
            SetTopRightRect(closeDrwRt, 12f, 12f, 26f, 26f);

            ScrollRect drawerScroll = CreateVerticalScrollArea("SimDrawerScroll", simDrawer.transform, 46f, 12f, out RectTransform simContainer);
            VerticalLayoutGroup simVlg = simContainer.gameObject.AddComponent<VerticalLayoutGroup>();
            simVlg.padding = new RectOffset(12, 12, 4, 12);
            simVlg.spacing = 6f;
            simVlg.childControlWidth = true;
            simVlg.childControlHeight = false;
            simVlg.childForceExpandWidth = true;

            ContentSizeFitter simCsf = simContainer.gameObject.AddComponent<ContentSizeFitter>();
            simCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            Button simTemplateBtn = CreateRoundedButton("SimCardTemplate", simContainer, "Item Budaya", 12, Color.white, Terracotta);
            AddLayoutElement(simTemplateBtn.gameObject, 36f);
            simTemplateBtn.gameObject.SetActive(false);

            simDrawer.SetActive(false);

            ctrl.Configure(
                rawCamGo.GetComponent<RawImage>(),
                fallbackBg,
                btnBack,
                btnShutter,
                btnUtility,
                reticleGo.GetComponent<Image>(),
                hintTxtGo.GetComponent<TMP_Text>(),
                simDrawer,
                btnCloseDrawer,
                simContainer,
                simTemplateBtn);

            return ctrl;
        }

        // ------------------------------------------------------------------
        // SCREEN 5: AR RESULT & CULTURAL INFO BOTTOM SHEET
        // ------------------------------------------------------------------
        private static ARResultController BuildARResultScreen(
            Transform parent,
            RenderTexture stageRt,
            Transform modelSpinRoot,
            GameObject senjataModel,
            GameObject batikModel,
            GameObject rumahModel)
        {
            GameObject root = CreatePanel("Screen_ARResult", parent, Color.clear);
            StretchFull(root.GetComponent<RectTransform>());
            ARResultController ctrl = root.AddComponent<ARResultController>();

            // Dual Backdrop (AR Camera dark vs Catalog Studio cream)
            GameObject darkBg = CreatePanel("AR_DarkBackdrop", root.transform, new Color32(0x1D, 0x1B, 0x19, 0xFF));
            StretchFull(darkBg.GetComponent<RectTransform>());

            GameObject darkUpper = CreatePanel("AR_DarkUpperGrad", darkBg.transform, new Color32(0x70, 0x6F, 0x6C, 0x60));
            RectTransform duRt = darkUpper.GetComponent<RectTransform>();
            duRt.anchorMin = new Vector2(0f, 0.35f);
            duRt.anchorMax = new Vector2(1f, 1f);
            duRt.offsetMin = Vector2.zero;
            duRt.offsetMax = Vector2.zero;

            GameObject creamBg = CreatePanel("Studio_CreamBackdrop", root.transform, CreamBg);
            StretchFull(creamBg.GetComponent<RectTransform>());
            GameObject creamOrn = CreateSpriteImage("Studio_Ornamen", creamBg.transform, "00_Shared/Ornaments/BG_Ornamen_Sunda.png", true);
            StretchFull(creamOrn.GetComponent<RectTransform>());
            creamOrn.GetComponent<Image>().color = new Color(0.64f, 0.26f, 0.16f, 0.10f);
            creamBg.SetActive(false);

            // 3D Stage RawImage (interactive touch/drag target)
            GameObject stageGo = new GameObject("AR3DStageViewport", typeof(RectTransform), typeof(RawImage));
            stageGo.transform.SetParent(root.transform, false);
            RectTransform stRt = stageGo.GetComponent<RectTransform>();
            stRt.anchorMin = new Vector2(0f, 0f);
            stRt.anchorMax = new Vector2(1f, 1f);
            stRt.offsetMin = new Vector2(0f, 110f);
            stRt.offsetMax = new Vector2(0f, -108f);
            RawImage stageRaw = stageGo.GetComponent<RawImage>();
            stageRaw.texture = stageRt;
            stageRaw.raycastTarget = true;

            // Top Header Info
            Button btnBack = CreateMaskedSpriteButton("Btn_Back_Result", root.transform, LoadSprite("00_Shared/Buttons/Btn_Back.png"), "00_Shared/Shapes/Mask_Circle.png", true, out RectTransform backResRt, out _);
            SetTopLeftRect(backResRt, 16f, 46f, 31f, 31f);

            GameObject catGo = CreateText("Result_Category", root.transform, "SENJATA PUSAKA", 12, FontStyles.Bold, GoldAccent, TextAlignmentOptions.Center);
            SetTopCenterRect(catGo.GetComponent<RectTransform>(), 0f, 34f, 260f, 20f);

            GameObject titleGo = CreateText("Result_Title", root.transform, "Kujang", 30, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            SetTopCenterRect(titleGo.GetComponent<RectTransform>(), 0f, 52f, 310f, 40f);

            GameObject modeBadge = CreateRoundedPanel("ModeBadge", root.transform, new Color32(0x00, 0x00, 0x00, 0x55));
            SetTopCenterRect(modeBadge.GetComponent<RectTransform>(), 0f, 96f, 166f, 20f);
            GameObject modeBadgeTxt = CreateText("ModeBadgeText", modeBadge.transform, "OBJEK AR TERDETEKSI", 9, FontStyles.Bold, GoldAccent, TextAlignmentOptions.Center);
            StretchFull(modeBadgeTxt.GetComponent<RectTransform>());

            // Rotate hint + 3D utility controls above Bottom Sheet
            CreateMaskedSpriteImage("NotifBar_Rotate3D", root.transform, "00_Shared/Buttons/NotifBar_Rotate3D.png", "00_Shared/Shapes/Mask_RoundedPill16.png", true, out GameObject rotateHintBar);
            SetBottomCenterRect(rotateHintBar.GetComponent<RectTransform>(), 0f, 134f, 137f, 38f);

            GameObject ctrlRow = new GameObject("StageControlsRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            ctrlRow.transform.SetParent(root.transform, false);
            SetBottomCenterRect(ctrlRow.GetComponent<RectTransform>(), 0f, 92f, 204f, 28f);
            HorizontalLayoutGroup cHlg = ctrlRow.GetComponent<HorizontalLayoutGroup>();
            cHlg.spacing = 8f;
            cHlg.childControlWidth = true;
            cHlg.childControlHeight = true;
            cHlg.childForceExpandWidth = true;

            Button btnAutoRotate = CreateRoundedButton("Btn_AutoRotate", ctrlRow.transform, "Jeda Putar", 10, Color.white, new Color32(0x35, 0x13, 0x0B, 0xCC));
            Button btnResetRot = CreateRoundedButton("Btn_Reset3D", ctrlRow.transform, "Reset 3D", 10, Color.white, new Color32(0x35, 0x13, 0x0B, 0xCC));

            // Collapsible Bottom Sheet (collapsed=74px, expanded=704px)
            GameObject sheetGo = new GameObject("BottomSheet", typeof(RectTransform), typeof(RectMask2D));
            sheetGo.transform.SetParent(root.transform, false);
            RectTransform sheetRt = sheetGo.GetComponent<RectTransform>();
            sheetRt.anchorMin = new Vector2(0f, 0f);
            sheetRt.anchorMax = new Vector2(1f, 0f);
            sheetRt.pivot = new Vector2(0.5f, 0f);
            sheetRt.anchoredPosition = Vector2.zero;
            sheetRt.sizeDelta = new Vector2(0f, 74f);

            // Body Cream Sheet below Header Pill
            GameObject sheetBody = CreateSpriteImage("BottomSheet_BG", sheetGo.transform, "06_ARResult/Panel_Base/BottomSheet_BG.png", false);
            RectTransform bodyRt = sheetBody.GetComponent<RectTransform>();
            bodyRt.anchorMin = new Vector2(0f, 0f);
            bodyRt.anchorMax = new Vector2(1f, 1f);
            bodyRt.offsetMin = Vector2.zero;
            bodyRt.offsetMax = new Vector2(0f, -70f);

            // Scrollable Info Sections inside Bottom Sheet Body
            ScrollRect infoScroll = CreateVerticalScrollArea("InfoBodyScroll", sheetBody.transform, 10f, 20f, out RectTransform infoContent);
            VerticalLayoutGroup iVlg = infoContent.gameObject.AddComponent<VerticalLayoutGroup>();
            iVlg.padding = new RectOffset(18, 18, 8, 28);
            iVlg.spacing = 12f;
            iVlg.childControlWidth = true;
            iVlg.childControlHeight = false;
            iVlg.childForceExpandWidth = true;

            ContentSizeFitter iCsf = infoContent.gameObject.AddComponent<ContentSizeFitter>();
            iCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Section 1: Definisi Banner + Text
            GameObject defSection = new GameObject("Section_Definisi", typeof(RectTransform), typeof(VerticalLayoutGroup));
            defSection.transform.SetParent(infoContent, false);
            VerticalLayoutGroup defVlg = defSection.GetComponent<VerticalLayoutGroup>();
            defVlg.spacing = 10f;
            defVlg.childControlWidth = true;
            defVlg.childControlHeight = true;
            defVlg.childForceExpandWidth = false;

            GameObject defBadgeRow = new GameObject("DefinisiBadgeRow", typeof(RectTransform));
            defBadgeRow.transform.SetParent(defSection.transform, false);
            AddLayoutElement(defBadgeRow, 37f);
            GameObject defBadge = CreateSpriteImage("Tag_Definisi", defBadgeRow.transform, "00_Shared/Shapes/Mask_RoundedPill16.png", false);
            defBadge.GetComponent<Image>().color = Terracotta;
            SetTopLeftRect(defBadge.GetComponent<RectTransform>(), 0f, 0f, 138f, 37f);
            GameObject defLbl = CreateText("Lbl_Definisi", defBadge.transform, "Definisi", 12, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            StretchFull(defLbl.GetComponent<RectTransform>());

            GameObject divider = CreatePanel("DividerLine", defSection.transform, new Color32(0xD3, 0xC4, 0xB8, 0xFF));
            AddLayoutElement(divider, 1f);

            GameObject defBody = CreateText("Text_Definisi", defSection.transform, "Definisi objek budaya...", 12, FontStyles.Normal, BodyCharcoal, TextAlignmentOptions.TopLeft);
            defBody.GetComponent<TMP_Text>().textWrappingMode = TextWrappingModes.Normal;

            // Section 2: Ciri Khas
            GameObject ciriBody = CreateCulturalTwoColSection("Section_CiriKhas", infoContent, "Ciri Khas", "Ciri khas objek budaya...");

            // Section 3: Sejarah
            GameObject sejBody = CreateCulturalTwoColSection("Section_Sejarah", infoContent, "Sejarah", "Sejarah objek budaya...");

            // Header Pill Bar (anchored top of sheet, clickable toggle)
            GameObject hdrPillGo = CreateSpriteImage("BottomSheet_HeaderPill", sheetGo.transform, "00_Shared/Shapes/Shape_TopRoundedSheet.png", false);
            RectTransform hpRt = hdrPillGo.GetComponent<RectTransform>();
            hpRt.anchorMin = new Vector2(0f, 1f);
            hpRt.anchorMax = new Vector2(1f, 1f);
            hpRt.pivot = new Vector2(0.5f, 1f);
            hpRt.anchoredPosition = Vector2.zero;
            hpRt.sizeDelta = new Vector2(0f, 74f);

            Button toggleSheetBtn = hdrPillGo.AddComponent<Button>();
            toggleSheetBtn.targetGraphic = hdrPillGo.GetComponent<Image>();

            GameObject dragHandle = CreateSpriteImage("Handle_DragBar", hdrPillGo.transform, "06_ARResult/Panel_Base/Handle_DragBar.png", true);
            SetTopCenterRect(dragHandle.GetComponent<RectTransform>(), 0f, 9f, 60f, 4f);

            GameObject sheetNameGo = CreateText("Sheet_ItemName", hdrPillGo.transform, "Kujang", 16, FontStyles.Bold, BrownHeader, TextAlignmentOptions.Left);
            SetTopLeftRect(sheetNameGo.GetComponent<RectTransform>(), 18f, 26f, 220f, 24f);

            GameObject lihatInfoGo = CreateText("Sheet_LihatInfoLabel", hdrPillGo.transform, "Lihat\nInfo", 11, FontStyles.Bold, new Color32(0xAE, 0x58, 0x42, 0xFF), TextAlignmentOptions.Right);
            SetTopRightRect(lihatInfoGo.GetComponent<RectTransform>(), 48f, 22f, 52f, 30f);

            GameObject arrowGo = CreateSpriteImage("Icon_Arrow_LihatInfo", hdrPillGo.transform, "06_ARResult/Panel_Base/Icon_Arrow_LihatInfo.png", true);
            SetTopRightRect(arrowGo.GetComponent<RectTransform>(), 24f, 32f, 14f, 8f);

            ctrl.Configure(
                darkBg,
                creamBg,
                btnBack,
                catGo.GetComponent<TMP_Text>(),
                titleGo.GetComponent<TMP_Text>(),
                modeBadgeTxt.GetComponent<TMP_Text>(),
                stageRaw,
                modelSpinRoot,
                senjataModel,
                batikModel,
                rumahModel,
                btnResetRot,
                btnAutoRotate,
                btnAutoRotate.GetComponentInChildren<TMP_Text>(),
                rotateHintBar,
                sheetRt,
                toggleSheetBtn,
                arrowGo.GetComponent<RectTransform>(),
                sheetNameGo.GetComponent<TMP_Text>(),
                lihatInfoGo.GetComponent<TMP_Text>(),
                defBody.GetComponent<TMP_Text>(),
                ciriBody.GetComponent<TMP_Text>(),
                sejBody.GetComponent<TMP_Text>(),
                infoScroll);

            return ctrl;
        }

        private static GameObject CreateCulturalTwoColSection(string name, Transform parent, string badgeLabel, string sampleText)
        {
            GameObject row = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup));
            row.transform.SetParent(parent, false);
            HorizontalLayoutGroup hlg = row.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 12f;
            hlg.childAlignment = TextAnchor.UpperLeft;
            hlg.childControlWidth = false;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            GameObject badgeWrap = new GameObject("BadgeWrap", typeof(RectTransform));
            badgeWrap.transform.SetParent(row.transform, false);
            AddLayoutElement(badgeWrap, 26f, 114f);

            GameObject badgePill = CreateRoundedPanel("Pill_" + badgeLabel, badgeWrap.transform, PillSand);
            SetTopLeftRect(badgePill.GetComponent<RectTransform>(), 0f, 0f, 114f, 24f);
            GameObject badgeTxt = CreateText("Lbl_" + badgeLabel, badgePill.transform, badgeLabel, 12, FontStyles.Bold, BrownSub, TextAlignmentOptions.Center);
            StretchFull(badgeTxt.GetComponent<RectTransform>());

            GameObject bodyTxt = CreateText("Text_" + badgeLabel, row.transform, sampleText, 12, FontStyles.Normal, BodyCharcoal, TextAlignmentOptions.TopLeft);
            LayoutElement bodyLe = bodyTxt.AddComponent<LayoutElement>();
            bodyLe.flexibleWidth = 1f;
            bodyLe.preferredWidth = 248f;
            bodyTxt.GetComponent<TMP_Text>().textWrappingMode = TextWrappingModes.Normal;

            return bodyTxt;
        }

        // ------------------------------------------------------------------
        // SCREEN 6: CREDIT
        // ------------------------------------------------------------------
        private static CreditScreenController BuildCreditScreen(Transform parent)
        {
            GameObject root = CreatePanel("Screen_Credit", parent, CreamBg);
            StretchFull(root.GetComponent<RectTransform>());
            CreditScreenController ctrl = root.AddComponent<CreditScreenController>();

            Button btnBack = CreateMaskedSpriteButton("Btn_Back_Credit", root.transform, LoadSprite("00_Shared/Buttons/Btn_Back.png"), "00_Shared/Shapes/Mask_Circle.png", true, out RectTransform backCreRt, out _);
            SetTopLeftRect(backCreRt, 23f, 63f, 31f, 31f);

            GameObject title = CreateText("Credit_Title", root.transform, "Credit", 32, FontStyles.Bold, Terracotta, TextAlignmentOptions.Center);
            SetTopCenterRect(title.GetComponent<RectTransform>(), 0f, 56f, 200f, 44f);

            // Team Hero Banner Card (239px tall matching Figma)
            GameObject heroBox = CreatePanel("Credit_BannerCard", root.transform, WarmSurface);
            RectTransform hbRt = heroBox.GetComponent<RectTransform>();
            hbRt.anchorMin = new Vector2(0f, 1f);
            hbRt.anchorMax = new Vector2(1f, 1f);
            hbRt.pivot = new Vector2(0.5f, 1f);
            hbRt.anchoredPosition = new Vector2(0f, -131f);
            hbRt.sizeDelta = new Vector2(0f, 239f);

            GameObject ornBg = CreateSpriteImage("Credit_Ornamen", heroBox.transform, "00_Shared/Ornaments/BG_Ornamen_Sunda.png", true);
            StretchFull(ornBg.GetComponent<RectTransform>());
            ornBg.GetComponent<Image>().color = new Color(0.64f, 0.26f, 0.16f, 0.15f);

            GameObject logoEmblem = CreateSpriteImage("Credit_Emblem", heroBox.transform, "01_Splash/Logo_NyawangSunda_Emblem.png", true);
            SetTopCenterRect(logoEmblem.GetComponent<RectTransform>(), 0f, 26f, 175f, 124f);

            GameObject logoTxt = CreateSpriteImage("Credit_LogoText", heroBox.transform, "01_Splash/Logo_NyawangSunda_Text.png", true);
            SetTopCenterRect(logoTxt.GetComponent<RectTransform>(), 0f, 152f, 224f, 33f);

            GameObject badgeTxt = CreateText("Credit_TeamTag", heroBox.transform, "Proyek Augmented Reality Budaya Sunda", 11, FontStyles.Bold, BrownSub, TextAlignmentOptions.Center);
            SetTopCenterRect(badgeTxt.GetComponent<RectTransform>(), 0f, 192f, 320f, 22f);

            CreateCreditEntry(root.transform, 426f, "Programmer", "Ahmad Nabil Zain");
            CreateCreditEntry(root.transform, 487f, "Asset Card", "Radithya Fauzi Subagja");
            CreateCreditEntry(root.transform, 548f, "UI/UX Designer", "Faiz At Thariq");
            CreateCreditEntry(root.transform, 609f, "3D Artist", "Mochammad Rashka Putra Nurjaman");

            ctrl.Configure(btnBack);
            return ctrl;
        }

        private static void CreateCreditEntry(Transform parent, float topY, string role, string personName)
        {
            GameObject roleGo = CreateText("Role_" + role, parent, role, 13, FontStyles.Bold, Terracotta, TextAlignmentOptions.Center);
            SetTopCenterRect(roleGo.GetComponent<RectTransform>(), 0f, topY, 300f, 20f);

            GameObject nameGo = CreateText("Name_" + role, parent, personName, 14, FontStyles.Bold, new Color32(0x2B, 0x1E, 0x1A, 0xFF), TextAlignmentOptions.Center);
            SetTopCenterRect(nameGo.GetComponent<RectTransform>(), 0f, topY + 18f, 340f, 22f);
        }

        // ------------------------------------------------------------------
        // MODAL: CARA PAKAI
        // ------------------------------------------------------------------
        private static CaraPakaiModalController BuildCaraPakaiModal(Transform parent)
        {
            GameObject root = CreatePanel("Modal_CaraPakai", parent, new Color32(0x00, 0x00, 0x00, 0xD1));
            StretchFull(root.GetComponent<RectTransform>());
            CaraPakaiModalController ctrl = root.AddComponent<CaraPakaiModalController>();

            Button backdropBtn = root.AddComponent<Button>();
            backdropBtn.targetGraphic = root.GetComponent<Image>();
            backdropBtn.transition = Selectable.Transition.None;

            GameObject cardGo = CreateMaskedSpriteImage("Modal_CaraPakai_Full", root.transform, "07_CaraPakai_Modal/Modal_CaraPakai_Full.png", "00_Shared/Shapes/Mask_RoundedCard.png", true, out GameObject modalCardWrap);
            RectTransform cardRt = modalCardWrap.GetComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0f);
            cardRt.anchorMax = new Vector2(0.5f, 0f);
            cardRt.pivot = new Vector2(0.5f, 0f);
            cardRt.anchoredPosition = new Vector2(0f, 82f);
            cardRt.sizeDelta = new Vector2(379f, 580f);

            // Prevent backdrop close clicks from firing when tapping inside the modal card
            modalCardWrap.GetComponent<Image>().raycastTarget = true;
            modalCardWrap.AddComponent<Button>().transition = Selectable.Transition.None;

            Button btnClose = CreateMaskedSpriteButton("Btn_Close_CaraPakai", modalCardWrap.transform, LoadSprite("00_Shared/Buttons/Btn_Close.png"), "00_Shared/Shapes/Mask_Circle.png", true, out RectTransform closeModRt, out _);
            SetTopRightRect(closeModRt, 18f, 18f, 31f, 31f);

            ctrl.Configure(btnClose, backdropBtn);
            return ctrl;
        }

        // ------------------------------------------------------------------
        // OVERLAY: TUTORIAL (5 STEPS + SKIP)
        // ------------------------------------------------------------------
        private static TutorialOverlayController BuildTutorialOverlay(Transform parent)
        {
            GameObject root = CreatePanel("Overlay_Tutorial", parent, new Color32(0x00, 0x00, 0x00, 0xBE));
            StretchFull(root.GetComponent<RectTransform>());
            TutorialOverlayController ctrl = root.AddComponent<TutorialOverlayController>();

            GameObject boxGo = CreateRoundedPanel("Tutorial_Tooltip_Box", root.transform, CreamBg);
            RectTransform boxRt = boxGo.GetComponent<RectTransform>();
            SetTopCenterRect(boxRt, 0f, 220f, 360f, 152f);

            GameObject stepGo = CreateText("Tutorial_Step", boxGo.transform, "Panduan 1/5", 10, FontStyles.Bold, Terracotta, TextAlignmentOptions.Left);
            SetTopLeftRect(stepGo.GetComponent<RectTransform>(), 18f, 14f, 120f, 18f);

            GameObject titleGo = CreateText("Tutorial_Title", boxGo.transform, "Selamat Datang", 15, FontStyles.Bold, DeepMaroon, TextAlignmentOptions.Left);
            SetTopLeftRect(titleGo.GetComponent<RectTransform>(), 18f, 34f, 324f, 22f);

            GameObject bodyGo = CreateText("Tutorial_Body", boxGo.transform, "Keterangan tutorial...", 11, FontStyles.Normal, BodyCharcoal, TextAlignmentOptions.TopLeft);
            SetTopLeftRect(bodyGo.GetComponent<RectTransform>(), 18f, 58f, 324f, 46f);
            bodyGo.GetComponent<TMP_Text>().textWrappingMode = TextWrappingModes.Normal;

            Button btnSkip = CreateRoundedButton("Btn_TutorialSkip", boxGo.transform, "Lewati", 11, MutedGrey, WarmSurface);
            SetBottomLeftRect(btnSkip.GetComponent<RectTransform>(), 18f, 12f, 84f, 28f);

            Button btnNext = CreateRoundedButton("Btn_TutorialNext", boxGo.transform, "Lanjut", 11, Color.white, Terracotta);
            SetBottomRightRect(btnNext.GetComponent<RectTransform>(), 18f, 12f, 96f, 28f);

            ctrl.Configure(
                stepGo.GetComponent<TMP_Text>(),
                titleGo.GetComponent<TMP_Text>(),
                bodyGo.GetComponent<TMP_Text>(),
                boxRt,
                btnNext,
                btnNext.GetComponentInChildren<TMP_Text>(),
                btnSkip);

            return ctrl;
        }

        // ------------------------------------------------------------------
        // SHARED BOTTOM TASKBAR
        // ------------------------------------------------------------------
        private static TaskbarController BuildTaskbar(Transform parent)
        {
            GameObject root = new GameObject("Shared_Taskbar", typeof(RectTransform));
            root.transform.SetParent(parent, false);
            RectTransform rt = root.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(0f, 88f);

            TaskbarController ctrl = root.AddComponent<TaskbarController>();

            GameObject bg = CreatePanel("BG_Taskbar", root.transform, Color.white);
            RectTransform bgRt = bg.GetComponent<RectTransform>();
            bgRt.anchorMin = new Vector2(0f, 0f);
            bgRt.anchorMax = new Vector2(1f, 0f);
            bgRt.pivot = new Vector2(0.5f, 0f);
            bgRt.anchoredPosition = Vector2.zero;
            bgRt.sizeDelta = new Vector2(0f, 71f);

            GameObject borderTop = CreatePanel("Taskbar_TopBorder", bg.transform, new Color32(0xE6, 0xDD, 0xD5, 0xFF));
            RectTransform bRt = borderTop.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0f, 1f);
            bRt.anchorMax = new Vector2(1f, 1f);
            bRt.pivot = new Vector2(0.5f, 1f);
            bRt.anchoredPosition = Vector2.zero;
            bRt.sizeDelta = new Vector2(0f, 1f);

            Sprite sprBerDef = LoadSprite("00_Shared/Taskbar/Icon_Beranda_Default.png");
            Sprite sprBerAct = LoadSprite("00_Shared/Taskbar/Icon_Beranda_Active.png");
            Sprite sprKolDef = LoadSprite("00_Shared/Taskbar/Icon_Koleksi_Default.png");
            Sprite sprKolAct = LoadSprite("00_Shared/Taskbar/Icon_Koleksi_Active.png");
            Sprite sprPanDef = LoadSprite("00_Shared/Taskbar/Icon_Panduan_Default.png");
            Sprite sprPanAct = LoadSprite("00_Shared/Taskbar/Icon_Panduan_Active.png");
            Sprite sprCreDef = LoadSprite("00_Shared/Taskbar/Icon_Credit_Default.png");
            Sprite sprCreAct = LoadSprite("00_Shared/Taskbar/Icon_Credit_Active.png");

            CreateTaskbarTab(root.transform, "Tab_Beranda", 0.10f, "Beranda", sprBerAct, new Vector2(25f, 25f), out Button bBer, out Image iBer, out TMP_Text tBer);
            CreateTaskbarTab(root.transform, "Tab_Koleksi", 0.275f, "Koleksi", sprKolDef, new Vector2(28f, 26f), out Button bKol, out Image iKol, out TMP_Text tKol);
            CreateTaskbarTab(root.transform, "Tab_Panduan", 0.72f, "Panduan", sprPanDef, new Vector2(28f, 22f), out Button bPan, out Image iPan, out TMP_Text tPan);
            CreateTaskbarTab(root.transform, "Tab_Credit", 0.895f, "Credit", sprCreDef, new Vector2(26f, 23f), out Button bCre, out Image iCre, out TMP_Text tCre);

            // Red Notification Badge on Koleksi tab
            GameObject badgeGo = CreateSpriteImage("Badge_Notif_Red", iKol.transform, "00_Shared/Taskbar/Badge_Notif_Red.png", true);
            SetTopRightRect(badgeGo.GetComponent<RectTransform>(), -5f, -5f, 16f, 16f);
            GameObject badgeTxt = CreateText("Badge_Text", badgeGo.transform, "1", 9, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            StretchFull(badgeTxt.GetComponent<RectTransform>());

            // Protruding Center Scan Button (65x65)
            Button btnScan = CreateMaskedSpriteButton("Btn_Scan_Center", root.transform, LoadSprite("00_Shared/Taskbar/Btn_Scan_Center.png"), "00_Shared/Shapes/Mask_Circle.png", true, out RectTransform scRt, out _);
            scRt.anchorMin = new Vector2(0.5f, 0f);
            scRt.anchorMax = new Vector2(0.5f, 0f);
            scRt.pivot = new Vector2(0.5f, 0f);
            scRt.anchoredPosition = new Vector2(0f, 18f);
            scRt.sizeDelta = new Vector2(65f, 65f);

            ctrl.Configure(
                bBer, iBer, tBer, sprBerDef, sprBerAct,
                bKol, iKol, tKol, sprKolDef, sprKolAct,
                btnScan,
                bPan, iPan, tPan, sprPanDef, sprPanAct,
                bCre, iCre, tCre, sprCreDef, sprCreAct,
                badgeGo, badgeTxt.GetComponent<TMP_Text>());

            return ctrl;
        }

        private static void CreateTaskbarTab(
            Transform parent,
            string name,
            float xAnchor,
            string labelText,
            Sprite initialSprite,
            Vector2 iconSize,
            out Button button,
            out Image icon,
            out TMP_Text label)
        {
            GameObject tabGo = CreateButtonContainer(name, parent, Color.clear).gameObject;
            RectTransform rt = tabGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(xAnchor, 0f);
            rt.anchorMax = new Vector2(xAnchor, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 6f);
            rt.sizeDelta = new Vector2(64f, 60f);

            button = tabGo.GetComponent<Button>();

            GameObject iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(tabGo.transform, false);
            RectTransform icRt = iconGo.GetComponent<RectTransform>();
            icRt.anchorMin = new Vector2(0.5f, 1f);
            icRt.anchorMax = new Vector2(0.5f, 1f);
            icRt.pivot = new Vector2(0.5f, 1f);
            icRt.anchoredPosition = new Vector2(0f, -8f);
            icRt.sizeDelta = iconSize;

            icon = iconGo.GetComponent<Image>();
            icon.sprite = initialSprite;
            icon.preserveAspect = true;

            GameObject lblGo = CreateText("Label", tabGo.transform, labelText, 10, FontStyles.Bold, MutedGrey, TextAlignmentOptions.Center);
            RectTransform lbRt = lblGo.GetComponent<RectTransform>();
            lbRt.anchorMin = new Vector2(0f, 0f);
            lbRt.anchorMax = new Vector2(1f, 0f);
            lbRt.pivot = new Vector2(0.5f, 0f);
            lbRt.anchoredPosition = new Vector2(0f, 4f);
            lbRt.sizeDelta = new Vector2(0f, 16f);
            label = lblGo.GetComponent<TMP_Text>();
        }

        // ------------------------------------------------------------------
        // 3D AR PREVIEW STAGE (DEDICATED RENDER TEXTURE)
        // ------------------------------------------------------------------
        private static void BuildARPreviewStage(
            RenderTexture targetRt,
            out Transform spinRoot,
            out GameObject senjataModel,
            out GameObject batikModel,
            out GameObject rumahModel)
        {
            Shader shader = Shader.Find("Standard") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Diffuse");
            Material matWood = CreateOrLoadMaterial("Mat_WoodDark.mat", shader, new Color32(0x5B, 0x24, 0x17, 0xFF), 0.1f, 0.35f);
            Material matGold = CreateOrLoadMaterial("Mat_GoldAccent.mat", shader, GoldAccent, 0.75f, 0.75f);
            Material matSteel = CreateOrLoadMaterial("Mat_SteelBlade.mat", shader, new Color32(0x6D, 0x72, 0x78, 0xFF), 0.85f, 0.72f);
            Material matBatik = CreateOrLoadMaterial("Mat_BatikIndigo.mat", shader, new Color32(0x1E, 0x4E, 0x79, 0xFF), 0.05f, 0.45f);
            Material matCream = CreateOrLoadMaterial("Mat_CreamWall.mat", shader, WarmSurface, 0.0f, 0.2f);
            Material matRoof = CreateOrLoadMaterial("Mat_RoofTerracotta.mat", shader, Terracotta, 0.1f, 0.35f);

            GameObject stageRoot = new GameObject("ARPreviewStageRoot");
            stageRoot.transform.position = new Vector3(0f, -200f, 0f);

            GameObject lightGo = new GameObject("StageDirectionalLight");
            lightGo.transform.SetParent(stageRoot.transform, false);
            lightGo.transform.rotation = Quaternion.Euler(35f, -35f, 0f);
            Light dirLight = lightGo.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.intensity = 1.25f;
            dirLight.color = new Color(1f, 0.96f, 0.90f);

            GameObject camGo = new GameObject("ARPreviewCamera");
            camGo.transform.SetParent(stageRoot.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 0.95f, -3.4f);
            camGo.transform.localRotation = Quaternion.Euler(10f, 0f, 0f);
            Camera stageCam = camGo.AddComponent<Camera>();
            stageCam.clearFlags = CameraClearFlags.SolidColor;
            stageCam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            stageCam.cullingMask = 1 << 0;
            stageCam.fieldOfView = 34f;
            stageCam.targetTexture = targetRt;

            GameObject spinGo = new GameObject("ModelSpinRoot");
            spinGo.transform.SetParent(stageRoot.transform, false);
            spinRoot = spinGo.transform;

            // Pedestal Base
            CreatePrimitivePart("PedestalBase", spinRoot, PrimitiveType.Cylinder, new Vector3(0f, -0.45f, 0f), new Vector3(1.1f, 0.08f, 1.1f), Vector3.zero, matWood);
            CreatePrimitivePart("PedestalTrim", spinRoot, PrimitiveType.Cylinder, new Vector3(0f, -0.36f, 0f), new Vector3(0.95f, 0.03f, 0.95f), Vector3.zero, matGold);

            // Placeholder 1: Stylized Senjata (Kujang)
            senjataModel = new GameObject("Placeholder_Senjata");
            senjataModel.transform.SetParent(spinRoot, false);
            CreatePrimitivePart("KujangHilt", senjataModel.transform, PrimitiveType.Cylinder, new Vector3(0f, -0.10f, 0f), new Vector3(0.11f, 0.22f, 0.11f), Vector3.zero, matWood);
            CreatePrimitivePart("KujangCollar", senjataModel.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.10f, 0f), new Vector3(0.16f, 0.04f, 0.16f), Vector3.zero, matGold);
            CreatePrimitivePart("KujangLowerBlade", senjataModel.transform, PrimitiveType.Cube, new Vector3(-0.04f, 0.36f, 0f), new Vector3(0.18f, 0.48f, 0.04f), new Vector3(0f, 0f, 14f), matSteel);
            CreatePrimitivePart("KujangUpperCurve", senjataModel.transform, PrimitiveType.Cube, new Vector3(0.06f, 0.72f, 0f), new Vector3(0.13f, 0.44f, 0.035f), new Vector3(0f, 0f, -22f), matSteel);
            CreatePrimitivePart("KujangMataEye", senjataModel.transform, PrimitiveType.Sphere, new Vector3(-0.03f, 0.42f, 0f), new Vector3(0.07f, 0.07f, 0.07f), Vector3.zero, matGold);

            // Placeholder 2: Stylized Batik Frame
            batikModel = new GameObject("Placeholder_Batik");
            batikModel.transform.SetParent(spinRoot, false);
            CreatePrimitivePart("BatikFrame", batikModel.transform, PrimitiveType.Cube, new Vector3(0f, 0.35f, 0f), new Vector3(0.92f, 1.15f, 0.06f), new Vector3(-8f, 0f, 0f), matWood);
            CreatePrimitivePart("BatikGoldTrim", batikModel.transform, PrimitiveType.Cube, new Vector3(0f, 0.35f, -0.02f), new Vector3(0.84f, 1.06f, 0.05f), new Vector3(-8f, 0f, 0f), matGold);
            CreatePrimitivePart("BatikCloth", batikModel.transform, PrimitiveType.Cube, new Vector3(0f, 0.35f, -0.04f), new Vector3(0.76f, 0.96f, 0.04f), new Vector3(-8f, 0f, 0f), matBatik);
            CreatePrimitivePart("BatikEmblem", batikModel.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.35f, -0.06f), new Vector3(0.32f, 0.02f, 0.32f), new Vector3(82f, 0f, 0f), matGold);

            // Placeholder 3: Stylized Rumah Adat (Stilt House)
            rumahModel = new GameObject("Placeholder_RumahAdat");
            rumahModel.transform.SetParent(spinRoot, false);
            CreatePrimitivePart("HouseStilts", rumahModel.transform, PrimitiveType.Cube, new Vector3(0f, -0.22f, 0f), new Vector3(0.78f, 0.20f, 0.62f), Vector3.zero, matWood);
            CreatePrimitivePart("HouseBody", rumahModel.transform, PrimitiveType.Cube, new Vector3(0f, 0.06f, 0f), new Vector3(0.82f, 0.38f, 0.64f), Vector3.zero, matCream);
            CreatePrimitivePart("RoofLeft", rumahModel.transform, PrimitiveType.Cube, new Vector3(-0.26f, 0.42f, 0f), new Vector3(0.68f, 0.06f, 0.88f), new Vector3(0f, 0f, 32f), matRoof);
            CreatePrimitivePart("RoofRight", rumahModel.transform, PrimitiveType.Cube, new Vector3(0.26f, 0.42f, 0f), new Vector3(0.68f, 0.06f, 0.88f), new Vector3(0f, 0f, -32f), matRoof);
            CreatePrimitivePart("RoofRidge", rumahModel.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.58f, 0f), new Vector3(0.08f, 0.46f, 0.08f), new Vector3(90f, 0f, 0f), matGold);
        }

        private static void CreatePrimitivePart(
            string name,
            Transform parent,
            PrimitiveType type,
            Vector3 localPos,
            Vector3 localScale,
            Vector3 localEuler,
            Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            Renderer r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
        }

        // ------------------------------------------------------------------
        // ASSETS & HELPERS
        // ------------------------------------------------------------------
        private static void EnsureDirectories()
        {
            string[] dirs = { "Assets/Scenes", MaterialsDir, RenderTexturesDir, FontsDir };
            for (int i = 0; i < dirs.Length; i++)
            {
                if (!Directory.Exists(dirs[i]))
                {
                    Directory.CreateDirectory(dirs[i]);
                }
            }
        }

        private static void EnsureTmpResources()
        {
            if (File.Exists("Assets/TextMesh Pro/Resources/TMP Settings.asset"))
            {
                return;
            }

            string fullPkg = Path.GetFullPath("Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage");
            if (!File.Exists(fullPkg))
            {
                string editorFallback = Path.Combine(
                    EditorApplication.applicationContentsPath,
                    "Resources/PackageManager/BuiltInPackages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage");
                if (File.Exists(editorFallback)) fullPkg = editorFallback;
            }

            if (File.Exists(fullPkg))
            {
                AssetDatabase.ImportPackage(fullPkg, false);
                Debug.Log("[NyawangUISceneBuilder] Imported TMP Essential Resources.");
            }
        }

        private static TMP_FontAsset ResolveTmpFont()
        {
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            if (font != null) return font;

            TMP_Settings settings = Resources.Load<TMP_Settings>("TMP Settings");
            if (settings != null && TMP_Settings.defaultFontAsset != null)
            {
                return TMP_Settings.defaultFontAsset;
            }

            string fallbackPath = FontsDir + "/FallbackRuntimeSDF.asset";
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fallbackPath);
            if (font != null) return font;

            Font legacyFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (legacyFont != null)
            {
                TMP_FontAsset generated = TMP_FontAsset.CreateFontAsset(legacyFont);
                AssetDatabase.CreateAsset(generated, fallbackPath);
                return generated;
            }
            return null;
        }

        private static Sprite TryLoadBuiltinUISprite()
        {
            try
            {
                return AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            }
            catch
            {
                return null;
            }
        }

        private static RenderTexture CreateOrLoadRenderTexture()
        {
            string rtPath = RenderTexturesDir + "/ARStageRT.renderTexture";
            RenderTexture existing = AssetDatabase.LoadAssetAtPath<RenderTexture>(rtPath);
            if (existing != null) return existing;

            RenderTexture rt = new RenderTexture(720, 960, 24, RenderTextureFormat.ARGB32)
            {
                name = "ARStageRT",
                antiAliasing = 4
            };
            AssetDatabase.CreateAsset(rt, rtPath);
            return rt;
        }

        private static Material CreateOrLoadMaterial(string fileName, Shader shader, Color color, float metallic, float smoothness)
        {
            string matPath = MaterialsDir + "/" + fileName;
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat != null) return mat;

            mat = new Material(shader)
            {
                color = color
            };
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            AssetDatabase.CreateAsset(mat, matPath);
            return mat;
        }

        private static Sprite LoadSprite(string relativePath)
        {
            if (string.IsNullOrEmpty(relativePath)) return null;
            string fullPath = SpriteRoot + relativePath;
            Sprite spr = AssetDatabase.LoadAssetAtPath<Sprite>(fullPath);
            if (spr == null)
            {
                Debug.LogWarning("[NyawangUISceneBuilder] Missing Sprite at " + fullPath);
            }
            return spr;
        }

        private static GameObject CreatePanel(string name, Transform parent, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            Image img = go.GetComponent<Image>();
            img.color = color;
            return go;
        }

        private static GameObject CreateRoundedPanel(string name, Transform parent, Color color)
        {
            GameObject go = CreatePanel(name, parent, color);
            Image img = go.GetComponent<Image>();
            if (_uiSprite != null)
            {
                img.sprite = _uiSprite;
                img.type = Image.Type.Sliced;
            }
            return go;
        }

        private static GameObject CreateSpriteImage(string name, Transform parent, string relPath, bool preserveAspect)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            Image img = go.GetComponent<Image>();
            img.sprite = LoadSprite(relPath);
            img.preserveAspect = preserveAspect;
            return go;
        }

        private static GameObject CreateMaskedSpriteImage(string name, Transform parent, string spriteRelPath, string maskRelPath, bool preserveAspect, out GameObject wrapperGo)
        {
            wrapperGo = new GameObject(name + "_Mask", typeof(RectTransform), typeof(Image), typeof(Mask));
            wrapperGo.transform.SetParent(parent, false);
            Image maskImg = wrapperGo.GetComponent<Image>();
            maskImg.sprite = LoadSprite(maskRelPath);
            maskImg.raycastTarget = false;
            Mask mask = wrapperGo.GetComponent<Mask>();
            mask.showMaskGraphic = false;

            GameObject go = CreateSpriteImage(name, wrapperGo.transform, spriteRelPath, preserveAspect);
            go.GetComponent<Image>().raycastTarget = false;
            StretchFull(go.GetComponent<RectTransform>());
            return go;
        }

        private static Button CreateMaskedSpriteButton(string name, Transform parent, Sprite sprite, string maskRelPath, bool preserveAspect, out RectTransform wrapperRt, out Image visualImg)
        {
            GameObject wrapperGo = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Mask), typeof(Button));
            wrapperGo.transform.SetParent(parent, false);
            wrapperRt = wrapperGo.GetComponent<RectTransform>();

            Image maskImg = wrapperGo.GetComponent<Image>();
            maskImg.sprite = LoadSprite(maskRelPath);
            Mask mask = wrapperGo.GetComponent<Mask>();
            mask.showMaskGraphic = false;

            GameObject visualGo = new GameObject(name + "_Visual", typeof(RectTransform), typeof(Image));
            visualGo.transform.SetParent(wrapperGo.transform, false);
            StretchFull(visualGo.GetComponent<RectTransform>());
            visualImg = visualGo.GetComponent<Image>();
            visualImg.sprite = sprite;
            visualImg.preserveAspect = preserveAspect;
            visualImg.raycastTarget = false;

            Button btn = wrapperGo.GetComponent<Button>();
            btn.targetGraphic = visualImg;
            return btn;
        }

        private static Button CreateButtonContainer(string name, Transform parent, Color bgColor)
        {
            GameObject go = CreatePanel(name, parent, bgColor);
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();
            return btn;
        }

        private static Button CreateSpriteButton(string name, Transform parent, Sprite sprite, bool preserveAspect)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            Image img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = preserveAspect;
            Button btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            return btn;
        }

        private static Button CreateRoundedButton(string name, Transform parent, string labelText, float fontSize, Color textColor, Color bgColor)
        {
            GameObject go = CreateRoundedPanel(name, parent, bgColor);
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();
            GameObject txt = CreateText("Label", go.transform, labelText, fontSize, FontStyles.Bold, textColor, TextAlignmentOptions.Center);
            StretchFull(txt.GetComponent<RectTransform>());
            return btn;
        }

        private static GameObject CreateText(string name, Transform parent, string content, float fontSize, FontStyles style, Color color, TextAlignmentOptions align)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            if (_fontRegular != null) tmp.font = _fontRegular;
            tmp.text = content;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            return go;
        }

        private static GameObject CreateHorizontalRow(string name, Transform parent, int padLeft, int padRight, float height)
        {
            GameObject row = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup));
            row.transform.SetParent(parent, false);
            HorizontalLayoutGroup hlg = row.GetComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(padLeft, padRight, 0, 0);
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = false;
            AddLayoutElement(row, height);
            return row;
        }

        private static ScrollRect CreateVerticalScrollArea(string name, Transform parent, float topOffset, float bottomOffset, out RectTransform content)
        {
            GameObject scrollGo = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(ScrollRect));
            scrollGo.transform.SetParent(parent, false);
            RectTransform scRt = scrollGo.GetComponent<RectTransform>();
            scRt.anchorMin = Vector2.zero;
            scRt.anchorMax = Vector2.one;
            scRt.offsetMin = new Vector2(0f, bottomOffset);
            scRt.offsetMax = new Vector2(0f, -topOffset);
            scrollGo.GetComponent<Image>().color = Color.clear;

            GameObject viewportGo = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D));
            viewportGo.transform.SetParent(scrollGo.transform, false);
            StretchFull(viewportGo.GetComponent<RectTransform>());

            GameObject contentGo = new GameObject("Content", typeof(RectTransform));
            contentGo.transform.SetParent(viewportGo.transform, false);
            content = contentGo.GetComponent<RectTransform>();
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(0f, 0f);

            ScrollRect sr = scrollGo.GetComponent<ScrollRect>();
            sr.viewport = viewportGo.GetComponent<RectTransform>();
            sr.content = content;
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Elastic;
            sr.scrollSensitivity = 28f;
            return sr;
        }

        private static void AddLayoutElement(GameObject go, float preferredHeight, float preferredWidth = -1f)
        {
            LayoutElement le = go.AddComponent<LayoutElement>();
            le.preferredHeight = preferredHeight;
            if (preferredWidth >= 0f) le.preferredWidth = preferredWidth;
        }

        private static void AddFlexibleLayout(GameObject go, float flexWidth, float preferredHeight)
        {
            LayoutElement le = go.AddComponent<LayoutElement>();
            le.flexibleWidth = flexWidth;
            le.preferredHeight = preferredHeight;
        }

        private static void StretchFull(RectTransform rt, float left = 0f, float right = 0f, float top = 0f, float bottom = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        private static void SetTopLeftRect(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
        }

        private static void SetTopRightRect(RectTransform rt, float right, float y, float w, float h)
        {
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-right, -y);
            rt.sizeDelta = new Vector2(w, h);
        }

        private static void SetTopCenterRect(RectTransform rt, float xOffset, float y, float w, float h)
        {
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(xOffset, -y);
            rt.sizeDelta = new Vector2(w, h);
        }

        private static void SetBottomCenterRect(RectTransform rt, float xOffset, float bottom, float w, float h)
        {
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(xOffset, bottom);
            rt.sizeDelta = new Vector2(w, h);
        }

        private static void SetBottomLeftRect(RectTransform rt, float left, float bottom, float w, float h)
        {
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0f, 0f);
            rt.anchoredPosition = new Vector2(left, bottom);
            rt.sizeDelta = new Vector2(w, h);
        }

        private static void SetBottomRightRect(RectTransform rt, float right, float bottom, float w, float h)
        {
            rt.anchorMin = new Vector2(1f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(1f, 0f);
            rt.anchoredPosition = new Vector2(-right, bottom);
            rt.sizeDelta = new Vector2(w, h);
        }
    }
}

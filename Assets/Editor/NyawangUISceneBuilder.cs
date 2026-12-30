using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NyawangSunda.Data;
using NyawangSunda.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using Image = UnityEngine.UI.Image;
using Vuforia;
using Vuforia.EditorClasses;

namespace NyawangSunda.Editor
{
    public static class NyawangUISceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/MainApp.unity";
        private const string SpriteRoot = "Assets/UI/Sprites/";
        private const string MaterialsDir = "Assets/Materials";
        private const string RenderTexturesDir = "Assets/RenderTextures";
        private const string FontsDir = "Assets/UI/Fonts";

        private const string ShapeCircle = "00_Shared/Shapes/Shape_Circle.png";
        private const string ShapeRounded8 = "00_Shared/Shapes/Shape_Rounded8.png";
        private const string ShapeRounded10 = "00_Shared/Shapes/Shape_Rounded10.png";
        private const string ShapeRounded15 = "00_Shared/Shapes/Shape_Rounded15.png";
        private const string ShapeRounded20 = "00_Shared/Shapes/Shape_Rounded20.png";
        private const string ShapeCapsule = "00_Shared/Shapes/Shape_Capsule.png";
        private const string ShapeTopSheet30 = "00_Shared/Shapes/Shape_TopRoundedSheet30.png";
        private const string ShapeBottomBanner35 = "00_Shared/Shapes/Shape_BottomRoundedBanner35.png";
        private const string ShapeSoftShadow15 = "00_Shared/Shapes/Shape_SoftShadow15.png";
        private const string ShapeAmbientGlow = "00_Shared/Shapes/Shape_AmbientGlow.png";

        private static readonly Color CreamBg = new Color32(0xF7, 0xF0, 0xE7, 0xFF);
        private static readonly Color WarmSurface = new Color32(0xF5, 0xEB, 0xE1, 0xFF);
        private static readonly Color SheetBg = new Color32(0xF0, 0xEA, 0xE2, 0xFF);
        private static readonly Color Terracotta = new Color32(0xA4, 0x42, 0x2A, 0xFF);
        private static readonly Color DeepMaroon = new Color32(0x60, 0x32, 0x32, 0xFF);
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
            ForceReimportShapeSprites();
            ForceReimportReplacementAssets();
            VirDesModelAutoImporter.SetupMaterialsAndRemapAll();
            EnsureHeroKujangRenderSprite();
            EnsureVuforiaConfiguration();

            _fontRegular = ResolveTmpFont();
            _uiSprite = TryLoadBuiltinUISprite();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. ARCamera (Vuforia-ready Main Camera; delayed init so camera opens only on CameraAR screen)
            GameObject camGo = new GameObject("ARCamera");
            camGo.tag = "MainCamera";
            Camera mainCam = camGo.AddComponent<Camera>();
            mainCam.clearFlags = CameraClearFlags.SolidColor;
            mainCam.backgroundColor = new Color32(0x1C, 0x14, 0x11, 0xFF);
            mainCam.cullingMask = 1 << 0;
            mainCam.nearClipPlane = 0.05f;
            mainCam.farClipPlane = 200f;
            camGo.AddComponent<AudioListener>();

            VuforiaBehaviour vuforiaBehaviour = camGo.AddComponent<VuforiaBehaviour>();
            vuforiaBehaviour.enabled = false;
            VuforiaARBridge arBridge = camGo.AddComponent<VuforiaARBridge>();

            GameObject targetsRoot = new GameObject("VuforiaTargetsRoot");
            arBridge.Configure(mainCam, vuforiaBehaviour, targetsRoot.transform);

            // 2. EventSystem
            GameObject esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<StandaloneInputModule>();

            // 3. 3D Preview Stage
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

            // 4-panel outer backdrop leaves PhoneViewport center open so ARCamera shows directly inside PhoneViewport
            GameObject desktopBackdrop = new GameObject("DesktopOuterBackdrop", typeof(RectTransform));
            desktopBackdrop.transform.SetParent(canvasGo.transform, false);
            StretchFull(desktopBackdrop.GetComponent<RectTransform>());

            Color outerColor = new Color32(0x14, 0x0F, 0x0D, 0xFF);
            GameObject bdLeft = CreatePanel("BackdropLeft", desktopBackdrop.transform, outerColor);
            GameObject bdRight = CreatePanel("BackdropRight", desktopBackdrop.transform, outerColor);
            GameObject bdTop = CreatePanel("BackdropTop", desktopBackdrop.transform, outerColor);
            GameObject bdBottom = CreatePanel("BackdropBottom", desktopBackdrop.transform, outerColor);
            bdLeft.GetComponent<Image>().raycastTarget = true;
            bdRight.GetComponent<Image>().raycastTarget = true;
            bdTop.GetComponent<Image>().raycastTarget = true;
            bdBottom.GetComponent<Image>().raycastTarget = true;

            GameObject hintOutside = CreateText("DesktopHint", bdLeft.transform, "Nyawang Sunda AR\nMode Potret HP (412×917)", 11, FontStyles.Normal, new Color(1f, 1f, 1f, 0.30f), TextAlignmentOptions.BottomLeft);
            RectTransform hintRt = hintOutside.GetComponent<RectTransform>();
            hintRt.anchorMin = new Vector2(0f, 0f);
            hintRt.anchorMax = new Vector2(1f, 0f);
            hintRt.pivot = new Vector2(0f, 0f);
            hintRt.anchoredPosition = new Vector2(14f, 14f);
            hintRt.sizeDelta = new Vector2(-28f, 36f);

            GameObject phoneBorder = new GameObject("PhoneFrameBorder", typeof(RectTransform));
            phoneBorder.transform.SetParent(canvasGo.transform, false);
            Color borderCol = new Color32(0x3D, 0x30, 0x2B, 0xFF);
            GameObject pfLeft = CreatePanel("BorderLeft", phoneBorder.transform, borderCol);
            RectTransform pfLRt = pfLeft.GetComponent<RectTransform>();
            pfLRt.anchorMin = new Vector2(0f, 0f); pfLRt.anchorMax = new Vector2(0f, 1f);
            pfLRt.pivot = new Vector2(0f, 0.5f); pfLRt.anchoredPosition = Vector2.zero; pfLRt.sizeDelta = new Vector2(4f, 0f);
            pfLeft.GetComponent<Image>().raycastTarget = false;

            GameObject pfRight = CreatePanel("BorderRight", phoneBorder.transform, borderCol);
            RectTransform pfRRt = pfRight.GetComponent<RectTransform>();
            pfRRt.anchorMin = new Vector2(1f, 0f); pfRRt.anchorMax = new Vector2(1f, 1f);
            pfRRt.pivot = new Vector2(1f, 0.5f); pfRRt.anchoredPosition = Vector2.zero; pfRRt.sizeDelta = new Vector2(4f, 0f);
            pfRight.GetComponent<Image>().raycastTarget = false;

            GameObject pfTop = CreatePanel("BorderTop", phoneBorder.transform, borderCol);
            RectTransform pfTRt = pfTop.GetComponent<RectTransform>();
            pfTRt.anchorMin = new Vector2(0f, 1f); pfTRt.anchorMax = new Vector2(1f, 1f);
            pfTRt.pivot = new Vector2(0.5f, 1f); pfTRt.anchoredPosition = Vector2.zero; pfTRt.sizeDelta = new Vector2(0f, 4f);
            pfTop.GetComponent<Image>().raycastTarget = false;

            GameObject pfBottom = CreatePanel("BorderBottom", phoneBorder.transform, borderCol);
            RectTransform pfBRt = pfBottom.GetComponent<RectTransform>();
            pfBRt.anchorMin = new Vector2(0f, 0f); pfBRt.anchorMax = new Vector2(1f, 0f);
            pfBRt.pivot = new Vector2(0.5f, 0f); pfBRt.anchoredPosition = Vector2.zero; pfBRt.sizeDelta = new Vector2(0f, 4f);
            pfBottom.GetComponent<Image>().raycastTarget = false;

            GameObject phoneViewport = new GameObject("PhoneViewport", typeof(RectTransform), typeof(RectMask2D));
            phoneViewport.transform.SetParent(canvasGo.transform, false);
            RectTransform viewportRt = phoneViewport.GetComponent<RectTransform>();
            viewportRt.anchorMin = new Vector2(0.5f, 0.5f);
            viewportRt.anchorMax = new Vector2(0.5f, 0.5f);
            viewportRt.pivot = new Vector2(0.5f, 0.5f);
            viewportRt.anchoredPosition = Vector2.zero;
            viewportRt.sizeDelta = new Vector2(412f, 917f);

            ResponsiveViewportFitter viewportFitter = canvasGo.AddComponent<ResponsiveViewportFitter>();
            viewportFitter.Configure(viewportRt, desktopBackdrop);
            viewportFitter.ConfigureFramePanels(
                bdLeft.GetComponent<RectTransform>(),
                bdRight.GetComponent<RectTransform>(),
                bdTop.GetComponent<RectTransform>(),
                bdBottom.GetComponent<RectTransform>(),
                phoneBorder.GetComponent<RectTransform>());

            // 5. Build Screens
            SplashScreenController splashCtrl = BuildSplashScreen(phoneViewport.transform);
            HomeScreenController homeCtrl = BuildHomeScreen(phoneViewport.transform, out RectTransform homeKoleksiCardRt, out RectTransform homeCaraPakaiCardRt);
            CatalogScreenController catalogCtrl = BuildCatalogScreen(phoneViewport.transform);
            CameraARController cameraCtrl = BuildCameraARScreen(
                phoneViewport.transform,
                arBridge,
                viewportFitter,
                stageRt,
                out RectTransform camShutterRt,
                out RawImage liveOverlayRaw,
                out GameObject liveCardBar,
                out TMP_Text liveCardTitleTxt,
                out Button liveCardDetailBtn,
                out Button liveCardCloseBtn);
            ARResultController resultCtrl = BuildARResultScreen(phoneViewport.transform, stageRt, modelSpinRoot, senjataModel, batikModel, rumahModel, out RectTransform arBackRt);
            Camera stageCam = modelSpinRoot.parent != null ? modelSpinRoot.parent.GetComponentInChildren<Camera>(true) : null;
            resultCtrl.ConfigurePedestal(
                null,
                null,
                stageCam,
                modelSpinRoot.Find("ARSummonRing")?.gameObject);
            cameraCtrl.ConfigureLiveAROverlay(liveOverlayRaw, resultCtrl, liveCardBar, liveCardTitleTxt, liveCardDetailBtn, liveCardCloseBtn);
            CreditScreenController creditCtrl = BuildCreditScreen(phoneViewport.transform);

            // 6. Overlays & Taskbar
            CaraPakaiModalController caraPakaiCtrl = BuildCaraPakaiModal(phoneViewport.transform);
            TaskbarController taskbarCtrl = BuildTaskbar(phoneViewport.transform, out RectTransform scanCenterRt);
            TutorialOverlayController tutorialCtrl = BuildTutorialOverlay(
                phoneViewport.transform,
                scanCenterRt,
                camShutterRt,
                arBackRt,
                homeKoleksiCardRt,
                homeCaraPakaiCardRt);

            // Layer order: Screens < CaraPakaiModal < Shared_Taskbar < TutorialOverlay
            int taskbarIndex = taskbarCtrl.transform.GetSiblingIndex();
            caraPakaiCtrl.transform.SetSiblingIndex(taskbarIndex);
            tutorialCtrl.transform.SetAsLastSibling();

            // 7. Coordinator
            GameObject appRoot = new GameObject("NyawangAppController");
            CollectionProgressService progressService = appRoot.AddComponent<CollectionProgressService>();
            NyawangUIManager uiManager = appRoot.AddComponent<NyawangUIManager>();

            List<CulturalItemData> items = BuildCulturalItemList();
            catalogCtrl.SetData(items, _ => false);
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
            Debug.Log("[NyawangUISceneBuilder] Rebuilt MainApp scene with " + items.Count + " cultural items.");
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
                    unlockedSprite = LoadSprite(seed.UnlockedSpriteRelativePath),
                    modelPrefab = string.IsNullOrEmpty(seed.ModelAssetPath) ? null : AssetDatabase.LoadAssetAtPath<GameObject>(seed.ModelAssetPath),
                    animationClip = string.IsNullOrEmpty(seed.ModelAssetPath) ? null : LoadPrimaryAnimationClip(seed.ModelAssetPath),
                    markerTexture = string.IsNullOrEmpty(seed.MarkerAssetPath) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(seed.MarkerAssetPath),
                    detailTexture = string.IsNullOrEmpty(seed.DetailTextureAssetPath) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(seed.DetailTextureAssetPath)
                });
            }
            return list;
        }

        private static AnimationClip LoadPrimaryAnimationClip(string modelAssetPath)
        {
            if (string.IsNullOrEmpty(modelAssetPath))
            {
                return null;
            }
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(modelAssetPath);
            for (int i = 0; i < assets.Length; i++)
            {
                if (assets[i] is AnimationClip clip &&
                    !string.IsNullOrEmpty(clip.name) &&
                    !clip.name.StartsWith("__preview__", StringComparison.OrdinalIgnoreCase))
                {
                    return clip;
                }
            }
            return null;
        }

        // ------------------------------------------------------------------
        // SCREEN 1: SPLASH / LOADING (Figma nodes 96:148 & 136:241)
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
            RectTransform emblemRt = emblem.GetComponent<RectTransform>();
            SetTopCenterRect(emblemRt, 0f, 148f, 305f, 215f);

            GameObject badge = CreateSpriteImage("Badge_AR", root.transform, "01_Splash/Badge_AugmentedReality.png", true);
            RectTransform badgeRt = badge.GetComponent<RectTransform>();
            SetTopCenterRect(badgeRt, 0f, 417f, 182f, 17f);

            GameObject logoText = CreateSpriteImage("Logo_Text", root.transform, "01_Splash/Logo_NyawangSunda_Text.png", true);
            RectTransform logoTextRt = logoText.GetComponent<RectTransform>();
            SetTopCenterRect(logoTextRt, 0f, 434f, 331f, 49f);

            GameObject tagline = CreateText(
                "Splash_Tagline",
                root.transform,
                "Jelajahi Budaya Sunda dalam\nAugmented Reality",
                12,
                FontStyles.Normal,
                new Color32(0x4E, 0x4E, 0x4E, 0xFF),
                TextAlignmentOptions.Center);
            RectTransform taglineRt = tagline.GetComponent<RectTransform>();
            tagline.GetComponent<TMP_Text>().textWrappingMode = TextWrappingModes.Normal;
            SetTopCenterRect(taglineRt, 0f, 486f, 220f, 36f);

            Sprite[] frames =
            {
                LoadSprite("00_Shared/Loading/Loading_Spinner_01.png"),
                LoadSprite("00_Shared/Loading/Loading_Spinner_02.png"),
                LoadSprite("00_Shared/Loading/Loading_Spinner_03.png"),
                LoadSprite("00_Shared/Loading/Loading_Spinner_04.png"),
                LoadSprite("00_Shared/Loading/Loading_Spinner_05.png")
            };

            GameObject spinnerTrackGo = CreateSpriteImage("Loading_Spinner_Track", root.transform, "00_Shared/Loading/Loading_Spinner_05.png", true);
            RectTransform spinnerTrackRt = spinnerTrackGo.GetComponent<RectTransform>();
            spinnerTrackRt.anchorMin = new Vector2(0.5f, 1f);
            spinnerTrackRt.anchorMax = new Vector2(0.5f, 1f);
            spinnerTrackRt.pivot = new Vector2(0.5f, 0.5f);
            spinnerTrackRt.anchoredPosition = new Vector2(0f, -637f);
            spinnerTrackRt.sizeDelta = new Vector2(35f, 35f);
            Image spinnerTrackImg = spinnerTrackGo.GetComponent<Image>();
            spinnerTrackImg.raycastTarget = false;
            spinnerTrackImg.color = new Color(1f, 1f, 1f, 0f);
            spinnerTrackGo.SetActive(false);

            GameObject spinnerGo = CreateSpriteImage("Loading_Spinner", root.transform, "00_Shared/Loading/Loading_Spinner_05.png", true);
            RectTransform spinnerRt = spinnerGo.GetComponent<RectTransform>();
            spinnerRt.anchorMin = new Vector2(0.5f, 1f);
            spinnerRt.anchorMax = new Vector2(0.5f, 1f);
            spinnerRt.pivot = new Vector2(0.5f, 0.5f);
            spinnerRt.anchoredPosition = new Vector2(0f, -637f);
            spinnerRt.sizeDelta = new Vector2(35f, 35f);
            Image spinnerImg = spinnerGo.GetComponent<Image>();
            spinnerImg.type = Image.Type.Filled;
            spinnerImg.fillMethod = Image.FillMethod.Radial360;
            spinnerImg.fillOrigin = (int)Image.Origin360.Top;
            spinnerImg.fillClockwise = true;
            spinnerImg.fillAmount = 0f;
            spinnerImg.raycastTarget = false;
            spinnerImg.color = new Color(1f, 1f, 1f, 0f);
            spinnerGo.SetActive(false);

            Sprite sprEnterDef = LoadSprite("01_Splash/Btn_MasukBeranda_Default.png");
            Sprite sprEnterHov = LoadSprite("01_Splash/Btn_MasukBeranda_Hover.png");
            Button enterBtn = CreateSpriteButton("Btn_MasukBeranda", root.transform, sprEnterDef, true);
            SetTopCenterRect(enterBtn.GetComponent<RectTransform>(), 0f, 699f, 206f, 37f);
            enterBtn.transition = Selectable.Transition.None;
            enterBtn.gameObject.AddComponent<NyawangButtonFeedback>().Configure(1.03f, 0.95f, enterBtn.GetComponent<Image>(), sprEnterDef, sprEnterHov);

            GameObject footer = CreateText(
                "FooterVersion",
                root.transform,
                "Version 1.0",
                12,
                FontStyles.Normal,
                new Color32(0x43, 0x43, 0x43, 0xFF),
                TextAlignmentOptions.Center);
            SetTopCenterRect(footer.GetComponent<RectTransform>(), 0f, 746f, 160f, 20f);

            ctrl.Configure(spinnerImg, frames, enterBtn);
            ctrl.ConfigureTrack(spinnerTrackImg);
            ctrl.ConfigureEntranceTargets(emblemRt, badgeRt, logoTextRt, taglineRt, ornRt);
            return ctrl;
        }

        // ------------------------------------------------------------------
        // SCREEN 2: HOME (Figma node 136:275)
        // ------------------------------------------------------------------
        private static HomeScreenController BuildHomeScreen(
            Transform parent,
            out RectTransform koleksiCardRt,
            out RectTransform caraPakaiCardRt)
        {
            GameObject root = CreatePanel("Screen_Home", parent, CreamBg);
            StretchFull(root.GetComponent<RectTransform>());
            HomeScreenController ctrl = root.AddComponent<HomeScreenController>();

            ScrollRect scroll = CreateVerticalScrollArea("HomeScroll", root.transform, 0f, 71f, out RectTransform content);
            content.sizeDelta = new Vector2(0f, 828f);

            // Ornamen watermark across lower cream area (top=550..828 & behind menu)
            GameObject ornTop = CreateSpriteImage("BG_Ornamen_1", content, "00_Shared/Ornaments/BG_Ornamen_Sunda.png", true);
            SetTopCenterRect(ornTop.GetComponent<RectTransform>(), 0f, 540f, 412f, 312f);
            ornTop.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.85f);

            // --- Hero Banner (412 x 278, bottom rounded 35px) ---
            GameObject heroGo = CreateSpriteImage("HeroBanner", content, "02_Home/Banner/Hero_Banner_BG.png", false);
            RectTransform heroRt = heroGo.GetComponent<RectTransform>();
            heroRt.anchorMin = new Vector2(0f, 1f);
            heroRt.anchorMax = new Vector2(1f, 1f);
            heroRt.pivot = new Vector2(0.5f, 1f);
            heroRt.anchoredPosition = Vector2.zero;
            heroRt.sizeDelta = new Vector2(0f, 278f);

            GameObject heroKujang = CreateSpriteImage("Hero_Kujang_Visual", heroGo.transform, "02_Home/Banner/Hero_Kujang_Visual.png", true);
            heroKujang.GetComponent<Image>().raycastTarget = false;
            SetTopRightRect(heroKujang.GetComponent<RectTransform>(), 8f, 62f, 150f, 202f);

            GameObject heroTitle = CreateText("HeroTitle", heroGo.transform, "Wilujeng Sumping", 24, FontStyles.Bold, DeepMaroon, TextAlignmentOptions.Left);
            SetTopLeftRect(heroTitle.GetComponent<RectTransform>(), 19f, 52f, 232f, 32f);

            Button tutorialBtn = CreateShapeButton("Btn_Tutorial", heroGo.transform, ShapeRounded8, "Tutorial", 10, DeepMaroon, new Color(1f, 1f, 1f, 0.78f));
            SetTopRightRect(tutorialBtn.GetComponent<RectTransform>(), 17f, 30f, 72f, 22f);

            GameObject heroLead = CreateText("HeroLead", heroGo.transform, "Discover Sundanese culture through AR cards", 17, FontStyles.Bold, Color.black, TextAlignmentOptions.TopLeft);
            heroLead.GetComponent<TMP_Text>().textWrappingMode = TextWrappingModes.Normal;
            SetTopLeftRect(heroLead.GetComponent<RectTransform>(), 19f, 88f, 236f, 44f);

            GameObject heroSub = CreateText(
                "HeroSubtitle",
                heroGo.transform,
                "Scan kartu budaya fisik untuk melihat pusaka Kujang, motif Batik & arsitektur Rumah Adat dalam proyek 3D interaktif",
                11.5f,
                FontStyles.Normal,
                new Color32(0x0F, 0x0F, 0x0F, 0xFF),
                TextAlignmentOptions.TopLeft);
            heroSub.GetComponent<TMP_Text>().textWrappingMode = TextWrappingModes.Normal;
            SetTopLeftRect(heroSub.GetComponent<RectTransform>(), 19f, 136f, 224f, 56f);

            GameObject pill1 = CreateShapePanel("Pill_Koleksi", heroGo.transform, ShapeRounded8, new Color(1f, 1f, 1f, 0.74f));
            SetTopLeftRect(pill1.GetComponent<RectTransform>(), 19f, 200f, 126f, 23f);
            GameObject pill1Txt = CreateText("Text", pill1.transform, "12 Koleksi Budaya", 11, FontStyles.Bold, DeepMaroon, TextAlignmentOptions.Center);
            StretchFull(pill1Txt.GetComponent<RectTransform>());

            GameObject pill2 = CreateShapePanel("Pill_3D", heroGo.transform, ShapeRounded8, new Color(1f, 1f, 1f, 0.74f));
            SetTopLeftRect(pill2.GetComponent<RectTransform>(), 19f, 229f, 88f, 23f);
            GameObject pill2Txt = CreateText("Text", pill2.transform, "3D Realtime", 11, FontStyles.Bold, DeepMaroon, TextAlignmentOptions.Center);
            StretchFull(pill2Txt.GetComponent<RectTransform>());

            GameObject pill3 = CreateShapePanel("Pill_AR", heroGo.transform, ShapeRounded8, new Color(1f, 1f, 1f, 0.74f));
            SetTopLeftRect(pill3.GetComponent<RectTransform>(), 114f, 229f, 74f, 23f);
            GameObject pill3Txt = CreateText("Text", pill3.transform, "AR Card", 11, FontStyles.Bold, DeepMaroon, TextAlignmentOptions.Center);
            StretchFull(pill3Txt.GetComponent<RectTransform>());

            // --- CTA Card: Mulai Scan Kartu AR (top=296, w=378, h=137) ---
            GameObject ctaShadow = CreateShapePanel("CTA_Shadow", content, ShapeSoftShadow15, new Color(1f, 1f, 1f, 0.55f));
            SetTopCenterRect(ctaShadow.GetComponent<RectTransform>(), 0f, 288f, 396f, 156f);

            Button btnMulaiScan = CreateSpriteButton("Card_CTA_MulaiScan", content, LoadSprite("02_Home/MenuCards/Card_CTA_MulaiScan_BG.png"), false);
            RectTransform ctaRt = btnMulaiScan.GetComponent<RectTransform>();
            SetTopCenterRect(ctaRt, 0f, 296f, 378f, 137f);
            btnMulaiScan.gameObject.AddComponent<NyawangButtonFeedback>().Configure(1.015f, 0.96f);

            GameObject camIcon = CreateSpriteImage("Icon_Camera_CTA", btnMulaiScan.transform, "02_Home/MenuCards/Icon_Camera_CTA.png", true);
            SetTopLeftRect(camIcon.GetComponent<RectTransform>(), 16f, 42f, 50f, 50f);

            GameObject tagMain = CreateText("CTA_Badge", btnMulaiScan.transform, "FITUR UTAMA", 10.5f, FontStyles.Bold, new Color32(0xF4, 0xD8, 0x8A, 0xFF), TextAlignmentOptions.Left);
            SetTopLeftRect(tagMain.GetComponent<RectTransform>(), 80f, 20f, 140f, 15f);

            GameObject ctaTitle = CreateText("CTA_Title", btnMulaiScan.transform, "MULAI SCAN KARTU AR", 18, FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
            SetTopLeftRect(ctaTitle.GetComponent<RectTransform>(), 80f, 38f, 236f, 26f);

            GameObject ctaSub = CreateText("CTA_Subtitle", btnMulaiScan.transform, "Arahkan Kamera ke kartu fisik budaya", 11, FontStyles.Normal, new Color32(0xE8, 0xE2, 0xDC, 0xFF), TextAlignmentOptions.TopLeft);
            ctaSub.GetComponent<TMP_Text>().textWrappingMode = TextWrappingModes.Normal;
            SetTopLeftRect(ctaSub.GetComponent<RectTransform>(), 80f, 70f, 222f, 34f);

            GameObject ctaArrowCircle = CreateShapePanel("CTA_ArrowCircle", btnMulaiScan.transform, ShapeCircle, new Color32(0xFF, 0xFF, 0xFF, 0x45));
            ctaArrowCircle.GetComponent<Image>().raycastTarget = false;
            SetTopLeftRect(ctaArrowCircle.GetComponent<RectTransform>(), 325f, 53f, 31f, 31f);

            GameObject ctaChevron = CreateSpriteImage("Chevron", ctaArrowCircle.transform, "02_Home/MenuCards/Icon_Chevron_Right.png", true);
            ctaChevron.GetComponent<Image>().raycastTarget = false;
            RectTransform chevRt = ctaChevron.GetComponent<RectTransform>();
            chevRt.anchorMin = new Vector2(0.5f, 0.5f);
            chevRt.anchorMax = new Vector2(0.5f, 0.5f);
            chevRt.pivot = new Vector2(0.5f, 0.5f);
            chevRt.anchoredPosition = Vector2.zero;
            chevRt.sizeDelta = new Vector2(15f, 15f);
            ctaChevron.AddComponent<NyawangIdleMotion>().Configure(NyawangIdleMotion.MotionKind.HorizontalNudge, 1.2f, 3.2f);

            // --- Menu Cards Row (top=452, 182x129 each, gap=14px) ---
            GameObject menuRow = new GameObject("MenuCards_Row", typeof(RectTransform));
            menuRow.transform.SetParent(content, false);
            RectTransform menuRowRt = menuRow.GetComponent<RectTransform>();
            SetTopCenterRect(menuRowRt, 0f, 452f, 378f, 129f);

            GameObject btnKolWrap = new GameObject("Btn_Menu_Koleksi", typeof(RectTransform), typeof(Image), typeof(Button));
            btnKolWrap.transform.SetParent(menuRow.transform, false);
            koleksiCardRt = btnKolWrap.GetComponent<RectTransform>();
            SetTopLeftRect(koleksiCardRt, 0f, 0f, 182f, 129f);
            btnKolWrap.GetComponent<Image>().color = Color.clear;
            Button btnMenuKoleksi = btnKolWrap.GetComponent<Button>();
            btnKolWrap.AddComponent<NyawangButtonFeedback>().Configure(1.02f, 0.95f);

            GameObject kolVisual = CreateSpriteImage("Card_Menu_Koleksi", btnKolWrap.transform, "02_Home/MenuCards/Card_Menu_Koleksi.png", false);
            kolVisual.GetComponent<Image>().raycastTarget = false;
            RectTransform kvRt = kolVisual.GetComponent<RectTransform>();
            kvRt.anchorMin = new Vector2(0.5f, 0.5f);
            kvRt.anchorMax = new Vector2(0.5f, 0.5f);
            kvRt.pivot = new Vector2(0.5f, 0.5f);
            kvRt.anchoredPosition = new Vector2(0f, -4f);
            kvRt.sizeDelta = new Vector2(198f, 145f);

            GameObject btnCaraWrap = new GameObject("Btn_Menu_CaraPakai", typeof(RectTransform), typeof(Image), typeof(Button));
            btnCaraWrap.transform.SetParent(menuRow.transform, false);
            caraPakaiCardRt = btnCaraWrap.GetComponent<RectTransform>();
            SetTopRightRect(caraPakaiCardRt, 0f, 0f, 182f, 129f);
            btnCaraWrap.GetComponent<Image>().color = Color.clear;
            Button btnMenuCara = btnCaraWrap.GetComponent<Button>();
            btnCaraWrap.AddComponent<NyawangButtonFeedback>().Configure(1.02f, 0.95f);

            GameObject caraVisual = CreateSpriteImage("Card_Menu_CaraPakai", btnCaraWrap.transform, "02_Home/MenuCards/Card_Menu_CaraPakai.png", false);
            caraVisual.GetComponent<Image>().raycastTarget = false;
            RectTransform cvRt = caraVisual.GetComponent<RectTransform>();
            cvRt.anchorMin = new Vector2(0.5f, 0.5f);
            cvRt.anchorMax = new Vector2(0.5f, 0.5f);
            cvRt.pivot = new Vector2(0.5f, 0.5f);
            cvRt.anchoredPosition = new Vector2(0f, -4f);
            cvRt.sizeDelta = new Vector2(198f, 145f);

            // --- Sorotan Budaya Section (top=600 header, 626 card -> clear gap above Taskbar) ---
            GameObject sorotanSection = new GameObject("Sorotan_Section", typeof(RectTransform));
            sorotanSection.transform.SetParent(content, false);
            RectTransform sorotanSecRt = sorotanSection.GetComponent<RectTransform>();
            SetTopCenterRect(sorotanSecRt, 0f, 600f, 378f, 210f);

            GameObject star = CreateSpriteImage("Icon_Star_Sorotan", sorotanSection.transform, "02_Home/MenuCards/Icon_Star_Sorotan.png", true);
            SetTopLeftRect(star.GetComponent<RectTransform>(), 0f, 0f, 17f, 17f);

            GameObject sorotanHeaderTxt = CreateText("Lbl_Sorotan", sorotanSection.transform, "Sorotan Budaya", 14, FontStyles.Bold, new Color32(0x6C, 0x49, 0x49, 0xFF), TextAlignmentOptions.Left);
            SetTopLeftRect(sorotanHeaderTxt.GetComponent<RectTransform>(), 23f, 0f, 160f, 18f);

            Button btnLihatSemua = CreateButtonContainer("Btn_LihatSemua", sorotanSection.transform, Color.clear);
            SetTopRightRect(btnLihatSemua.GetComponent<RectTransform>(), 0f, 0f, 80f, 18f);
            GameObject lihatTxt = CreateText("Text", btnLihatSemua.transform, "Lihat Semua", 11, FontStyles.Bold, new Color32(0x9A, 0x39, 0x39, 0xFF), TextAlignmentOptions.Right);
            StretchFull(lihatTxt.GetComponent<RectTransform>());

            // Interactive Sorotan Card container (378x178 at y=27 relative to section -> 654)
            Button btnSorotan = CreateButtonContainer("Btn_SorotanCard", sorotanSection.transform, Color.clear);
            SetTopCenterRect(btnSorotan.GetComponent<RectTransform>(), 0f, 27f, 378f, 178f);
            btnSorotan.gameObject.AddComponent<NyawangButtonFeedback>().Configure(1.015f, 0.97f);

            // Locked Sorotan visual (394x194 centered with transparent drop shadow)
            GameObject sorotanLockedGo = CreateSpriteImage("Sorotan_Locked", btnSorotan.transform, "02_Home/Sorotan/Sorotan_Locked.png", false);
            RectTransform slRt = sorotanLockedGo.GetComponent<RectTransform>();
            slRt.anchorMin = new Vector2(0.5f, 0.5f);
            slRt.anchorMax = new Vector2(0.5f, 0.5f);
            slRt.pivot = new Vector2(0.5f, 0.5f);
            slRt.anchoredPosition = new Vector2(0f, -2f);
            slRt.sizeDelta = new Vector2(394f, 194f);
            sorotanLockedGo.GetComponent<Image>().raycastTarget = false;

            // Unlocked Sorotan Card (white 378x178 + soft shadow + Thumb + Title + Body)
            GameObject sorotanUnlockedGrp = new GameObject("Sorotan_Unlocked", typeof(RectTransform));
            sorotanUnlockedGrp.transform.SetParent(btnSorotan.transform, false);
            StretchFull(sorotanUnlockedGrp.GetComponent<RectTransform>());

            GameObject sorotanShadow = CreateShapePanel("Shadow", sorotanUnlockedGrp.transform, ShapeSoftShadow15, new Color(1f, 1f, 1f, 0.50f));
            StretchFull(sorotanShadow.GetComponent<RectTransform>(), -10f, -10f, -8f, -12f);

            GameObject sorotanBg = CreateShapePanel("BG", sorotanUnlockedGrp.transform, ShapeRounded15, Color.white);
            StretchFull(sorotanBg.GetComponent<RectTransform>());

            GameObject thumbGo = CreateSpriteImage("Thumb", sorotanUnlockedGrp.transform, "02_Home/Sorotan/Thumb_01_kujang.png", true);
            SetTopLeftRect(thumbGo.GetComponent<RectTransform>(), 14f, 18f, 98f, 142f);
            thumbGo.GetComponent<Image>().raycastTarget = false;

            GameObject uTitle = CreateText("Title", sorotanUnlockedGrp.transform, "Kujang", 16, FontStyles.Bold, new Color32(0x78, 0x42, 0x42, 0xFF), TextAlignmentOptions.Left);
            SetTopLeftRect(uTitle.GetComponent<RectTransform>(), 122f, 26f, 236f, 24f);

            GameObject uDesc = CreateText("Description", sorotanUnlockedGrp.transform, "Deskripsi budaya...", 10.5f, FontStyles.Normal, Color.black, TextAlignmentOptions.TopLeft);
            uDesc.GetComponent<TMP_Text>().textWrappingMode = TextWrappingModes.Normal;
            SetTopLeftRect(uDesc.GetComponent<RectTransform>(), 122f, 54f, 238f, 106f);

            sorotanUnlockedGrp.SetActive(false);

            string[] ids = new string[CulturalDatabase.Seeds.Length];
            Sprite[] thumbs = new Sprite[CulturalDatabase.Seeds.Length];
            string[] thumbFiles =
            {
                "Thumb_01_kujang.png", "Thumb_02_bedog.png", "Thumb_03_patik.png", "Thumb_04_aniani.png",
                "Thumb_05_megamendung.png", "Thumb_06_merak.png", "Thumb_07_kujangrusa.png", "Thumb_08_ganasan.png",
                "Thumb_09_badak.png", "Thumb_10_jolopong.png", "Thumb_11_julang.png", "Thumb_12_tagog.png"
            };
            for (int i = 0; i < CulturalDatabase.Seeds.Length; i++)
            {
                ids[i] = CulturalDatabase.Seeds[i].Id;
                thumbs[i] = LoadSprite("02_Home/Sorotan/" + thumbFiles[i]);
            }

            ctrl.Configure(
                btnMulaiScan,
                btnMenuKoleksi,
                btnMenuCara,
                tutorialBtn,
                pill1Txt.GetComponent<TMP_Text>(),
                sorotanLockedGo.GetComponent<Image>(),
                sorotanUnlockedGrp,
                thumbGo.GetComponent<Image>(),
                null,
                uTitle.GetComponent<TMP_Text>(),
                uDesc.GetComponent<TMP_Text>(),
                btnSorotan);

            ctrl.ConfigureExtras(
                btnLihatSemua,
                ids,
                thumbs,
                heroRt,
                ctaRt,
                menuRowRt,
                sorotanSecRt);

            return ctrl;
        }

        // ------------------------------------------------------------------
        // SCREEN 3: KOLEKSI BUDAYA (Figma nodes 160:1147 / 2173 / 2531)
        // ------------------------------------------------------------------
        private static CatalogScreenController BuildCatalogScreen(Transform parent)
        {
            GameObject root = CreatePanel("Screen_Catalog", parent, CreamBg);
            StretchFull(root.GetComponent<RectTransform>());
            CatalogScreenController ctrl = root.AddComponent<CatalogScreenController>();

            // Background ornaments inside scrollable grid area
            ScrollRect gridScroll = CreateVerticalScrollArea("CatalogGridScroll", root.transform, 203f, 71f, out RectTransform gridContent);

            GameObject gridOrnBg = new GameObject("Catalog_Ornamen_BG", typeof(RectTransform), typeof(LayoutElement));
            gridOrnBg.transform.SetParent(gridContent, false);
            gridOrnBg.GetComponent<LayoutElement>().ignoreLayout = true;
            RectTransform ornBgRt = gridOrnBg.GetComponent<RectTransform>();
            ornBgRt.anchorMin = new Vector2(0f, 0f);
            ornBgRt.anchorMax = new Vector2(1f, 1f);
            ornBgRt.offsetMin = Vector2.zero;
            ornBgRt.offsetMax = Vector2.zero;

            for (int k = 0; k < 4; k++)
            {
                GameObject tile = CreateSpriteImage("OrnTile_" + k, gridOrnBg.transform, "00_Shared/Ornaments/BG_Ornamen_Sunda.png", true);
                SetTopCenterRect(tile.GetComponent<RectTransform>(), 0f, 20f + k * 410f, 412f, 312f);
                tile.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.85f);
            }

            GridLayoutGroup grid = gridContent.gameObject.AddComponent<GridLayoutGroup>();
            grid.padding = new RectOffset(12, 12, 14, 28);
            grid.cellSize = new Vector2(189f, 254f);
            grid.spacing = new Vector2(10f, 18f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            grid.childAlignment = TextAnchor.UpperCenter;

            ContentSizeFitter gridCsf = gridContent.gameObject.AddComponent<ContentSizeFitter>();
            gridCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // All 12 card slots cleanly stacked across Senjata -> Batik -> RumahAdat
            CatalogItemCardView[] cardViews = new CatalogItemCardView[12];
            for (int i = 0; i < cardViews.Length; i++)
            {
                GameObject cardGo = CreateButtonContainer("CatalogCard_" + i, gridContent, Color.white).gameObject;
                Button cBtn = cardGo.GetComponent<Button>();
                Image cImg = cardGo.GetComponent<Image>();
                cImg.preserveAspect = true;
                cardGo.AddComponent<NyawangButtonFeedback>().Configure(1.025f, 0.95f);

                CatalogItemCardView view = cardGo.AddComponent<CatalogItemCardView>();
                view.Configure(cBtn, cImg);
                cardViews[i] = view;
            }

            // --- Header Frame 6 (0..100px white w/ #CDB69E bottom border) ---
            GameObject frame6 = CreatePanel("Header_Frame6", root.transform, Color.white);
            RectTransform f6Rt = frame6.GetComponent<RectTransform>();
            f6Rt.anchorMin = new Vector2(0f, 1f);
            f6Rt.anchorMax = new Vector2(1f, 1f);
            f6Rt.pivot = new Vector2(0.5f, 1f);
            f6Rt.anchoredPosition = Vector2.zero;
            f6Rt.sizeDelta = new Vector2(0f, 100f);

            GameObject f6Line = CreatePanel("BorderBottom", frame6.transform, new Color32(0xCD, 0xB6, 0x9E, 0x8C));
            RectTransform f6LRt = f6Line.GetComponent<RectTransform>();
            f6LRt.anchorMin = new Vector2(0f, 0f);
            f6LRt.anchorMax = new Vector2(1f, 0f);
            f6LRt.pivot = new Vector2(0.5f, 0f);
            f6LRt.anchoredPosition = Vector2.zero;
            f6LRt.sizeDelta = new Vector2(0f, 1f);

            GameObject hdrOrn = CreateSpriteImage("Ornamen_Header_Top", frame6.transform, "00_Shared/Ornaments/Ornamen_Header_Top.png", true);
            SetTopCenterRect(hdrOrn.GetComponent<RectTransform>(), 0f, 9f, 78f, 35f);

            Button btnBack = CreateSpriteButton("Btn_Back_Catalog", frame6.transform, LoadSprite("00_Shared/Buttons/Btn_Back.png"), true);
            SetTopLeftRect(btnBack.GetComponent<RectTransform>(), 16f, 51f, 31f, 31f);
            btnBack.gameObject.AddComponent<NyawangButtonFeedback>().Configure(1.06f, 0.92f);

            GameObject titleGo = CreateText("Catalog_Title", frame6.transform, "Koleksi Budaya", 22, FontStyles.Bold, new Color32(0x7E, 0x2F, 0x35, 0xFF), TextAlignmentOptions.Center);
            SetTopCenterRect(titleGo.GetComponent<RectTransform>(), 0f, 43f, 240f, 28f);

            GameObject subtitleGo = CreateText("Catalog_Subtitle", frame6.transform, "Pilih kartu marker untuk dipelajari & di scan", 11, FontStyles.Normal, new Color32(0x7D, 0x7D, 0x7D, 0xFF), TextAlignmentOptions.Center);
            SetTopCenterRect(subtitleGo.GetComponent<RectTransform>(), 0f, 71f, 290f, 16f);

            // --- Tabs Frame 5 (100..157px white w/ #CDB69E border) ---
            GameObject frame5 = CreatePanel("Tabs_Frame5", root.transform, Color.white);
            RectTransform f5Rt = frame5.GetComponent<RectTransform>();
            f5Rt.anchorMin = new Vector2(0f, 1f);
            f5Rt.anchorMax = new Vector2(1f, 1f);
            f5Rt.pivot = new Vector2(0.5f, 1f);
            f5Rt.anchoredPosition = new Vector2(0f, -100f);
            f5Rt.sizeDelta = new Vector2(0f, 57f);

            GameObject f5Line = CreatePanel("BorderBottom", frame5.transform, new Color32(0xCD, 0xB6, 0x9E, 0x8C));
            RectTransform f5LRt = f5Line.GetComponent<RectTransform>();
            f5LRt.anchorMin = new Vector2(0f, 0f);
            f5LRt.anchorMax = new Vector2(1f, 0f);
            f5LRt.pivot = new Vector2(0.5f, 0f);
            f5LRt.anchoredPosition = Vector2.zero;
            f5LRt.sizeDelta = new Vector2(0f, 1f);

            GameObject tabRow = new GameObject("Tabs_Row", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            tabRow.transform.SetParent(frame5.transform, false);
            SetTopCenterRect(tabRow.GetComponent<RectTransform>(), 0f, 14f, 386f, 29f);
            HorizontalLayoutGroup tHlg = tabRow.GetComponent<HorizontalLayoutGroup>();
            tHlg.spacing = 6f;
            tHlg.childAlignment = TextAnchor.MiddleCenter;
            tHlg.childControlWidth = true;
            tHlg.childControlHeight = true;
            tHlg.childForceExpandWidth = false;

            Button btnTabSen = CreateCategoryTabPill("Tab_Senjata", tabRow.transform, "Senjata Pusaka", out Image imgSenBg, out TMP_Text lblSen, out Image bdgSenBg, out TMP_Text bdgSenTxt);
            AddLayoutElement(btnTabSen.gameObject, 29f, 138f);
            Button btnTabBat = CreateCategoryTabPill("Tab_Batik", tabRow.transform, "Batik Sunda", out Image imgBatBg, out TMP_Text lblBat, out Image bdgBatBg, out TMP_Text bdgBatTxt);
            AddLayoutElement(btnTabBat.gameObject, 29f, 118f);
            Button btnTabRum = CreateCategoryTabPill("Tab_Rumah", tabRow.transform, "Rumah Adat", out Image imgRumBg, out TMP_Text lblRum, out Image bdgRumBg, out TMP_Text bdgRumTxt);
            AddLayoutElement(btnTabRum.gameObject, 29f, 118f);

            // --- Sub-bar (157..203px white card w/ Koleksi Terbuka / X/12 + Buka Semua) ---
            GameObject subBar = CreatePanel("Catalog_SubBar", root.transform, Color.white);
            RectTransform sbRt = subBar.GetComponent<RectTransform>();
            sbRt.anchorMin = new Vector2(0f, 1f);
            sbRt.anchorMax = new Vector2(1f, 1f);
            sbRt.pivot = new Vector2(0.5f, 1f);
            sbRt.anchoredPosition = new Vector2(0f, -157f);
            sbRt.sizeDelta = new Vector2(0f, 46f);

            GameObject sbLine = CreatePanel("BorderBottom", subBar.transform, new Color32(0xCD, 0xB6, 0x9E, 0x8C));
            RectTransform sbLRt = sbLine.GetComponent<RectTransform>();
            sbLRt.anchorMin = new Vector2(0f, 0f);
            sbLRt.anchorMax = new Vector2(1f, 0f);
            sbLRt.pivot = new Vector2(0.5f, 0f);
            sbLRt.anchoredPosition = Vector2.zero;
            sbLRt.sizeDelta = new Vector2(0f, 1f);

            GameObject sbLbl = CreateText("Lbl_KoleksiTerbuka", subBar.transform, "Koleksi Terbuka", 11.5f, FontStyles.Bold, new Color32(0x6B, 0x6B, 0x6B, 0xFF), TextAlignmentOptions.Left);
            SetTopLeftRect(sbLbl.GetComponent<RectTransform>(), 18f, 8f, 160f, 16f);

            GameObject progressGo = CreateText("Catalog_Progress", subBar.transform, "0/12 Kartu Terkoleksi", 12, FontStyles.Bold, Terracotta, TextAlignmentOptions.Left);
            SetTopLeftRect(progressGo.GetComponent<RectTransform>(), 18f, 23f, 200f, 16f);

            Button demoBtn = CreateShapeButton("Btn_DemoToggle", subBar.transform, ShapeCapsule, "Buka Semua", 10, Terracotta, WarmSurface);
            SetTopRightRect(demoBtn.GetComponent<RectTransform>(), 16f, 11f, 94f, 24f);
            TMP_Text demoLbl = demoBtn.GetComponentInChildren<TMP_Text>();

            // --- Locked Toast Banner ---
            GameObject toastGo = CreateShapePanel("LockedToast", root.transform, ShapeRounded15, new Color32(0x35, 0x13, 0x0B, 0xEB));
            RectTransform toastRt = toastGo.GetComponent<RectTransform>();
            toastRt.anchorMin = new Vector2(0f, 0f);
            toastRt.anchorMax = new Vector2(1f, 0f);
            toastRt.pivot = new Vector2(0.5f, 0f);
            toastRt.anchoredPosition = new Vector2(0f, 92f);
            toastRt.sizeDelta = new Vector2(-32f, 54f);

            GameObject toastTxtGo = CreateText("ToastMessage", toastGo.transform, "Kartu terkunci.", 11, FontStyles.Normal, Color.white, TextAlignmentOptions.Left);
            RectTransform tTxtRt = toastTxtGo.GetComponent<RectTransform>();
            tTxtRt.anchorMin = new Vector2(0f, 0f);
            tTxtRt.anchorMax = new Vector2(1f, 1f);
            tTxtRt.offsetMin = new Vector2(16f, 6f);
            tTxtRt.offsetMax = new Vector2(-94f, -6f);
            toastTxtGo.GetComponent<TMP_Text>().textWrappingMode = TextWrappingModes.Normal;

            Button toastScanBtn = CreateShapeButton("Btn_ToastScan", toastGo.transform, ShapeCapsule, "Scan", 11, Color.white, Terracotta);
            RectTransform tsRt = toastScanBtn.GetComponent<RectTransform>();
            tsRt.anchorMin = new Vector2(1f, 0.5f);
            tsRt.anchorMax = new Vector2(1f, 0.5f);
            tsRt.pivot = new Vector2(1f, 0.5f);
            tsRt.anchoredPosition = new Vector2(-10f, 0f);
            tsRt.sizeDelta = new Vector2(72f, 30f);

            toastGo.SetActive(false);

            ctrl.Configure(
                btnBack,
                progressGo.GetComponent<TMP_Text>(),
                btnTabSen, null, null, null,
                btnTabBat, null, null, null,
                btnTabRum, null, null, null,
                cardViews,
                gridScroll,
                toastGo, toastTxtGo.GetComponent<TMP_Text>(), toastScanBtn,
                demoBtn, demoLbl);

            ctrl.ConfigureNativeTabs(
                imgSenBg, lblSen, bdgSenBg, bdgSenTxt,
                imgBatBg, lblBat, bdgBatBg, bdgBatTxt,
                imgRumBg, lblRum, bdgRumBg, bdgRumTxt);

            return ctrl;
        }

        private static Button CreateCategoryTabPill(
            string name,
            Transform parent,
            string title,
            out Image bgImg,
            out TMP_Text labelTxt,
            out Image badgeBgImg,
            out TMP_Text badgeTxt)
        {
            GameObject go = CreateShapePanel(name, parent, ShapeCapsule, WarmSurface);
            bgImg = go.GetComponent<Image>();
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = bgImg;
            go.AddComponent<NyawangButtonFeedback>().Configure(1.03f, 0.94f);

            GameObject lblGo = CreateText("Label", go.transform, title, 10.5f, FontStyles.Bold, new Color32(0x27, 0x27, 0x27, 0xFF), TextAlignmentOptions.Left);
            RectTransform lRt = lblGo.GetComponent<RectTransform>();
            lRt.anchorMin = new Vector2(0f, 0f);
            lRt.anchorMax = new Vector2(1f, 1f);
            lRt.offsetMin = new Vector2(10f, 0f);
            lRt.offsetMax = new Vector2(-26f, 0f);
            labelTxt = lblGo.GetComponent<TMP_Text>();

            GameObject bdgGo = CreateShapePanel("CountBadge", go.transform, ShapeCircle, new Color32(0xDD, 0xCB, 0xB8, 0xFF));
            RectTransform bRt = bdgGo.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(1f, 0.5f);
            bRt.anchorMax = new Vector2(1f, 0.5f);
            bRt.pivot = new Vector2(1f, 0.5f);
            bRt.anchoredPosition = new Vector2(-7f, 0f);
            bRt.sizeDelta = new Vector2(15f, 15f);
            badgeBgImg = bdgGo.GetComponent<Image>();

            GameObject bTxtGo = CreateText("CountText", bdgGo.transform, "4", 10, FontStyles.Bold, new Color32(0x2D, 0x2D, 0x2D, 0xFF), TextAlignmentOptions.Center);
            StretchFull(bTxtGo.GetComponent<RectTransform>());
            badgeTxt = bTxtGo.GetComponent<TMP_Text>();

            return btn;
        }

        // ------------------------------------------------------------------
        // SCREEN 4: CAMERA AR (Figma node 160:679)
        // ------------------------------------------------------------------
        private static CameraARController BuildCameraARScreen(
            Transform parent,
            VuforiaARBridge arBridge,
            ResponsiveViewportFitter viewportFitter,
            RenderTexture stageRt,
            out RectTransform shutterRtOut,
            out RawImage liveOverlayRawOut,
            out GameObject liveActionBarOut,
            out TMP_Text liveTitleOut,
            out Button liveDetailBtnOut,
            out Button liveCloseBtnOut)
        {
            GameObject root = CreatePanel("Screen_CameraAR", parent, Color.black);
            StretchFull(root.GetComponent<RectTransform>());
            root.AddComponent<RectMask2D>();
            Image rootBgImg = root.GetComponent<Image>();
            rootBgImg.raycastTarget = false;
            CameraARController ctrl = root.AddComponent<CameraARController>();

            GameObject fallbackBg = CreateSpriteImage("FallbackBackdrop", root.transform, "00_Shared/Shapes/Grad_Camera_BG.png", false);
            StretchFull(fallbackBg.GetComponent<RectTransform>());

            GameObject rawCamGo = new GameObject("WebCamPreview", typeof(RectTransform), typeof(RawImage));
            rawCamGo.transform.SetParent(root.transform, false);
            StretchFull(rawCamGo.GetComponent<RectTransform>());
            rawCamGo.SetActive(false);

            // Live 3D AR Model Overlay hovering directly on top of detected physical/virtual card
            GameObject liveOverlayGo = new GameObject("LiveARModelViewport", typeof(RectTransform), typeof(RawImage));
            liveOverlayGo.transform.SetParent(root.transform, false);
            RectTransform liveRt = liveOverlayGo.GetComponent<RectTransform>();
            liveRt.anchorMin = new Vector2(0.5f, 0.5f);
            liveRt.anchorMax = new Vector2(0.5f, 0.5f);
            liveRt.pivot = new Vector2(0.5f, 0.5f);
            liveRt.anchoredPosition = new Vector2(0f, 36f);
            liveRt.sizeDelta = new Vector2(260f, 460f);
            liveOverlayRawOut = liveOverlayGo.GetComponent<RawImage>();
            liveOverlayRawOut.texture = stageRt;
            liveOverlayRawOut.raycastTarget = true;
            liveOverlayGo.SetActive(false);

            // Reticle Scan Frame (transparent center & corners, exact Figma 75, 313, 262x229)
            GameObject reticleGo = CreateSpriteImage("Reticle_ScanFrame", root.transform, "05_CameraAR/Reticle_ScanFrame.png", true);
            SetTopCenterRect(reticleGo.GetComponent<RectTransform>(), 0f, 313f, 262f, 229f);
            reticleGo.GetComponent<Image>().raycastTarget = false;

            // Animated Gold Scan Sweep Laser Line inside reticle
            GameObject scanLineGo = CreatePanel("ScanLaserLine", reticleGo.transform, new Color32(0xFF, 0xCE, 0x2F, 0x66));
            RectTransform scanLineRt = scanLineGo.GetComponent<RectTransform>();
            scanLineRt.anchorMin = new Vector2(0.5f, 0.5f);
            scanLineRt.anchorMax = new Vector2(0.5f, 0.5f);
            scanLineRt.pivot = new Vector2(0.5f, 0.5f);
            scanLineRt.anchoredPosition = Vector2.zero;
            scanLineRt.sizeDelta = new Vector2(228f, 2.5f);
            scanLineGo.GetComponent<Image>().raycastTarget = false;

            // Subtle non-intrusive hint right above shutter (keeps upper viewport pure Figma!)
            GameObject hintPill = CreateShapePanel("HintStatusPill", root.transform, ShapeRounded15, new Color32(0x00, 0x00, 0x00, 0x72));
            RectTransform hintPillRt = hintPill.GetComponent<RectTransform>();
            SetBottomCenterRect(hintPillRt, 0f, 118f, 284f, 30f);
            GameObject hintTxtGo = CreateText("HintStatusText", hintPill.transform, "Arahkan kamera ke kartu budaya", 10, FontStyles.Normal, new Color(1f, 1f, 1f, 0.90f), TextAlignmentOptions.Center);
            StretchFull(hintTxtGo.GetComponent<RectTransform>(), 12f, 12f, 2f, 2f);

            // Figma Notif Bar 2 ("Arahkan Kamera ke Kartu Budaya") displayed once rear live camera is actively scanning
            GameObject notifCamHint = CreateSpriteImage("NotifBar_CameraHint", root.transform, "00_Shared/Buttons/NotifBar_CameraHint.png", true);
            RectTransform notifCamHintRt = notifCamHint.GetComponent<RectTransform>();
            SetBottomCenterRect(notifCamHintRt, 0f, 114f, 144f, 40.4f);
            notifCamHint.GetComponent<Image>().raycastTarget = false;
            notifCamHint.AddComponent<NyawangIdleMotion>().Configure(NyawangIdleMotion.MotionKind.VerticalFloat, 2.0f, 1.8f);
            notifCamHint.SetActive(false);

            // Back Button (16, 46, 31x31)
            Button btnBack = CreateSpriteButton("Btn_Back_Camera", root.transform, LoadSprite("00_Shared/Buttons/Btn_Back.png"), true);
            SetTopLeftRect(btnBack.GetComponent<RectTransform>(), 16f, 46f, 31f, 31f);
            btnBack.gameObject.AddComponent<NyawangButtonFeedback>().Configure(1.06f, 0.92f);

            // Shutter Button (bottom center, 65x65)
            Button btnShutter = CreateSpriteButton("Btn_Camera_Shutter", root.transform, LoadSprite("05_CameraAR/Btn_Camera_Shutter.png"), true);
            shutterRtOut = btnShutter.GetComponent<RectTransform>();
            SetBottomCenterRect(shutterRtOut, 0f, 39f, 65f, 65f);
            btnShutter.gameObject.AddComponent<NyawangButtonFeedback>().Configure(1.05f, 0.90f);

            // Utility Button (bottom right, 36x36, center pivot so 180-deg spin & bounce stay in place)
            Button btnUtility = CreateSpriteButton("Btn_Camera_Utility", root.transform, LoadSprite("05_CameraAR/Btn_Camera_Utility.png"), true);
            RectTransform utilRt = btnUtility.GetComponent<RectTransform>();
            utilRt.anchorMin = new Vector2(1f, 0f);
            utilRt.anchorMax = new Vector2(1f, 0f);
            utilRt.pivot = new Vector2(0.5f, 0.5f);
            utilRt.anchoredPosition = new Vector2(-(26f + 18f), 53f + 18f);
            utilRt.sizeDelta = new Vector2(36f, 36f);
            btnUtility.gameObject.AddComponent<NyawangButtonFeedback>().Configure(1.08f, 0.92f);

            // Top-right subtle controls: Rotate 90 | Orientasi Auto/Potret/Lanskap | Pilih Kartu
            Button btnDemoDrawer = CreateShapeButton("Btn_DemoSimDrawer", root.transform, ShapeCapsule, "Pilih Kartu", 10.5f, Color.white, new Color32(0x1D, 0x16, 0x13, 0xC8));
            SetTopRightRect(btnDemoDrawer.GetComponent<RectTransform>(), 16f, 46f, 88f, 31f);

            Button btnOrientation = CreateShapeButton("Btn_Camera_Orientation", root.transform, ShapeCapsule, "Auto", 10.5f, Color.white, new Color32(0x1D, 0x16, 0x13, 0xB8));
            SetTopRightRect(btnOrientation.GetComponent<RectTransform>(), 110f, 46f, 72f, 31f);
            TMP_Text orientLabel = btnOrientation.GetComponentInChildren<TMP_Text>();

            Button btnRotate90 = CreateShapeButton("Btn_Camera_Rotate90", root.transform, ShapeCapsule, "90°", 10.5f, Color.white, new Color32(0x1D, 0x16, 0x13, 0xB8));
            SetTopRightRect(btnRotate90.GetComponent<RectTransform>(), 188f, 46f, 44f, 31f);

            Button btnMirror = CreateShapeButton("Btn_Camera_Mirror", root.transform, ShapeCapsule, "Flip", 10.5f, Color.white, new Color32(0x1D, 0x16, 0x13, 0xB8));
            SetTopRightRect(btnMirror.GetComponent<RectTransform>(), 238f, 46f, 46f, 31f);
            TMP_Text mirrorLabel = btnMirror.GetComponentInChildren<TMP_Text>();

            // Floating action bar shown when a card is actively tracked live in AR above camera
            liveActionBarOut = CreateShapePanel("LiveARActionBar", root.transform, ShapeCapsule, new Color32(0x1E, 0x14, 0x11, 0xEB));
            RectTransform liveBarRt = liveActionBarOut.GetComponent<RectTransform>();
            SetBottomCenterRect(liveBarRt, 0f, 154f, 344f, 44f);
            GameObject liveTitleGo = CreateText("LiveARTitle", liveActionBarOut.transform, "Objek 3D AR", 12f, FontStyles.Bold, GoldAccent, TextAlignmentOptions.Left);
            RectTransform lTitleRt = liveTitleGo.GetComponent<RectTransform>();
            lTitleRt.anchorMin = new Vector2(0f, 0f);
            lTitleRt.anchorMax = new Vector2(1f, 1f);
            lTitleRt.offsetMin = new Vector2(16f, 4f);
            lTitleRt.offsetMax = new Vector2(-146f, -4f);
            liveTitleOut = liveTitleGo.GetComponent<TMP_Text>();

            liveDetailBtnOut = CreateShapeButton("Btn_LiveAR_Detail", liveActionBarOut.transform, ShapeCapsule, "Lihat Info", 11f, Color.white, Terracotta);
            RectTransform lDetRt = liveDetailBtnOut.GetComponent<RectTransform>();
            lDetRt.anchorMin = new Vector2(1f, 0.5f);
            lDetRt.anchorMax = new Vector2(1f, 0.5f);
            lDetRt.pivot = new Vector2(1f, 0.5f);
            lDetRt.anchoredPosition = new Vector2(-42f, 0f);
            lDetRt.sizeDelta = new Vector2(96f, 30f);

            liveCloseBtnOut = CreateSpriteButton("Btn_LiveAR_Close", liveActionBarOut.transform, LoadSprite("00_Shared/Buttons/Btn_Close.png"), true);
            RectTransform lClsRt = liveCloseBtnOut.GetComponent<RectTransform>();
            lClsRt.anchorMin = new Vector2(1f, 0.5f);
            lClsRt.anchorMax = new Vector2(1f, 0.5f);
            lClsRt.pivot = new Vector2(1f, 0.5f);
            lClsRt.anchoredPosition = new Vector2(-10f, 0f);
            lClsRt.sizeDelta = new Vector2(24f, 24f);
            liveActionBarOut.SetActive(false);

            // Simulasi Pilih Kartu Drawer
            GameObject simDrawer = CreateShapePanel("SimDrawer", root.transform, ShapeRounded15, new Color32(0x1D, 0x16, 0x13, 0xF2));
            RectTransform drawerRt = simDrawer.GetComponent<RectTransform>();
            drawerRt.anchorMin = new Vector2(0f, 0f);
            drawerRt.anchorMax = new Vector2(1f, 0f);
            drawerRt.pivot = new Vector2(0.5f, 0f);
            drawerRt.anchoredPosition = new Vector2(0f, 114f);
            drawerRt.sizeDelta = new Vector2(-32f, 420f);

            GameObject drawerHeader = CreateText("SimDrawerTitle", simDrawer.transform, "Simulasi Scan Kartu (Editor / Demo)", 13, FontStyles.Bold, GoldAccent, TextAlignmentOptions.Left);
            SetTopLeftRect(drawerHeader.GetComponent<RectTransform>(), 16f, 14f, 270f, 24f);

            Button btnCloseDrawer = CreateSpriteButton("Btn_CloseSimDrawer", simDrawer.transform, LoadSprite("00_Shared/Buttons/Btn_Close.png"), true);
            SetTopRightRect(btnCloseDrawer.GetComponent<RectTransform>(), 12f, 12f, 26f, 26f);

            CreateVerticalScrollArea("SimDrawerScroll", simDrawer.transform, 46f, 12f, out RectTransform simContainer);
            VerticalLayoutGroup simVlg = simContainer.gameObject.AddComponent<VerticalLayoutGroup>();
            simVlg.padding = new RectOffset(12, 12, 4, 12);
            simVlg.spacing = 6f;
            simVlg.childControlWidth = true;
            simVlg.childControlHeight = false;
            simVlg.childForceExpandWidth = true;

            ContentSizeFitter simCsf = simContainer.gameObject.AddComponent<ContentSizeFitter>();
            simCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            Button simTemplateBtn = CreateShapeButton("SimCardTemplate", simContainer, ShapeRounded10, "Item Budaya", 12, Color.white, Terracotta);
            AddLayoutElement(simTemplateBtn.gameObject, 36f);
            simTemplateBtn.gameObject.SetActive(false);

            simDrawer.SetActive(false);

            // Shutter Flash Overlay
            GameObject flashGo = CreatePanel("ShutterFlash", root.transform, new Color(1f, 1f, 1f, 0f));
            StretchFull(flashGo.GetComponent<RectTransform>());
            Image flashImg = flashGo.GetComponent<Image>();
            flashImg.raycastTarget = false;

            // Captured AR Photo Preview Modal (shows real camera photo + 3D model, auto-saved to Pictures/Gallery)
            GameObject photoModal = CreatePanel("PhotoCaptureOverlay", root.transform, new Color32(0x10, 0x0B, 0x09, 0xEC));
            StretchFull(photoModal.GetComponent<RectTransform>());

            GameObject photoCard = CreateShapePanel("PhotoPreviewCard", photoModal.transform, ShapeRounded20, new Color32(0x1F, 0x16, 0x13, 0xFF));
            RectTransform pcRt = photoCard.GetComponent<RectTransform>();
            pcRt.anchorMin = new Vector2(0.06f, 0.14f);
            pcRt.anchorMax = new Vector2(0.94f, 0.89f);
            pcRt.offsetMin = Vector2.zero;
            pcRt.offsetMax = Vector2.zero;

            GameObject previewRawGo = new GameObject("PhotoPreviewImage", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
            previewRawGo.transform.SetParent(photoCard.transform, false);
            RectTransform prRt = previewRawGo.GetComponent<RectTransform>();
            prRt.anchorMin = new Vector2(0f, 0.14f);
            prRt.anchorMax = new Vector2(1f, 0.91f);
            prRt.offsetMin = new Vector2(12f, 8f);
            prRt.offsetMax = new Vector2(-12f, -8f);
            RawImage photoPreviewRaw = previewRawGo.GetComponent<RawImage>();
            photoPreviewRaw.raycastTarget = false;
            AspectRatioFitter photoAspect = previewRawGo.GetComponent<AspectRatioFitter>();
            photoAspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            photoAspect.aspectRatio = 412f / 917f;

            GameObject photoCapGo = CreateText("PhotoCaptionText", photoCard.transform, "Foto AR • Nyawang Sunda", 14f, FontStyles.Bold, GoldAccent, TextAlignmentOptions.Left);
            SetTopLeftRect(photoCapGo.GetComponent<RectTransform>(), 16f, 12f, 280f, 22f);

            Button btnClosePhoto = CreateSpriteButton("Btn_Photo_Close", photoCard.transform, LoadSprite("00_Shared/Buttons/Btn_Close.png"), true);
            SetTopRightRect(btnClosePhoto.GetComponent<RectTransform>(), 14f, 12f, 26f, 26f);

            GameObject photoPathGo = CreateText("PhotoSavedPathText", photoCard.transform, "Foto tersimpan", 10.5f, FontStyles.Normal, new Color(1f, 1f, 1f, 0.82f), TextAlignmentOptions.Center);
            RectTransform ppRt = photoPathGo.GetComponent<RectTransform>();
            ppRt.anchorMin = new Vector2(0f, 0.08f);
            ppRt.anchorMax = new Vector2(1f, 0.14f);
            ppRt.offsetMin = new Vector2(14f, 0f);
            ppRt.offsetMax = new Vector2(-14f, 0f);

            GameObject photoBtnRow = new GameObject("PhotoActionButtons", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            photoBtnRow.transform.SetParent(photoCard.transform, false);
            RectTransform pbrRt = photoBtnRow.GetComponent<RectTransform>();
            pbrRt.anchorMin = new Vector2(0f, 0f);
            pbrRt.anchorMax = new Vector2(1f, 0.08f);
            pbrRt.offsetMin = new Vector2(12f, 10f);
            pbrRt.offsetMax = new Vector2(-12f, -4f);
            HorizontalLayoutGroup pHlg = photoBtnRow.GetComponent<HorizontalLayoutGroup>();
            pHlg.spacing = 8f;
            pHlg.childControlWidth = true;
            pHlg.childControlHeight = true;
            pHlg.childForceExpandWidth = true;
            pHlg.childForceExpandHeight = true;

            Button btnRetakePhoto = CreateShapeButton("Btn_Photo_Retake", photoBtnRow.transform, ShapeCapsule, "Foto Lagi", 11.5f, Color.white, new Color32(0x3D, 0x30, 0x2B, 0xFF));
            Button btnSharePhoto = CreateShapeButton("Btn_Photo_Share", photoBtnRow.transform, ShapeCapsule, "Buka Folder", 11.5f, BrownDark, PillSand);
            Button btnInfoPhoto = CreateShapeButton("Btn_Photo_Info", photoBtnRow.transform, ShapeCapsule, "Info 3D", 11.5f, Color.white, Terracotta);

            photoModal.SetActive(false);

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
            ctrl.ConfigureEffects(scanLineRt, flashImg);
            ctrl.ConfigureARIntegration(rootBgImg, arBridge);
            ctrl.ConfigureCameraSwitch(btnDemoDrawer);
            ctrl.ConfigureAdaptiveControls(viewportFitter, hintPillRt, btnOrientation, orientLabel, btnRotate90);
            ctrl.ConfigureMirrorControl(btnMirror, mirrorLabel);
            ctrl.ConfigureCameraHintBanner(notifCamHintRt);
            ctrl.ConfigurePhotoCaptureOverlay(
                photoModal,
                photoPreviewRaw,
                photoCapGo.GetComponent<TMP_Text>(),
                photoPathGo.GetComponent<TMP_Text>(),
                btnRetakePhoto,
                btnClosePhoto,
                btnSharePhoto,
                btnSharePhoto.GetComponentInChildren<TMP_Text>(),
                btnInfoPhoto,
                photoAspect);

            return ctrl;
        }

        // ------------------------------------------------------------------
        // SCREEN 5: AR RESULT & BOTTOM SHEET (Figma nodes 160:694 & 270:14813)
        // ------------------------------------------------------------------
        private static ARResultController BuildARResultScreen(
            Transform parent,
            RenderTexture stageRt,
            Transform modelSpinRoot,
            GameObject senjataModel,
            GameObject batikModel,
            GameObject rumahModel,
            out RectTransform backResRtOut)
        {
            GameObject root = CreatePanel("Screen_ARResult", parent, Color.clear);
            StretchFull(root.GetComponent<RectTransform>());
            ARResultController ctrl = root.AddComponent<ARResultController>();

            GameObject darkBg = CreateSpriteImage("AR_DarkBackdrop", root.transform, "00_Shared/Shapes/Grad_Camera_BG.png", false);
            StretchFull(darkBg.GetComponent<RectTransform>());

            GameObject creamBg = CreatePanel("Studio_CreamBackdrop", root.transform, CreamBg);
            StretchFull(creamBg.GetComponent<RectTransform>());
            GameObject creamOrn = CreateSpriteImage("Studio_Ornamen", creamBg.transform, "00_Shared/Ornaments/BG_Ornamen_Sunda.png", true);
            SetTopCenterRect(creamOrn.GetComponent<RectTransform>(), 0f, 200f, 412f, 312f);
            creamOrn.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.85f);
            creamBg.SetActive(false);

            // 3D Stage RawImage
            GameObject stageGo = new GameObject("AR3DStageViewport", typeof(RectTransform), typeof(RawImage));
            stageGo.transform.SetParent(root.transform, false);
            RectTransform stRt = stageGo.GetComponent<RectTransform>();
            stRt.anchorMin = new Vector2(0f, 0f);
            stRt.anchorMax = new Vector2(1f, 1f);
            stRt.offsetMin = new Vector2(0f, 70f);
            stRt.offsetMax = new Vector2(0f, -96f);
            RawImage stageRaw = stageGo.GetComponent<RawImage>();
            stageRaw.texture = stageRt;
            stageRaw.raycastTarget = true;

            // Top Header (matches Figma 160:694 exact alignment)
            Button btnBack = CreateSpriteButton("Btn_Back_Result", root.transform, LoadSprite("00_Shared/Buttons/Btn_Back.png"), true);
            backResRtOut = btnBack.GetComponent<RectTransform>();
            SetTopLeftRect(backResRtOut, 16f, 46f, 31f, 31f);
            btnBack.gameObject.AddComponent<NyawangButtonFeedback>().Configure(1.06f, 0.92f);

            GameObject catGo = CreateText("Result_Category", root.transform, "SENJATA PUSAKA", 12, FontStyles.Bold, GoldAccent, TextAlignmentOptions.Center);
            SetTopCenterRect(catGo.GetComponent<RectTransform>(), 0f, 34f, 260f, 18f);

            GameObject titleGo = CreateText("Result_Title", root.transform, "Kujang", 32, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            SetTopCenterRect(titleGo.GetComponent<RectTransform>(), 0f, 48f, 310f, 42f);

            // Rotate 3D Hint Bar (clean rounded corners + vertical float)
            GameObject rotateHintBar = CreateSpriteImage("NotifBar_Rotate3D", root.transform, "00_Shared/Buttons/NotifBar_Rotate3D.png", true);
            SetBottomCenterRect(rotateHintBar.GetComponent<RectTransform>(), 0f, 86f, 137f, 38f);
            rotateHintBar.GetComponent<Image>().raycastTarget = false;
            rotateHintBar.AddComponent<NyawangIdleMotion>().Configure(NyawangIdleMotion.MotionKind.VerticalFloat, 3.0f, 2.2f);

            // Collapsible Bottom Sheet (70px collapsed <-> 704px expanded)
            GameObject sheetGo = new GameObject("BottomSheet", typeof(RectTransform));
            sheetGo.transform.SetParent(root.transform, false);
            RectTransform sheetRt = sheetGo.GetComponent<RectTransform>();
            sheetRt.anchorMin = new Vector2(0f, 0f);
            sheetRt.anchorMax = new Vector2(1f, 0f);
            sheetRt.pivot = new Vector2(0.5f, 0f);
            sheetRt.anchoredPosition = Vector2.zero;
            sheetRt.sizeDelta = new Vector2(0f, ARResultController.CollapsedSheetHeight);

            // Sheet Cream Body (#F0EAE2 below 72px header)
            GameObject sheetBody = CreatePanel("BottomSheet_BG", sheetGo.transform, SheetBg);
            RectTransform bodyRt = sheetBody.GetComponent<RectTransform>();
            bodyRt.anchorMin = new Vector2(0f, 0f);
            bodyRt.anchorMax = new Vector2(1f, 1f);
            bodyRt.offsetMin = Vector2.zero;
            bodyRt.offsetMax = new Vector2(0f, -68f);

            ScrollRect infoScroll = CreateVerticalScrollArea("SheetInfoScroll", sheetBody.transform, 10f, 28f, out RectTransform infoContent);
            VerticalLayoutGroup infoVlg = infoContent.gameObject.AddComponent<VerticalLayoutGroup>();
            infoVlg.padding = new RectOffset(18, 18, 8, 28);
            infoVlg.spacing = 14f;
            infoVlg.childControlWidth = true;
            infoVlg.childControlHeight = true;
            infoVlg.childForceExpandWidth = true;
            infoVlg.childForceExpandHeight = false;

            ContentSizeFitter infoCsf = infoContent.gameObject.AddComponent<ContentSizeFitter>();
            infoCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Section 1: Definisi Badge + Divider + Summary
            GameObject defSection = new GameObject("Section_Definisi", typeof(RectTransform), typeof(VerticalLayoutGroup));
            defSection.transform.SetParent(infoContent, false);
            VerticalLayoutGroup dVlg = defSection.GetComponent<VerticalLayoutGroup>();
            dVlg.spacing = 10f;
            dVlg.childControlWidth = true;
            dVlg.childControlHeight = true;
            dVlg.childForceExpandWidth = true;
            dVlg.childForceExpandHeight = false;

            GameObject defBadgeWrap = new GameObject("DefinisiBadgeRow", typeof(RectTransform));
            defBadgeWrap.transform.SetParent(defSection.transform, false);
            AddLayoutElement(defBadgeWrap, 37f);
            GameObject defBadge = CreateShapePanel("Pill_Definisi", defBadgeWrap.transform, ShapeRounded10, Terracotta);
            SetTopLeftRect(defBadge.GetComponent<RectTransform>(), 0f, 0f, 138f, 37f);
            GameObject defLbl = CreateText("Lbl_Definisi", defBadge.transform, "Definisi", 12, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            StretchFull(defLbl.GetComponent<RectTransform>());

            GameObject divider = CreatePanel("DividerLine", defSection.transform, new Color32(0xA9, 0xA9, 0xA9, 0xFF));
            AddLayoutElement(divider, 1f);

            GameObject defBody = CreateText("Text_Definisi", defSection.transform, "Definisi objek budaya...", 12, FontStyles.Normal, BodyCharcoal, TextAlignmentOptions.TopLeft);
            defBody.GetComponent<TMP_Text>().textWrappingMode = TextWrappingModes.Normal;

            // Section 2: Ciri Khas
            GameObject ciriBody = CreateCulturalTwoColSection("Section_CiriKhas", infoContent, "Ciri Khas", "Ciri khas objek budaya...");

            // Section 3: Sejarah
            GameObject sejBody = CreateCulturalTwoColSection("Section_Sejarah", infoContent, "Sejarah", "Sejarah objek budaya...");

            // Bottom Gesture Indicator inside Sheet (Figma Rectangle 58, 137x4)
            GameObject bottomIndicator = CreateShapePanel("Sheet_BottomIndicator", sheetBody.transform, ShapeCapsule, new Color32(0xAF, 0xAC, 0xAC, 0xFF));
            bottomIndicator.GetComponent<Image>().pixelsPerUnitMultiplier = 7f;
            SetBottomCenterRect(bottomIndicator.GetComponent<RectTransform>(), 0f, 12f, 137f, 4f);

            // White Top-Rounded Header Pill (72px tall)
            GameObject hdrPillGo = CreateShapePanel("BottomSheet_HeaderPill", sheetGo.transform, ShapeTopSheet30, Color.white);
            RectTransform hpRt = hdrPillGo.GetComponent<RectTransform>();
            hpRt.anchorMin = new Vector2(0f, 1f);
            hpRt.anchorMax = new Vector2(1f, 1f);
            hpRt.pivot = new Vector2(0.5f, 1f);
            hpRt.anchoredPosition = Vector2.zero;
            hpRt.sizeDelta = new Vector2(0f, 72f);

            Button toggleSheetBtn = hdrPillGo.AddComponent<Button>();
            toggleSheetBtn.targetGraphic = hdrPillGo.GetComponent<Image>();
            toggleSheetBtn.transition = Selectable.Transition.None;

            GameObject dragHandle = CreateShapePanel("Handle_DragBar", hdrPillGo.transform, ShapeCapsule, new Color32(0xAF, 0xAC, 0xAC, 0xFF));
            dragHandle.GetComponent<Image>().pixelsPerUnitMultiplier = 7f;
            SetTopCenterRect(dragHandle.GetComponent<RectTransform>(), 0f, 9f, 60f, 4f);

            GameObject sheetNameGo = CreateText("Sheet_ItemName", hdrPillGo.transform, "Kujang", 15, FontStyles.Bold, BrownHeader, TextAlignmentOptions.Left);
            SetTopLeftRect(sheetNameGo.GetComponent<RectTransform>(), 18f, 26f, 220f, 24f);

            GameObject lihatInfoGo = CreateText("Sheet_LihatInfoLabel", hdrPillGo.transform, "Lihat\nInfo", 11, FontStyles.Bold, new Color32(0xAE, 0x58, 0x42, 0xFF), TextAlignmentOptions.Right);
            SetTopRightRect(lihatInfoGo.GetComponent<RectTransform>(), 48f, 21f, 52f, 30f);

            GameObject arrowGo = CreateSpriteImage("Icon_Arrow_LihatInfo", hdrPillGo.transform, "06_ARResult/Panel_Base/Icon_Arrow_LihatInfo.png", true);
            SetTopRightRect(arrowGo.GetComponent<RectTransform>(), 24f, 32f, 14f, 8f);

            ctrl.Configure(
                darkBg,
                creamBg,
                btnBack,
                catGo.GetComponent<TMP_Text>(),
                titleGo.GetComponent<TMP_Text>(),
                null,
                stageRaw,
                modelSpinRoot,
                senjataModel,
                batikModel,
                rumahModel,
                null,
                null,
                null,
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
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            GameObject badgeWrap = new GameObject("BadgeWrap", typeof(RectTransform));
            badgeWrap.transform.SetParent(row.transform, false);
            LayoutElement badgeLe = badgeWrap.AddComponent<LayoutElement>();
            badgeLe.minWidth = 116f;
            badgeLe.preferredWidth = 116f;
            badgeLe.flexibleWidth = 0f;
            badgeLe.preferredHeight = 24f;

            GameObject badgePill = CreateShapePanel("Pill_" + badgeLabel, badgeWrap.transform, ShapeRounded10, new Color32(0xEC, 0xDF, 0xCE, 0xFF));
            SetTopLeftRect(badgePill.GetComponent<RectTransform>(), 0f, 0f, 116f, 22f);
            GameObject badgeTxt = CreateText("Lbl_" + badgeLabel, badgePill.transform, badgeLabel, 11, FontStyles.Bold, BrownHeader, TextAlignmentOptions.Center);
            StretchFull(badgeTxt.GetComponent<RectTransform>());

            GameObject bodyTxt = CreateText("Text_" + badgeLabel, row.transform, sampleText, 11.5f, FontStyles.Normal, BodyCharcoal, TextAlignmentOptions.TopLeft);
            LayoutElement bodyLe = bodyTxt.AddComponent<LayoutElement>();
            bodyLe.flexibleWidth = 1f;
            bodyLe.preferredWidth = 246f;
            bodyTxt.GetComponent<TMP_Text>().textWrappingMode = TextWrappingModes.Normal;

            return bodyTxt;
        }

        // ------------------------------------------------------------------
        // SCREEN 6: CREDIT (Figma node 168:3162)
        // ------------------------------------------------------------------
        private static CreditScreenController BuildCreditScreen(Transform parent)
        {
            GameObject root = CreatePanel("Screen_Credit", parent, CreamBg);
            StretchFull(root.GetComponent<RectTransform>());
            CreditScreenController ctrl = root.AddComponent<CreditScreenController>();

            Button btnBack = CreateSpriteButton("Btn_Back_Credit", root.transform, LoadSprite("00_Shared/Buttons/Btn_Back.png"), true);
            SetTopLeftRect(btnBack.GetComponent<RectTransform>(), 23f, 63f, 31f, 31f);
            btnBack.gameObject.AddComponent<NyawangButtonFeedback>().Configure(1.06f, 0.92f);

            GameObject title = CreateText("Credit_Title", root.transform, "Credit", 32, FontStyles.Bold, Terracotta, TextAlignmentOptions.Center);
            SetTopCenterRect(title.GetComponent<RectTransform>(), 0f, 59f, 200f, 44f);

            GameObject heroBox = CreatePanel("Credit_BannerCard", root.transform, new Color32(0xE8, 0xDF, 0xD3, 0xFF));
            RectTransform hbRt = heroBox.GetComponent<RectTransform>();
            hbRt.anchorMin = new Vector2(0f, 1f);
            hbRt.anchorMax = new Vector2(1f, 1f);
            hbRt.pivot = new Vector2(0.5f, 1f);
            hbRt.anchoredPosition = new Vector2(0f, -131f);
            hbRt.sizeDelta = new Vector2(0f, 239f);

            GameObject ornLeft = CreateSpriteImage("Credit_Ornamen_Left", heroBox.transform, "00_Shared/Ornaments/BG_Ornamen_Sunda_Left.png", true);
            RectTransform ornLRt = ornLeft.GetComponent<RectTransform>();
            ornLRt.anchorMin = new Vector2(0f, 0f);
            ornLRt.anchorMax = new Vector2(0f, 1f);
            ornLRt.pivot = new Vector2(0f, 0.5f);
            ornLRt.anchoredPosition = Vector2.zero;
            ornLRt.sizeDelta = new Vector2(65.4f, 0f);
            ornLeft.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.55f);
            ornLeft.GetComponent<Image>().raycastTarget = false;

            GameObject ornRight = CreateSpriteImage("Credit_Ornamen_Right", heroBox.transform, "00_Shared/Ornaments/BG_Ornamen_Sunda_Right.png", true);
            RectTransform ornRRt = ornRight.GetComponent<RectTransform>();
            ornRRt.anchorMin = new Vector2(1f, 0f);
            ornRRt.anchorMax = new Vector2(1f, 1f);
            ornRRt.pivot = new Vector2(1f, 0.5f);
            ornRRt.anchoredPosition = Vector2.zero;
            ornRRt.sizeDelta = new Vector2(65.4f, 0f);
            ornRight.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.55f);
            ornRight.GetComponent<Image>().raycastTarget = false;

            GameObject logoEmblem = CreateSpriteImage("Credit_Emblem", heroBox.transform, "01_Splash/Logo_NyawangSunda_Emblem.png", true);
            SetTopCenterRect(logoEmblem.GetComponent<RectTransform>(), 0f, 26f, 175f, 124f);

            GameObject logoTxt = CreateSpriteImage("Credit_LogoText", heroBox.transform, "01_Splash/Logo_NyawangSunda_Text.png", true);
            SetTopCenterRect(logoTxt.GetComponent<RectTransform>(), 0f, 152f, 224f, 33f);

            GameObject badgeTxt = CreateText("Credit_TeamTag", heroBox.transform, "Proyek Augmented Reality Budaya Sunda", 11, FontStyles.Bold, BrownSub, TextAlignmentOptions.Center);
            SetTopCenterRect(badgeTxt.GetComponent<RectTransform>(), 0f, 192f, 320f, 22f);

            RectTransform e1 = CreateCreditEntry(root.transform, 426f, "Programmer", "Ahmad Nabil Zain");
            RectTransform e2 = CreateCreditEntry(root.transform, 487f, "Asset Card", "Radithya Fauzi Subagja");
            RectTransform e3 = CreateCreditEntry(root.transform, 548f, "UI/UX Designer", "Faiz At Thariq");
            RectTransform e4 = CreateCreditEntry(root.transform, 609f, "3D Artist", "Mochammad Rashka Putra Nurjaman");

            ctrl.Configure(btnBack);
            ctrl.ConfigureAnimationTargets(hbRt, new[] { e1, e2, e3, e4 });
            return ctrl;
        }

        private static RectTransform CreateCreditEntry(Transform parent, float topY, string role, string personName)
        {
            GameObject wrap = new GameObject("Entry_" + role, typeof(RectTransform));
            wrap.transform.SetParent(parent, false);
            RectTransform wRt = wrap.GetComponent<RectTransform>();
            SetTopCenterRect(wRt, 0f, topY, 360f, 44f);

            GameObject roleGo = CreateText("Role_" + role, wrap.transform, role, 13, FontStyles.Bold, Terracotta, TextAlignmentOptions.Center);
            SetTopCenterRect(roleGo.GetComponent<RectTransform>(), 0f, 0f, 300f, 18f);

            GameObject nameGo = CreateText("Name_" + role, wrap.transform, personName, 13.5f, FontStyles.Bold, new Color32(0x18, 0x13, 0x11, 0xFF), TextAlignmentOptions.Center);
            SetTopCenterRect(nameGo.GetComponent<RectTransform>(), 0f, 18f, 340f, 20f);
            return wRt;
        }

        // ------------------------------------------------------------------
        // MODAL: CARA PAKAI (Figma node 160:744)
        // ------------------------------------------------------------------
        private static CaraPakaiModalController BuildCaraPakaiModal(Transform parent)
        {
            GameObject root = CreatePanel("Modal_CaraPakai", parent, new Color32(0x00, 0x00, 0x00, 0xD1));
            StretchFull(root.GetComponent<RectTransform>());
            CanvasGroup backdropCg = root.AddComponent<CanvasGroup>();
            CaraPakaiModalController ctrl = root.AddComponent<CaraPakaiModalController>();

            Button backdropBtn = root.AddComponent<Button>();
            backdropBtn.targetGraphic = root.GetComponent<Image>();
            backdropBtn.transition = Selectable.Transition.None;

            // Anchored bottom-center: sits cleanly down to y=917 behind Taskbar (step 3 finishes cleanly above Taskbar!)
            GameObject cardGo = CreateShapePanel("CaraPakai_Sheet", root.transform, ShapeTopSheet30, Color.white);
            RectTransform cardRt = cardGo.GetComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0f);
            cardRt.anchorMax = new Vector2(0.5f, 0f);
            cardRt.pivot = new Vector2(0.5f, 0f);
            cardRt.anchoredPosition = Vector2.zero;
            cardRt.sizeDelta = new Vector2(379f, 598f);

            // Prevent backdrop clicks when tapping card interior
            cardGo.GetComponent<Image>().raycastTarget = true;
            cardGo.AddComponent<Button>().transition = Selectable.Transition.None;

            GameObject subGo = CreateText("Lbl_Panduan", cardGo.transform, "Panduan Pengguna", 12, FontStyles.Bold, Terracotta, TextAlignmentOptions.Left);
            SetTopLeftRect(subGo.GetComponent<RectTransform>(), 25f, 20f, 180f, 16f);

            GameObject titleGo = CreateText("Lbl_Title", cardGo.transform, "CARA PAKAI SCAN AR", 16, FontStyles.Bold, new Color32(0x17, 0x17, 0x17, 0xFF), TextAlignmentOptions.Left);
            SetTopLeftRect(titleGo.GetComponent<RectTransform>(), 25f, 36f, 230f, 22f);

            Button btnClose = CreateSpriteButton("Btn_Close_CaraPakai", cardGo.transform, LoadSprite("00_Shared/Buttons/Btn_Close.png"), true);
            SetTopRightRect(btnClose.GetComponent<RectTransform>(), 24f, 22f, 31f, 31f);
            btnClose.gameObject.AddComponent<NyawangButtonFeedback>().Configure(1.08f, 0.90f);

            GameObject div = CreatePanel("Divider", cardGo.transform, WarmSurface);
            RectTransform divRt = div.GetComponent<RectTransform>();
            divRt.anchorMin = new Vector2(0f, 1f);
            divRt.anchorMax = new Vector2(1f, 1f);
            divRt.pivot = new Vector2(0.5f, 1f);
            divRt.anchoredPosition = new Vector2(0f, -66f);
            divRt.sizeDelta = new Vector2(0f, 1f);

            RectTransform s1 = CreateCaraPakaiStepCard(cardGo.transform, 84f, "1", "Siapkan Kartu Budaya",
                "Letakkan kartu fisik budaya sunda di atas meja rata dengan pencahayaan ruangan yang cukup dan tidak terlalu silau");
            RectTransform s2 = CreateCaraPakaiStepCard(cardGo.transform, 214f, "2", "Arahkan Kamera Ponsel",
                "Buka menu Scan AR dan sejajarkan kotak bidik (reticle) tepat ke permukaan gambar kartu (jarak 20-40 cm)");
            RectTransform s3 = CreateCaraPakaiStepCard(cardGo.transform, 344f, "3", "Eksplorasi Objek 3D",
                "Objek budaya akan muncul secara virtual");

            ctrl.Configure(btnClose, backdropBtn);
            ctrl.ConfigureAnimationTargets(cardRt, backdropCg, new[] { s1, s2, s3 });
            return ctrl;
        }

        private static RectTransform CreateCaraPakaiStepCard(Transform parent, float topY, string stepNum, string title, string body)
        {
            GameObject card = CreateShapePanel("StepCard_" + stepNum, parent, ShapeRounded15, WarmSurface);
            RectTransform rt = card.GetComponent<RectTransform>();
            SetTopCenterRect(rt, 0f, topY, 330f, 118f);

            GameObject numCircle = CreateShapePanel("NumCircle", card.transform, ShapeCircle, Terracotta);
            SetTopLeftRect(numCircle.GetComponent<RectTransform>(), 16f, 18f, 25f, 25f);
            GameObject numTxt = CreateText("Num", numCircle.transform, stepNum, 12.5f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            StretchFull(numTxt.GetComponent<RectTransform>());

            GameObject titleGo = CreateText("Title", card.transform, title, 14, FontStyles.Bold, new Color32(0x0F, 0x0F, 0x0F, 0xFF), TextAlignmentOptions.Left);
            SetTopLeftRect(titleGo.GetComponent<RectTransform>(), 56f, 20f, 254f, 20f);

            GameObject bodyGo = CreateText("Body", card.transform, body, 11.5f, FontStyles.Normal, new Color32(0x52, 0x52, 0x52, 0xFF), TextAlignmentOptions.TopLeft);
            bodyGo.GetComponent<TMP_Text>().textWrappingMode = TextWrappingModes.Normal;
            SetTopLeftRect(bodyGo.GetComponent<RectTransform>(), 56f, 44f, 254f, 64f);

            return rt;
        }

        // ------------------------------------------------------------------
        // OVERLAY: 7-STEP SPOTLIGHT TUTORIAL (Figma page 270:222)
        // ------------------------------------------------------------------
        private static TutorialOverlayController BuildTutorialOverlay(
            Transform parent,
            RectTransform scanCenterTarget,
            RectTransform cameraShutterTarget,
            RectTransform arBackTarget,
            RectTransform koleksiCardTarget,
            RectTransform caraPakaiCardTarget)
        {
            GameObject root = new GameObject("Overlay_Tutorial", typeof(RectTransform));
            root.transform.SetParent(parent, false);
            StretchFull(root.GetComponent<RectTransform>());
            TutorialOverlayController ctrl = root.AddComponent<TutorialOverlayController>();

            GameObject dimGo = CreatePanel("DimOverlay", root.transform, Color.white);
            StretchFull(dimGo.GetComponent<RectTransform>());
            Image dimImg = dimGo.GetComponent<Image>();
            dimImg.raycastTarget = true;

            Material spotlightMat = CreateOrLoadTutorialSpotlightMaterial();
            if (spotlightMat != null)
            {
                dimImg.material = spotlightMat;
            }
            else
            {
                dimImg.color = new Color32(0x00, 0x00, 0x00, 0xB8);
            }

            Button spotlightBtn = CreateButtonContainer("SpotlightTapArea", root.transform, Color.clear);
            spotlightBtn.gameObject.SetActive(false);

            // White Tooltip Card (332x76) with ultra-soft Gaussian ambient glow behind it
            GameObject boxGo = new GameObject("Tutorial_Tooltip_Box", typeof(RectTransform));
            boxGo.transform.SetParent(root.transform, false);
            RectTransform boxRt = boxGo.GetComponent<RectTransform>();
            SetTopCenterRect(boxRt, 0f, 667f, 332f, 76f);

            GameObject glowGo = CreatePanel("TooltipGlow", boxGo.transform, Color.white);
            StretchFull(glowGo.GetComponent<RectTransform>(), -34f, -34f, -34f, -34f);
            Image glowImg = glowGo.GetComponent<Image>();
            glowImg.raycastTarget = false;
            Material tooltipGlowMat = CreateOrLoadTutorialTooltipGlowMaterial();
            if (tooltipGlowMat != null)
            {
                glowImg.material = tooltipGlowMat;
                glowImg.color = new Color32(0xFF, 0xFE, 0xF5, 0xDA);
            }
            else
            {
                glowImg.sprite = LoadSprite(ShapeAmbientGlow);
                glowImg.type = Image.Type.Sliced;
                glowImg.color = new Color32(0xFF, 0xFD, 0xF7, 0xD2);
            }

            GameObject bgGo = CreateShapePanel("TooltipBG", boxGo.transform, ShapeRounded10, Color.white);
            StretchFull(bgGo.GetComponent<RectTransform>());
            bgGo.GetComponent<Image>().raycastTarget = true;

            GameObject bodyGo = CreateText("Tutorial_Body", boxGo.transform, "Selamat datang di Nyawang Sunda...", 12, FontStyles.Normal, Color.black, TextAlignmentOptions.TopLeft);
            StretchFull(bodyGo.GetComponent<RectTransform>(), 16f, 44f, 12f, 24f);
            bodyGo.GetComponent<TMP_Text>().textWrappingMode = TextWrappingModes.Normal;

            GameObject stepGo = CreateText("Tutorial_Step", boxGo.transform, "1/7", 9.5f, FontStyles.Bold, new Color32(0x9A, 0x8F, 0x85, 0xFF), TextAlignmentOptions.Left);
            SetBottomLeftRect(stepGo.GetComponent<RectTransform>(), 16f, 6f, 40f, 14f);

            GameObject titleGo = CreateText("Tutorial_Title", boxGo.transform, "", 12, FontStyles.Bold, DeepMaroon, TextAlignmentOptions.Left);
            titleGo.SetActive(false);

            Button btnSkip = CreateButtonContainer("Btn_TutorialSkip", boxGo.transform, Color.clear);
            SetBottomLeftRect(btnSkip.GetComponent<RectTransform>(), 54f, 5f, 56f, 16f);
            GameObject skipLbl = CreateText("Label", btnSkip.transform, "Lewati", 9.5f, FontStyles.Bold, MutedGrey, TextAlignmentOptions.Left);
            StretchFull(skipLbl.GetComponent<RectTransform>());

            Button btnNext = CreateButtonContainer("Btn_TutorialNext", boxGo.transform, Color.clear);
            SetBottomRightRect(btnNext.GetComponent<RectTransform>(), 10f, 6f, 64f, 32f);
            GameObject nextLbl = CreateText("Label", btnNext.transform, "", 11, FontStyles.Bold, Terracotta, TextAlignmentOptions.Right);
            StretchFull(nextLbl.GetComponent<RectTransform>(), 4f, 6f, 0f, 0f);

            GameObject arrowGo = CreateSpriteImage("Icon_Next_DoubleArrow", boxGo.transform, "03_Tutorial/Icon_Next_DoubleArrow.png", true);
            RectTransform arrowRt = arrowGo.GetComponent<RectTransform>();
            SetBottomRightRect(arrowRt, 16f, 12f, 15f, 15f);
            arrowGo.GetComponent<Image>().raycastTarget = false;

            ctrl.Configure(
                stepGo.GetComponent<TMP_Text>(),
                titleGo.GetComponent<TMP_Text>(),
                bodyGo.GetComponent<TMP_Text>(),
                boxRt,
                btnNext,
                nextLbl.GetComponent<TMP_Text>(),
                btnSkip);

            ctrl.ConfigureSpotlight(
                dimImg,
                spotlightBtn,
                arrowRt,
                scanCenterTarget,
                cameraShutterTarget,
                arBackTarget,
                koleksiCardTarget,
                caraPakaiCardTarget);

            return ctrl;
        }

        private static Material CreateOrLoadTutorialSpotlightMaterial()
        {
            const string matPath = "Assets/Materials/TutorialSpotlightMat.mat";
            Shader shader = Shader.Find("Nyawang/TutorialSpotlightOverlay");
            if (shader == null)
            {
                AssetDatabase.ImportAsset("Assets/Shaders/NyawangTutorialSpotlight.shader", ImportAssetOptions.ForceSynchronousImport);
                shader = Shader.Find("Nyawang/TutorialSpotlightOverlay");
            }
            if (shader == null) return null;

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(shader) { name = "TutorialSpotlightMat" };
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
                EditorUtility.SetDirty(mat);
            }

            mat.SetColor("_DimColor", new Color(0f, 0f, 0f, 0.72f));
            mat.SetColor("_RimColor", new Color(1f, 0.96f, 0.78f, 0.40f));
            mat.SetFloat("_EdgeFeatherPx", 5.5f);
            mat.SetFloat("_RimWidthPx", 16f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrLoadTutorialTooltipGlowMaterial()
        {
            const string matPath = "Assets/Materials/TutorialTooltipGlowMat.mat";
            Shader shader = Shader.Find("Nyawang/TutorialTooltipGlow");
            if (shader == null)
            {
                AssetDatabase.ImportAsset("Assets/Shaders/NyawangTutorialTooltipGlow.shader", ImportAssetOptions.ForceSynchronousImport);
                shader = Shader.Find("Nyawang/TutorialTooltipGlow");
            }
            if (shader == null) return null;

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(shader) { name = "TutorialTooltipGlowMat" };
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
                EditorUtility.SetDirty(mat);
            }

            mat.SetColor("_Color", new Color(1f, 0.992f, 0.95f, 0.85f));
            mat.SetVector("_QuadSizePx", new Vector4(400f, 144f, 0f, 0f));
            mat.SetVector("_InnerSizePx", new Vector4(332f, 76f, 0f, 0f));
            mat.SetFloat("_CornerRadiusPx", 10f);
            mat.SetFloat("_GlowSpreadPx", 28f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ------------------------------------------------------------------
        // SHARED BOTTOM TASKBAR (Figma node 136:322)
        // ------------------------------------------------------------------
        private static TaskbarController BuildTaskbar(Transform parent, out RectTransform scanCenterRtOut)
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

            CreateTaskbarTab(root.transform, "Tab_Beranda", 0.1007f, "Beranda", sprBerAct, new Vector2(25f, 25f), out Button bBer, out Image iBer, out TMP_Text tBer);
            CreateTaskbarTab(root.transform, "Tab_Koleksi", 0.2731f, "Koleksi", sprKolDef, new Vector2(28f, 26f), out Button bKol, out Image iKol, out TMP_Text tKol);
            CreateTaskbarTab(root.transform, "Tab_Panduan", 0.7051f, "Panduan", sprPanDef, new Vector2(28f, 22f), out Button bPan, out Image iPan, out TMP_Text tPan);
            CreateTaskbarTab(root.transform, "Tab_Credit", 0.8762f, "Credit", sprCreDef, new Vector2(26f, 23f), out Button bCre, out Image iCre, out TMP_Text tCre);

            // Yellow Notification Badge on Koleksi Tab (Figma #FFBE45 + #361209 text + pulse loop)
            GameObject badgeGo = CreateSpriteImage("Badge_Notif_Red", iKol.transform, "00_Shared/Taskbar/Badge_Notif_Red.png", true);
            SetTopRightRect(badgeGo.GetComponent<RectTransform>(), -7f, -6f, 19f, 19f);
            badgeGo.GetComponent<Image>().raycastTarget = false;
            badgeGo.AddComponent<NyawangIdleMotion>().Configure(NyawangIdleMotion.MotionKind.ScalePulse, 0.14f, 4.2f);
            GameObject badgeTxt = CreateText("Badge_Text", badgeGo.transform, "1", 11, FontStyles.Bold, new Color32(0x36, 0x12, 0x09, 0xFF), TextAlignmentOptions.Center);
            StretchFull(badgeTxt.GetComponent<RectTransform>());

            // Protruding Center Scan Button (65x65, transparent corners)
            Button btnScan = CreateSpriteButton("Btn_Scan_Center", root.transform, LoadSprite("00_Shared/Taskbar/Btn_Scan_Center.png"), true);
            scanCenterRtOut = btnScan.GetComponent<RectTransform>();
            scanCenterRtOut.anchorMin = new Vector2(0.5f, 0f);
            scanCenterRtOut.anchorMax = new Vector2(0.5f, 0f);
            scanCenterRtOut.pivot = new Vector2(0.5f, 0f);
            scanCenterRtOut.anchoredPosition = new Vector2(0f, 19f);
            scanCenterRtOut.sizeDelta = new Vector2(65f, 65f);
            btnScan.gameObject.AddComponent<NyawangButtonFeedback>().Configure(1.06f, 0.91f);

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
            tabGo.AddComponent<NyawangButtonFeedback>().Configure(1.04f, 0.93f);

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
            icon.raycastTarget = false;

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

            GameObject stageRoot = new GameObject("ARPreviewStageRoot");
            stageRoot.transform.position = new Vector3(0f, -5000f, 0f);

            GameObject lightGo = new GameObject("StageDirectionalLight");
            lightGo.transform.SetParent(stageRoot.transform, false);
            lightGo.transform.rotation = Quaternion.Euler(30f, -35f, 0f);
            Light dirLight = lightGo.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.intensity = 1.05f;
            dirLight.color = new Color(1f, 0.96f, 0.90f);

            GameObject fillGo = new GameObject("StageFillLight");
            fillGo.transform.SetParent(stageRoot.transform, false);
            fillGo.transform.rotation = Quaternion.Euler(-20f, 145f, 0f);
            Light fillLight = fillGo.AddComponent<Light>();
            fillLight.type = LightType.Directional;
            fillLight.intensity = 0.38f;
            fillLight.color = new Color(0.95f, 0.90f, 0.85f);

            GameObject camGo = new GameObject("ARPreviewCamera");
            camGo.transform.SetParent(stageRoot.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 0.56f, -3.50f);
            camGo.transform.localRotation = Quaternion.Euler(7f, 0f, 0f);
            Camera stageCam = camGo.AddComponent<Camera>();
            stageCam.clearFlags = CameraClearFlags.SolidColor;
            stageCam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            stageCam.cullingMask = 1 << 0;
            stageCam.fieldOfView = 34f;
            stageCam.targetTexture = targetRt;

            GameObject spinGo = new GameObject("ModelSpinRoot");
            spinGo.transform.SetParent(stageRoot.transform, false);
            spinRoot = spinGo.transform;

            CreateSummonRingObject(spinRoot, shader);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.60f, 0.56f);
            RenderSettings.ambientEquatorColor = new Color(0.46f, 0.42f, 0.38f);
            RenderSettings.ambientGroundColor = new Color(0.24f, 0.20f, 0.17f);

            GameObject kujangFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/VirDes_3D/Senjata/Kujang_Attack_Sequence.fbx");
            AnimationClip kujangClip = LoadPrimaryAnimationClip("Assets/Models/VirDes_3D/Senjata/Kujang_Attack_Sequence.fbx");
            GameObject batikFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/VirDes_3D/Batik/ATBM_TanpaLantai_Megamendung.fbx");
            AnimationClip batikClip = LoadPrimaryAnimationClip("Assets/Models/VirDes_3D/Batik/ATBM_TanpaLantai_Megamendung.fbx");
            GameObject rumahFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/VirDes_3D/RumahAdat/Jolopong_Tanpa_Hiasan.fbx");

            senjataModel = SpawnCategoryPlaceholder(spinRoot, "Placeholder_Senjata", kujangFbx, CulturalCategory.Senjata, ModelStageUtility.GetDefaultStageExtent(CulturalCategory.Senjata), null, matGold, kujangClip);
            batikModel = SpawnCategoryPlaceholder(spinRoot, "Placeholder_Batik", batikFbx, CulturalCategory.Batik, ModelStageUtility.GetDefaultStageExtent(CulturalCategory.Batik), null, matWood, batikClip);
            rumahModel = SpawnCategoryPlaceholder(spinRoot, "Placeholder_RumahAdat", rumahFbx, CulturalCategory.RumahAdat, ModelStageUtility.GetDefaultStageExtent(CulturalCategory.RumahAdat), null, matWood, null);
        }

        private static GameObject SpawnCategoryPlaceholder(
            Transform parent,
            string placeholderName,
            GameObject fbxPrefab,
            CulturalCategory category,
            float targetExtent,
            Texture2D optionalSwatch,
            Material fallbackMat,
            AnimationClip animationClip = null)
        {
            if (fbxPrefab != null)
            {
                GameObject spawned = ModelStageUtility.SpawnNormalizedModel(
                    fbxPrefab,
                    parent,
                    placeholderName,
                    targetExtent,
                    -0.32f,
                    ModelStageUtility.GetDefaultShowcaseEuler(category),
                    optionalSwatch,
                    animationClip);
                if (spawned != null)
                {
                    return spawned;
                }
            }

            GameObject fallback = new GameObject(placeholderName);
            fallback.transform.SetParent(parent, false);
            CreatePrimitivePart("FallbackMesh", fallback.transform, PrimitiveType.Cube, new Vector3(0f, 0.25f, 0f), new Vector3(0.6f, 0.6f, 0.6f), Vector3.zero, fallbackMat);
            return fallback;
        }

        private static void CreatePrimitivePart(string name, Transform parent, PrimitiveType type, Vector3 localPos, Vector3 localScale, Vector3 localEuler, Material mat)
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

        private static GameObject CreateSummonRingObject(Transform parent, Shader shader)
        {
            GameObject ringGo = new GameObject("ARSummonRing", typeof(MeshFilter), typeof(MeshRenderer));
            ringGo.transform.SetParent(parent, false);
            ringGo.transform.localPosition = new Vector3(0f, -0.326f, 0f);
            ringGo.transform.localRotation = Quaternion.identity;
            ringGo.transform.localScale = Vector3.one;

            Mesh ringMesh = CreateOrLoadSummonRingMesh();
            MeshFilter mf = ringGo.GetComponent<MeshFilter>();
            mf.sharedMesh = ringMesh;

            Material ringMat = CreateOrLoadSummonRingMaterial(shader);
            MeshRenderer mr = ringGo.GetComponent<MeshRenderer>();
            mr.sharedMaterial = ringMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;

            ringGo.SetActive(false);
            return ringGo;
        }

        private static Material CreateOrLoadSummonRingMaterial(Shader shader)
        {
            string matPath = MaterialsDir + "/Mat_ARSummonRing.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(shader) { color = GoldAccent };
                if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.78f);
                if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.80f);
                if (mat.HasProperty("_EmissionColor"))
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", new Color(0.45f, 0.33f, 0.08f, 1f));
                }
                AssetDatabase.CreateAsset(mat, matPath);
            }
            return mat;
        }

        private static Mesh CreateOrLoadSummonRingMesh()
        {
            string meshPath = MaterialsDir + "/ARSummonRingMesh.asset";
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (existing != null && existing.vertexCount > 100)
            {
                return existing;
            }
            if (existing != null)
            {
                AssetDatabase.DeleteAsset(meshPath);
            }

            List<Vector3> verts = new List<Vector3>();
            List<Vector3> normals = new List<Vector3>();
            List<int> tris = new List<int>();

            AppendBeveledRingBand(verts, normals, tris, 0.370f, 0.430f, 0.008f, 0f, 360f, 48);
            AppendBeveledRingBand(verts, normals, tris, 0.255f, 0.285f, 0.006f, 0f, 360f, 48);

            for (int q = 0; q < 4; q++)
            {
                float centerDeg = q * 90f;
                AppendBeveledRingBand(verts, normals, tris, 0.422f, 0.472f, 0.009f, centerDeg - 5f, centerDeg + 5f, 3);
            }

            Mesh mesh = new Mesh { name = "ARSummonRingMesh" };
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, meshPath);
            return mesh;
        }

        private static void AppendBeveledRingBand(
            List<Vector3> verts,
            List<Vector3> normals,
            List<int> tris,
            float rInner,
            float rOuter,
            float halfH,
            float startDeg,
            float endDeg,
            int segments)
        {
            float stepRad = ((endDeg - startDeg) * Mathf.Deg2Rad) / segments;
            float startRad = startDeg * Mathf.Deg2Rad;

            for (int i = 0; i < segments; i++)
            {
                float a0 = startRad + i * stepRad;
                float a1 = a0 + stepRad;
                float c0 = Mathf.Cos(a0), s0 = Mathf.Sin(a0);
                float c1 = Mathf.Cos(a1), s1 = Mathf.Sin(a1);

                Vector3 i0Top = new Vector3(c0 * rInner, halfH, s0 * rInner);
                Vector3 i1Top = new Vector3(c1 * rInner, halfH, s1 * rInner);
                Vector3 o0Top = new Vector3(c0 * rOuter, halfH, s0 * rOuter);
                Vector3 o1Top = new Vector3(c1 * rOuter, halfH, s1 * rOuter);

                Vector3 i0Bot = new Vector3(c0 * rInner, -halfH, s0 * rInner);
                Vector3 i1Bot = new Vector3(c1 * rInner, -halfH, s1 * rInner);
                Vector3 o0Bot = new Vector3(c0 * rOuter, -halfH, s0 * rOuter);
                Vector3 o1Bot = new Vector3(c1 * rOuter, -halfH, s1 * rOuter);

                // Top face (+Y)
                int b = verts.Count;
                verts.Add(i0Top); verts.Add(i1Top); verts.Add(o1Top); verts.Add(o0Top);
                for (int n = 0; n < 4; n++) normals.Add(Vector3.up);
                tris.Add(b + 0); tris.Add(b + 1); tris.Add(b + 2);
                tris.Add(b + 0); tris.Add(b + 2); tris.Add(b + 3);

                // Outer rim (+radial)
                b = verts.Count;
                verts.Add(o0Bot); verts.Add(o0Top); verts.Add(o1Top); verts.Add(o1Bot);
                normals.Add(new Vector3(c0, 0.25f, s0).normalized);
                normals.Add(new Vector3(c0, 0.25f, s0).normalized);
                normals.Add(new Vector3(c1, 0.25f, s1).normalized);
                normals.Add(new Vector3(c1, 0.25f, s1).normalized);
                tris.Add(b + 0); tris.Add(b + 1); tris.Add(b + 2);
                tris.Add(b + 0); tris.Add(b + 2); tris.Add(b + 3);

                // Inner rim (-radial)
                b = verts.Count;
                verts.Add(i0Bot); verts.Add(i1Top); verts.Add(i0Top); verts.Add(i1Bot);
                normals.Add(new Vector3(-c0, 0.25f, -s0).normalized);
                normals.Add(new Vector3(-c1, 0.25f, -s1).normalized);
                normals.Add(new Vector3(-c0, 0.25f, -s0).normalized);
                normals.Add(new Vector3(-c1, 0.25f, -s1).normalized);
                tris.Add(b + 0); tris.Add(b + 1); tris.Add(b + 2);
                tris.Add(b + 0); tris.Add(b + 3); tris.Add(b + 1);
            }
        }

        // ------------------------------------------------------------------
        // ASSETS & UI BUILD HELPERS
        // ------------------------------------------------------------------
        private static void EnsureDirectories()
        {
            string[] dirs = { "Assets/Scenes", MaterialsDir, RenderTexturesDir, FontsDir };
            for (int i = 0; i < dirs.Length; i++)
            {
                if (!Directory.Exists(dirs[i])) Directory.CreateDirectory(dirs[i]);
            }
        }

        private static void EnsureHeroKujangRenderSprite()
        {
            const string outputPath = SpriteRoot + "02_Home/Banner/Hero_Kujang_Visual.png";
            GameObject kujangFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/VirDes_3D/Senjata/Kujang_Attack_Sequence.fbx");
            if (kujangFbx == null) return;

            GameObject stageRoot = new GameObject("TmpHeroKujangRenderStage");
            stageRoot.transform.position = new Vector3(0f, 9200f, 0f);

            const int w = 512;
            const int h = 688;
            RenderTexture rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 4;
            RenderTexture prevActive = RenderTexture.active;

            try
            {
                GameObject model = ModelStageUtility.SpawnNormalizedModel(
                    kujangFbx,
                    stageRoot.transform,
                    "KujangHero",
                    1.0f,
                    -0.5f,
                    new Vector3(4f, -14f, -14f));
                if (model != null)
                {
                    model.transform.localPosition = Vector3.zero;
                }

                GameObject keyGo = new GameObject("KeyLight");
                keyGo.transform.SetParent(stageRoot.transform, false);
                keyGo.transform.rotation = Quaternion.Euler(26f, -38f, 0f);
                Light key = keyGo.AddComponent<Light>();
                key.type = LightType.Directional;
                key.intensity = 1.25f;
                key.color = new Color(1f, 0.98f, 0.95f);

                GameObject rimGo = new GameObject("RimLight");
                rimGo.transform.SetParent(stageRoot.transform, false);
                rimGo.transform.rotation = Quaternion.Euler(-15f, 148f, 0f);
                Light rim = rimGo.AddComponent<Light>();
                rim.type = LightType.Directional;
                rim.intensity = 0.65f;
                rim.color = new Color(0.84f, 0.91f, 1f);

                GameObject camGo = new GameObject("RenderCam");
                camGo.transform.SetParent(stageRoot.transform, false);
                camGo.transform.localPosition = new Vector3(0f, 0.02f, -2.05f);
                camGo.transform.localRotation = Quaternion.identity;
                Camera cam = camGo.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
                cam.fieldOfView = 32f;
                cam.nearClipPlane = 0.1f;
                cam.farClipPlane = 20f;
                cam.targetTexture = rt;
                cam.Render();

                RenderTexture.active = rt;
                Texture2D shot = new Texture2D(w, h, TextureFormat.RGBA32, false);
                shot.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                shot.Apply(false, false);
                byte[] png = shot.EncodeToPNG();
                UnityEngine.Object.DestroyImmediate(shot);

                string fullOut = Path.GetFullPath(outputPath);
                string dir = Path.GetDirectoryName(fullOut);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                File.WriteAllBytes(fullOut, png);
                AssetDatabase.ImportAsset(outputPath, ImportAssetOptions.ForceUpdate);
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            }
            finally
            {
                RenderTexture.active = prevActive;
                RenderTexture.ReleaseTemporary(rt);
                UnityEngine.Object.DestroyImmediate(stageRoot);
            }
        }

        private static void EnsureVuforiaConfiguration()
        {
            if (!Directory.Exists("Assets/Resources"))
            {
                Directory.CreateDirectory("Assets/Resources");
            }

            const string assetPath = "Assets/Resources/VuforiaConfiguration.asset";
            VuforiaConfiguration config = AssetDatabase.LoadAssetAtPath<VuforiaConfiguration>(assetPath);
            if (config == null)
            {
                config = VuforiaConfigurationEditor.LoadConfigurationObject();
            }
            if (config == null)
            {
                config = VuforiaConfiguration.Instance;
            }
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<VuforiaConfiguration>();
            }
            if (config != null)
            {
                string existingPath = AssetDatabase.GetAssetPath(config);
                if (string.IsNullOrEmpty(existingPath) || !existingPath.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase))
                {
                    config = UnityEngine.Object.Instantiate(config);
                    config.name = "VuforiaConfiguration";
                    AssetDatabase.CreateAsset(config, assetPath);
                }
                config.Vuforia.DelayedInitialization = true;
                config.PlayMode.PlayModeType = PlayModeType.WEBCAM;
                AcceptVuforiaEula(config);
                EditorUtility.SetDirty(config);
                AssetDatabase.SaveAssets();
            }
        }

        private static void AcceptVuforiaEula(VuforiaConfiguration config)
        {
            try
            {
                System.Reflection.Assembly editorAsm = typeof(VuforiaConfigurationEditor).Assembly;
                Type evuType = editorAsm.GetType("Vuforia.EditorClasses.EulaVersioningUtility");
                if (evuType != null)
                {
                    MethodInfo createMethod = evuType.GetMethod(
                        "CreateDefaultEulEulaVersioningUtility",
                        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                    object evu = createMethod?.Invoke(null, null);
                    if (evu != null)
                    {
                        MethodInfo acceptMethod = evuType.GetMethod(
                            "AcceptCurrentVuforiaVersion",
                            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                        acceptMethod?.Invoke(evu, null);
                    }
                }

                Type taskType = editorAsm.GetType("Vuforia.EditorClasses.SetEulaAcceptedInConfigTask");
                if (taskType != null)
                {
                    object task = Activator.CreateInstance(taskType, true);
                    taskType.GetMethod("Execute", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                        ?.Invoke(task, null);
                }

                if (config != null)
                {
                    EditorUtility.SetDirty(config);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[NyawangUISceneBuilder] Could not auto-accept Vuforia EULA: " + ex.Message);
            }
        }

        private static void ForceReimportShapeSprites()
        {
            bool anyReimported = false;

            if (Directory.Exists(SpriteRoot))
            {
                string[] allSprites = Directory.GetFiles(SpriteRoot, "*.png", SearchOption.AllDirectories);
                for (int i = 0; i < allSprites.Length; i++)
                {
                    string assetPath = allSprites[i].Replace('\\', '/');
                    if (AssetImporter.GetAtPath(assetPath) is TextureImporter importer)
                    {
                        bool needsUpdate =
                            importer.textureType != TextureImporterType.Sprite ||
                            importer.textureCompression != TextureImporterCompression.Uncompressed ||
                            importer.maxTextureSize < 2048 ||
                            importer.anisoLevel < 4 ||
                            importer.mipmapEnabled;

                        if (!needsUpdate && assetPath.Contains("/Shape_"))
                        {
                            needsUpdate = Mathf.Abs(importer.spritePixelsPerUnit - 300f) > 0.1f ||
                                (!assetPath.Contains("Shape_Circle") && importer.spriteBorder == Vector4.zero) ||
                                (assetPath.EndsWith("Shape_AmbientGlow.png") && importer.spriteBorder.x < 190f);
                        }

                        if (!needsUpdate && assetPath.Contains("/Loading/"))
                        {
                            TextureImporterSettings settings = new TextureImporterSettings();
                            importer.ReadTextureSettings(settings);
                            needsUpdate = settings.spriteMeshType != SpriteMeshType.FullRect;
                        }

                        if (needsUpdate)
                        {
                            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
                            anyReimported = true;
                        }
                    }
                }
            }

            if (anyReimported)
            {
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            }
        }

        private static void ForceReimportReplacementAssets()
        {
            bool changed = false;

            if (Directory.Exists("Assets/Markers_Printable"))
            {
                string[] allPngs = Directory.GetFiles("Assets/Markers_Printable", "*.png", SearchOption.TopDirectoryOnly);
                for (int i = 0; i < allPngs.Length; i++)
                {
                    string fileName = Path.GetFileName(allPngs[i]);
                    if (!fileName.StartsWith("marker_", StringComparison.OrdinalIgnoreCase)) continue;

                    string p = allPngs[i].Replace('\\', '/');
                    if (AssetImporter.GetAtPath(p) is TextureImporter ti)
                    {
                        TextureImporterPlatformSettings androidPs = ti.GetPlatformTextureSettings("Android");
                        bool androidOk = androidPs != null && androidPs.overridden && androidPs.maxTextureSize == 1024
                            && androidPs.format == TextureImporterFormat.RGB24
                            && androidPs.textureCompression == TextureImporterCompression.Uncompressed;

                        if (!ti.isReadable || ti.textureType != TextureImporterType.Default
                            || ti.textureCompression != TextureImporterCompression.Uncompressed
                            || ti.maxTextureSize != 1024 || !androidOk)
                        {
                            AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate);
                            changed = true;
                        }
                    }
                }
            }

            if (Directory.Exists("Assets/Models/Replacement_FBX"))
            {
                string[] models = Directory.GetFiles("Assets/Models/Replacement_FBX", "*.fbx", SearchOption.AllDirectories);
                for (int i = 0; i < models.Length; i++)
                {
                    string p = models[i].Replace('\\', '/');
                    if (AssetImporter.GetAtPath(p) is ModelImporter mi)
                    {
                        if (!mi.isReadable || !mi.useFileScale || mi.importBlendShapes)
                        {
                            AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate);
                            changed = true;
                        }
                    }
                }
            }

            if (changed)
            {
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            }
        }

        private static void EnsureTmpResources()
        {
            if (File.Exists("Assets/TextMesh Pro/Resources/TMP Settings.asset")) return;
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
            }
        }

        private static TMP_FontAsset ResolveTmpFont()
        {
            const string PrebakeChars =
                "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 " +
                ".,;:!?-_()/&+%@#'\"°•×—–…";

            TMP_FontAsset interRegular = CreateOrLoadTmpFontAsset("Inter_24pt-Regular.ttf", "Inter_24pt-Regular SDF.asset", true, PrebakeChars);
            TMP_FontAsset interMedium = CreateOrLoadTmpFontAsset("Inter_24pt-Medium.ttf", "Inter_24pt-Medium SDF.asset", false, PrebakeChars);
            TMP_FontAsset interSemiBold = CreateOrLoadTmpFontAsset("Inter_24pt-SemiBold.ttf", "Inter_24pt-SemiBold SDF.asset", false, PrebakeChars);
            TMP_FontAsset interBold = CreateOrLoadTmpFontAsset("Inter_24pt-Bold.ttf", "Inter_24pt-Bold SDF.asset", true, PrebakeChars);
            TMP_FontAsset interItalic = CreateOrLoadTmpFontAsset("Inter_24pt-Italic.ttf", "Inter_24pt-Italic SDF.asset", false, PrebakeChars);
            TMP_FontAsset interBoldItalic = CreateOrLoadTmpFontAsset("Inter_24pt-BoldItalic.ttf", "Inter_24pt-BoldItalic SDF.asset", false, PrebakeChars);
            TMP_FontAsset imFellDisplay = CreateOrLoadTmpFontAsset("IMFellGreatPrimerSC-Regular.ttf", "IMFellGreatPrimerSC-Regular SDF.asset", true, PrebakeChars);

            TMP_FontAsset libFallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");

            if (interRegular != null)
            {
                TMP_FontWeightPair[] weights = interRegular.fontWeightTable;
                if (weights != null && weights.Length >= 8)
                {
                    weights[4] = new TMP_FontWeightPair { regularTypeface = interRegular, italicTypeface = interItalic };
                    weights[5] = new TMP_FontWeightPair { regularTypeface = interMedium, italicTypeface = interItalic };
                    weights[6] = new TMP_FontWeightPair { regularTypeface = interSemiBold, italicTypeface = interItalic };
                    weights[7] = new TMP_FontWeightPair { regularTypeface = interBold, italicTypeface = interBoldItalic };
                }

                if (interRegular.fallbackFontAssetTable == null)
                {
                    interRegular.fallbackFontAssetTable = new List<TMP_FontAsset>();
                }
                if (imFellDisplay != null && !interRegular.fallbackFontAssetTable.Contains(imFellDisplay))
                {
                    interRegular.fallbackFontAssetTable.Add(imFellDisplay);
                }
                if (libFallback != null && !interRegular.fallbackFontAssetTable.Contains(libFallback))
                {
                    interRegular.fallbackFontAssetTable.Add(libFallback);
                }

                EditorUtility.SetDirty(interRegular);

                TMP_Settings settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>("Assets/TextMesh Pro/Resources/TMP Settings.asset")
                    ?? Resources.Load<TMP_Settings>("TMP Settings");
                if (settings != null)
                {
                    SerializedObject so = new SerializedObject(settings);
                    SerializedProperty prop = so.FindProperty("m_defaultFontAsset");
                    if (prop != null && prop.objectReferenceValue != interRegular)
                    {
                        prop.objectReferenceValue = interRegular;
                        so.ApplyModifiedPropertiesWithoutUndo();
                        EditorUtility.SetDirty(settings);
                    }
                }

                AssetDatabase.SaveAssets();
                return interRegular;
            }

            if (libFallback != null) return libFallback;
            TMP_Settings fallbackSettings = Resources.Load<TMP_Settings>("TMP Settings");
            if (fallbackSettings != null && TMP_Settings.defaultFontAsset != null) return TMP_Settings.defaultFontAsset;
            string fallbackPath = FontsDir + "/FallbackRuntimeSDF.asset";
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fallbackPath);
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

        private static TMP_FontAsset CreateOrLoadTmpFontAsset(string ttfFileName, string sdfAssetFileName, bool prebakeChars, string sampleChars)
        {
            string ttfPath = FontsDir + "/" + ttfFileName;
            string assetPath = FontsDir + "/" + sdfAssetFileName;
            Font sourceFont = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (sourceFont == null)
            {
                return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            }

            TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (existing != null &&
                existing.sourceFontFile == sourceFont &&
                existing.atlasTextures != null &&
                existing.atlasTextures.Length > 0 &&
                existing.atlasTextures[0] != null &&
                existing.material != null)
            {
                if (prebakeChars)
                {
                    existing.TryAddCharacters(sampleChars, out _);
                    EditorUtility.SetDirty(existing);
                }
                return existing;
            }

            if (existing != null)
            {
                AssetDatabase.DeleteAsset(assetPath);
            }

            TMP_FontAsset fa = TMP_FontAsset.CreateFontAsset(
                sourceFont,
                72,
                7,
                GlyphRenderMode.SDFAA,
                1024,
                1024,
                AtlasPopulationMode.Dynamic,
                true);
            if (fa == null)
            {
                return null;
            }

            string assetBaseName = Path.GetFileNameWithoutExtension(sdfAssetFileName);
            fa.name = assetBaseName;
            if (fa.atlasTextures != null && fa.atlasTextures.Length > 0 && fa.atlasTextures[0] != null)
            {
                fa.atlasTextures[0].name = assetBaseName + " Atlas";
            }
            if (fa.material != null)
            {
                fa.material.name = assetBaseName + " Material";
            }

            AssetDatabase.CreateAsset(fa, assetPath);
            if (fa.atlasTextures != null && fa.atlasTextures.Length > 0 && fa.atlasTextures[0] != null)
            {
                AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
            }
            if (fa.material != null)
            {
                AssetDatabase.AddObjectToAsset(fa.material, fa);
            }

            if (prebakeChars)
            {
                fa.TryAddCharacters(sampleChars, out _);
            }

            EditorUtility.SetDirty(fa);
            AssetDatabase.SaveAssets();
            return fa;
        }

        private static Sprite TryLoadBuiltinUISprite()
        {
            try { return AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"); }
            catch { return null; }
        }

        private static RenderTexture CreateOrLoadRenderTexture()
        {
            const int rtWidth = 720;
            const int rtHeight = 1312;
            string rtPath = RenderTexturesDir + "/ARStageRT.renderTexture";
            RenderTexture existing = AssetDatabase.LoadAssetAtPath<RenderTexture>(rtPath);
            if (existing != null)
            {
                if (existing.width == rtWidth && existing.height == rtHeight) return existing;
                AssetDatabase.DeleteAsset(rtPath);
            }
            RenderTexture rt = new RenderTexture(rtWidth, rtHeight, 24, RenderTextureFormat.ARGB32)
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
            mat = new Material(shader) { color = color };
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
            go.GetComponent<Image>().color = color;
            return go;
        }

        private static GameObject CreateShapePanel(string name, Transform parent, string shapeRelPath, Color color)
        {
            GameObject go = CreatePanel(name, parent, color);
            Image img = go.GetComponent<Image>();
            Sprite spr = LoadSprite(shapeRelPath);
            if (spr != null)
            {
                img.sprite = spr;
                img.type = shapeRelPath == ShapeCircle ? Image.Type.Simple : Image.Type.Sliced;
                img.preserveAspect = shapeRelPath == ShapeCircle;
            }
            else if (_uiSprite != null)
            {
                img.sprite = _uiSprite;
                img.type = Image.Type.Sliced;
            }
            return go;
        }

        private static Button CreateShapeButton(string name, Transform parent, string shapeRelPath, string labelText, float fontSize, Color textColor, Color bgColor)
        {
            GameObject go = CreateShapePanel(name, parent, shapeRelPath, bgColor);
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();
            go.AddComponent<NyawangButtonFeedback>().Configure(1.03f, 0.95f);
            GameObject txt = CreateText("Label", go.transform, labelText, fontSize, FontStyles.Bold, textColor, TextAlignmentOptions.Center);
            StretchFull(txt.GetComponent<RectTransform>());
            return btn;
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

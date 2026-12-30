using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using NyawangSunda.Data;
using NyawangSunda.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Image = UnityEngine.UI.Image;
using Object = UnityEngine.Object;

namespace NyawangSunda.Tests.PlayMode
{
    public class NyawangPlayModeTests
    {
        private IEnumerator LoadMainSceneRoutine()
        {
            SceneManager.LoadScene(0);
            yield return null;
            yield return null;
            Canvas.ForceUpdateCanvases();
        }

        private static Transform FindDeep(Transform root, string name)
        {
            if (root == null) return null;
            if (root.name == name) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindDeep(root.GetChild(i), name);
                if (found != null) return found;
            }
            return null;
        }

        private static T FindRequired<T>(Transform root, string name) where T : Component
        {
            Transform tr = FindDeep(root, name);
            Assert.IsNotNull(tr, "Required GameObject not found: " + name);
            T comp = tr.GetComponent<T>();
            Assert.IsNotNull(comp, "Component " + typeof(T).Name + " missing on " + name);
            return comp;
        }

        [UnityTest]
        public IEnumerator Splash_IdleHiddenAndSmoothRadialFillTransition()
        {
            yield return LoadMainSceneRoutine();

            NyawangUIManager uiManager = Object.FindFirstObjectByType<NyawangUIManager>();
            Assert.IsNotNull(uiManager);
            Assert.AreEqual(AppScreen.Splash, uiManager.CurrentScreen);

            GameObject canvasGo = GameObject.Find("NyawangCanvas");
            Assert.IsNotNull(canvasGo);
            Transform vp = canvasGo.transform.Find("PhoneViewport");
            Transform splashTr = vp.Find("Screen_Splash");
            Assert.IsNotNull(splashTr);
            Assert.IsTrue(splashTr.gameObject.activeSelf);

            SplashScreenController splashCtrl = splashTr.GetComponent<SplashScreenController>();
            Transform spinnerTr = splashTr.Find("Loading_Spinner");
            Transform trackTr = splashTr.Find("Loading_Spinner_Track");
            Assert.IsNotNull(spinnerTr);
            Assert.IsNotNull(trackTr);

            // Idle state must hide spinner cleanly (Figma 96:148)
            Assert.IsFalse(spinnerTr.gameObject.activeSelf, "Spinner must be inactive at Splash idle.");
            Assert.IsFalse(trackTr.gameObject.activeSelf, "Spinner track must be inactive at Splash idle.");
            Assert.IsFalse(splashCtrl.IsLoading);

            Button enterBtn = FindRequired<Button>(splashTr, "Btn_MasukBeranda");
            enterBtn.onClick.Invoke();

            yield return null;
            Assert.IsTrue(splashCtrl.IsLoading, "Splash must enter loading transition on click.");
            Assert.IsTrue(spinnerTr.gameObject.activeSelf, "Loading_Spinner must become active when loading starts.");
            Assert.IsTrue(trackTr.gameObject.activeSelf, "Loading_Spinner_Track must become active when loading starts.");

            Image spinnerImg = spinnerTr.GetComponent<Image>();
            Assert.AreEqual(Image.Type.Filled, spinnerImg.type);
            Assert.AreEqual(Image.FillMethod.Radial360, spinnerImg.fillMethod);
            Assert.AreEqual("Loading_Spinner_05", spinnerImg.sprite.name);

            float firstFill = -1f;
            float minFill = 2f;
            float maxFill = -1f;
            bool sawRotationChange = false;
            float firstRotZ = spinnerTr.localEulerAngles.z;

            RectTransform spinnerRt = spinnerTr.GetComponent<RectTransform>();
            RectTransform trackRt = trackTr.GetComponent<RectTransform>();
            Assert.AreEqual(new Vector2(0.5f, 0.5f), spinnerRt.pivot, "Spinner must pivot around exact center (0.5, 0.5) so it doesn't orbit like a figure-8.");
            Assert.AreEqual(new Vector2(0.5f, 0.5f), trackRt.pivot, "Spinner track must share exact center pivot.");

            float waitStart = Time.unscaledTime;
            while (splashCtrl.IsLoading && Time.unscaledTime - waitStart < 2.2f)
            {
                Assert.AreEqual("Loading_Spinner_05", spinnerImg.sprite.name, "Spinner must NEVER swap back to frame 01.");
                Assert.Less(Vector2.Distance(spinnerRt.anchoredPosition, trackRt.anchoredPosition), 0.5f, "Spinner must stay concentric with track.");
                float curFill = spinnerImg.fillAmount;
                if (firstFill < 0f) firstFill = curFill;
                if (curFill < minFill) minFill = curFill;
                if (curFill > maxFill) maxFill = curFill;
                Assert.Less(curFill, 0.90f, $"Spinner arc must stay open (<0.90) instead of freezing as a static closed ring (cur={curFill}).");

                if (Mathf.Abs(Mathf.DeltaAngle(firstRotZ, spinnerTr.localEulerAngles.z)) > 5f)
                {
                    sawRotationChange = true;
                }
                yield return null;
            }

            Assert.Greater(maxFill - Mathf.Min(firstFill, minFill), 0.20f, $"Radial fillAmount must breathe cleanly during loading (first={firstFill}, min={minFill}, max={maxFill}).");
            Assert.IsTrue(sawRotationChange, "Loading_Spinner must rotate continuously during loading.");
            Assert.AreEqual(AppScreen.Home, uiManager.CurrentScreen, "After loading finishes, app must navigate to Home.");
        }

        [UnityTest]
        public IEnumerator ResponsiveViewport_MaintainsPhone412x917AcrossAspectRatios()
        {
            yield return LoadMainSceneRoutine();

            GameObject canvasGo = GameObject.Find("NyawangCanvas");
            Assert.IsNotNull(canvasGo);
            RectTransform canvasRt = canvasGo.GetComponent<RectTransform>();
            RectTransform vpRt = FindRequired<RectTransform>(canvasGo.transform, "PhoneViewport");
            Transform backdropTr = canvasGo.transform.Find("DesktopOuterBackdrop");
            Assert.IsNotNull(backdropTr);

            // 1. Live scene viewport must respect 412:917 portrait framing (never widen!)
            float liveW = vpRt.rect.width;
            float liveH = vpRt.rect.height;
            float expectedAspect = 412f / 917f;
            float liveAspect = liveW / Mathf.Max(1f, liveH);
            Assert.AreEqual(expectedAspect, liveAspect, 0.02f, $"Live PhoneViewport aspect {liveW}x{liveH} drifted from 412:917.");

            if (canvasRt.rect.width > 10f && canvasRt.rect.height > 10f)
            {
                float parentAspect = canvasRt.rect.width / canvasRt.rect.height;
                if (Mathf.Abs(parentAspect - expectedAspect) > 0.015f)
                {
                    Assert.IsTrue(backdropTr.gameObject.activeSelf, "Outer backdrop must surround PhoneViewport when aspect != 9:20.");
                }
            }

            // 2. Test explicit simulated parent container across all target desktop & mobile aspect ratios
            GameObject testCanvasGo = new GameObject("TestAspectCanvas", typeof(RectTransform), typeof(Canvas));
            testCanvasGo.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            RectTransform testParent = testCanvasGo.GetComponent<RectTransform>();

            GameObject outerBd = new GameObject("OuterBd", typeof(RectTransform));
            outerBd.transform.SetParent(testParent, false);
            RectTransform bdL = new GameObject("L", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>(); bdL.SetParent(outerBd.transform, false);
            RectTransform bdR = new GameObject("R", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>(); bdR.SetParent(outerBd.transform, false);
            RectTransform bdT = new GameObject("T", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>(); bdT.SetParent(outerBd.transform, false);
            RectTransform bdB = new GameObject("B", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>(); bdB.SetParent(outerBd.transform, false);
            GameObject hintGo = new GameObject("DesktopHint", typeof(RectTransform)); hintGo.transform.SetParent(bdL, false);

            GameObject borderGo = new GameObject("Border", typeof(RectTransform));
            borderGo.transform.SetParent(testParent, false);
            RectTransform borderRt = borderGo.GetComponent<RectTransform>();

            RectTransform simVp = new GameObject("SimPhoneViewport", typeof(RectTransform)).GetComponent<RectTransform>();
            simVp.SetParent(testParent, false);

            ResponsiveViewportFitter fitter = testCanvasGo.AddComponent<ResponsiveViewportFitter>();
            fitter.Configure(simVp, outerBd);
            fitter.ConfigureFramePanels(bdL, bdR, bdT, bdB, borderRt);

            Vector2[] testSizes =
            {
                new Vector2(1920f, 1080f), // Desktop 16:9
                new Vector2(800f, 600f),   // 4:3
                new Vector2(800f, 800f),   // 1:1
                new Vector2(517.5f, 920f), // Mobile 9:16 (wider than 412:917)
                new Vector2(412f, 917f),   // Exact Figma 9:20
                new Vector2(300f, 900f)    // Ultra-narrow mobile
            };

            try
            {
                foreach (Vector2 size in testSizes)
                {
                    testParent.sizeDelta = size;
                    yield return null;
                    fitter.ForceRefresh();

                    float vw = simVp.rect.width;
                    float vh = simVp.rect.height;
                    float vAspect = vw / Mathf.Max(1f, vh);
                    float pAspect = size.x / size.y;

                    Assert.AreEqual(expectedAspect, vAspect, 0.015f, $"Simulated ratio {size.x}x{size.y} produced bad PhoneViewport {vw}x{vh}.");
                    Assert.LessOrEqual(vw, size.x + 0.5f, $"Viewport width {vw} overflowed parent {size.x}.");
                    Assert.LessOrEqual(vh, size.y + 0.5f, $"Viewport height {vh} overflowed parent {size.y}.");

                    if (Mathf.Abs(pAspect - expectedAspect) > 0.015f)
                    {
                        Assert.IsTrue(outerBd.activeSelf, $"Backdrop should be active on {size.x}x{size.y}.");
                        // PhoneFrameBorder sits 4px outside each edge of PhoneViewport (+8 total width/height) and shares uniform frameScale
                        Assert.AreEqual(vw + 8f, borderRt.sizeDelta.x, 0.5f, "PhoneFrameBorder width must wrap PhoneViewport (+4px each side).");
                        Assert.AreEqual(vh + 8f, borderRt.sizeDelta.y, 0.5f, "PhoneFrameBorder height must wrap PhoneViewport (+4px top/bottom).");

                        float visualW = vw * simVp.localScale.x;
                        float visualH = vh * simVp.localScale.y;
                        float sideStripW = (size.x - visualW) * 0.5f;
                        Assert.AreEqual(sideStripW, bdL.sizeDelta.x, 0.5f);
                        Assert.AreEqual(sideStripW, bdR.sizeDelta.x, 0.5f);
                        Assert.AreEqual(sideStripW >= 150f, hintGo.activeSelf, "DesktopHint must hide when side strip < 150px.");

                        if (pAspect > 0.65f)
                        {
                            float borderVisualH = borderRt.sizeDelta.y * borderRt.localScale.y;
                            Assert.LessOrEqual(borderVisualH, size.y + 0.5f, $"PhoneFrameBorder vertical bounds ({borderVisualH}) must fit inside {size.y} without clipping.");
                            Assert.GreaterOrEqual(size.y - visualH, 20f, "Wide desktop aspect should include outer vertical bezel around phone frame.");
                        }
                    }
                    else
                    {
                        Assert.IsFalse(outerBd.activeSelf, "Exact 412x917 should hide outer backdrop.");
                        Assert.IsFalse(borderGo.activeSelf, "Exact 412x917 should hide border.");
                    }
                }
            }
            finally
            {
                Object.Destroy(testCanvasGo);
            }
        }

        [UnityTest]
        public IEnumerator CameraAR_And_VuforiaBridge_NeverDeadBlackAndSupportsFallbackScan()
        {
            List<string> errors = new List<string>();
            string capturedTestPhotoPath = null;
            string prevUnlockedPrefs = PlayerPrefs.GetString("NyawangSunda_UnlockedIds_v1", string.Empty);
            Vuforia.PlayModeType prevPlayMode = Vuforia.VuforiaConfiguration.Instance != null
                ? Vuforia.VuforiaConfiguration.Instance.PlayMode.PlayModeType
                : Vuforia.PlayModeType.WEBCAM;
            void LogHandler(string msg, string stack, LogType type)
            {
                if (type == LogType.Exception) errors.Add(msg);
                if (type == LogType.Error && msg != null && (msg.Contains("Developer Agreement") || msg.Contains("referenced script")))
                {
                    errors.Add(msg);
                }
            }

            Application.logMessageReceived += LogHandler;
            try
            {
                yield return LoadMainSceneRoutine();

                NyawangUIManager uiManager = Object.FindFirstObjectByType<NyawangUIManager>();
                CameraARController camCtrl = Object.FindFirstObjectByType<CameraARController>(FindObjectsInactive.Include);
                VuforiaARBridge arBridge = Object.FindFirstObjectByType<VuforiaARBridge>(FindObjectsInactive.Include);
                Assert.IsNotNull(camCtrl);
                Assert.IsNotNull(arBridge);

                // Navigate to CameraAR
                uiManager.NavigateTo(AppScreen.CameraAR, false);
                yield return null;
                Assert.AreEqual(AppScreen.CameraAR, uiManager.CurrentScreen);

                // Wait for Vuforia/webcam probe up to 5.5s (3 candidate resolutions * 1.6s max if offline virtual cam)
                float waitStart = Time.unscaledTime;
                Transform camTr = camCtrl.transform;
                GameObject fallbackGo = camTr.Find("FallbackBackdrop").gameObject;
                GameObject rawPreviewGo = camTr.Find("WebCamPreview").gameObject;
                TMP_Text hintTxt = FindRequired<TMP_Text>(camTr, "HintStatusText");

                while (Time.unscaledTime - waitStart < 5.5f)
                {
                    if (camCtrl.IsUsingVuforia || (camCtrl.IsUsingWebcam && rawPreviewGo.activeSelf) || !camCtrl.IsProbingCamera)
                    {
                        break;
                    }
                    yield return null;
                }

                // Wait a moment if probe finished to fallback
                yield return new WaitForSecondsRealtime(0.2f);

                RawImage camRawImg = rawPreviewGo.GetComponent<RawImage>();
                string pxInfo = "n/a";
                if (camRawImg.texture is WebCamTexture wct && wct.width > 16)
                {
                    Color c0 = wct.GetPixel(wct.width / 2, wct.height / 2);
                    Color c1 = wct.GetPixel(10, 10);
                    pxInfo = $"c0={c0} c1={c1} rot={wct.videoRotationAngle} mir={wct.videoVerticallyMirrored} upd={wct.didUpdateThisFrame}";
                }
                TestContext.Out.WriteLine($"[CameraDiag] devices={WebCamTexture.devices.Length} ({string.Join(",", System.Array.ConvertAll(WebCamTexture.devices, d => d.name))}) usingWebcam={camCtrl.IsUsingWebcam} usingVuforia={camCtrl.IsUsingVuforia} rawActive={rawPreviewGo.activeSelf} fallbackActive={fallbackGo.activeSelf} tex={(camRawImg.texture != null ? camRawImg.texture.width + "x" + camRawImg.texture.height : "null")} {pxInfo} hint='{hintTxt.text}' wait={(Time.unscaledTime - waitStart):F2}s");

                bool hasLiveFeed = camCtrl.IsUsingVuforia || rawPreviewGo.activeSelf;
                if (!hasLiveFeed)
                {
                    // Must NEVER show dead black WebCamPreview when no frame arrived
                    Assert.IsTrue(fallbackGo.activeSelf, "FallbackBackdrop must remain visible when no live webcam/Vuforia frames arrive.");
                    Assert.IsFalse(rawPreviewGo.activeSelf, "WebCamPreview must stay inactive without a valid frame.");
                }
                else
                {
                    Assert.IsFalse(fallbackGo.activeSelf, "FallbackBackdrop should hide when live camera feed is active.");
                    if (camRawImg.texture is WebCamTexture activeWct && activeWct.width > 16)
                    {
                        Color mid = activeWct.GetPixel(activeWct.width / 2, activeWct.height / 2);
                        Color corner = activeWct.GetPixel(10, 10);
                        Assert.IsTrue(mid.r + mid.g + mid.b > 0.01f || corner.r + corner.g + corner.b > 0.01f || activeWct.didUpdateThisFrame,
                            $"WebCamPreview should never remain active over a frozen solid-black buffer (mid={mid}, corner={corner}).");
                    }
                    else if (camRawImg.texture is Texture2D nativeTex)
                    {
                        Assert.Greater(nativeTex.width, 16, "Native DirectShow camera texture must have valid resolution.");
                        Assert.Greater(nativeTex.height, 16, "Native DirectShow camera texture must have valid resolution.");
                    }
                }

                Assert.IsFalse(string.IsNullOrEmpty(hintTxt.text), "Camera status hint must be populated.");
                Assert.IsFalse(hintTxt.text.Contains("\u2014"), "Camera status hint must not contain AI em-dashes.");

                // Explicit test: Vuforia Engine initializes cleanly in SIMULATOR mode without manual LicenseKey popups or error handlers
                if (arBridge.IsVuforiaInitialized || arBridge.IsVuforiaRunning)
                {
                    arBridge.DeactivateAR();
                    yield return null;
                }
                arBridge.SetEditorPlayMode(Vuforia.PlayModeType.SIMULATOR);
                arBridge.ActivateAR();
                float vWait = 0f;
                while (vWait < 2.5f && !arBridge.IsVuforiaRunning)
                {
                    vWait += Time.unscaledDeltaTime;
                    yield return null;
                }
                Assert.IsTrue(arBridge.IsVuforiaInitialized, "Vuforia Engine must initialize cleanly via installed package & pre-accepted EULA.");
                Assert.IsTrue(arBridge.IsVuforiaRunning, "Vuforia Engine must reach running state in Simulator mode.");
                TestContext.Out.WriteLine($"[VuforiaDiag] dbTargets={arBridge.LoadedDatabaseTargetCount} runtimeTargets={arBridge.LoadedRuntimeTargetCount} webcam='{arBridge.ActiveWebcamDeviceName}'");
                Assert.IsNull(arBridge.GetComponent<DefaultInitializationErrorHandler>());
                arBridge.DeactivateAR();
                arBridge.SetEditorPlayMode(prevPlayMode);
                yield return null;

                // Utility button must strictly switch rear/front camera (never fake mirror rear camera on single-device PC) and NOT open SimDrawer
                Transform simDrawer = camTr.Find("SimDrawer");
                bool beforeMirror = camCtrl.IsMirroredHorizontally;
                Button utilityBtn = FindRequired<Button>(camTr, "Btn_Camera_Utility");
                utilityBtn.onClick.Invoke();
                yield return new WaitForSecondsRealtime(0.25f);
                Assert.IsFalse(simDrawer.gameObject.activeSelf, "Btn_Camera_Utility must switch camera rather than opening SimDrawer.");
                if (WebCamTexture.devices != null && WebCamTexture.devices.Length <= 1)
                {
                    Assert.AreEqual(beforeMirror, camCtrl.IsMirroredHorizontally,
                        "Single-camera PC must NOT fake camera switch by mirroring rear preview.");
                }

                // Orientation toggle adapts PhoneViewport + CameraAR layout between Portrait (412x917) and Landscape (917x412)
                ResponsiveViewportFitter vpFitter = Object.FindFirstObjectByType<ResponsiveViewportFitter>();
                Assert.IsNotNull(vpFitter);
                Assert.IsFalse(vpFitter.IsLandscapeActive, "CameraAR must start in Portrait when Desktop screen is in Portrait default.");
                Button orientBtn = FindRequired<Button>(camTr, "Btn_Camera_Orientation");
                orientBtn.onClick.Invoke();
                yield return null;
                Assert.IsTrue(vpFitter.IsLandscapeActive, "Switching to Landscape orientation must adapt PhoneViewport to Landscape.");
                RectTransform phoneVpRt = camTr.parent.GetComponent<RectTransform>();
                Assert.AreEqual(917f, phoneVpRt.sizeDelta.x, 1f);
                Assert.AreEqual(412f, phoneVpRt.sizeDelta.y, 1f);
                // Switch back to Auto/Portrait cleanly
                orientBtn.onClick.Invoke();
                orientBtn.onClick.Invoke();
                yield return null;
                Assert.IsFalse(vpFitter.IsLandscapeActive);

                // Open SimDrawer via top-right Demo button and click an item card -> must unlock and navigate to ARResult cleanly
                Button demoDrawerBtn = FindRequired<Button>(camTr, "Btn_DemoSimDrawer");
                demoDrawerBtn.onClick.Invoke();
                yield return new WaitForSecondsRealtime(0.35f);

                Assert.IsTrue(simDrawer.gameObject.activeSelf, "SimDrawer must open on Demo pill button click.");

                Transform simListContent = FindDeep(simDrawer, "Content");
                Assert.IsNotNull(simListContent);
                Button firstItemBtn = null;
                for (int i = 0; i < simListContent.childCount; i++)
                {
                    Transform child = simListContent.GetChild(i);
                    if (child.gameObject.activeSelf)
                    {
                        firstItemBtn = child.GetComponent<Button>();
                        if (firstItemBtn != null) break;
                    }
                }
                Assert.IsNotNull(firstItemBtn, "SimDrawer must populate active cultural card buttons.");
                firstItemBtn.onClick.Invoke();

                // Wait scan feedback duration (0.28s) + screen transition
                yield return new WaitForSecondsRealtime(0.75f);
                Assert.AreEqual(AppScreen.ARResult, uiManager.CurrentScreen, "Scanning a card in SimDrawer must open ARResult.");
                Assert.IsFalse(camCtrl.IsUsingWebcam, "Leaving CameraAR must stop WebCamTexture.");
                Assert.IsFalse(arBridge.IsVuforiaRunning, "Leaving CameraAR must stop Vuforia.");

                // Regression: when a card (e.g. Julang Ngapak) is tracked in CameraAR:
                // - If live camera is active, Shutter captures & saves real AR photo (person + card + 3D model),
                //   shows PhotoCaptureOverlay, and Info 3D opens Julang Ngapak on ARResult.
                // - Pressing Back from ARResult MUST return to CameraAR (not Home).
                uiManager.NavigateTo(AppScreen.CameraAR, false);
                yield return null;
                float camWait = Time.unscaledTime;
                while (Time.unscaledTime - camWait < 3.5f)
                {
                    if (camCtrl.IsUsingVuforia || camCtrl.IsUsingWebcam || !camCtrl.IsProbingCamera) break;
                    yield return null;
                }
                CulturalItemData julangTarget = CulturalDatabase.CreateAll().Find(x => x.id == "julang");
                Assert.IsNotNull(julangTarget);
                var recMethod = typeof(CameraARController).GetMethod("HandleVuforiaTargetRecognized",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                Assert.IsNotNull(recMethod);
                recMethod.Invoke(camCtrl, new object[] { julangTarget });
                Button shutterBtn = FindRequired<Button>(camTr, "Btn_Camera_Shutter");
                shutterBtn.onClick.Invoke();
                yield return new WaitForSecondsRealtime(0.85f);

                if (camCtrl.IsUsingVuforia || camCtrl.IsUsingWebcam || camCtrl.IsUsingNativeDirectShow)
                {
                    Assert.IsTrue(camCtrl.IsPhotoPreviewOpen, "Shutter with live camera must capture AR photo and open PhotoCaptureOverlay.");
                    Assert.IsFalse(string.IsNullOrEmpty(camCtrl.LastSavedPhotoPath), "Saved AR photo path must be populated.");
                    capturedTestPhotoPath = camCtrl.LastSavedPhotoPath;
                    Assert.IsTrue(System.IO.File.Exists(capturedTestPhotoPath), "Captured AR photo PNG must exist on disk: " + capturedTestPhotoPath);
                    Assert.AreEqual("julang", camCtrl.LastCapturedPhotoItem?.id);

                    FindRequired<Button>(camTr, "Btn_Photo_Info").onClick.Invoke();
                    yield return new WaitForSecondsRealtime(0.45f);
                }

                Assert.AreEqual(AppScreen.ARResult, uiManager.CurrentScreen);
                Transform arResultTr = camTr.parent.Find("Screen_ARResult");
                TMP_Text resTitle = FindRequired<TMP_Text>(arResultTr, "Result_Title");
                Assert.AreEqual("Julang Ngapak", resTitle.text, "Shutter must open the currently tracked Julang Ngapak card.");

                FindRequired<Button>(arResultTr, "Btn_Back_Result").onClick.Invoke();
                yield return new WaitForSecondsRealtime(0.45f);
                Assert.AreEqual(AppScreen.CameraAR, uiManager.CurrentScreen, "Back button from ARResult scanned in CameraAR must return to CameraAR.");

                Assert.AreEqual(0, errors.Count, "Unhandled exceptions occurred: " + string.Join("; ", errors));
            }
            finally
            {
                if (!string.IsNullOrEmpty(capturedTestPhotoPath) && System.IO.File.Exists(capturedTestPhotoPath))
                {
                    try { System.IO.File.Delete(capturedTestPhotoPath); } catch { }
                }
                Application.logMessageReceived -= LogHandler;
                if (Vuforia.VuforiaConfiguration.Instance != null)
                {
                    Vuforia.VuforiaConfiguration.Instance.PlayMode.PlayModeType = prevPlayMode;
                }
                if (string.IsNullOrEmpty(prevUnlockedPrefs))
                {
                    PlayerPrefs.DeleteKey("NyawangSunda_UnlockedIds_v1");
                }
                else
                {
                    PlayerPrefs.SetString("NyawangSunda_UnlockedIds_v1", prevUnlockedPrefs);
                }
                PlayerPrefs.Save();
            }
        }

        [UnityTest]
        public IEnumerator Catalog_ARResultSheetDrag_Tutorial7Steps_And_RapidNavigation()
        {
            string prevUnlockedPrefs = PlayerPrefs.GetString("NyawangSunda_UnlockedIds_v1", string.Empty);
            try
            {
                PlayerPrefs.DeleteKey("NyawangSunda_UnlockedIds_v1");
                PlayerPrefs.Save();
                yield return LoadMainSceneRoutine();

                NyawangUIManager uiManager = Object.FindFirstObjectByType<NyawangUIManager>();
                GameObject canvasGo = GameObject.Find("NyawangCanvas");
                Transform vp = canvasGo.transform.Find("PhoneViewport");

                // 1. Catalog opens on Senjata (ScrollSpy doesn't wrongly jump to RumahAdat)
                uiManager.NavigateTo(AppScreen.Catalog, false);
                yield return null;
                yield return null;

                CatalogScreenController catalog = FindRequired<CatalogScreenController>(vp, "Screen_Catalog");
                Assert.AreEqual(CulturalCategory.Senjata, catalog.ActiveCategory, "Catalog must start on Senjata.");

                Button tabBatik = FindRequired<Button>(catalog.transform, "Tab_Batik");
                tabBatik.onClick.Invoke();
                yield return new WaitForSecondsRealtime(0.45f);
                Assert.AreEqual(CulturalCategory.Batik, catalog.ActiveCategory);

                Button tabRumah = FindRequired<Button>(catalog.transform, "Tab_Rumah");
                tabRumah.onClick.Invoke();
                yield return new WaitForSecondsRealtime(0.45f);
                Assert.AreEqual(CulturalCategory.RumahAdat, catalog.ActiveCategory);

                // Reset progress lock state check: locked card must deterministically show LockedToast
                Button tabSenjata = FindRequired<Button>(catalog.transform, "Tab_Senjata");
                tabSenjata.onClick.Invoke();
                yield return new WaitForSecondsRealtime(0.45f);

                CollectionProgressService progress = Object.FindFirstObjectByType<CollectionProgressService>();
                Button demoBtn = FindRequired<Button>(catalog.transform, "Btn_DemoToggle");
                Assert.AreEqual(0, progress.UnlockedCount, "Test precondition: progress must start locked at 0.");
                Button firstCardBtn = FindRequired<Button>(catalog.transform, "CatalogCard_0");
                firstCardBtn.onClick.Invoke();
                yield return null;
                Assert.IsTrue(catalog.transform.Find("LockedToast").gameObject.activeSelf, "Clicking locked card must show toast.");
                demoBtn.onClick.Invoke();
                yield return null;

            // Open unlocked card 0 -> ARResult
            FindRequired<Button>(catalog.transform, "CatalogCard_0").onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.45f);
            Assert.AreEqual(AppScreen.ARResult, uiManager.CurrentScreen);

            // 2. ARResult text layout width + drag vs click suppression bug
            Transform arTr = vp.Find("Screen_ARResult");
            ARResultController arCtrl = arTr.GetComponent<ARResultController>();
            Canvas.ForceUpdateCanvases();
            yield return null;

            RectTransform ciriTextRt = FindRequired<RectTransform>(arTr, "Text_Ciri Khas");
            RectTransform sejTextRt = FindRequired<RectTransform>(arTr, "Text_Sejarah");
            Assert.GreaterOrEqual(ciriTextRt.rect.width, 150f, "Text_Ciri Khas must NOT collapse to 0px width.");
            Assert.GreaterOrEqual(sejTextRt.rect.width, 150f, "Text_Sejarah must NOT collapse to 0px width.");
            Assert.IsFalse(arCtrl.IsSheetExpanded);

            Button headerPillBtn = FindRequired<Button>(arTr, "BottomSheet_HeaderPill");
            ARSheetDragHandler dragHandler = headerPillBtn.GetComponent<ARSheetDragHandler>();
            Assert.IsNotNull(dragHandler);

            EventSystem es = Object.FindFirstObjectByType<EventSystem>();
            PointerEventData ped = new PointerEventData(es) { position = new Vector2(200f, 100f) };
            dragHandler.OnBeginDrag(ped);
            ped.position = new Vector2(200f, 360f);
            dragHandler.OnDrag(ped);
            dragHandler.OnEndDrag(ped);
            // Simulate Unity UGUI firing onClick immediately on release after dragging!
            headerPillBtn.onClick.Invoke();
            yield return null;

            Assert.IsTrue(arCtrl.IsSheetExpanded, "Drag upward + same-frame onClick must KEEP sheet expanded instead of toggling back closed.");

            // 3. Full 7-step Interactive Tutorial
            uiManager.NavigateTo(AppScreen.Home, false);
            yield return null;

            CaraPakaiModalController caraPakai = FindRequired<CaraPakaiModalController>(vp, "Modal_CaraPakai");
            FindRequired<Button>(vp, "Btn_Menu_CaraPakai").onClick.Invoke();
            yield return null;
            Assert.IsTrue(caraPakai.IsOpen);

            TutorialOverlayController tutorial = FindRequired<TutorialOverlayController>(vp, "Overlay_Tutorial");
            tutorial.BeginTutorial();
            yield return null;
            Assert.IsFalse(caraPakai.IsOpen, "Starting tutorial while CaraPakai modal is open must auto-close the modal.");
            Assert.AreEqual(7, tutorial.TotalSteps);
            Assert.AreEqual(0, tutorial.CurrentStep);
            Assert.IsTrue(tutorial.gameObject.activeSelf);

            Transform nextArrow = FindDeep(tutorial.transform, "Icon_Next_DoubleArrow");
            Button tutorialNextBtn = FindRequired<Button>(tutorial.transform, "Btn_TutorialNext");
            TMP_Text nextLabel = tutorialNextBtn.GetComponentInChildren<TMP_Text>(true);
            Assert.IsTrue(nextArrow.gameObject.activeInHierarchy, "Step 1 must display Icon_Next_DoubleArrow so user can click Next.");
            Assert.AreEqual("", nextLabel.text);

            // Step 1 -> 2 via actual button click, then 2 -> 3 -> 4 -> 5 -> 6 -> 7
            tutorialNextBtn.onClick.Invoke();
            yield return null;
            Assert.AreEqual(1, tutorial.CurrentStep);
            for (int step = 1; step < 6; step++)
            {
                tutorial.AdvanceStep();
                yield return null;
                Assert.AreEqual(step + 1, tutorial.CurrentStep);
            }

            Assert.AreEqual(6, tutorial.CurrentStep, "Should be on final Step 7 (index 6).");
            Assert.AreEqual("Selesai", nextLabel.text, "Final step button must read 'Selesai'.");
            Assert.IsFalse(nextArrow.gameObject.activeSelf, "Icon_Next_DoubleArrow must hide on Step 7 so it doesn't overlap 'Selesai'.");

            tutorial.AdvanceStep();
            yield return null;
            Assert.IsFalse(tutorial.gameObject.activeSelf, "Advancing past Step 7 must close Tutorial overlay.");
            Assert.AreEqual(AppScreen.Home, uiManager.CurrentScreen);

                // 4. Per-item real .fbx switching verification in ARResult via Catalog card selection
                Transform spinRootTr = FindDeep(GameObject.Find("ARPreviewStageRoot").transform, "ModelSpinRoot");
                Assert.IsNotNull(spinRootTr);
                Transform kujangModel = spinRootTr.Find("Model_kujang");
                Assert.IsNotNull(kujangModel, "Step 2 clicking CatalogCard_0 must spawn real FBX Model_kujang.");
                int kujangMeshCount = kujangModel.GetComponentsInChildren<MeshFilter>(true).Length + kujangModel.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length;
                Assert.Greater(kujangMeshCount, 0, "Model_kujang must carry FBX MeshFilter or SkinnedMeshRenderer.");
                CulturalModelAnimator kujangAnim = kujangModel.GetComponentInChildren<CulturalModelAnimator>(true);
                Assert.IsNotNull(kujangAnim, "Model_kujang must attach CulturalModelAnimator.");
                Assert.IsTrue(kujangAnim.IsPlaying, "Model_kujang animation PlayableGraph must be playing.");

                var cardCases = new (int cardIndex, string expectedId, bool expectAnim)[]
                {
                    (1, "bedog", true),
                    (4, "megamendung", true),
                    (5, "merak", true),
                    (9, "jolopong", false),
                    (11, "tagog", false)
                };

                for (int idx = 0; idx < cardCases.Length; idx++)
                {
                    uiManager.NavigateTo(AppScreen.Catalog, false);
                    yield return null;
                    FindRequired<Button>(catalog.transform, "CatalogCard_" + cardCases[idx].cardIndex).onClick.Invoke();
                    yield return null;

                    string targetId = cardCases[idx].expectedId;
                    Transform modelChild = spinRootTr.Find("Model_" + targetId);
                    Assert.IsNotNull(modelChild, $"ARResult must spawn real FBX Model_{targetId} under ModelSpinRoot.");
                    Assert.IsTrue(modelChild.gameObject.activeSelf, $"Model_{targetId} must be active when inspected.");
                    int childMeshCount = modelChild.GetComponentsInChildren<MeshFilter>(true).Length + modelChild.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length;
                    Assert.Greater(childMeshCount, 0, $"Model_{targetId} must contain MeshFilter or SkinnedMeshRenderer meshes.");
                    if (cardCases[idx].expectAnim)
                    {
                        CulturalModelAnimator anim = modelChild.GetComponentInChildren<CulturalModelAnimator>(true);
                        Assert.IsNotNull(anim, $"Model_{targetId} must attach CulturalModelAnimator.");
                        Assert.IsTrue(anim.IsPlaying, $"Model_{targetId} animation PlayableGraph must be playing.");
                    }
                }

                // 4b. Catalog scroll position & active tab persistence when returning from ARResult
                uiManager.NavigateTo(AppScreen.Catalog, false);
                yield return null;
                ScrollRect catalogScroll = FindRequired<ScrollRect>(catalog.transform, "CatalogGridScroll");
                FindRequired<Button>(catalog.transform, "Tab_Rumah").onClick.Invoke();
                yield return new WaitForSecondsRealtime(0.45f);
                Assert.AreEqual(CulturalCategory.RumahAdat, catalog.ActiveCategory, "Tab_Rumah must activate RumahAdat.");
                Assert.LessOrEqual(catalogScroll.verticalNormalizedPosition, 0.12f, "Catalog scroll must settle at RumahAdat near bottom.");

                FindRequired<Button>(catalog.transform, "CatalogCard_9").onClick.Invoke();
                yield return new WaitForSecondsRealtime(0.4f);
                Assert.AreEqual(AppScreen.ARResult, uiManager.CurrentScreen, "Clicking CatalogCard_9 must open ARResult.");

                FindRequired<Button>(arTr, "Btn_Back_Result").onClick.Invoke();
                yield return new WaitForSecondsRealtime(0.45f);
                Assert.AreEqual(AppScreen.Catalog, uiManager.CurrentScreen, "Back button from ARResult must return to Catalog.");
                Assert.AreEqual(CulturalCategory.RumahAdat, catalog.ActiveCategory, "Returning from ARResult must keep RumahAdat tab active.");
                Assert.LessOrEqual(catalogScroll.verticalNormalizedPosition, 0.15f, "Returning from ARResult must preserve scroll position instead of resetting to top.");

                // 5. Rapid navigation stress check
                uiManager.NavigateTo(AppScreen.Catalog, true);
                uiManager.NavigateTo(AppScreen.Credit, true);
                uiManager.NavigateTo(AppScreen.CameraAR, false);
                uiManager.NavigateTo(AppScreen.Home, false);
                yield return null;
                Assert.AreEqual(AppScreen.Home, uiManager.CurrentScreen);
            }
            finally
            {
                if (string.IsNullOrEmpty(prevUnlockedPrefs))
                {
                    PlayerPrefs.DeleteKey("NyawangSunda_UnlockedIds_v1");
                }
                else
                {
                    PlayerPrefs.SetString("NyawangSunda_UnlockedIds_v1", prevUnlockedPrefs);
                }
                PlayerPrefs.Save();
            }
        }

        [UnityTest]
        public IEnumerator ARStage_DragResumesAutoRotate_AndSupportsScrollAndPinchZoom()
        {
            yield return LoadMainSceneRoutine();

            NyawangUIManager uiManager = Object.FindFirstObjectByType<NyawangUIManager>();
            Assert.IsNotNull(uiManager);

            GameObject canvasGo = GameObject.Find("NyawangCanvas");
            Transform vp = canvasGo.transform.Find("PhoneViewport");
            Transform arTr = vp.Find("Screen_ARResult");
            ARResultController arCtrl = arTr.GetComponent<ARResultController>();
            Assert.IsNotNull(arCtrl);

            CulturalItemData kujang = CulturalDatabase.CreateAll()[0];
            arCtrl.ShowItem(kujang, true);
            uiManager.NavigateTo(AppScreen.ARResult, false);
            yield return null;

            ARStageDragHandler dragHandler = arTr.GetComponentInChildren<ARStageDragHandler>(true);
            Assert.IsNotNull(dragHandler, "ARStageDragHandler must exist inside Screen_ARResult.");
            Camera stageCam = FindRequired<Camera>(GameObject.Find("ARPreviewStageRoot").transform, "ARPreviewCamera");
            EventSystem es = Object.FindFirstObjectByType<EventSystem>();

            // 1. Drag rotates model, releasing automatically resumes auto-rotate
            float yawBefore = arCtrl.CurrentYaw;
            PointerEventData p1 = new PointerEventData(es) { pointerId = 1, position = new Vector2(200f, 400f), delta = new Vector2(80f, 0f) };
            dragHandler.OnPointerDown(p1);
            dragHandler.OnDrag(p1);
            float yawAfterDrag = arCtrl.CurrentYaw;
            Assert.Greater(Mathf.Abs(yawAfterDrag - yawBefore), 15f, "Dragging stage must rotate model yaw.");
            Assert.IsTrue(arCtrl.IsAutoRotating, "Dragging must not permanently disable auto-rotate.");

            dragHandler.OnPointerUp(p1);
            yield return new WaitForSecondsRealtime(0.75f);
            Assert.Greater(arCtrl.CurrentYaw, yawAfterDrag + 2f, "Auto-rotate must resume automatically after pointer release.");

            // 2. PC scroll wheel zoom
            PointerEventData scrollData = new PointerEventData(es) { scrollDelta = new Vector2(0f, 4f) };
            dragHandler.OnScroll(scrollData);
            yield return new WaitForSecondsRealtime(0.25f);
            float zoomAfterScroll = arCtrl.TargetZoom;
            Assert.Greater(zoomAfterScroll, 1.25f, "Mouse scroll up must zoom in.");
            Assert.Less(stageCam.fieldOfView, 30f, "Stage camera FOV must narrow when zooming in.");

            // 3. Mobile 2-finger pinch zoom (must zoom without jumping yaw)
            float yawBeforePinch = arCtrl.CurrentYaw;
            PointerEventData touch1 = new PointerEventData(es) { pointerId = 10, position = new Vector2(150f, 400f) };
            PointerEventData touch2 = new PointerEventData(es) { pointerId = 11, position = new Vector2(250f, 400f) };
            dragHandler.OnPointerDown(touch1);
            dragHandler.OnPointerDown(touch2);
            touch2.position = new Vector2(360f, 400f);
            touch2.delta = new Vector2(110f, 0f);
            dragHandler.OnDrag(touch2);
            dragHandler.OnPointerUp(touch1);
            dragHandler.OnPointerUp(touch2);
            yield return null;
            Assert.Greater(arCtrl.TargetZoom, zoomAfterScroll, "2-finger pinch spread must increase zoom.");
            Assert.Less(Mathf.Abs(arCtrl.CurrentYaw - yawBeforePinch), 1f, "2-finger pinch must not jump model yaw.");

            // 4. Double-tap resets zoom and FOV back to default
            PointerEventData tap1 = new PointerEventData(es) { pointerId = 20, position = new Vector2(200f, 400f) };
            dragHandler.OnPointerDown(tap1);
            dragHandler.OnPointerUp(tap1);
            yield return null;
            dragHandler.OnPointerDown(tap1);
            dragHandler.OnPointerUp(tap1);
            yield return null;
            Assert.AreEqual(1f, arCtrl.TargetZoom, 0.02f, "Double-tap must reset target zoom to 1f.");
            Assert.AreEqual(34f, stageCam.fieldOfView, 0.25f, "Double-tap must reset camera FOV to 34 deg.");
        }
    }
}

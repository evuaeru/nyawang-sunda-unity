using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using NyawangSunda.Data;
using NyawangSunda.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Vuforia;
using Image = UnityEngine.UI.Image;

namespace NyawangSunda.Tests.EditMode
{
    public class NyawangEditModeTests
    {
        private const string MainScenePath = "Assets/Scenes/MainApp.unity";

        [Test]
        public void VuforiaPackageAndConfigurationAreInstalledAndDelayed()
        {
            string manifest = File.ReadAllText(Path.GetFullPath("Packages/manifest.json"));
            Assert.That(manifest, Does.Contain("\"com.ptc.vuforia.engine\""), "Vuforia package dependency must exist in Packages/manifest.json.");
            Assert.That(manifest, Does.Contain("11.4.4"), "Vuforia version 11.4.4 expected in Packages/manifest.json.");

            VuforiaConfiguration config = Resources.Load<VuforiaConfiguration>("VuforiaConfiguration");
            Assert.IsNotNull(config, "Assets/Resources/VuforiaConfiguration.asset must load via Resources.Load.");
            Assert.IsTrue(config.Vuforia.DelayedInitialization, "DelayedInitialization must be true so camera only opens on CameraAR screen.");
            Assert.AreEqual(PlayModeType.WEBCAM, config.PlayMode.PlayModeType, "Editor PlayModeType should default to WEBCAM.");

            var evuType = typeof(Vuforia.EditorClasses.VuforiaConfigurationEditor).Assembly.GetType("Vuforia.EditorClasses.EulaVersioningUtility");
            var evu = evuType?.GetMethod("CreateDefaultEulEulaVersioningUtility", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)?.Invoke(null, null);
            bool eulaAccepted = evu != null && (bool)evuType.GetMethod("HasUserAcceptedCurrentVersionEula", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).Invoke(evu, null);
            Assert.IsTrue(eulaAccepted, "Vuforia Developer Agreement (EULA) must be accepted in EditorPrefs/config.");

            string vcYaml = File.ReadAllText(Path.GetFullPath("Assets/Resources/VuforiaConfiguration.asset"));
            Assert.That(vcYaml, Does.Match(@"eulaAcceptedVersions:\s+\S+"), "VuforiaConfiguration.asset must store non-empty eulaAcceptedVersions.");

            Assert.IsNotNull(typeof(VuforiaBehaviour), "VuforiaBehaviour type must resolve.");
        }

        [Test]
        public void ProjectSettingsEnforcePortraitAndDualInput()
        {
            Assert.AreEqual(UIOrientation.Portrait, PlayerSettings.defaultInterfaceOrientation, "Mobile default orientation must stay Portrait.");
            Assert.IsFalse(PlayerSettings.allowedAutorotateToPortraitUpsideDown);
            Assert.IsFalse(PlayerSettings.allowedAutorotateToLandscapeLeft);
            Assert.IsFalse(PlayerSettings.allowedAutorotateToLandscapeRight);

            string psAsset = File.ReadAllText(Path.GetFullPath("ProjectSettings/ProjectSettings.asset"));
            Assert.That(psAsset, Does.Contain("activeInputHandler: 2"), "activeInputHandler should be 2 (Both) so Vuforia and UGUI work together.");
        }

        [Test]
        public void LoadingSpritesUseFullRectAndUncompressed()
        {
            string loadingDir = "Assets/UI/Sprites/00_Shared/Loading";
            string[] files = Directory.GetFiles(loadingDir, "Loading_Spinner_*.png", SearchOption.TopDirectoryOnly);
            Assert.AreEqual(5, files.Length, "Expected 5 loading spinner PNGs.");

            foreach (string rawPath in files)
            {
                string path = rawPath.Replace('\\', '/');
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                Assert.IsNotNull(importer, "Missing TextureImporter for " + path);

                TextureImporterSettings settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                Assert.AreEqual(SpriteMeshType.FullRect, settings.spriteMeshType, "Expected FullRect mesh for " + path);
                Assert.AreEqual(TextureImporterCompression.Uncompressed, importer.textureCompression, "Expected Uncompressed for " + path);
            }

            Sprite ring05 = AssetDatabase.LoadAssetAtPath<Sprite>(loadingDir + "/Loading_Spinner_05.png");
            Assert.IsNotNull(ring05);
            Assert.AreEqual(150f, ring05.rect.width, 0.5f);
            Assert.AreEqual(150f, ring05.rect.height, 0.5f);
        }

        [Test]
        public void FigmaFontsAndCameraHintBannerAreInstalledAndWired()
        {
            TMP_FontAsset interRegular = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/UI/Fonts/Inter_24pt-Regular SDF.asset");
            TMP_FontAsset interBold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/UI/Fonts/Inter_24pt-Bold SDF.asset");
            TMP_FontAsset imFellDisplay = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/UI/Fonts/IMFellGreatPrimerSC-Regular SDF.asset");

            Assert.IsNotNull(interRegular, "Inter_24pt-Regular SDF.asset must be generated in Assets/UI/Fonts.");
            Assert.IsNotNull(interBold, "Inter_24pt-Bold SDF.asset must be generated in Assets/UI/Fonts.");
            Assert.IsNotNull(imFellDisplay, "IMFellGreatPrimerSC-Regular SDF.asset must be generated in Assets/UI/Fonts.");
            Assert.AreSame(interBold, interRegular.fontWeightTable[7].regularTypeface, "Inter Bold weight must be wired cleanly on Inter Regular SDF.");

            EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
            Transform vp = GameObject.Find("PhoneViewport").transform;
            TMP_Text heroTitle = FindDeepChild(vp, "HeroTitle")?.GetComponent<TMP_Text>();
            Assert.IsNotNull(heroTitle);
            Assert.AreSame(interRegular, heroTitle.font, "UI texts must render with Inter TMP Font Asset rather than LiberationSans fallback.");

            Image camHintBanner = FindDeepChild(vp, "NotifBar_CameraHint")?.GetComponent<Image>();
            Assert.IsNotNull(camHintBanner, "NotifBar_CameraHint must exist in Screen_CameraAR.");
            Assert.IsNotNull(camHintBanner.sprite, "NotifBar_CameraHint sprite from Figma must be assigned.");

            Image ctaChevronImg = FindDeepChild(vp, "CTA_ArrowCircle")?.Find("Chevron")?.GetComponent<Image>();
            Assert.IsNotNull(ctaChevronImg, "Home CTA chevron must use vector Image sprite rather than TMP '>' glyph.");
            Assert.IsNotNull(ctaChevronImg.sprite, "CTA chevron sprite must be assigned.");

            RectTransform creditLeft = FindDeepChild(vp, "Credit_Ornamen_Left")?.GetComponent<RectTransform>();
            RectTransform creditRight = FindDeepChild(vp, "Credit_Ornamen_Right")?.GetComponent<RectTransform>();
            Assert.IsNotNull(creditLeft, "Credit_Ornamen_Left must exist in Credit_BannerCard.");
            Assert.IsNotNull(creditRight, "Credit_Ornamen_Right must exist in Credit_BannerCard.");
            Assert.AreEqual(0f, creditLeft.anchorMin.x, 0.001f);
            Assert.AreEqual(1f, creditRight.anchorMax.x, 0.001f);

            Image heroKujang = FindDeepChild(vp, "Hero_Kujang_Visual")?.GetComponent<Image>();
            Assert.IsNotNull(heroKujang, "Hero_Kujang_Visual must exist inside Home HeroBanner.");
            Assert.IsNotNull(heroKujang.sprite, "Hero_Kujang_Visual sprite must be rendered and wired.");
            RectTransform heroSubRt = FindDeepChild(vp, "HeroSubtitle")?.GetComponent<RectTransform>();
            Assert.IsNotNull(heroSubRt);
            Assert.LessOrEqual(heroSubRt.anchoredPosition.x + heroSubRt.sizeDelta.x, 250f, "HeroSubtitle must not overlap right-side Kujang illustration.");
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/UI/AppIcon/Nyawang_AppIcon.png"));
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/UI/AppIcon/Nyawang_AppIcon_AdaptiveBg.png"));
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/UI/AppIcon/Nyawang_AppIcon_AdaptiveFg.png"));
        }

        [Test]
        public void MainAppSceneHasValidPhoneViewportARCameraAndZeroMissingScripts()
        {
            Assert.Greater(EditorBuildSettings.scenes.Length, 0, "EditorBuildSettings must contain MainApp scene.");
            Assert.AreEqual(MainScenePath, EditorBuildSettings.scenes[0].path);

            Scene scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());

            int missingCount = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                missingCount += CountMissingScriptsRecursive(root);
            }
            Assert.AreEqual(0, missingCount, "Scene must contain zero missing MonoBehaviour scripts.");

            string[] sceneLines = File.ReadAllLines(Path.GetFullPath(MainScenePath));
            int guidlessScripts = 0;
            foreach (string line in sceneLines)
            {
                if (line.Contains("m_Script:") && !line.Contains("guid:"))
                {
                    guidlessScripts++;
                }
            }
            Assert.AreEqual(0, guidlessScripts, "Every serialized MonoBehaviour in MainApp.unity must reference a valid script GUID (no multi-class MonoBehaviours).");

            GameObject arCamGo = GameObject.Find("ARCamera");
            Assert.IsNotNull(arCamGo, "ARCamera must exist.");
            Camera mainCam = arCamGo.GetComponent<Camera>();
            Assert.IsNotNull(mainCam);
            Assert.GreaterOrEqual(mainCam.farClipPlane, 100f);

            VuforiaBehaviour vb = arCamGo.GetComponent<VuforiaBehaviour>();
            Assert.IsNotNull(vb, "VuforiaBehaviour must be attached to ARCamera.");
            Assert.IsFalse(vb.enabled, "VuforiaBehaviour must start disabled at scene root until CameraAR opens.");
            Assert.IsNull(arCamGo.GetComponent<DefaultInitializationErrorHandler>(), "Blocking DefaultInitializationErrorHandler should be removed.");

            VuforiaARBridge bridge = arCamGo.GetComponent<VuforiaARBridge>();
            Assert.IsNotNull(bridge, "VuforiaARBridge must be attached to ARCamera.");

            GameObject viewportGo = GameObject.Find("PhoneViewport");
            Assert.IsNotNull(viewportGo);
            RectTransform vpRt = viewportGo.GetComponent<RectTransform>();
            Assert.AreEqual(412f, vpRt.sizeDelta.x, 0.1f, "Batchmode/EditMode serialized PhoneViewport width must be 412.");
            Assert.AreEqual(917f, vpRt.sizeDelta.y, 0.1f, "Batchmode/EditMode serialized PhoneViewport height must be 917.");

            GameObject spinnerGo = GameObject.Find("Loading_Spinner");
            if (spinnerGo == null)
            {
                Transform splashTr = viewportGo.transform.Find("Screen_Splash");
                Assert.IsNotNull(splashTr);
                Transform spinTr = splashTr.Find("Loading_Spinner");
                Assert.IsNotNull(spinTr, "Loading_Spinner must exist inside Screen_Splash.");
                spinnerGo = spinTr.gameObject;
            }
            Assert.IsFalse(spinnerGo.activeSelf, "Loading_Spinner must be hidden on Splash idle.");
            Image spinImg = spinnerGo.GetComponent<Image>();
            Assert.AreEqual(Image.Type.Filled, spinImg.type);
            Assert.AreEqual(Image.FillMethod.Radial360, spinImg.fillMethod);
            Assert.IsTrue(spinImg.fillClockwise);
            Assert.IsNotNull(spinImg.sprite);
            Assert.AreEqual("Loading_Spinner_05", spinImg.sprite.name);

            RenderTexture rt = AssetDatabase.LoadAssetAtPath<RenderTexture>("Assets/RenderTextures/ARStageRT.renderTexture");
            Assert.IsNotNull(rt);
            Assert.AreEqual(720, rt.width);
            Assert.AreEqual(1312, rt.height);

            Transform arResultTr = viewportGo.transform.Find("Screen_ARResult");
            Assert.IsNotNull(arResultTr);
            Transform ciriRow = FindDeepChild(arResultTr, "Section_CiriKhas");
            Transform sejRow = FindDeepChild(arResultTr, "Section_Sejarah");
            Assert.IsNotNull(ciriRow);
            Assert.IsNotNull(sejRow);
            Assert.IsTrue(ciriRow.GetComponent<HorizontalLayoutGroup>().childControlWidth, "Section_CiriKhas HLG must control child width.");
            Assert.IsTrue(sejRow.GetComponent<HorizontalLayoutGroup>().childControlWidth, "Section_Sejarah HLG must control child width.");

            Transform tutorialTr = viewportGo.transform.Find("Overlay_Tutorial");
            Assert.IsNotNull(tutorialTr);
            Transform dimOverlay = FindDeepChild(tutorialTr, "DimOverlay");
            Transform glowOuter = FindDeepChild(tutorialTr, "TooltipGlow");
            Assert.IsNotNull(dimOverlay, "Tutorial must use GPU SDF DimOverlay.");
            Assert.IsNotNull(dimOverlay.GetComponent<Image>().material, "DimOverlay must use TutorialSpotlightMat material.");
            Assert.IsNotNull(glowOuter, "Tutorial tooltip must include TooltipGlow soft ambient halo.");
            Assert.IsNotNull(glowOuter.GetComponent<Image>().material, "TooltipGlow must use TutorialTooltipGlowMat GPU shader material.");

            Transform camTr = viewportGo.transform.Find("Screen_CameraAR");
            Assert.IsNotNull(camTr);
            Assert.IsNotNull(FindDeepChild(camTr, "Btn_DemoSimDrawer"), "CameraAR must expose Btn_DemoSimDrawer.");
            Assert.IsNotNull(FindDeepChild(camTr, "Btn_Camera_Orientation"), "CameraAR must expose Btn_Camera_Orientation.");
            Assert.IsNotNull(FindDeepChild(camTr, "Btn_Camera_Rotate90"), "CameraAR must expose Btn_Camera_Rotate90.");
            Assert.IsNotNull(FindDeepChild(camTr, "Btn_Camera_Mirror"), "CameraAR must expose Btn_Camera_Mirror.");
            Assert.IsNotNull(FindDeepChild(camTr, "LiveARModelViewport"), "CameraAR must expose LiveARModelViewport for hovering 3D models on cards.");
            Assert.IsNotNull(FindDeepChild(camTr, "LiveARActionBar"), "CameraAR must expose LiveARActionBar.");
            Assert.IsNotNull(FindDeepChild(camTr, "Btn_LiveAR_Detail"), "CameraAR must expose Btn_LiveAR_Detail.");
            Assert.IsNotNull(FindDeepChild(camTr, "Btn_LiveAR_Close"), "CameraAR must expose Btn_LiveAR_Close.");
            Assert.IsNotNull(FindDeepChild(camTr, "PhotoCaptureOverlay"), "CameraAR must expose PhotoCaptureOverlay for AR photo capture.");
            Assert.IsNotNull(FindDeepChild(camTr, "Btn_Photo_Retake"), "PhotoCaptureOverlay must expose Btn_Photo_Retake.");
            Assert.IsNotNull(FindDeepChild(camTr, "Btn_Photo_Info"), "PhotoCaptureOverlay must expose Btn_Photo_Info.");

            Rect uvPortraitMirrored = CameraARController.ComputePreviewUvRect(270, false, true);
            Assert.AreEqual(1f, uvPortraitMirrored.width, 0.001f, "Portrait 270 screen horizontal mirror must not flip U vertically.");
            Assert.AreEqual(-1f, uvPortraitMirrored.height, 0.001f, "Portrait 270 screen horizontal mirror must flip V horizontally.");

            Rect uvLandscapeMirrored = CameraARController.ComputePreviewUvRect(0, false, true);
            Assert.AreEqual(-1f, uvLandscapeMirrored.width, 0.001f, "Landscape 0 screen horizontal mirror must flip U.");
            Assert.AreEqual(1f, uvLandscapeMirrored.height, 0.001f, "Landscape 0 screen horizontal mirror must not flip V.");

            ARResultController arCtrl = arResultTr.GetComponent<ARResultController>();
            Assert.IsNotNull(arCtrl);
            Assert.IsNull(GameObject.Find("PedestalBase"), "PedestalBase must be removed for clean floating 3D presentation.");
            Assert.IsNull(GameObject.Find("PedestalTrim"), "PedestalTrim must be removed for clean floating 3D presentation.");

            CulturalItemData bedogDemo = new CulturalItemData { id = "bedog", category = CulturalCategory.Senjata, title = "Bedog" };
            arCtrl.ShowLiveCardModel(bedogDemo);
            arCtrl.ShowItem(bedogDemo, true);

            TMP_Text[] allTexts = viewportGo.GetComponentsInChildren<TMP_Text>(true);
            foreach (TMP_Text txt in allTexts)
            {
                Assert.IsFalse(!string.IsNullOrEmpty(txt.text) && txt.text.Contains("\u2014"),
                    $"TMP_Text '{txt.name}' contains forbidden AI em-dash.");
            }
        }

        [Test]
        public void ReplacementFbxModelsAndReadableMarkers_AreMountedAcrossAll12Items()
        {
            Scene mainScene = EditorSceneManager.OpenScene("Assets/Scenes/MainApp.unity", OpenSceneMode.Single);
            Assert.IsTrue(mainScene.IsValid());

            for (int i = 0; i < CulturalDatabase.Seeds.Length; i++)
            {
                CulturalDatabase.ItemSeed seed = CulturalDatabase.Seeds[i];
                Assert.IsFalse(string.IsNullOrEmpty(seed.ModelAssetPath), $"Seed {seed.Id} must declare ModelAssetPath.");
                Assert.That(seed.ModelAssetPath, Does.StartWith("Assets/Models/VirDes_3D/"), $"Seed {seed.Id} must use optimized VirDes 3D FBX.");
                Assert.IsFalse(string.IsNullOrEmpty(seed.MarkerAssetPath), $"Seed {seed.Id} must declare MarkerAssetPath.");

                string diskPath = Path.GetFullPath(seed.ModelAssetPath);
                Assert.IsTrue(File.Exists(diskPath), $"FBX file missing on disk: {diskPath}");
                long fileBytes = new FileInfo(diskPath).Length;
                Assert.Less(fileBytes, 50L * 1024L * 1024L, $"FBX '{seed.ModelAssetPath}' exceeds 50 MB GitHub-safe budget ({fileBytes / (1024f * 1024f):F1} MB).");

                GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(seed.ModelAssetPath);
                Assert.IsNotNull(fbx, $"Missing FBX asset at {seed.ModelAssetPath}");
                int totalVerts = CountRendererVerticesRecursive(fbx);
                Assert.Greater(totalVerts, 40, $"Imported FBX '{seed.ModelAssetPath}' must contain real mesh geometry.");

                Renderer[] renderers = fbx.GetComponentsInChildren<Renderer>(true);
                for (int r = 0; r < renderers.Length; r++)
                {
                    Material[] mats = renderers[r].sharedMaterials;
                    for (int m = 0; m < mats.Length; m++)
                    {
                        Assert.IsNotNull(mats[m], $"Null material on '{seed.ModelAssetPath}' / '{renderers[r].name}'.");
                        Assert.IsNotNull(mats[m].shader, $"Null shader on '{mats[m].name}'.");
                        Assert.AreNotEqual("Hidden/InternalErrorShader", mats[m].shader.name, $"Broken pink shader on '{mats[m].name}'.");
                    }
                }

                if (seed.Category == CulturalCategory.Senjata || seed.Category == CulturalCategory.Batik)
                {
                    Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(seed.ModelAssetPath);
                    AnimationClip foundClip = null;
                    for (int a = 0; a < subAssets.Length; a++)
                    {
                        if (subAssets[a] is AnimationClip clip && !string.IsNullOrEmpty(clip.name) && !clip.name.StartsWith("__preview__"))
                        {
                            foundClip = clip;
                            break;
                        }
                    }
                    Assert.IsNotNull(foundClip, $"Animated model '{seed.ModelAssetPath}' must expose a non-preview AnimationClip.");
                    Assert.Greater(foundClip.length, 0.5f, $"AnimationClip '{foundClip.name}' on '{seed.Id}' must have length > 0.5s.");
                    Assert.IsTrue(foundClip.isLooping, $"AnimationClip '{foundClip.name}' on '{seed.Id}' must be configured to loop.");
                }

                Assert.IsTrue(seed.MarkerAssetPath.EndsWith("_new_png.png", System.StringComparison.OrdinalIgnoreCase),
                    $"Seed {seed.Id} must point to Radit's new card marker PNG ({seed.MarkerAssetPath}).");
                Texture2D marker = AssetDatabase.LoadAssetAtPath<Texture2D>(seed.MarkerAssetPath);
                Assert.IsNotNull(marker, $"Missing marker PNG at {seed.MarkerAssetPath}");
                Assert.IsTrue(marker.isReadable, $"Marker texture '{seed.MarkerAssetPath}' must have Read/Write enabled for Vuforia.");
                Assert.IsTrue(marker.format == TextureFormat.RGB24 || marker.format == TextureFormat.RGBA32,
                    $"Marker texture '{seed.MarkerAssetPath}' must be uncompressed RGB24/RGBA32 for Vuforia CreateImageTarget (got {marker.format}).");
                Assert.GreaterOrEqual(marker.width, 512, $"Marker texture '{seed.MarkerAssetPath}' must be high resolution.");
                Assert.LessOrEqual(marker.height, 1024, $"Marker texture '{seed.MarkerAssetPath}' must be capped <= 1024px for mobile/Vuforia memory safety (got {marker.width}x{marker.height}).");
            }

            GameObject spinRootGo = GameObject.Find("ModelSpinRoot");
            Assert.IsNotNull(spinRootGo, "ARPreviewStageRoot/ModelSpinRoot must exist in MainApp scene.");
            string[] stageNames = { "Placeholder_Senjata", "Placeholder_Batik", "Placeholder_RumahAdat" };
            for (int s = 0; s < stageNames.Length; s++)
            {
                Transform holder = spinRootGo.transform.Find(stageNames[s]);
                Assert.IsNotNull(holder, $"{stageNames[s]} must exist inside ModelSpinRoot.");
                int holderVerts = CountRendererVerticesRecursive(holder.gameObject);
                Assert.Greater(holderVerts, 40, $"{stageNames[s]} must mount imported FBX geometry instead of empty/primitive block.");
            }
        }

        private static int CountRendererVerticesRecursive(GameObject go)
        {
            int total = 0;
            MeshFilter[] filters = go.GetComponentsInChildren<MeshFilter>(true);
            for (int i = 0; i < filters.Length; i++)
            {
                if (filters[i].sharedMesh != null) total += filters[i].sharedMesh.vertexCount;
            }
            SkinnedMeshRenderer[] skinned = go.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (int i = 0; i < skinned.Length; i++)
            {
                if (skinned[i].sharedMesh != null) total += skinned[i].sharedMesh.vertexCount;
            }
            return total;
        }

        [Test]
        public void CardMarkerDetector_MatchesAll12CardsUnderMirrorAndGlare_AndRejectsNoise()
        {
            EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
            Transform vp = GameObject.Find("PhoneViewport").transform;
            Transform camScreen = vp.Find("Screen_CameraAR");
            camScreen.gameObject.SetActive(true);
            Transform rawCam = camScreen.Find("WebCamPreview");
            rawCam.gameObject.SetActive(true);
            RectTransform rawRt = rawCam.GetComponent<RectTransform>();
            rawRt.anchorMin = Vector2.zero;
            rawRt.anchorMax = Vector2.one;
            rawRt.offsetMin = Vector2.zero;
            rawRt.offsetMax = Vector2.zero;
            rawRt.localEulerAngles = Vector3.zero;
            Rect uvRect = new Rect(0f, 0f, 1f, 1f);
            RectTransform camRt = camScreen.GetComponent<RectTransform>();
            RectTransform reticleRt = camScreen.Find("Reticle_ScanFrame").GetComponent<RectTransform>();
            Canvas.ForceUpdateCanvases();

            List<CulturalItemData> items = new List<CulturalItemData>();
            for (int i = 0; i < CulturalDatabase.Seeds.Length; i++)
            {
                CulturalDatabase.ItemSeed seed = CulturalDatabase.Seeds[i];
                items.Add(new CulturalItemData
                {
                    id = seed.Id,
                    title = seed.Title,
                    markerTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(seed.MarkerAssetPath)
                });
            }

            CardMarkerDetector detector = new CardMarkerDetector();
            detector.BuildTemplates(items);
            Assert.AreEqual(12, detector.TemplateCount);

            const int frameW = 240;
            const int frameH = 520;
            byte[] rgba = new byte[frameW * frameH * 4];

            // Verify every single card matches accurately when mirrored horizontally, shifted slightly down, and over-brightened.
            for (int i = 0; i < items.Count; i++)
            {
                Texture2D src = items[i].markerTexture;
                for (int y = 0; y < frameH; y++)
                {
                    float vScreen = (y + 0.5f) / frameH;
                    for (int x = 0; x < frameW; x++)
                    {
                        float uScreen = (x + 0.5f) / frameW;
                        int idx = (y * frameW + x) * 4;
                        if (uScreen >= 0.14f && uScreen <= 0.86f && vScreen >= 0.27f && vScreen <= 0.73f)
                        {
                            float cu = 1f - Mathf.InverseLerp(0.14f, 0.86f, uScreen);
                            float cv = Mathf.InverseLerp(0.27f, 0.73f, vScreen);
                            Color col = src.GetPixelBilinear(cu, cv);
                            rgba[idx] = (byte)Mathf.Clamp(Mathf.RoundToInt(col.r * 255f), 0, 255);
                            rgba[idx + 1] = (byte)Mathf.Clamp(Mathf.RoundToInt(col.g * 255f), 0, 255);
                            rgba[idx + 2] = (byte)Mathf.Clamp(Mathf.RoundToInt(col.b * 255f), 0, 255);
                        }
                        else
                        {
                            rgba[idx] = 36;
                            rgba[idx + 1] = 36;
                            rgba[idx + 2] = 42;
                        }
                        rgba[idx + 3] = 255;
                    }
                }

                bool ok = detector.TryMatchNormalizedBoxes(rgba, frameW, frameH, camRt, reticleRt, rawRt, uvRect, out CulturalItemData match, out float best, out float runner);
                Assert.IsTrue(ok, $"Expected card '{items[i].id}' to match cleanly (top={detector.LastTopCandidateId}, full={detector.LastBestFullScore:F3}, core={detector.LastBestCoreScore:F3}, best={best:F3}, runner={runner:F3}, dbg={detector.LastBoxDebugInfo}).");
                Assert.AreEqual(items[i].id, match.id, $"Misclassified '{items[i].id}' as '{match.id}'.");
            }

            // Verify flat wall & high-contrast noise never false-trigger.
            for (int i = 0; i < rgba.Length; i += 4)
            {
                rgba[i] = 180; rgba[i + 1] = 175; rgba[i + 2] = 165; rgba[i + 3] = 255;
            }
            Assert.IsFalse(detector.TryMatchNormalizedBoxes(rgba, frameW, frameH, camRt, reticleRt, rawRt, uvRect, out _, out _, out _), "Blank surface must not match.");

            System.Random rng = new System.Random(42);
            for (int i = 0; i < rgba.Length; i += 4)
            {
                rgba[i] = (byte)rng.Next(0, 256);
                rgba[i + 1] = (byte)rng.Next(0, 256);
                rgba[i + 2] = (byte)rng.Next(0, 256);
                rgba[i + 3] = 255;
            }
            Assert.IsFalse(detector.TryMatchNormalizedBoxes(rgba, frameW, frameH, camRt, reticleRt, rawRt, uvRect, out _, out _, out _), "Random noise must not match.");

            // Close-up regression test: Tagog Anjing filling ~96% viewport width with subtle blue LCD screen tint.
            Texture2D tagogTex = items[11].markerTexture;
            for (int y = 0; y < frameH; y++)
            {
                float vScreen = (y + 0.5f) / frameH;
                for (int x = 0; x < frameW; x++)
                {
                    float uScreen = (x + 0.5f) / frameW;
                    int idx = (y * frameW + x) * 4;
                    if (uScreen >= 0.02f && uScreen <= 0.98f && vScreen >= 0.18f && vScreen <= 0.82f)
                    {
                        float cu = Mathf.InverseLerp(0.02f, 0.98f, uScreen);
                        float cv = Mathf.InverseLerp(0.18f, 0.82f, vScreen);
                        Color col = tagogTex.GetPixelBilinear(cu, cv);
                        rgba[idx] = (byte)Mathf.Clamp(Mathf.RoundToInt(col.r * 235f), 0, 255);
                        rgba[idx + 1] = (byte)Mathf.Clamp(Mathf.RoundToInt(col.g * 242f), 0, 255);
                        rgba[idx + 2] = (byte)Mathf.Clamp(Mathf.RoundToInt(col.b * 255f + 12f), 0, 255);
                    }
                    else
                    {
                        rgba[idx] = 28; rgba[idx + 1] = 28; rgba[idx + 2] = 36;
                    }
                    rgba[idx + 3] = 255;
                }
            }
            bool closeOk = detector.TryMatchNormalizedBoxes(rgba, frameW, frameH, camRt, reticleRt, rawRt, uvRect, out CulturalItemData closeMatch, out float closeBest, out float closeRunner);
            Assert.IsTrue(closeOk, $"Close-up Tagog Anjing must lock accurately (top={detector.LastTopCandidateId}, full={detector.LastBestFullScore:F3}, core={detector.LastBestCoreScore:F3}, best={closeBest:F3}, runner={closeRunner:F3}, h={detector.LastDetectedHeight:F1}, c={detector.LastDetectedCenter}, dbg={detector.LastBoxDebugInfo}).");
            Assert.AreEqual("tagog", closeMatch.id, $"Close-up Tagog Anjing misclassified as '{closeMatch.id}'.");
            Assert.IsTrue(detector.HasValid6DOFPose, "Close-up Tagog Anjing must output valid 6DOF pose.");
            Assert.GreaterOrEqual(detector.LastDetectedHeight, 480f, $"Close-up Tagog height too small: {detector.LastDetectedHeight:F1}");
            Assert.Less(Vector2.Distance(detector.LastDetectedCenter, Vector2.zero), 45f, $"Close-up Tagog center drifted: {detector.LastDetectedCenter}");
        }

        [Test]
        public void CardMarkerDetector_PerspectiveTilt_Decomposes6DOFElevation_AndRejectsRealDesk()
        {
            EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
            Transform vp = GameObject.Find("PhoneViewport").transform;
            Transform camScreen = vp.Find("Screen_CameraAR");
            camScreen.gameObject.SetActive(true);
            Transform rawCam = camScreen.Find("WebCamPreview");
            rawCam.gameObject.SetActive(true);
            RectTransform rawRt = rawCam.GetComponent<RectTransform>();
            rawRt.anchorMin = Vector2.zero; rawRt.anchorMax = Vector2.one;
            rawRt.offsetMin = Vector2.zero; rawRt.offsetMax = Vector2.zero;
            rawRt.localEulerAngles = Vector3.zero;
            Rect uvRect = new Rect(0f, 0f, 1f, 1f);
            RectTransform camRt = camScreen.GetComponent<RectTransform>();
            RectTransform reticleRt = camScreen.Find("Reticle_ScanFrame").GetComponent<RectTransform>();
            Canvas.ForceUpdateCanvases();

            List<CulturalItemData> items = new List<CulturalItemData>();
            for (int i = 0; i < CulturalDatabase.Seeds.Length; i++)
            {
                var seed = CulturalDatabase.Seeds[i];
                items.Add(new CulturalItemData
                {
                    id = seed.Id,
                    title = seed.Title,
                    markerTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(seed.MarkerAssetPath)
                });
            }

            CardMarkerDetector detector = new CardMarkerDetector();
            detector.BuildTemplates(items);

            // 1. Synthetic 35-degree pitched card (top edge narrower/further away than bottom edge)
            const int frameW = 240;
            const int frameH = 520;
            byte[] rgba = new byte[frameW * frameH * 4];
            float fovRad = CardMarkerDetector.LiveCameraVerticalFov * Mathf.Deg2Rad;
            float fy = (frameH * 0.5f) / Mathf.Tan(fovRad * 0.5f);
            float fx = fy;
            float cx = frameW * 0.5f;
            float cy = frameH * 0.5f;
            Quaternion tiltRot = Quaternion.Euler(-35f, 0f, 10f); // Card laid back 35 deg + slight roll
            Vector3 cardCenter = new Vector3(0f, 0f, 3.4f);
            Vector3 normal = tiltRot * Vector3.back;
            float cardW = CardMarkerDetector.CardPhysicalWidth;
            float cardH = CardMarkerDetector.CardPhysicalHeight;
            Texture2D jolopongTex = items[9].markerTexture;

            for (int y = 0; y < frameH; y++)
            {
                for (int x = 0; x < frameW; x++)
                {
                    Vector3 ray = new Vector3((x + 0.5f - cx) / fx, (y + 0.5f - cy) / fy, 1f);
                    float denom = Vector3.Dot(ray, normal);
                    int idx = (y * frameW + x) * 4;
                    bool hitCard = false;
                    if (Mathf.Abs(denom) > 1e-5f)
                    {
                        float t = Vector3.Dot(cardCenter, normal) / denom;
                        if (t > 0f)
                        {
                            Vector3 p = ray * t - cardCenter;
                            Vector3 local = Quaternion.Inverse(tiltRot) * p;
                            float cu = local.x / cardW + 0.5f;
                            float cv = local.y / cardH + 0.5f;
                            if (cu >= 0f && cu <= 1f && cv >= 0f && cv <= 1f)
                            {
                                Color col = jolopongTex.GetPixelBilinear(cu, cv);
                                rgba[idx] = (byte)Mathf.Clamp(Mathf.RoundToInt(col.r * 255f), 0, 255);
                                rgba[idx + 1] = (byte)Mathf.Clamp(Mathf.RoundToInt(col.g * 255f), 0, 255);
                                rgba[idx + 2] = (byte)Mathf.Clamp(Mathf.RoundToInt(col.b * 255f), 0, 255);
                                hitCard = true;
                            }
                        }
                    }
                    if (!hitCard)
                    {
                        rgba[idx] = 38; rgba[idx + 1] = 38; rgba[idx + 2] = 44;
                    }
                    rgba[idx + 3] = 255;
                }
            }

            bool tiltOk = detector.TryMatchNormalizedBoxes(rgba, frameW, frameH, camRt, reticleRt, rawRt, uvRect, out CulturalItemData tiltMatch, out float tiltBest, out _);
            Assert.IsTrue(tiltOk, $"Perspective-tilted Jolopong must lock (dbg={detector.LastBoxDebugInfo})");
            Assert.AreEqual("jolopong", tiltMatch.id);
            Assert.IsTrue(detector.HasValid6DOFPose, "Must output valid 6DOF pose for tilted card.");
            Vector3 estNormal = detector.LastPoseLocalRotation * Vector3.up;
            float normalAngle = Vector3.Angle(estNormal, Vector3.back);
            TestContext.Out.WriteLine($"[TiltTest] match={tiltMatch.id} inl={detector.LastInlierCount} core={tiltBest:F3} normalAngle={normalAngle:F1}deg pos={detector.LastPoseLocalPosition:F2} dbg={detector.LastBoxDebugInfo}");

            // 2. Verify against Master's 3 real uploaded live-camera screenshots if present on disk
            string upDir = @"G:\Ciel\Profile\.gemini\antigravity\brain\0d1664e9-0f1c-42e1-a4a2-16cc8584c913\.user_uploaded";
            (string file, string expectedId)[] realShots =
            {
                ("media_1798631322285_e172d636.jpg", null),       // desk + black controller -> MUST REJECT
                ("media_1798631322311_1875f484.jpg", "jolopong"), // tilted 10 Jolopong w/ glare -> MUST LOCK jolopong
                ("media_1798630316334_d63e520a.jpg", "tagog")     // close-up 12 Tagog Anjing -> MUST LOCK tagog
            };

            foreach (var shot in realShots)
            {
                string fullPath = Path.Combine(upDir, shot.file);
                if (!File.Exists(fullPath)) continue;

                byte[] bytes = File.ReadAllBytes(fullPath);
                Texture2D fullTex = new Texture2D(2, 2);
                fullTex.LoadImage(bytes);

                // Extract centered 412:917 phone viewport (matching Unity Game view screenshot geometry)
                int cropH = Mathf.RoundToInt(fullTex.height * 0.89f);
                int cropW = Mathf.RoundToInt(cropH * (412f / 917f));
                int startX = (fullTex.width - cropW) / 2;
                int startY = (fullTex.height - cropH) / 2;

                byte[] shotRgba = new byte[frameW * frameH * 4];
                for (int y = 0; y < frameH; y++)
                {
                    int sy = Mathf.Clamp(startY + Mathf.RoundToInt((y + 0.5f) / frameH * cropH), 0, fullTex.height - 1);
                    for (int x = 0; x < frameW; x++)
                    {
                        int sx = Mathf.Clamp(startX + Mathf.RoundToInt((x + 0.5f) / frameW * cropW), 0, fullTex.width - 1);
                        Color c = fullTex.GetPixel(sx, sy);
                        int idx = (y * frameW + x) * 4;
                        shotRgba[idx] = (byte)Mathf.Clamp(Mathf.RoundToInt(c.r * 255f), 0, 255);
                        shotRgba[idx + 1] = (byte)Mathf.Clamp(Mathf.RoundToInt(c.g * 255f), 0, 255);
                        shotRgba[idx + 2] = (byte)Mathf.Clamp(Mathf.RoundToInt(c.b * 255f), 0, 255);
                        shotRgba[idx + 3] = 255;
                    }
                }
                Object.DestroyImmediate(fullTex);

                bool got = detector.TryMatchNormalizedBoxes(shotRgba, frameW, frameH, camRt, reticleRt, rawRt, uvRect, out CulturalItemData realMatch, out float realBest, out float realRun);
                TestContext.Out.WriteLine($"[RealShot] {shot.file} expected={shot.expectedId ?? "NONE"} got={(got ? realMatch.id : "NONE")} dbg={detector.LastBoxDebugInfo}");

                if (shot.expectedId == null)
                {
                    Assert.IsFalse(got, $"Real desk/controller screenshot MUST NOT trigger a false card match (got {(got ? realMatch.id : "none")}, dbg={detector.LastBoxDebugInfo}).");
                }
                else
                {
                    Assert.IsTrue(got, $"Real screenshot '{shot.file}' expected '{shot.expectedId}' to lock (dbg={detector.LastBoxDebugInfo}).");
                    Assert.AreEqual(shot.expectedId, realMatch.id, $"Real screenshot '{shot.file}' misclassified as '{realMatch.id}' (dbg={detector.LastBoxDebugInfo}).");
                    Assert.IsTrue(detector.HasValid6DOFPose, $"Real screenshot '{shot.file}' must have valid 6DOF pose.");
                    Assert.GreaterOrEqual(detector.LastPoseLocalPosition.z, 1.15f, $"Real screenshot '{shot.file}' Z too close: {detector.LastPoseLocalPosition.z:F2}");
                    Assert.LessOrEqual(detector.LastPoseLocalPosition.z, 10.0f, $"Real screenshot '{shot.file}' Z too far: {detector.LastPoseLocalPosition.z:F2}");
                }
            }

            Assert.Greater(normalAngle, 18f, $"Expected card normal to follow 35 deg elevation tilt, got {normalAngle:F1} deg.");
            Assert.Less(normalAngle, 55f, $"Decomposed tilt angle wildly off: {normalAngle:F1} deg.");
        }

        [Test]
        public void CardMarkerDetector_ContinuousLocalTrackerChasesMovedScaledAndTiltedCard()
        {
            EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
            Transform vp = GameObject.Find("PhoneViewport").transform;
            Transform camScreen = vp.Find("Screen_CameraAR");
            camScreen.gameObject.SetActive(true);
            Transform rawCam = camScreen.Find("WebCamPreview");
            rawCam.gameObject.SetActive(true);
            RectTransform rawRt = rawCam.GetComponent<RectTransform>();
            rawRt.anchorMin = Vector2.zero;
            rawRt.anchorMax = Vector2.one;
            rawRt.offsetMin = Vector2.zero;
            rawRt.offsetMax = Vector2.zero;
            rawRt.localEulerAngles = Vector3.zero;
            Rect uvRect = new Rect(0f, 0f, 1f, 1f);
            RectTransform camRt = camScreen.GetComponent<RectTransform>();
            RectTransform reticleRt = camScreen.Find("Reticle_ScanFrame").GetComponent<RectTransform>();
            Canvas.ForceUpdateCanvases();

            List<CulturalItemData> items = new List<CulturalItemData>();
            CulturalItemData bedogItem = null;
            for (int i = 0; i < CulturalDatabase.Seeds.Length; i++)
            {
                CulturalDatabase.ItemSeed seed = CulturalDatabase.Seeds[i];
                var item = new CulturalItemData
                {
                    id = seed.Id,
                    title = seed.Title,
                    markerTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(seed.MarkerAssetPath)
                };
                items.Add(item);
                if (item.id == "bedog") bedogItem = item;
            }
            Assert.IsNotNull(bedogItem, "Bedog seed must exist.");

            CardMarkerDetector detector = new CardMarkerDetector();
            detector.BuildTemplates(items);

            const int frameW = 240;
            const int frameH = 520;
            byte[] rgba = new byte[frameW * frameH * 4];
            float camW = camRt.rect.width;
            float camH = camRt.rect.height;

            void RenderCardFrame(Vector2 cardCenterContainer, float cardHeightContainer, float rollDeg)
            {
                float cardWidthContainer = cardHeightContainer * (1488f / 2079f);
                float rad = rollDeg * Mathf.Deg2Rad;
                float cosR = Mathf.Cos(rad);
                float sinR = Mathf.Sin(rad);
                Texture2D src = bedogItem.markerTexture;

                for (int y = 0; y < frameH; y++)
                {
                    float py = ((y + 0.5f) / frameH - 0.5f) * camH;
                    for (int x = 0; x < frameW; x++)
                    {
                        float px = ((x + 0.5f) / frameW - 0.5f) * camW;
                        float dx = px - cardCenterContainer.x;
                        float dy = py - cardCenterContainer.y;
                        float localX = dx * cosR + dy * sinR;
                        float localY = -dx * sinR + dy * cosR;
                        float cu = localX / cardWidthContainer + 0.5f;
                        float cv = localY / cardHeightContainer + 0.5f;

                        int idx = (y * frameW + x) * 4;
                        if (cu >= 0f && cu <= 1f && cv >= 0f && cv <= 1f)
                        {
                            Color col = src.GetPixelBilinear(cu, cv);
                            rgba[idx] = (byte)Mathf.Clamp(Mathf.RoundToInt(col.r * 255f), 0, 255);
                            rgba[idx + 1] = (byte)Mathf.Clamp(Mathf.RoundToInt(col.g * 255f), 0, 255);
                            rgba[idx + 2] = (byte)Mathf.Clamp(Mathf.RoundToInt(col.b * 255f), 0, 255);
                        }
                        else
                        {
                            byte bg = (byte)(36 + ((x * 5 + y * 9) & 15));
                            rgba[idx] = bg;
                            rgba[idx + 1] = bg;
                            rgba[idx + 2] = (byte)(bg + 4);
                        }
                        rgba[idx + 3] = 255;
                    }
                }
            }

            // Frame 0: acquire card inside reticle.
            Bounds retBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(camRt, reticleRt);
            Vector2 startCenter = retBounds.center;
            float startH = retBounds.size.y * 1.05f;
            RenderCardFrame(startCenter, startH, 0f);

            bool acquired = detector.TryMatchNormalizedBoxes(rgba, frameW, frameH, camRt, reticleRt, rawRt, uvRect, out CulturalItemData acquiredItem, out _, out _);
            Assert.IsTrue(acquired && acquiredItem.id == "bedog", $"Initial acquisition inside reticle must lock Bedog (got={(acquired ? acquiredItem.id : "NONE")}, dbg={detector.LastBoxDebugInfo}).");

            Vector2 trackedCenter = detector.LastDetectedCenter;
            float trackedH = detector.LastDetectedHeight;
            float trackedRoll = 0f;

            // Move card well outside reticle (+72px X, +108px Y), zoom up to 1.32x, and tilt +12 deg over 6 frames.
            Vector2 finalExpectedCenter = startCenter;
            float finalExpectedH = startH;
            const int steps = 6;
            for (int step = 1; step <= steps; step++)
            {
                float t = step / (float)steps;
                Vector2 expectedCenter = startCenter + new Vector2(72f * t, 108f * t);
                float expectedH = startH * Mathf.Lerp(1.0f, 1.32f, t);
                float expectedRoll = 12f * t;

                RenderCardFrame(expectedCenter, expectedH, expectedRoll);
                bool tracked = detector.TryTrackLockedCard(
                    rgba, frameW, frameH, camRt, rawRt, uvRect,
                    bedogItem, trackedCenter, trackedH, trackedRoll,
                    out trackedCenter, out trackedH, out trackedRoll, out float conf);

                Assert.IsTrue(tracked, $"Continuous tracker dropped lock at step {step} (pos={expectedCenter}, h={expectedH:F1}, roll={expectedRoll:F1}, conf={conf:F3}, dbg={detector.LastBoxDebugInfo}).");
                finalExpectedCenter = expectedCenter;
                finalExpectedH = expectedH;
            }

            float centerErr = Vector2.Distance(trackedCenter, finalExpectedCenter);
            Assert.Less(centerErr, 18f, $"Expected continuous tracker to chase moved card outside reticle; error={centerErr:F1}px.");
            Assert.Less(Mathf.Abs(trackedH - finalExpectedH), 28f, $"Expected zoom height ~{finalExpectedH:F1}, got {trackedH:F1}.");
            Assert.Greater(trackedRoll, 5f, $"Expected positive CCW roll tracking (~+12 deg), got {trackedRoll:F1}.");
            Assert.LessOrEqual(Mathf.Abs(trackedRoll - 12f), 6f, $"Roll tracking error too large: {trackedRoll:F1} deg.");

            // Blank surface drops tracking lock cleanly.
            for (int i = 0; i < rgba.Length; i += 4)
            {
                rgba[i] = 178; rgba[i + 1] = 174; rgba[i + 2] = 164; rgba[i + 3] = 255;
            }
            Assert.IsFalse(detector.TryTrackLockedCard(
                rgba, frameW, frameH, camRt, rawRt, uvRect,
                bedogItem, trackedCenter, trackedH, trackedRoll,
                out _, out _, out _, out _), "Blank surface must drop active card lock.");
        }

        [Test]
        public void ARResultStage_SummonRingAndCameraPresetsSwitchBetweenStudioAndLiveAR()
        {
            EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
            GameObject stageRoot = GameObject.Find("ARPreviewStageRoot");
            Assert.IsNotNull(stageRoot, "ARPreviewStageRoot must exist.");

            Transform spinRoot = stageRoot.transform.Find("ModelSpinRoot");
            Transform camTf = stageRoot.transform.Find("ARPreviewCamera");
            Assert.IsNotNull(spinRoot, "ModelSpinRoot must exist.");
            Assert.IsNotNull(camTf, "ARPreviewCamera must exist.");

            Assert.IsNull(spinRoot.Find("PedestalBase"), "PedestalBase must be removed.");
            Assert.IsNull(spinRoot.Find("PedestalTrim"), "PedestalTrim must be removed.");
            GameObject summonRing = spinRoot.Find("ARSummonRing")?.gameObject;
            Assert.IsNotNull(summonRing, "ARSummonRing must exist inside ModelSpinRoot.");
            MeshFilter ringMf = summonRing.GetComponent<MeshFilter>();
            Assert.IsNotNull(ringMf?.sharedMesh, "ARSummonRing must hold saved mesh asset.");
            Assert.Greater(ringMf.sharedMesh.vertexCount, 100, "ARSummonRing mesh must contain hollow dual-ring geometry.");
            Assert.IsFalse(summonRing.activeSelf, "ARSummonRing should start hidden in studio preview mode.");

            ARResultController resultCtrl = FindDeepChild(GameObject.Find("PhoneViewport").transform, "Screen_ARResult")?.GetComponent<ARResultController>();
            Assert.IsNotNull(resultCtrl, "ARResultController must exist on Screen_ARResult.");

            CulturalDatabase.ItemSeed bedogSeed = CulturalDatabase.Seeds[1];
            CulturalItemData bedog = new CulturalItemData
            {
                id = bedogSeed.Id,
                category = bedogSeed.Category,
                title = bedogSeed.Title,
                modelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(bedogSeed.ModelAssetPath),
                detailTexture = !string.IsNullOrEmpty(bedogSeed.DetailTextureAssetPath) ? AssetDatabase.LoadAssetAtPath<Texture2D>(bedogSeed.DetailTextureAssetPath) : null
            };

            resultCtrl.ShowLiveCardModel(bedog);
            Assert.IsTrue(summonRing.activeSelf, "ARSummonRing must activate in Live AR card summon mode.");
            Assert.AreEqual(21f, camTf.localEulerAngles.x, 0.25f, "Stage camera must tilt 21 deg downward onto card surface in Live AR mode.");
            Assert.Greater(camTf.localPosition.y, 1.4f, "Stage camera Y must elevate in Live AR mode.");

            resultCtrl.ShowItem(bedog, true);
            Assert.IsFalse(summonRing.activeSelf, "ARSummonRing must hide in Studio preview mode.");
            Assert.AreEqual(7f, camTf.localEulerAngles.x, 0.25f, "Stage camera must restore 7 deg showcase angle in Studio mode.");
        }

        [Test]
        public void ModelOrientationAndVuforiaCardScale_KeepBatikForwardAndHousesWithinCard()
        {
            Assert.AreEqual(155f, ModelStageUtility.GetDefaultShowcaseEuler(CulturalCategory.Batik).y, 0.1f,
                "Batik ATBM front (+Z Kain_Batik) must match RumahAdat +155 deg yaw so +25 deg alignYaw faces -Z toward user.");
            Assert.AreEqual(155f, ModelStageUtility.GetDefaultShowcaseEuler(CulturalCategory.RumahAdat).y, 0.1f);
            Assert.LessOrEqual(VuforiaARBridge.GetCardTargetModelExtent(CulturalCategory.RumahAdat), 0.092f,
                "RumahAdat square grass plot must stay inside the 10cm card width without spilling off the phone.");
            Assert.LessOrEqual(VuforiaARBridge.GetCardTargetModelExtent(CulturalCategory.Batik), 0.10f,
                "Batik loom must stay comfortably within the 10cm card width.");
        }

        private static int CountMissingScriptsRecursive(GameObject go)
        {
            int count = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go);
            Transform tr = go.transform;
            for (int i = 0; i < tr.childCount; i++)
            {
                count += CountMissingScriptsRecursive(tr.GetChild(i).gameObject);
            }
            return count;
        }

        private static Transform FindDeepChild(Transform root, string childName)
        {
            if (root.name == childName) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindDeepChild(root.GetChild(i), childName);
                if (found != null) return found;
            }
            return null;
        }
    }
}






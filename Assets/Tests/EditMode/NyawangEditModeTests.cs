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

            Rect uvPortraitMirrored = CameraARController.ComputePreviewUvRect(270, false, true);
            Assert.AreEqual(1f, uvPortraitMirrored.width, 0.001f, "Portrait 270 screen horizontal mirror must not flip U vertically.");
            Assert.AreEqual(-1f, uvPortraitMirrored.height, 0.001f, "Portrait 270 screen horizontal mirror must flip V horizontally.");

            Rect uvLandscapeMirrored = CameraARController.ComputePreviewUvRect(0, false, true);
            Assert.AreEqual(-1f, uvLandscapeMirrored.width, 0.001f, "Landscape 0 screen horizontal mirror must flip U.");
            Assert.AreEqual(1f, uvLandscapeMirrored.height, 0.001f, "Landscape 0 screen horizontal mirror must not flip V.");

            ARResultController arCtrl = arResultTr.GetComponent<ARResultController>();
            Assert.IsNotNull(arCtrl);
            GameObject pedBase = GameObject.Find("PedestalBase");
            GameObject pedTrim = GameObject.Find("PedestalTrim");
            Assert.IsNotNull(pedBase);
            Assert.IsNotNull(pedTrim);

            CulturalItemData bedogDemo = new CulturalItemData { id = "bedog", category = CulturalCategory.Senjata, title = "Bedog" };
            arCtrl.ShowLiveCardModel(bedogDemo);
            Assert.IsFalse(pedBase.activeSelf, "Live 3D card hover must hide turntable PedestalBase.");
            Assert.IsFalse(pedTrim.activeSelf, "Live 3D card hover must hide turntable PedestalTrim.");
            arCtrl.ShowItem(bedogDemo, true);
            Assert.IsTrue(pedBase.activeSelf, "ARResult inspect must restore turntable PedestalBase.");
            Assert.IsTrue(pedTrim.activeSelf, "ARResult inspect must restore turntable PedestalTrim.");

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
                Assert.IsFalse(string.IsNullOrEmpty(seed.MarkerAssetPath), $"Seed {seed.Id} must declare MarkerAssetPath.");

                GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(seed.ModelAssetPath);
                Assert.IsNotNull(fbx, $"Missing FBX asset at {seed.ModelAssetPath}");
                MeshFilter[] filters = fbx.GetComponentsInChildren<MeshFilter>(true);
                int totalVerts = 0;
                for (int f = 0; f < filters.Length; f++)
                {
                    if (filters[f].sharedMesh != null) totalVerts += filters[f].sharedMesh.vertexCount;
                }
                Assert.Greater(totalVerts, 40, $"Imported FBX '{seed.ModelAssetPath}' must contain real mesh geometry.");

                Texture2D marker = AssetDatabase.LoadAssetAtPath<Texture2D>(seed.MarkerAssetPath);
                Assert.IsNotNull(marker, $"Missing marker PNG at {seed.MarkerAssetPath}");
                Assert.IsTrue(marker.isReadable, $"Marker texture '{seed.MarkerAssetPath}' must have Read/Write enabled for Vuforia.");
                Assert.GreaterOrEqual(marker.width, 512, $"Marker texture '{seed.MarkerAssetPath}' must be high resolution.");
            }

            GameObject spinRootGo = GameObject.Find("ModelSpinRoot");
            Assert.IsNotNull(spinRootGo, "ARPreviewStageRoot/ModelSpinRoot must exist in MainApp scene.");
            string[] stageNames = { "Placeholder_Senjata", "Placeholder_Batik", "Placeholder_RumahAdat" };
            for (int s = 0; s < stageNames.Length; s++)
            {
                Transform holder = spinRootGo.transform.Find(stageNames[s]);
                Assert.IsNotNull(holder, $"{stageNames[s]} must exist inside ModelSpinRoot.");
                MeshFilter[] holderMeshes = holder.GetComponentsInChildren<MeshFilter>(true);
                int holderVerts = 0;
                for (int m = 0; m < holderMeshes.Length; m++)
                {
                    if (holderMeshes[m].sharedMesh != null) holderVerts += holderMeshes[m].sharedMesh.vertexCount;
                }
                Assert.Greater(holderVerts, 40, $"{stageNames[s]} must mount imported FBX geometry instead of empty/primitive block.");
            }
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
                        if (uScreen >= 0.24f && uScreen <= 0.74f && vScreen >= 0.32f && vScreen <= 0.64f)
                        {
                            float cu = 1f - Mathf.InverseLerp(0.24f, 0.74f, uScreen);
                            float cv = Mathf.InverseLerp(0.32f, 0.64f, vScreen);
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
                Assert.IsTrue(ok, $"Expected card '{items[i].id}' to match cleanly (top={detector.LastTopCandidateId}, full={detector.LastBestFullScore:F3}, core={detector.LastBestCoreScore:F3}, best={best:F3}, runner={runner:F3}).");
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






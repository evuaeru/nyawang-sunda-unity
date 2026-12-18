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

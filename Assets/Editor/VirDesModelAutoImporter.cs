using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace NyawangSunda.Editor
{
    /// <summary>
    /// Automatically configures texture import settings, FBX animation/mesh settings,
    /// looping clips, and Standard PBR material remaps for Rashka's VirDes 3D assets
    /// under Assets/Models/VirDes_3D/.
    /// </summary>
    public sealed class VirDesModelAutoImporter : AssetPostprocessor
    {
        private const string VirDesRoot = "Assets/Models/VirDes_3D/";
        private const string TexturesDir = "Assets/Models/VirDes_3D/Textures/";
        private const string MaterialsDir = "Assets/Models/VirDes_3D/Materials";
        private const string ManifestPath = "Assets/Models/VirDes_3D/virdes_materials.json";

        [Serializable]
        private sealed class MaterialManifest
        {
            public MaterialEntry[] entries;
        }

        [Serializable]
        private sealed class MaterialEntry
        {
            public string fbxRelPath;
            public string materialName;
            public string assetMatName;
            public string baseColorTex;
            public string normalTex;
            public string metallicGlossTex;
            public float colorR;
            public float colorG;
            public float colorB;
            public float colorA;
            public float metallic;
            public float smoothness;
            public bool isCutout;
        }

        private void OnPreprocessTexture()
        {
            string p = assetPath.Replace('\\', '/');
            if (!p.StartsWith(TexturesDir, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            if (!(assetImporter is TextureImporter importer))
            {
                return;
            }

            string fileName = Path.GetFileName(p);
            importer.mipmapEnabled = true;
            importer.anisoLevel = 4;
            importer.filterMode = FilterMode.Bilinear;
            importer.npotScale = TextureImporterNPOTScale.ToNearest;

            if (fileName.IndexOf("_Normal", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                importer.textureType = TextureImporterType.NormalMap;
                importer.sRGBTexture = false;
                importer.maxTextureSize = 1024;
                importer.textureCompression = TextureImporterCompression.Compressed;
            }
            else if (fileName.IndexOf("_MetallicGloss", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = false;
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
                importer.alphaIsTransparency = false;
                importer.maxTextureSize = 1024;
                importer.textureCompression = TextureImporterCompression.Compressed;
            }
            else
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
                importer.alphaIsTransparency = fileName.EndsWith(".png", StringComparison.OrdinalIgnoreCase);
                importer.maxTextureSize = fileName.IndexOf("Batik", StringComparison.OrdinalIgnoreCase) >= 0 ? 2048 : 1024;
                importer.textureCompression = TextureImporterCompression.Compressed;
            }
        }

        private void OnPreprocessModel()
        {
            string p = assetPath.Replace('\\', '/');
            if (!p.StartsWith(VirDesRoot, StringComparison.OrdinalIgnoreCase) ||
                !p.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            if (!(assetImporter is ModelImporter importer))
            {
                return;
            }

            importer.globalScale = 1.0f;
            importer.useFileScale = true;
            importer.isReadable = true;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importBlendShapes = false;
            importer.meshCompression = ModelImporterMeshCompression.Medium;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;

            bool isAnimated = p.IndexOf("/Senjata/", StringComparison.OrdinalIgnoreCase) >= 0
                || p.IndexOf("/Batik/", StringComparison.OrdinalIgnoreCase) >= 0;
            if (isAnimated)
            {
                importer.animationType = ModelImporterAnimationType.Generic;
                importer.importAnimation = true;
            }
            else
            {
                importer.animationType = ModelImporterAnimationType.None;
                importer.importAnimation = false;
            }
        }

        private void OnPreprocessAnimation()
        {
            string p = assetPath.Replace('\\', '/');
            if (!p.StartsWith(VirDesRoot, StringComparison.OrdinalIgnoreCase) ||
                !p.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            if (!(assetImporter is ModelImporter importer))
            {
                return;
            }

            if (!importer.importAnimation)
            {
                return;
            }

            ModelImporterClipAnimation[] defaults = importer.defaultClipAnimations;
            if (defaults == null || defaults.Length == 0)
            {
                return;
            }

            for (int i = 0; i < defaults.Length; i++)
            {
                defaults[i].loopTime = true;
            }
            importer.clipAnimations = defaults;
        }

        [MenuItem("Nyawang Sunda/Sync VirDes 3D Materials")]
        public static void SetupMaterialsAndRemapAll()
        {
            if (!File.Exists(ManifestPath))
            {
                Debug.LogWarning("[VirDesModelAutoImporter] Manifest not found: " + ManifestPath);
                return;
            }

            string json = File.ReadAllText(ManifestPath);
            MaterialManifest manifest = JsonUtility.FromJson<MaterialManifest>(json);
            if (manifest == null || manifest.entries == null || manifest.entries.Length == 0)
            {
                Debug.LogWarning("[VirDesModelAutoImporter] Empty material manifest: " + ManifestPath);
                return;
            }

            if (!Directory.Exists(MaterialsDir))
            {
                Directory.CreateDirectory(MaterialsDir);
            }

            Shader standardShader = Shader.Find("Standard");
            if (standardShader == null)
            {
                Debug.LogError("[VirDesModelAutoImporter] Unity Standard shader not found.");
                return;
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // Create or update shared/unique Standard PBR materials
            Dictionary<string, Material> createdMats = new Dictionary<string, Material>(StringComparer.Ordinal);
            Dictionary<string, Dictionary<string, Material>> fbxRemaps = new Dictionary<string, Dictionary<string, Material>>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < manifest.entries.Length; i++)
            {
                MaterialEntry entry = manifest.entries[i];
                if (entry == null || string.IsNullOrEmpty(entry.assetMatName) || string.IsNullOrEmpty(entry.materialName))
                {
                    continue;
                }

                if (!createdMats.TryGetValue(entry.assetMatName, out Material mat))
                {
                    string matPath = MaterialsDir + "/" + entry.assetMatName + ".mat";
                    mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                    if (mat == null)
                    {
                        mat = new Material(standardShader);
                        AssetDatabase.CreateAsset(mat, matPath);
                    }
                    else
                    {
                        mat.shader = standardShader;
                    }

                    ApplyEntryToMaterial(mat, entry);
                    EditorUtility.SetDirty(mat);
                    createdMats[entry.assetMatName] = mat;
                }

                string fbxPath = VirDesRoot + entry.fbxRelPath.Replace('\\', '/');
                if (!fbxRemaps.TryGetValue(fbxPath, out Dictionary<string, Material> map))
                {
                    map = new Dictionary<string, Material>(StringComparer.Ordinal);
                    fbxRemaps[fbxPath] = map;
                }
                map[entry.materialName] = mat;
            }

            AssetDatabase.SaveAssets();

            // Remap FBX embedded material slots to our Standard PBR materials
            int remappedFbxs = 0;
            foreach (KeyValuePair<string, Dictionary<string, Material>> kvp in fbxRemaps)
            {
                string fbxPath = kvp.Key;
                if (!(AssetImporter.GetAtPath(fbxPath) is ModelImporter importer))
                {
                    continue;
                }

                bool dirty = false;
                Dictionary<AssetImporter.SourceAssetIdentifier, UnityEngine.Object> existingMap = importer.GetExternalObjectMap();

                // Collect both existing sub-asset material names and manifest material names
                HashSet<string> candidateNames = new HashSet<string>(kvp.Value.Keys, StringComparer.Ordinal);
                UnityEngine.Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
                for (int s = 0; s < subAssets.Length; s++)
                {
                    if (subAssets[s] is Material subMat && !string.IsNullOrEmpty(subMat.name))
                    {
                        candidateNames.Add(subMat.name);
                    }
                }

                foreach (string matName in candidateNames)
                {
                    if (!kvp.Value.TryGetValue(matName, out Material targetMat) || targetMat == null)
                    {
                        continue;
                    }

                    AssetImporter.SourceAssetIdentifier id = new AssetImporter.SourceAssetIdentifier(typeof(Material), matName);
                    if (!existingMap.TryGetValue(id, out UnityEngine.Object current) || current != targetMat)
                    {
                        importer.AddRemap(id, targetMat);
                        dirty = true;
                    }
                }

                // Also ensure looping animation flags are enforced on reimport
                if (importer.importAnimation)
                {
                    ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
                    if (clips != null && clips.Length > 0)
                    {
                        ModelImporterClipAnimation[] currentClips = importer.clipAnimations;
                        bool clipsDirty = currentClips == null || currentClips.Length != clips.Length;
                        if (!clipsDirty)
                        {
                            for (int c = 0; c < currentClips.Length; c++)
                            {
                                if (!currentClips[c].loopTime)
                                {
                                    clipsDirty = true;
                                    break;
                                }
                            }
                        }
                        if (clipsDirty)
                        {
                            for (int c = 0; c < clips.Length; c++)
                            {
                                clips[c].loopTime = true;
                            }
                            importer.clipAnimations = clips;
                            dirty = true;
                        }
                    }
                }

                if (dirty)
                {
                    importer.SaveAndReimport();
                    remappedFbxs++;
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log($"[VirDesModelAutoImporter] Synced {createdMats.Count} Standard PBR materials across {fbxRemaps.Count} FBXs (reimported={remappedFbxs}).");
        }

        private static void ApplyEntryToMaterial(Material mat, MaterialEntry entry)
        {
            mat.SetColor("_Color", new Color(entry.colorR, entry.colorG, entry.colorB, entry.colorA <= 0f ? 1f : entry.colorA));

            if (entry.isCutout)
            {
                // Cutout mode for grass blade alpha cards
                mat.SetFloat("_Mode", 1f);
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
                mat.SetInt("_ZWrite", 1);
                mat.EnableKeyword("_ALPHATEST_ON");
                mat.DisableKeyword("_ALPHABLEND_ON");
                mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
                mat.SetFloat("_Cutoff", 0.35f);
            }
            else
            {
                mat.SetFloat("_Mode", 0f);
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
                mat.SetInt("_ZWrite", 1);
                mat.DisableKeyword("_ALPHATEST_ON");
                mat.DisableKeyword("_ALPHABLEND_ON");
                mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                mat.renderQueue = -1;
            }

            if (!string.IsNullOrEmpty(entry.baseColorTex))
            {
                Texture2D albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturesDir + entry.baseColorTex);
                mat.SetTexture("_MainTex", albedo);
            }
            else
            {
                mat.SetTexture("_MainTex", null);
            }

            if (!string.IsNullOrEmpty(entry.normalTex))
            {
                Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturesDir + entry.normalTex);
                if (normal != null)
                {
                    mat.SetTexture("_BumpMap", normal);
                    mat.SetFloat("_BumpScale", 1.0f);
                    mat.EnableKeyword("_NORMALMAP");
                }
            }
            else
            {
                mat.SetTexture("_BumpMap", null);
                mat.DisableKeyword("_NORMALMAP");
            }

            if (!string.IsNullOrEmpty(entry.metallicGlossTex))
            {
                Texture2D mg = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturesDir + entry.metallicGlossTex);
                if (mg != null)
                {
                    mat.SetTexture("_MetallicGlossMap", mg);
                    mat.SetFloat("_Metallic", 1.0f);
                    mat.SetFloat("_GlossMapScale", 1.0f);
                    mat.SetFloat("_SmoothnessTextureChannel", 0f);
                    mat.EnableKeyword("_METALLICGLOSSMAP");
                    return;
                }
            }

            mat.SetTexture("_MetallicGlossMap", null);
            mat.DisableKeyword("_METALLICGLOSSMAP");
            mat.SetFloat("_Metallic", Mathf.Clamp01(entry.metallic));
            mat.SetFloat("_Glossiness", Mathf.Clamp(entry.smoothness, 0.05f, 0.92f));
        }
    }
}

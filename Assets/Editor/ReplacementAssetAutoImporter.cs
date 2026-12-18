using UnityEditor;
using UnityEngine;

namespace NyawangSunda.Editor
{
    /// <summary>
    /// Automatically configures import settings for high-feature Vuforia card markers under
    /// Assets/Markers_Printable/ and CC0 .fbx 3D replacement models under Assets/Models/Replacement_FBX/.
    /// </summary>
    public sealed class ReplacementAssetAutoImporter : AssetPostprocessor
    {
        private const string MarkersPrefix = "Assets/Markers_Printable/";
        private const string ModelsPrefix = "Assets/Models/Replacement_FBX/";

        private void OnPreprocessTexture()
        {
            string normalizedPath = assetPath.Replace('\\', '/');
            if (!normalizedPath.StartsWith(MarkersPrefix))
            {
                return;
            }

            // Skip contact-sheet previews unless marked as card markers; keep all marker PNGs RGB24 readable & uncompressed.
            if (assetImporter is TextureImporter importer)
            {
                importer.textureType = TextureImporterType.Default;
                importer.isReadable = true;
                importer.mipmapEnabled = true;
                importer.sRGBTexture = true;
                importer.alphaSource = TextureImporterAlphaSource.None;
                importer.alphaIsTransparency = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.anisoLevel = 4;
                importer.maxTextureSize = 2048;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
            }
        }

        private void OnPreprocessModel()
        {
            string normalizedPath = assetPath.Replace('\\', '/');
            if (!normalizedPath.StartsWith(ModelsPrefix))
            {
                return;
            }

            if (assetImporter is ModelImporter importer)
            {
                importer.globalScale = 1.0f;
                importer.useFileScale = true;
                importer.isReadable = true;
                importer.importCameras = false;
                importer.importLights = false;
                importer.importBlendShapes = false;
                importer.importAnimation = false;
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
                importer.meshCompression = ModelImporterMeshCompression.Off;
            }
        }
    }
}

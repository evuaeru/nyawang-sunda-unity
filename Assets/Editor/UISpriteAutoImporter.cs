using UnityEditor;

namespace NyawangSunda.Editor
{
    /// <summary>
    /// Automatically imports PNGs placed under Assets/UI/Sprites/ as UI Sprites (Single, no mipmaps).
    /// </summary>
    public sealed class UISpriteAutoImporter : AssetPostprocessor
    {
        private const string TargetPrefix = "Assets/UI/Sprites/";

        private void OnPreprocessTexture()
        {
            string normalizedPath = assetPath.Replace('\\', '/');
            if (!normalizedPath.StartsWith(TargetPrefix))
            {
                return;
            }

            if (assetImporter is TextureImporter importer)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.sRGBTexture = true;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
            }
        }
    }
}

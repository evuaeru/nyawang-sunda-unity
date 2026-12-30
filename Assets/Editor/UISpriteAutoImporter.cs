using UnityEditor;
using UnityEngine;

namespace NyawangSunda.Editor
{
    /// <summary>
    /// Automatically imports PNGs placed under Assets/UI/Sprites/ as UI Sprites (Single, no mipmaps)
    /// and configures crisp 9-slice borders for procedural UI shape primitives.
    /// </summary>
    public sealed class UISpriteAutoImporter : AssetPostprocessor
    {
        private const string TargetPrefix = "Assets/UI/Sprites/";
        private const string AppIconPrefix = "Assets/UI/AppIcon/";
        private const string ShapesPrefix = "Assets/UI/Sprites/00_Shared/Shapes/Shape_";
        private const string LoadingPrefix = "Assets/UI/Sprites/00_Shared/Loading/";

        private void OnPreprocessTexture()
        {
            string normalizedPath = assetPath.Replace('\\', '/');
            if (normalizedPath.StartsWith(AppIconPrefix))
            {
                if (assetImporter is TextureImporter iconImporter)
                {
                    iconImporter.textureType = TextureImporterType.Default;
                    iconImporter.mipmapEnabled = false;
                    iconImporter.alphaIsTransparency = true;
                    iconImporter.sRGBTexture = true;
                    iconImporter.filterMode = FilterMode.Bilinear;
                    iconImporter.maxTextureSize = 1024;
                    iconImporter.npotScale = TextureImporterNPOTScale.None;
                    iconImporter.textureCompression = TextureImporterCompression.Uncompressed;
                }
                return;
            }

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
                importer.filterMode = FilterMode.Bilinear;
                importer.anisoLevel = 4;
                importer.maxTextureSize = 4096;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.textureCompression = TextureImporterCompression.Uncompressed;

                if (normalizedPath.StartsWith(ShapesPrefix))
                {
                    importer.spritePixelsPerUnit = 300f;
                    ApplyShapeBorder(normalizedPath, importer);
                }
                else if (normalizedPath.StartsWith(LoadingPrefix))
                {
                    TextureImporterSettings settings = new TextureImporterSettings();
                    importer.ReadTextureSettings(settings);
                    settings.spriteMeshType = SpriteMeshType.FullRect;
                    settings.spritePivot = new Vector2(0.5f, 0.5f);
                    importer.SetTextureSettings(settings);
                }
            }
        }

        private static void ApplyShapeBorder(string normalizedPath, TextureImporter importer)
        {
            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spritePixelsPerUnit = 300f;
            settings.spriteGenerateFallbackPhysicsShape = false;

            if (normalizedPath.EndsWith("Shape_Rounded8.png"))
                settings.spriteBorder = new Vector4(26f, 26f, 26f, 26f);
            else if (normalizedPath.EndsWith("Shape_Rounded10.png"))
                settings.spriteBorder = new Vector4(32f, 32f, 32f, 32f);
            else if (normalizedPath.EndsWith("Shape_Rounded15.png"))
                settings.spriteBorder = new Vector4(47f, 47f, 47f, 47f);
            else if (normalizedPath.EndsWith("Shape_Rounded20.png"))
                settings.spriteBorder = new Vector4(62f, 62f, 62f, 62f);
            else if (normalizedPath.EndsWith("Shape_Capsule.png"))
                settings.spriteBorder = new Vector4(46f, 42f, 46f, 42f);
            else if (normalizedPath.EndsWith("Shape_TopRoundedSheet30.png"))
                settings.spriteBorder = new Vector4(92f, 4f, 92f, 92f);
            else if (normalizedPath.EndsWith("Shape_BottomRoundedBanner35.png"))
                settings.spriteBorder = new Vector4(108f, 108f, 108f, 4f);
            else if (normalizedPath.EndsWith("Shape_SoftShadow15.png"))
                settings.spriteBorder = new Vector4(68f, 68f, 68f, 68f);
            else if (normalizedPath.EndsWith("Shape_AmbientGlow.png"))
                settings.spriteBorder = new Vector4(196f, 196f, 196f, 196f);

            importer.SetTextureSettings(settings);
        }
    }
}

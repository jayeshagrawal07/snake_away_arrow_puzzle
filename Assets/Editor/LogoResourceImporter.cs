#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace SnakeEscape.Editor
{
    /// <summary>
    /// Ensures runtime logo assets inside Assets/Resources are always imported as crisp single Sprites.
    /// </summary>
    public sealed class LogoResourceImporter : AssetPostprocessor
    {
        private static readonly string[] LogoPaths =
        {
            "Assets/Resources/LynosLogo.png",
            "Assets/Resources/LynosLogo.jpg",
            "Assets/Resources/LynosLogo.jpeg",
            "Assets/Resources/SnakePuzzleLogo.png",
            "Assets/Resources/SnakePuzzleLogo.jpg",
            "Assets/Resources/SnakePuzzleLogo.jpeg"
        };

        private void OnPreprocessTexture()
        {
            if (string.IsNullOrEmpty(assetPath))
                return;

            for (int i = 0; i < LogoPaths.Length; i++)
            {
                if (string.Equals(assetPath, LogoPaths[i], System.StringComparison.OrdinalIgnoreCase))
                {
                    ConfigureSpriteImporter((TextureImporter)assetImporter);
                    return;
                }
            }
        }

        private static void ConfigureSpriteImporter(TextureImporter importer)
        {
            if (importer == null)
                return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.sRGBTexture = true;
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
        }
    }
}
#endif

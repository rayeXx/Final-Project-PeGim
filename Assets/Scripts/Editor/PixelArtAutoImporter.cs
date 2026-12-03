#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace QuarantineBreach.Editor
{
    /// <summary>
    /// Automatically configures newly imported PNG/ASE sprites in Assets/Sprites for crisp pixel art rendering.
    /// </summary>
    public class PixelArtAutoImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Sprites/")) return;

            TextureImporter importer = assetImporter as TextureImporter;
            if (importer == null) return;

            // Only enforce defaults on first import so manual Sprite Editor slicing is preserved
            if (!importer.importSettingsMissing) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.spritePixelsPerUnit = assetPath.EndsWith("WhiteSquare.png") ? 16f : 32f;
        }
    }
}
#endif

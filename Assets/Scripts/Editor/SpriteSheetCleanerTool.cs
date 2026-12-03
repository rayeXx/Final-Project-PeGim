#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace QuarantineBreach.Editor
{
    /// <summary>
    /// Utility to strip solid/chroma-key backgrounds (like magenta or corner color) from generated PNG sprites into transparent PNGs.
    /// </summary>
    public static class SpriteSheetCleanerTool
    {
        [MenuItem("Quarantine Breach/Tools/Strip Background Color From Selected Textures", false, 50)]
        public static void StripBackgroundFromSelected()
        {
            Object[] selected = Selection.GetFiltered(typeof(Texture2D), SelectionMode.Assets);
            if (selected == null || selected.Length == 0)
            {
                EditorUtility.DisplayDialog("Sprite Cleaner", "Pilih minimal satu file Texture/Sprite di jendela Project terlebih dahulu.", "OK");
                return;
            }

            int processed = 0;
            foreach (Object obj in selected)
            {
                string path = AssetDatabase.GetAssetPath(obj);
                if (string.IsNullOrEmpty(path) || !path.EndsWith(".png", System.StringComparison.OrdinalIgnoreCase)) continue;

                StripCornerBackground(path, 0.22f);
                processed++;
            }

            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("Sprite Cleaner", $"Selesai membersihkan background pada {processed} file PNG.", "OK");
        }

        [MenuItem("Quarantine Breach/Tools/Downscale Selected Texture To Pixel Art (64px Height)", false, 51)]
        public static void DownscaleSelectedTo64()
        {
            Object[] selected = Selection.GetFiltered(typeof(Texture2D), SelectionMode.Assets);
            if (selected == null || selected.Length == 0)
            {
                EditorUtility.DisplayDialog("Pixel Downscaler", "Pilih minimal satu file Texture/Sprite di jendela Project terlebih dahulu.", "OK");
                return;
            }

            int processed = 0;
            foreach (Object obj in selected)
            {
                string path = AssetDatabase.GetAssetPath(obj);
                if (string.IsNullOrEmpty(path) || !path.EndsWith(".png", System.StringComparison.OrdinalIgnoreCase)) continue;

                DownscaleNearestNeighbor(path, 64);
                processed++;
            }

            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("Pixel Downscaler", $"Selesai mengubah ukuran pixel art pada {processed} file PNG.", "OK");
        }

        public static void DownscaleNearestNeighbor(string assetPath, int targetHeight)
        {
            byte[] bytes = File.ReadAllBytes(assetPath);
            Texture2D src = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            src.LoadImage(bytes);

            int newH = Mathf.Max(8, targetHeight);
            int newW = Mathf.Max(8, Mathf.RoundToInt(src.width * (newH / (float)src.height)));

            Texture2D dst = new Texture2D(newW, newH, TextureFormat.RGBA32, false);
            for (int y = 0; y < newH; y++)
            {
                int sy = Mathf.Clamp(Mathf.FloorToInt((y + 0.5f) * src.height / newH), 0, src.height - 1);
                for (int x = 0; x < newW; x++)
                {
                    int sx = Mathf.Clamp(Mathf.FloorToInt((x + 0.5f) * src.width / newW), 0, src.width - 1);
                    dst.SetPixel(x, y, src.GetPixel(sx, sy));
                }
            }
            dst.Apply();

            File.WriteAllBytes(assetPath, dst.EncodeToPNG());
            Object.DestroyImmediate(src);
            Object.DestroyImmediate(dst);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
        }

        public static void StripCornerBackground(string assetPath, float tolerance = 0.22f)
        {
            byte[] bytes = File.ReadAllBytes(assetPath);
            Texture2D readable = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            readable.LoadImage(bytes);

            Color[] pixels = readable.GetPixels();
            Color keyColor = pixels[0]; // Bottom-left corner color
            bool keyIsMagenta = keyColor.r > 0.5f && keyColor.b > 0.5f && keyColor.g < 0.45f;

            for (int i = 0; i < pixels.Length; i++)
            {
                Color c = pixels[i];
                float dist = Mathf.Sqrt(
                    (c.r - keyColor.r) * (c.r - keyColor.r) +
                    (c.g - keyColor.g) * (c.g - keyColor.g) +
                    (c.b - keyColor.b) * (c.b - keyColor.b)
                );

                bool isMagentaPixel = keyIsMagenta && c.r > 0.5f && c.b > 0.5f && c.g < 0.47f && (c.r - c.g) > 0.16f && (c.b - c.g) > 0.16f;
                if (dist <= tolerance || isMagentaPixel)
                {
                    pixels[i] = new Color(0f, 0f, 0f, 0f);
                }
            }

            readable.SetPixels(pixels);
            readable.Apply();

            File.WriteAllBytes(assetPath, readable.EncodeToPNG());
            Object.DestroyImmediate(readable);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
        }
    }
}
#endif

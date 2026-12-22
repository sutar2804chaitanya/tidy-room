using System.IO;
using UnityEditor;
using UnityEngine;

namespace TidyRoom.Editor
{
    /// <summary>
    /// Generates glossy rounded 9-slice UI sprites (buttons, cards, panels)
    /// in Assets/_Project/Art/UI/ with proper TextureImporter 9-slice borders.
    /// </summary>
    public static class GlossyUIArtGenerator
    {
        private const string UIFolder = "Assets/_Project/Art/UI";

        public static void GenerateAllUISprites()
        {
            Directory.CreateDirectory(UIFolder);

            CreateGlossyButton("btn_green.png", new Color(0.22f, 0.78f, 0.34f), new Color(0.14f, 0.54f, 0.22f), new Color(0.88f, 1f, 0.90f));
            CreateGlossyButton("btn_blue.png", new Color(0.22f, 0.62f, 0.96f), new Color(0.14f, 0.42f, 0.74f), new Color(0.86f, 0.95f, 1f));
            CreateGlossyButton("btn_orange.png", new Color(0.98f, 0.64f, 0.16f), new Color(0.76f, 0.44f, 0.08f), new Color(1f, 0.94f, 0.80f));
            CreateGlossyButton("btn_purple.png", new Color(0.68f, 0.46f, 0.92f), new Color(0.46f, 0.28f, 0.70f), new Color(0.95f, 0.88f, 1f));
            CreateGlossyButton("btn_red.png", new Color(0.94f, 0.34f, 0.30f), new Color(0.68f, 0.18f, 0.16f), new Color(1f, 0.88f, 0.86f));
            CreateGlossyButton("btn_grey.png", new Color(0.66f, 0.70f, 0.76f), new Color(0.46f, 0.50f, 0.56f), new Color(0.94f, 0.96f, 0.98f));

            CreateGlossyButton("panel_cream.png", new Color(0.99f, 0.97f, 0.92f), new Color(0.85f, 0.74f, 0.58f), new Color(0.42f, 0.30f, 0.20f));
            CreateGlossyButton("panel_blue.png", new Color(0.16f, 0.36f, 0.74f), new Color(0.10f, 0.22f, 0.50f), new Color(0.65f, 0.84f, 1f));

            AssetDatabase.Refresh();

            string[] files =
            {
                "btn_green.png", "btn_blue.png", "btn_orange.png",
                "btn_purple.png", "btn_red.png", "btn_grey.png",
                "panel_cream.png", "panel_blue.png"
            };

            foreach (string f in files)
            {
                string path = $"{UIFolder}/{f}";
                TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp != null)
                {
                    imp.textureType = TextureImporterType.Sprite;
                    imp.spriteImportMode = SpriteImportMode.Single;
                    imp.spriteBorder = new Vector4(32, 32, 32, 32);
                    imp.SaveAndReimport();
                }
            }
        }

        private static void CreateGlossyButton(string fileName, Color topColor, Color bottomColor, Color outlineColor)
        {
            const int size = 128;
            const float radius = 28f;
            const float border = 5f;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);

            for (int y = 0; y < size; y++)
            {
                float ny = y / (float)(size - 1);
                for (int x = 0; x < size; x++)
                {
                    float dist = RoundedRectSDF(x - size * 0.5f, y - size * 0.5f, size * 0.5f - 3f, size * 0.5f - 3f, radius);
                    if (dist > 0f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                    else if (dist > -border)
                    {
                        tex.SetPixel(x, y, outlineColor);
                    }
                    else
                    {
                        Color col = Color.Lerp(bottomColor, topColor, Mathf.SmoothStep(0f, 1f, ny));
                        // Glossy top highlight band
                        if (ny > 0.72f && ny < 0.88f)
                        {
                            col = Color.Lerp(col, Color.white, 0.28f);
                        }
                        tex.SetPixel(x, y, col);
                    }
                }
            }
            tex.Apply();

            string outPath = Path.Combine(UIFolder, fileName);
            File.WriteAllBytes(outPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        private static float RoundedRectSDF(float px, float py, float halfW, float halfH, float r)
        {
            float qx = Mathf.Abs(px) - (halfW - r);
            float qy = Mathf.Abs(py) - (halfH - r);
            return Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f))
                 + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        }
    }
}

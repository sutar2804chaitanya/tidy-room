using UnityEngine;

namespace TidyRoom.Gameplay
{
    /// <summary>
    /// Creates crisp cartoon-outlined sprites at runtime (rounded cards, circles,
    /// organic stain splats, and 4-point sparkles) when custom art is not assigned.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class PlaceholderSpriteFactory
    {
        private static Sprite cachedSquare;
        private static Sprite cachedCircle;
        private static Sprite cachedStain;
        private static Sprite cachedSparkle;

        public static Sprite GetSquareSprite()
        {
            if (cachedSquare != null) return cachedSquare;

            const int size = 128;
            const int radius = 22;
            const int border = 5;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color outline = new Color(0.22f, 0.18f, 0.16f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = RoundedRectSDF(x - size * 0.5f, y - size * 0.5f, size * 0.5f - 4f, size * 0.5f - 4f, radius);
                    if (dist > 0f) tex.SetPixel(x, y, Color.clear);
                    else if (dist > -border) tex.SetPixel(x, y, outline);
                    else
                    {
                        float shine = y > size * 0.72f ? 1.0f : 0.94f;
                        tex.SetPixel(x, y, new Color(shine, shine, shine, 1f));
                    }
                }
            }
            tex.Apply();

            cachedSquare = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            return cachedSquare;
        }

        public static Sprite GetCircleSprite()
        {
            if (cachedCircle != null) return cachedCircle;

            const int size = 96;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            float r = size * 0.45f;
            Color outline = new Color(0.22f, 0.18f, 0.16f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), center);
                    if (d > r) tex.SetPixel(x, y, Color.clear);
                    else if (d > r - 4f) tex.SetPixel(x, y, outline);
                    else tex.SetPixel(x, y, Color.white);
                }
            }
            tex.Apply();

            cachedCircle = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            return cachedCircle;
        }

        public static Sprite GetStainSprite()
        {
            if (cachedStain != null) return cachedStain;

            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Vector2 c = new Vector2(size * 0.5f, size * 0.5f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x, y) - c;
                    float angle = Mathf.Atan2(p.y, p.x);
                    float wobble = 0.72f + 0.16f * Mathf.Sin(angle * 5f) + 0.10f * Mathf.Cos(angle * 3f + 1.2f);
                    float maxR = size * 0.44f * wobble;
                    float d = p.magnitude / maxR;
                    if (d > 1f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                    else
                    {
                        float alpha = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.65f, 1f, d));
                        float shade = 0.85f + 0.15f * (1f - d);
                        tex.SetPixel(x, y, new Color(shade, shade, shade, alpha));
                    }
                }
            }
            tex.Apply();

            cachedStain = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            return cachedStain;
        }

        public static Sprite GetSparkleSprite()
        {
            if (cachedSparkle != null) return cachedSparkle;

            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x - half) / half;
                    float dy = Mathf.Abs(y - half) / half;
                    float star = Mathf.Pow(1f - Mathf.Min(1f, dx), 3f) * Mathf.Pow(1f - Mathf.Min(1f, dy), 0.7f)
                               + Mathf.Pow(1f - Mathf.Min(1f, dy), 3f) * Mathf.Pow(1f - Mathf.Min(1f, dx), 0.7f);
                    float a = Mathf.Clamp01(star * 1.4f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();

            cachedSparkle = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            return cachedSparkle;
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

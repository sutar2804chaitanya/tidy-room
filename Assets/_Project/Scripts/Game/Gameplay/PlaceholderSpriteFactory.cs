using UnityEngine;

namespace TidyRoom.Gameplay
{
    /// <summary>
    /// Creates crisp cartoon-outlined sprites at runtime (rounded cards, circles)
    /// when custom art sprites are not yet assigned.
    /// </summary>
    public static class PlaceholderSpriteFactory
    {
        private static Sprite cachedSquare;
        private static Sprite cachedCircle;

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
                    if (dist > 0f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                    else if (dist > -border)
                    {
                        tex.SetPixel(x, y, outline);
                    }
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

        private static float RoundedRectSDF(float px, float py, float halfW, float halfH, float r)
        {
            float qx = Mathf.Abs(px) - (halfW - r);
            float qy = Mathf.Abs(py) - (halfH - r);
            return Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f))
                 + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        }
    }
}

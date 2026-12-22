using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace TidyRoom.Editor
{
    /// <summary>
    /// Slices 4x3 cartoon item sprite sheets into individual transparent PNG sprites
    /// by flood-filling out the outer white background.
    /// </summary>
    public static class SpriteSheetSlicer
    {
        public static void SliceSheet4x3(string sourceAssetPath, string outputFolder, string[] itemNames)
        {
            if (!File.Exists(sourceAssetPath))
            {
                Debug.LogWarning($"[SpriteSheetSlicer] Missing sheet: {sourceAssetPath}");
                return;
            }

            Directory.CreateDirectory(outputFolder);

            byte[] bytes = File.ReadAllBytes(sourceAssetPath);
            Texture2D src = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            src.LoadImage(bytes);

            int cols = 4;
            int rows = 3;
            int cellW = src.width / cols;
            int cellH = src.height / rows;

            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    int index = r * cols + c;
                    if (index >= itemNames.Length) break;

                    string itemName = itemNames[index];
                    if (string.IsNullOrEmpty(itemName)) continue;

                    // Texture2D y=0 is bottom, so row 0 (top) is at height - (r + 1) * cellH
                    int startX = c * cellW;
                    int startY = src.height - (r + 1) * cellH;

                    Color[] pixels = src.GetPixels(startX, startY, cellW, cellH);
                    RemoveWhiteBackground(pixels, cellW, cellH);
                    Texture2D cropped = CropTransparent(pixels, cellW, cellH);

                    string outPath = Path.Combine(outputFolder, itemName + ".png").Replace("\\", "/");
                    File.WriteAllBytes(outPath, cropped.EncodeToPNG());
                    Object.DestroyImmediate(cropped);
                }
            }

            Object.DestroyImmediate(src);
        }

        private static void RemoveWhiteBackground(Color[] pixels, int w, int h)
        {
            bool[] visited = new bool[w * h];
            Queue<int> queue = new Queue<int>();

            // Seed from all 4 borders of the cell
            for (int x = 0; x < w; x++)
            {
                EnqueueIfWhite(x, 0, w, h, pixels, visited, queue);
                EnqueueIfWhite(x, h - 1, w, h, pixels, visited, queue);
            }
            for (int y = 0; y < h; y++)
            {
                EnqueueIfWhite(0, y, w, h, pixels, visited, queue);
                EnqueueIfWhite(w - 1, y, w, h, pixels, visited, queue);
            }

            int[] dx = { 1, -1, 0, 0 };
            int[] dy = { 0, 0, 1, -1 };

            while (queue.Count > 0)
            {
                int idx = queue.Dequeue();
                pixels[idx] = Color.clear;

                int cx = idx % w;
                int cy = idx / w;

                for (int d = 0; d < 4; d++)
                {
                    int nx = cx + dx[d];
                    int ny = cy + dy[d];
                    if (nx >= 0 && nx < w && ny >= 0 && ny < h)
                    {
                        EnqueueIfWhite(nx, ny, w, h, pixels, visited, queue);
                    }
                }
            }
        }

        private static void EnqueueIfWhite(int x, int y, int w, int h, Color[] pixels, bool[] visited, Queue<int> queue)
        {
            int idx = y * w + x;
            if (visited[idx]) return;
            Color c = pixels[idx];
            if (c.r > 0.86f && c.g > 0.86f && c.b > 0.86f)
            {
                visited[idx] = true;
                queue.Enqueue(idx);
            }
        }

        private static Texture2D CropTransparent(Color[] pixels, int w, int h)
        {
            int minX = w, minY = h, maxX = -1, maxY = -1;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (pixels[y * w + x].a > 0.05f)
                    {
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
                }
            }

            if (maxX < minX || maxY < minY)
            {
                Texture2D empty = new Texture2D(16, 16, TextureFormat.RGBA32, false);
                return empty;
            }

            int pad = 4;
            minX = Mathf.Max(0, minX - pad);
            minY = Mathf.Max(0, minY - pad);
            maxX = Mathf.Min(w - 1, maxX + pad);
            maxY = Mathf.Min(h - 1, maxY + pad);

            int cw = maxX - minX + 1;
            int ch = maxY - minY + 1;
            Texture2D result = new Texture2D(cw, ch, TextureFormat.RGBA32, false);
            Color[] cropped = new Color[cw * ch];

            for (int y = 0; y < ch; y++)
            {
                for (int x = 0; x < cw; x++)
                {
                    cropped[y * cw + x] = pixels[(minY + y) * w + (minX + x)];
                }
            }

            result.SetPixels(cropped);
            result.Apply();
            return result;
        }
    }
}

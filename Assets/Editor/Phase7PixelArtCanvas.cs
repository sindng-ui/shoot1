#if UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;

namespace HappyShoot.Editor
{
    /// <summary>
    /// Crisp native-grid pixel art canvas utility for Phase 7 Stage B deterministic
    /// weapon & articulated chibi hero part generation.
    /// Supports automatic 1-texel dark fantasy outlines and lossless nearest-neighbor upscaling.
    /// </summary>
    public sealed class Phase7PixelArtCanvas
    {
        public readonly int Width;
        public readonly int Height;
        private readonly Color[] _pixels;

        public static readonly Color DefaultOutline = new Color(0.085f, 0.095f, 0.14f, 1f);

        public Phase7PixelArtCanvas(int width, int height)
        {
            Width = width;
            Height = height;
            _pixels = new Color[width * height];
            Clear();
        }

        public void Clear()
        {
            for (int i = 0; i < _pixels.Length; i++) _pixels[i] = Color.clear;
        }

        public bool InBounds(int x, int y) => x >= 0 && x < Width && y >= 0 && y < Height;

        public Color GetPixel(int x, int y) => InBounds(x, y) ? _pixels[y * Width + x] : Color.clear;

        public void SetPixel(int x, int y, Color col)
        {
            if (!InBounds(x, y) || col.a <= 0.001f) return;
            if (col.a >= 0.999f)
            {
                _pixels[y * Width + x] = col;
                return;
            }

            Color dst = _pixels[y * Width + x];
            float outA = col.a + dst.a * (1f - col.a);
            if (outA <= 0.0001f) return;
            float r = (col.r * col.a + dst.r * dst.a * (1f - col.a)) / outA;
            float g = (col.g * col.a + dst.g * dst.a * (1f - col.a)) / outA;
            float b = (col.b * col.a + dst.b * dst.a * (1f - col.a)) / outA;
            _pixels[y * Width + x] = new Color(r, g, b, outA);
        }

        public void FillRect(int x0, int y0, int w, int h, Color col)
        {
            for (int y = y0; y < y0 + h; y++)
            {
                for (int x = x0; x < x0 + w; x++)
                {
                    SetPixel(x, y, col);
                }
            }
        }

        public void FillEllipse(float cx, float cy, float rx, float ry, Color col)
        {
            int minX = Mathf.FloorToInt(cx - rx - 1);
            int maxX = Mathf.CeilToInt(cx + rx + 1);
            int minY = Mathf.FloorToInt(cy - ry - 1);
            int maxY = Mathf.CeilToInt(cy + ry + 1);

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    float nx = (x - cx) / Mathf.Max(0.1f, rx);
                    float ny = (y - cy) / Mathf.Max(0.1f, ry);
                    if (nx * nx + ny * ny <= 1.0f)
                    {
                        SetPixel(x, y, col);
                    }
                }
            }
        }

        public void FillCircle(float cx, float cy, float r, Color col) => FillEllipse(cx, cy, r, r, col);

        public void DrawLine(int x0, int y0, int x1, int y1, Color col, int thickness = 1)
        {
            int dx = Mathf.Abs(x1 - x0);
            int dy = Mathf.Abs(y1 - y0);
            int sx = x0 < x1 ? 1 : -1;
            int sy = y0 < y1 ? 1 : -1;
            int err = dx - dy;

            int r = Mathf.Max(0, thickness - 1);
            while (true)
            {
                if (r == 0) SetPixel(x0, y0, col);
                else FillCircle(x0, y0, r * 0.65f, col);

                if (x0 == x1 && y0 == y1) break;
                int e2 = 2 * err;
                if (e2 > -dy) { err -= dy; x0 += sx; }
                if (e2 < dx) { err += dx; y0 += sy; }
            }
        }

        public void FillTriangle(Vector2 a, Vector2 b, Vector2 c, Color col)
        {
            int minX = Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x)));
            int maxX = Mathf.CeilToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x)));
            int minY = Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y)));
            int maxY = Mathf.CeilToInt(Mathf.Max(a.y, Mathf.Max(b.y, c.y)));

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    if (PointInTriangle(p, a, b, c)) SetPixel(x, y, col);
                }
            }
        }

        public void ApplyAutoOutline(Color outlineColor, float alphaThreshold = 0.5f)
        {
            var copy = new Color[_pixels.Length];
            Array.Copy(_pixels, copy, _pixels.Length);

            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    if (copy[y * Width + x].a >= alphaThreshold) continue;
                    bool hasOpaqueNeighbor =
                        (x > 0 && copy[y * Width + (x - 1)].a >= alphaThreshold) ||
                        (x < Width - 1 && copy[y * Width + (x + 1)].a >= alphaThreshold) ||
                        (y > 0 && copy[(y - 1) * Width + x].a >= alphaThreshold) ||
                        (y < Height - 1 && copy[(y + 1) * Width + x].a >= alphaThreshold);
                    if (hasOpaqueNeighbor)
                    {
                        _pixels[y * Width + x] = outlineColor;
                    }
                }
            }
        }

        public void SaveUpscaledPng(string assetPath, int upscale)
        {
            int scale = Mathf.Max(1, upscale);
            int outW = Width * scale;
            int outH = Height * scale;

            string dir = Path.GetDirectoryName(assetPath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            var outPixels = new Color[outW * outH];
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    Color c = _pixels[y * Width + x];
                    if (c.a <= 0.001f) continue;

                    int baseY = y * scale;
                    int baseX = x * scale;
                    for (int sy = 0; sy < scale; sy++)
                    {
                        int rowOffset = (baseY + sy) * outW + baseX;
                        for (int sx = 0; sx < scale; sx++)
                        {
                            outPixels[rowOffset + sx] = c;
                        }
                    }
                }
            }

            var tex = new Texture2D(outW, outH, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.SetPixels(outPixels);
            tex.Apply(false, false);

            File.WriteAllBytes(assetPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }

        private static bool PointInTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = Sign(p, a, b);
            float d2 = Sign(p, b, c);
            float d3 = Sign(p, c, a);
            bool hasNeg = (d1 < 0f) || (d2 < 0f) || (d3 < 0f);
            bool hasPos = (d1 > 0f) || (d2 > 0f) || (d3 > 0f);
            return !(hasNeg && hasPos);
        }

        private static float Sign(Vector2 p1, Vector2 p2, Vector2 p3)
        {
            return (p1.x - p3.x) * (p2.y - p3.y) - (p2.x - p3.x) * (p1.y - p3.y);
        }
    }
}
#endif

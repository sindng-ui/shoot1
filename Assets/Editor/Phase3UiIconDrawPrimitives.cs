#if UNITY_EDITOR
using UnityEngine;

namespace HappyShoot.Editor
{
    /// <summary>
    /// Anti-aliased SDF drawing primitives used by Phase3UiIconGenerator.
    /// </summary>
    public static class Phase3UiIconDrawPrimitives
    {
        public const int IconSize = Phase3UiIconGenerator.IconSize;

        public static void BlendPixel(Color[] buf, int x, int y, Color src, float alphaMul = 1f)
        {
            if (x < 0 || x >= IconSize || y < 0 || y >= IconSize) return;
            float a = src.a * Mathf.Clamp01(alphaMul);
            if (a <= 0.001f) return;
            int idx = y * IconSize + x;
            Color dst = buf[idx];
            float outA = a + dst.a * (1f - a);
            if (outA <= 0.0001f) return;
            buf[idx] = new Color(
                (src.r * a + dst.r * dst.a * (1f - a)) / outA,
                (src.g * a + dst.g * dst.a * (1f - a)) / outA,
                (src.b * a + dst.b * dst.a * (1f - a)) / outA,
                outA);
        }

        public static void DrawDisc(Color[] buf, float cx, float cy, float r, Color fill, Color outline, float outlineW)
        {
            int minX = Mathf.Max(0, Mathf.FloorToInt(cx - r - outlineW - 2));
            int maxX = Mathf.Min(IconSize - 1, Mathf.CeilToInt(cx + r + outlineW + 2));
            int minY = Mathf.Max(0, Mathf.FloorToInt(cy - r - outlineW - 2));
            int maxY = Mathf.Min(IconSize - 1, Mathf.CeilToInt(cy + r + outlineW + 2));
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                    if (outlineW > 0f && d <= r + outlineW + 1f && d >= r - 0.5f)
                    {
                        float oa = Mathf.Clamp01(r + outlineW - d + 0.5f);
                        BlendPixel(buf, x, y, outline, oa);
                    }
                    if (d <= r + 1f)
                    {
                        float fa = Mathf.Clamp01(r - d + 0.5f);
                        BlendPixel(buf, x, y, fill, fa);
                    }
                }
            }
        }

        public static void DrawRing(Color[] buf, float cx, float cy, float r, float thickness, Color color)
        {
            float half = thickness * 0.5f;
            for (int y = 0; y < IconSize; y++)
            {
                for (int x = 0; x < IconSize; x++)
                {
                    float d = Mathf.Abs(Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r);
                    if (d <= half + 1f)
                        BlendPixel(buf, x, y, color, Mathf.Clamp01(half - d + 0.5f));
                }
            }
        }

        public static void DrawRect(Color[] buf, float rx, float ry, float rw, float rh, Color fill, Color outline, float ow)
        {
            for (int y = 0; y < IconSize; y++)
            {
                for (int x = 0; x < IconSize; x++)
                {
                    float dx = Mathf.Max(rx - x, x - (rx + rw));
                    float dy = Mathf.Max(ry - y, y - (ry + rh));
                    float d = Mathf.Max(dx, dy);
                    if (ow > 0f && d <= ow + 0.5f && d >= -0.5f)
                        BlendPixel(buf, x, y, outline, Mathf.Clamp01(ow - d + 0.5f));
                    if (d <= 0.5f)
                        BlendPixel(buf, x, y, fill, Mathf.Clamp01(-d + 0.5f));
                }
            }
        }

        public static void DrawLine(Color[] buf, float x0, float y0, float x1, float y1, float width, Color color)
        {
            float dx = x1 - x0;
            float dy = y1 - y0;
            float lenSq = Mathf.Max(0.0001f, dx * dx + dy * dy);
            float half = width * 0.5f;
            for (int y = 0; y < IconSize; y++)
            {
                for (int x = 0; x < IconSize; x++)
                {
                    float t = Mathf.Clamp01(((x - x0) * dx + (y - y0) * dy) / lenSq);
                    float px = x0 + t * dx;
                    float py = y0 + t * dy;
                    float d = Mathf.Sqrt((x - px) * (x - px) + (y - py) * (y - py));
                    if (d <= half + 1f)
                        BlendPixel(buf, x, y, color, Mathf.Clamp01(half - d + 0.5f));
                }
            }
        }

        public static void DrawTriangle(Color[] buf, float x0, float y0, float x1, float y1, float x2, float y2, Color fill, Color outline, float ow)
        {
            for (int y = 0; y < IconSize; y++)
            {
                for (int x = 0; x < IconSize; x++)
                {
                    float d = SignedDistTriangle(x, y, x0, y0, x1, y1, x2, y2);
                    if (ow > 0f && d <= ow + 0.5f && d >= -0.5f)
                        BlendPixel(buf, x, y, outline, Mathf.Clamp01(ow - d + 0.5f));
                    if (d <= 0.5f)
                        BlendPixel(buf, x, y, fill, Mathf.Clamp01(-d + 0.5f));
                }
            }
        }

        private static float SignedDistTriangle(float px, float py, float ax, float ay, float bx, float by, float cx, float cy)
        {
            float e0x = bx - ax, e0y = by - ay;
            float e1x = cx - bx, e1y = cy - by;
            float e2x = ax - cx, e2y = ay - cy;
            float v0x = px - ax, v0y = py - ay;
            float v1x = px - bx, v1y = py - by;
            float v2x = px - cx, v2y = py - cy;

            float t0 = Mathf.Clamp01((v0x * e0x + v0y * e0y) / Mathf.Max(0.0001f, e0x * e0x + e0y * e0y));
            float t1 = Mathf.Clamp01((v1x * e1x + v1y * e1y) / Mathf.Max(0.0001f, e1x * e1x + e1y * e1y));
            float t2 = Mathf.Clamp01((v2x * e2x + v2y * e2y) / Mathf.Max(0.0001f, e2x * e2x + e2y * e2y));

            float d0 = (v0x - e0x * t0) * (v0x - e0x * t0) + (v0y - e0y * t0) * (v0y - e0y * t0);
            float d1 = (v1x - e1x * t1) * (v1x - e1x * t1) + (v1y - e1y * t1) * (v1y - e1y * t1);
            float d2 = (v2x - e2x * t2) * (v2x - e2x * t2) + (v2y - e2y * t2) * (v2y - e2y * t2);
            float minD = Mathf.Sqrt(Mathf.Min(d0, Mathf.Min(d1, d2)));

            float s = Mathf.Sign(e0x * e2y - e0y * e2x);
            bool inside = s * (v0x * e0y - v0y * e0x) <= 0f
                && s * (v1x * e1y - v1y * e1x) <= 0f
                && s * (v2x * e2y - v2y * e2x) <= 0f;
            return inside ? -minD : minD;
        }

        public static void DrawDiamond(Color[] buf, float cx, float cy, float rx, float ry, Color color)
        {
            for (int y = 0; y < IconSize; y++)
            {
                for (int x = 0; x < IconSize; x++)
                {
                    float v = Mathf.Abs(x - cx) / rx + Mathf.Abs(y - cy) / ry;
                    if (v <= 1.06f)
                        BlendPixel(buf, x, y, color, Mathf.Clamp01((1.03f - v) * 14f));
                }
            }
        }

        public static void DrawStar(Color[] buf, float cx, float cy, float outerR, float innerR, int points, Color color)
        {
            for (int y = 0; y < IconSize; y++)
            {
                for (int x = 0; x < IconSize; x++)
                {
                    float dx = x - cx, dy = y - cy;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);
                    float sector = Mathf.PI / points;
                    float local = Mathf.Abs(((ang + Mathf.PI * 2f + Mathf.PI * 0.5f) % (sector * 2f)) - sector) / sector;
                    float targetR = Mathf.Lerp(outerR, innerR, local);
                    if (r <= targetR + 1f)
                        BlendPixel(buf, x, y, color, Mathf.Clamp01(targetR - r + 0.5f));
                }
            }
        }

        public static void DrawShield(Color[] buf, Color primary, Color accent)
        {
            DrawRect(buf, 18f, 26f, 28f, 22f, primary, Color.black, 2f);
            DrawTriangle(buf, 32f, 13f, 18f, 28f, 46f, 28f, primary, Color.black, 2f);
            DrawDiamond(buf, 32f, 33f, 7f, 10f, accent);
        }

        public static void DrawBow(Color[] buf, Color primary, Color accent)
        {
            for (int i = -14; i <= 14; i++)
            {
                float t = i / 14f;
                float bx = 22f + (1f - t * t) * 14f;
                float by = 32f + t * 18f;
                DrawDisc(buf, bx, by, 2.5f, primary, Color.clear, 0f);
            }
            DrawLine(buf, 22f, 14f, 22f, 50f, 1.8f, Color.white);
            DrawLine(buf, 16f, 32f, 48f, 32f, 3.2f, accent);
            DrawTriangle(buf, 52f, 32f, 42f, 38f, 42f, 26f, accent, Color.black, 1f);
        }

        public static void DrawFlame(Color[] buf, Color primary, Color accent)
        {
            DrawDisc(buf, 32f, 26f, 13f, primary, Color.black, 1.8f);
            DrawTriangle(buf, 32f, 52f, 19f, 26f, 45f, 26f, primary, Color.black, 1.5f);
            DrawDisc(buf, 32f, 24f, 7f, accent, Color.clear, 0f);
            DrawTriangle(buf, 32f, 40f, 25f, 24f, 39f, 24f, accent, Color.clear, 0f);
        }

        public static void DrawSnowflake(Color[] buf, Color primary, Color accent)
        {
            for (int i = 0; i < 3; i++)
            {
                float a = i * Mathf.PI / 3f;
                float dx = Mathf.Cos(a) * 18f;
                float dy = Mathf.Sin(a) * 18f;
                DrawLine(buf, 32f - dx, 32f - dy, 32f + dx, 32f + dy, 3.6f, primary);
            }
            DrawDisc(buf, 32f, 32f, 5f, accent, Color.clear, 0f);
        }

        public static void DrawBolt(Color[] buf, Color primary, Color accent)
        {
            DrawTriangle(buf, 37f, 51f, 20f, 30f, 35f, 30f, primary, Color.black, 1.5f);
            DrawTriangle(buf, 27f, 13f, 44f, 34f, 29f, 34f, accent, Color.black, 1.5f);
        }

        public static void DrawHeart(Color[] buf, Color primary, bool broken)
        {
            DrawDisc(buf, 24f, 37f, 10f, primary, Color.black, 1.8f);
            DrawDisc(buf, 40f, 37f, 10f, primary, Color.black, 1.8f);
            DrawTriangle(buf, 32f, 15f, 15f, 34f, 49f, 34f, primary, Color.black, 1.5f);
            if (broken)
            {
                DrawLine(buf, 32f, 44f, 28f, 33f, 3f, Color.black);
                DrawLine(buf, 28f, 33f, 35f, 25f, 3f, Color.black);
                DrawLine(buf, 35f, 25f, 31f, 16f, 3f, Color.black);
            }
        }
    }
}
#endif

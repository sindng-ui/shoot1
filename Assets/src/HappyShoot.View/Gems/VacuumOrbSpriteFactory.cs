using UnityEngine;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Gems
{
    /// <summary>
    /// Factory for generating high-definition procedural sprites for the Vacuum Magnet Orb.
    /// Includes memoized core crystal, neon aura, orbit rings, star flare, sparkle glints, and ground glyph.
    /// Strictly modular, zero-allocation cache, and under 500 lines.
    /// </summary>
    public static class VacuumOrbSpriteFactory
    {
        private static Sprite _proceduralCoreSprite;
        private static Sprite _auraSprite;
        private static Sprite _ringSprite;
        private static Sprite _starFlareSprite;
        private static Sprite _sparkleSprite;
        private static Sprite _glyphSprite;

        public static Sprite GetCoreSprite()
        {
            var custom = CustomResourceSpriteLoader.TryGetVacuumOrbSprite();
            if (custom != null) return custom;

            return GetOrCreateProceduralCoreSprite();
        }

        public static Sprite GetOrCreateProceduralCoreSprite(int size = 96)
        {
            if (_proceduralCoreSprite != null) return _proceduralCoreSprite;

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var pixels = new Color[size * size];
            float center = size * 0.5f;
            float maxR = center - 2f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - center) / maxR;
                    float dy = (y - center) / maxR;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);

                    if (dist > 1.0f)
                    {
                        pixels[y * size + x] = Color.clear;
                        continue;
                    }

                    float angle = Mathf.Atan2(dy, dx);
                    float facet = Mathf.Cos(angle * 8f);
                    float crossStar = Mathf.Pow(Mathf.Abs(Mathf.Cos(angle * 2f)), 16f) * (1f - dist);

                    Color c;
                    if (dist < 0.28f)
                        c = Color.Lerp(Color.white, new Color(0.4f, 0.95f, 1.0f, 1f), dist / 0.28f);
                    else if (dist < 0.65f)
                        c = Color.Lerp(new Color(0.4f, 0.95f, 1.0f, 1f), new Color(0.1f, 0.45f, 0.95f, 1f), (dist - 0.28f) / 0.37f);
                    else
                        c = Color.Lerp(new Color(0.1f, 0.45f, 0.95f, 1f), new Color(0.6f, 0.1f, 0.95f, 0.95f), (dist - 0.65f) / 0.35f);

                    c += new Color(0.25f, 0.4f, 0.5f, 0f) * facet * (1f - dist);
                    c = Color.Lerp(c, Color.white, crossStar * 0.85f);

                    float rim = Mathf.Clamp01((1f - dist) * 4f);
                    c.a *= rim;
                    pixels[y * size + x] = c;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            _proceduralCoreSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 96f);
            return _proceduralCoreSprite;
        }

        public static Sprite GetOrCreateAuraSprite(int size = 96)
        {
            if (_auraSprite != null) return _auraSprite;

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var pixels = new Color[size * size];
            float center = size * 0.5f;
            float maxR = center - 1f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                    float t = Mathf.Clamp01(dist / maxR);
                    float alpha = Mathf.Pow(1f - t, 2.2f);
                    pixels[y * size + x] = new Color(0.3f, 0.9f, 1.0f, alpha * 0.85f);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            _auraSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 96f);
            return _auraSprite;
        }

        public static Sprite GetOrCreateRingSprite(int size = 96)
        {
            if (_ringSprite != null) return _ringSprite;

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var pixels = new Color[size * size];
            float center = size * 0.5f;
            float targetR = center * 0.82f;
            float thickness = 4.2f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                    float diff = Mathf.Abs(dist - targetR);

                    if (diff > thickness)
                    {
                        pixels[y * size + x] = Color.clear;
                        continue;
                    }

                    float t = 1f - (diff / thickness);
                    float alpha = Mathf.SmoothStep(0f, 1f, t);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha * 0.9f);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            _ringSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 96f);
            return _ringSprite;
        }

        public static Sprite GetOrCreateStarFlareSprite(int size = 64)
        {
            if (_starFlareSprite != null) return _starFlareSprite;

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var pixels = new Color[size * size];
            float center = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x - center) / center;
                    float dy = Mathf.Abs(y - center) / center;

                    float cross = (Mathf.Pow(Mathf.Clamp01(1f - dx), 4f) * Mathf.Pow(Mathf.Clamp01(1f - dy * 6f), 2f)) +
                                  (Mathf.Pow(Mathf.Clamp01(1f - dy), 4f) * Mathf.Pow(Mathf.Clamp01(1f - dx * 6f), 2f));

                    float centerGlow = Mathf.Clamp01(1f - (Vector2.Distance(new Vector2(x, y), new Vector2(center, center)) / (center * 0.4f)));
                    float alpha = Mathf.Clamp01(cross + centerGlow * 0.8f);

                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            _starFlareSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
            return _starFlareSprite;
        }

        public static Sprite GetOrCreateSparkleSprite(int size = 32)
        {
            if (_sparkleSprite != null) return _sparkleSprite;

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var pixels = new Color[size * size];
            float center = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x - center) / center;
                    float dy = Mathf.Abs(y - center) / center;
                    float diamond = Mathf.Clamp01(1f - (dx + dy));
                    pixels[y * size + x] = new Color(1f, 1f, 1f, diamond * diamond);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            _sparkleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f);
            return _sparkleSprite;
        }

        public static Sprite GetOrCreateGlyphSprite(int size = 64)
        {
            if (_glyphSprite != null) return _glyphSprite;

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var pixels = new Color[size * size];
            float center = size * 0.5f;
            float maxR = center - 2f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                    if (dist > maxR)
                    {
                        pixels[y * size + x] = Color.clear;
                        continue;
                    }

                    float angle = Mathf.Atan2(y - center, x - center);
                    float ringDiff = Mathf.Abs(dist - maxR * 0.75f);
                    float ring = Mathf.Clamp01(1f - ringDiff / 3.5f);
                    float spokes = Mathf.Pow(Mathf.Abs(Mathf.Cos(angle * 6f)), 8f) * (1f - dist / maxR);

                    float alpha = Mathf.Clamp01(ring * 0.8f + spokes * 0.6f);
                    pixels[y * size + x] = new Color(0.4f, 0.9f, 1.0f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            _glyphSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
            return _glyphSprite;
        }
    }
}

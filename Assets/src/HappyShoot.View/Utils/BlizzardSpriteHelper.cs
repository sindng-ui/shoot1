using System;
using UnityEngine;
using HappyShoot.View.Assets;

namespace HappyShoot.View.Utils
{
    /// <summary>
    /// Sprite loader and procedural fallback generator for the Wizard's Blizzard skill:
    /// - Icon: Glowing arcane icy blizzard storm icon
    /// - Rune Circle: Ground decal with intricate frost runes and crystalline snowflake patterns
    /// - Vortex: Swirling spiral of snow and icy blizzard mist
    /// - Icicle: Sharp vertical glacial ice shard plunging from above
    /// Delegates custom asset loading to UnifiedSpriteLoader (sealing Editor disk Texture2D leaks).
    /// </summary>
    public static class BlizzardSpriteHelper
    {
        private static readonly string[] IconPaths = { "Skills/Blizzard/icon_blizzard_ready", "Skills/Blizzard/icon_blizzard" };
        private static readonly string[] RuneCirclePaths = { "Skills/Blizzard/blizzard_rune_circle_ready", "Skills/Blizzard/blizzard_rune_circle" };
        private static readonly string[] VortexPaths = { "Skills/Blizzard/blizzard_vortex_ready", "Skills/Blizzard/blizzard_vortex" };
        private static readonly string[] IciclePaths = { "Skills/Blizzard/blizzard_icicle_ready", "Skills/Blizzard/blizzard_icicle" };

        private static Sprite _cachedIcon;
        private static Sprite _cachedRuneCircle;
        private static Sprite _cachedVortex;
        private static Sprite _cachedIcicle;

        public static Sprite GetOrCreateBlizzardIcon(int size = 80)
        {
            if (_cachedIcon != null) return _cachedIcon;
            _cachedIcon = UnifiedSpriteLoader.ResolveSpriteFromCandidates(
                "icon_blizzard_ready", IconPaths, new Vector2(0.5f, 0.5f), 100f)
                ?? GenerateProceduralIcon(size);
            return _cachedIcon;
        }

        public static Sprite GetOrCreateRuneCircleSprite()
        {
            if (_cachedRuneCircle != null) return _cachedRuneCircle;
            _cachedRuneCircle = UnifiedSpriteLoader.ResolveSpriteFromCandidates(
                "blizzard_rune_circle_ready", RuneCirclePaths, new Vector2(0.5f, 0.5f), 1024f)
                ?? GenerateProceduralRuneCircle(128);
            return _cachedRuneCircle;
        }

        public static Sprite GetOrCreateVortexSprite()
        {
            if (_cachedVortex != null) return _cachedVortex;
            _cachedVortex = UnifiedSpriteLoader.ResolveSpriteFromCandidates(
                "blizzard_vortex_ready", VortexPaths, new Vector2(0.5f, 0.5f), 1024f)
                ?? GenerateProceduralVortex(96);
            return _cachedVortex;
        }

        public static Sprite GetOrCreateIcicleSprite()
        {
            if (_cachedIcicle != null) return _cachedIcicle;
            _cachedIcicle = UnifiedSpriteLoader.ResolveSpriteFromCandidates(
                "blizzard_icicle_ready", IciclePaths, new Vector2(0.5f, 0.5f), 550f)
                ?? GenerateProceduralIcicle(16, 48);
            return _cachedIcicle;
        }

        public static void ClearCache()
        {
            _cachedIcon = null;
            _cachedRuneCircle = null;
            _cachedVortex = null;
            _cachedIcicle = null;
        }

        private static Sprite GenerateProceduralIcon(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            Color[] p = new Color[size * size];
            int cx = size / 2, cy = size / 2;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy));
                    if (dist < size * 0.46f)
                    {
                        float t = dist / (size * 0.46f);
                        p[y * size + x] = Color.Lerp(new Color(0.2f, 0.85f, 1f, 0.95f), new Color(0.08f, 0.18f, 0.35f, 0.90f), t);
                    }
                    else
                    {
                        p[y * size + x] = Color.clear;
                    }
                }
            }
            tex.SetPixels(p);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite GenerateProceduralRuneCircle(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            Color[] p = new Color[size * size];
            int cx = size / 2, cy = size / 2;
            float maxR = size * 0.48f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy));
                    if (Math.Abs(dist - maxR) < 3.5f || Math.Abs(dist - maxR * 0.65f) < 2.0f)
                    {
                        p[y * size + x] = new Color(0.35f, 0.90f, 1f, 0.85f);
                    }
                    else if (dist < maxR)
                    {
                        float a = Mathf.Sin(dist * 0.2f) * 0.15f;
                        p[y * size + x] = new Color(0.20f, 0.70f, 0.95f, a);
                    }
                    else
                    {
                        p[y * size + x] = Color.clear;
                    }
                }
            }
            tex.SetPixels(p);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite GenerateProceduralVortex(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            Color[] p = new Color[size * size];
            int cx = size / 2, cy = size / 2;
            float maxR = size * 0.45f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy));
                    if (dist < maxR)
                    {
                        float angle = Mathf.Atan2(y - cy, x - cx);
                        float spiral = Mathf.Sin(angle * 3f + dist * 0.15f);
                        float alpha = Mathf.Clamp01((1f - (dist / maxR)) * (0.35f + 0.35f * spiral));
                        p[y * size + x] = new Color(0.6f, 0.92f, 1.0f, alpha);
                    }
                    else
                    {
                        p[y * size + x] = Color.clear;
                    }
                }
            }
            tex.SetPixels(p);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite GenerateProceduralIcicle(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            Color[] p = new Color[w * h];
            int cx = w / 2;

            for (int y = 0; y < h; y++)
            {
                float t = (float)y / h;
                float currentHalfWidth = Mathf.Lerp(1.0f, cx, t);
                for (int x = 0; x < w; x++)
                {
                    if (Mathf.Abs(x - cx) <= currentHalfWidth)
                    {
                        p[y * w + x] = Color.Lerp(new Color(0.95f, 1f, 1f, 0.95f), new Color(0.35f, 0.85f, 1f, 0.80f), Mathf.Abs(x - cx) / Mathf.Max(1f, currentHalfWidth));
                    }
                    else
                    {
                        p[y * w + x] = Color.clear;
                    }
                }
            }
            tex.SetPixels(p);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}

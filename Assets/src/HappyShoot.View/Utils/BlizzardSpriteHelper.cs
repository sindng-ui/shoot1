using System;
using System.IO;
using UnityEngine;

namespace HappyShoot.View.Utils
{
    /// <summary>
    /// Sprite loader and procedural fallback generator for the Wizard's Blizzard skill:
    /// - Icon: Glowing arcane icy blizzard storm icon
    /// - Rune Circle: Ground decal with intricate frost runes and crystalline snowflake patterns
    /// - Vortex: Swirling spiral of snow and icy blizzard mist
    /// - Icicle: Sharp vertical glacial ice shard plunging from above
    /// Strictly modular and under 500 lines.
    /// </summary>
    public static class BlizzardSpriteHelper
    {
        private static Sprite _cachedIcon;
        private static Sprite _cachedRuneCircle;
        private static Sprite _cachedVortex;
        private static Sprite _cachedIcicle;

        public static Sprite GetOrCreateBlizzardIcon(int size = 80)
        {
            if (_cachedIcon != null) return _cachedIcon;
            var atlas = SpriteAtlasProvider.TryGetSprite("icon_blizzard_ready");
            if (atlas != null) return _cachedIcon = atlas;

            string[] res = { "skills/Blizzard/icon_blizzard_ready", "skills/Blizzard/icon_blizzard" };
            string[] disk = {
                Path.Combine(Application.dataPath, "Resources", "skills", "Blizzard", "icon_blizzard_ready.png"),
                Path.Combine(Application.dataPath, "Resources", "skills", "Blizzard", "icon_blizzard.png")
            };

            var tex = LoadTexture(res, disk);
            if (tex != null)
            {
                _cachedIcon = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                return _cachedIcon;
            }

            _cachedIcon = GenerateProceduralIcon(size);
            return _cachedIcon;
        }

        public static Sprite GetOrCreateRuneCircleSprite()
        {
            if (_cachedRuneCircle != null) return _cachedRuneCircle;
            var atlas = SpriteAtlasProvider.TryGetSprite("blizzard_rune_circle_ready");
            if (atlas != null) return _cachedRuneCircle = atlas;

            string[] res = { "skills/Blizzard/blizzard_rune_circle_ready", "skills/Blizzard/blizzard_rune_circle" };
            string[] disk = {
                Path.Combine(Application.dataPath, "Resources", "skills", "Blizzard", "blizzard_rune_circle_ready.png"),
                Path.Combine(Application.dataPath, "Resources", "skills", "Blizzard", "blizzard_rune_circle.png")
            };

            var tex = LoadTexture(res, disk);
            if (tex != null)
            {
                _cachedRuneCircle = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 1024f);
                return _cachedRuneCircle;
            }

            _cachedRuneCircle = GenerateProceduralRuneCircle(128);
            return _cachedRuneCircle;
        }

        public static Sprite GetOrCreateVortexSprite()
        {
            if (_cachedVortex != null) return _cachedVortex;
            var atlas = SpriteAtlasProvider.TryGetSprite("blizzard_vortex_ready");
            if (atlas != null) return _cachedVortex = atlas;

            string[] res = { "skills/Blizzard/blizzard_vortex_ready", "skills/Blizzard/blizzard_vortex" };
            string[] disk = {
                Path.Combine(Application.dataPath, "Resources", "skills", "Blizzard", "blizzard_vortex_ready.png"),
                Path.Combine(Application.dataPath, "Resources", "skills", "Blizzard", "blizzard_vortex.png")
            };

            var tex = LoadTexture(res, disk);
            if (tex != null)
            {
                _cachedVortex = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 1024f);
                return _cachedVortex;
            }

            _cachedVortex = GenerateProceduralVortex(96);
            return _cachedVortex;
        }

        public static Sprite GetOrCreateIcicleSprite()
        {
            if (_cachedIcicle != null) return _cachedIcicle;
            var atlas = SpriteAtlasProvider.TryGetSprite("blizzard_icicle_ready");
            if (atlas != null) return _cachedIcicle = atlas;

            string[] res = { "skills/Blizzard/blizzard_icicle_ready", "skills/Blizzard/blizzard_icicle" };
            string[] disk = {
                Path.Combine(Application.dataPath, "Resources", "skills", "Blizzard", "blizzard_icicle_ready.png"),
                Path.Combine(Application.dataPath, "Resources", "skills", "Blizzard", "blizzard_icicle.png")
            };

            var tex = LoadTexture(res, disk);
            if (tex != null)
            {
                _cachedIcicle = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 550f);
                return _cachedIcicle;
            }

            _cachedIcicle = GenerateProceduralIcicle(16, 48);
            return _cachedIcicle;
        }

        public static void ClearCache()
        {
            _cachedIcon = null;
            _cachedRuneCircle = null;
            _cachedVortex = null;
            _cachedIcicle = null;
        }

        private static Texture2D LoadTexture(string[] resPaths, string[] diskPaths)
        {
#if UNITY_EDITOR
            if (diskPaths != null)
            {
                foreach (var disk in diskPaths)
                {
                    if (File.Exists(disk))
                    {
                        Texture2D tex = null;
                        try
                        {
                            byte[] bytes = File.ReadAllBytes(disk);
                            tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                            if (tex.LoadImage(bytes, markNonReadable: true))
                            {
                                tex.filterMode = FilterMode.Bilinear;
                                tex.wrapMode = TextureWrapMode.Clamp;
                                var result = tex;
                                tex = null;
                                return result;
                            }
                        }
                        catch { }
                        finally
                        {
                            if (tex != null)
                            {
                                if (Application.isPlaying) UnityEngine.Object.Destroy(tex);
                                else UnityEngine.Object.DestroyImmediate(tex);
                            }
                        }
                    }
                }
            }
#endif

            if (resPaths != null)
            {
                foreach (var path in resPaths)
                {
                    var tex = Resources.Load<Texture2D>(path);
                    if (tex != null) return tex;
                    var sp = Resources.Load<Sprite>(path);
                    if (sp != null) return sp.texture;
                }
            }

            return null;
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
                float t = (float)y / h; // 0 (tip at bottom) to 1 (thick base at top)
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

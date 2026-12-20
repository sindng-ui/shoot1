using UnityEngine;

namespace HappyShoot.View.Bastion
{
    /// <summary>
    /// High-performance procedural sprite and texture factory for the Act 2 Arcane Core.
    /// Provides memoized 0-GC sprites for the crystal body, the 5m guardian aura ring, and shatter shards.
    /// Strictly modular and under 300 lines.
    /// </summary>
    public static class ArcaneCoreSpriteFactory
    {
        private static Sprite _cachedCrystalSprite;
        private static Sprite _cachedAuraRingSprite;
        private static Sprite _cachedShardSprite;

        /// <summary>
        /// Generates a high-res 128x192 faceted arcane crystal sprite with glowing cyan/purple gradients.
        /// </summary>
        public static Sprite GetOrCreateCrystalSprite()
        {
            if (_cachedCrystalSprite != null) return _cachedCrystalSprite;
            var atlas = Utils.SpriteAtlasProvider.TryGetSprite("arcane_core_crystal");
            if (atlas != null) return _cachedCrystalSprite = atlas;

            int width = 128;
            int height = 192;
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Color[] colors = new Color[width * height];
            Vector2 center = new Vector2(width * 0.5f, height * 0.5f);
            float rx = width * 0.44f;
            float ry = height * 0.46f;

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float dx = (x - center.x) / rx;
                    float dy = (y - center.y) / ry;

                    // Diamond/octagonal faceted shape: |x| + |y| <= 1.0f
                    float diamondDist = Mathf.Abs(dx) + Mathf.Abs(dy) * 0.85f;

                    if (diamondDist <= 1.0f)
                    {
                        // Facet edge shading
                        float edgeDist = 1.0f - diamondDist;
                        float verticalGradient = (float)y / height;

                        // Deep mystical indigo at bottom, radiant cyan at top
                        Color baseColor = Color.Lerp(
                            new Color(0.35f, 0.05f, 0.65f, 0.95f), // Royal Arcane Purple
                            new Color(0.15f, 0.85f, 1.00f, 0.98f), // Radiant Cyan Core
                            verticalGradient);

                        // Facet highlights on left and center ridge
                        float facetShade = 1.0f;
                        if (x < center.x - 4f) facetShade = 0.85f; // Left flank shadow
                        else if (Mathf.Abs(x - center.x) < 4f) facetShade = 1.25f; // Center sharp ridge

                        // Edge glow border
                        if (diamondDist > 0.88f)
                        {
                            baseColor = Color.Lerp(baseColor, new Color(0.8f, 0.95f, 1.0f, 1.0f), (diamondDist - 0.88f) / 0.12f);
                        }

                        Color finalColor = baseColor * facetShade;
                        finalColor.a = baseColor.a;
                        colors[y * width + x] = finalColor;
                    }
                    else
                    {
                        // Soft outer bloom aura
                        float bloomDist = Mathf.Sqrt(dx * dx + dy * dy);
                        if (bloomDist < 1.15f)
                        {
                            float bloomAlpha = (1.15f - bloomDist) / 0.15f * 0.25f;
                            colors[y * width + x] = new Color(0.3f, 0.7f, 1.0f, bloomAlpha);
                        }
                        else
                        {
                            colors[y * width + x] = Color.clear;
                        }
                    }
                }
            }

            tex.SetPixels(colors);
            tex.Apply(false, true);

            _cachedCrystalSprite = Sprite.Create(
                tex,
                new Rect(0, 0, width, height),
                new Vector2(0.5f, 0.40f),
                100f // 1.28m x 1.92m base size
            );
            return _cachedCrystalSprite;
        }

        /// <summary>
        /// Generates a circular 256x256 arcane rune ring representing the 5m guardian aura boundary.
        /// </summary>
        public static Sprite GetOrCreateAuraRingSprite()
        {
            if (_cachedAuraRingSprite != null) return _cachedAuraRingSprite;
            var atlas = Utils.SpriteAtlasProvider.TryGetSprite("arcane_core_aura_ring");
            if (atlas != null) return _cachedAuraRingSprite = atlas;

            int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Color[] colors = new Color[size * size];
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            float maxR = size * 0.48f;
            float innerR = size * 0.44f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), center);

                    if (dist >= innerR && dist <= maxR)
                    {
                        // Ring body
                        float ringProgress = (dist - innerR) / (maxR - innerR);
                        float intensity = Mathf.Sin(ringProgress * Mathf.PI);

                        // Arcane runes simulation: 16 dash sectors
                        float angle = Mathf.Atan2(y - center.y, x - center.x);
                        float sector = Mathf.Sin(angle * 16f);

                        Color runeColor = new Color(0.25f, 0.85f, 1.0f, 0.65f * intensity);
                        if (sector > 0.3f)
                        {
                            runeColor = new Color(0.8f, 0.4f, 1.0f, 0.90f * intensity); // Purple runes
                        }

                        colors[y * size + x] = runeColor;
                    }
                    else if (dist < innerR)
                    {
                        // Soft interior energy fill
                        float fillRatio = dist / innerR;
                        float interiorAlpha = Mathf.Pow(fillRatio, 4f) * 0.12f;
                        colors[y * size + x] = new Color(0.2f, 0.6f, 1.0f, interiorAlpha);
                    }
                    else
                    {
                        colors[y * size + x] = Color.clear;
                    }
                }
            }

            tex.SetPixels(colors);
            tex.Apply(false, true);

            _cachedAuraRingSprite = Sprite.Create(
                tex,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                size / 10f // 256 / 25.6 = 10 units diameter (5m radius)
            );
            return _cachedAuraRingSprite;
        }

        /// <summary>
        /// Generates a sharp crystal shard sprite for shatter explosions.
        /// </summary>
        public static Sprite GetOrCreateShardSprite()
        {
            if (_cachedShardSprite != null) return _cachedShardSprite;

            int size = 32;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Color[] colors = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Triangle shard
                    float u = (float)x / size;
                    float v = (float)y / size;
                    if (u >= v * 0.4f && u <= (1.0f - v * 0.4f))
                    {
                        colors[y * size + x] = new Color(0.3f, 0.8f, 1.0f, 0.95f);
                    }
                    else
                    {
                        colors[y * size + x] = Color.clear;
                    }
                }
            }

            tex.SetPixels(colors);
            tex.Apply(false, true);

            _cachedShardSprite = Sprite.Create(
                tex,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                100f
            );
            return _cachedShardSprite;
        }
    }
}

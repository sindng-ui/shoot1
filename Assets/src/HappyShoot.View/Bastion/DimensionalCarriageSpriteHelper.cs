using UnityEngine;

namespace HappyShoot.View.Bastion
{
    /// <summary>
    /// Procedural pixel-art sprite generator for the Dimensional Carriage and its magical wheels.
    /// Uses 0-GC static cached textures (32x24 chassis and 12x12 rune wheel).
    /// Strictly modular and under 250 lines.
    /// </summary>
    public static class DimensionalCarriageSpriteHelper
    {
        private static Sprite _cachedChassisSprite;
        private static Sprite _cachedWheelSprite;
        private static Sprite _cachedSpeedLineSprite;

        public static Sprite GetOrCreateChassisSprite()
        {
            if (_cachedChassisSprite != null) return _cachedChassisSprite;
            var atlas = Utils.SpriteAtlasProvider.TryGetSprite("carriage_chassis");
            if (atlas != null) return _cachedChassisSprite = atlas;

            const int width = 32;
            const int height = 24;
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point
            };

            var clear = Color.clear;
            var woodBase = new Color(0.38f, 0.24f, 0.14f, 1f);
            var woodHighlight = new Color(0.52f, 0.35f, 0.22f, 1f);
            var ironRim = new Color(0.25f, 0.26f, 0.28f, 1f);
            var arcaneGold = new Color(0.92f, 0.78f, 0.25f, 1f);
            var arcaneCyan = new Color(0.18f, 0.88f, 0.95f, 1f);
            var lanternGlow = new Color(0.98f, 0.90f, 0.40f, 1f);

            var pixels = new Color[width * height];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = clear;

            // Chassis Body (Platform bed: y = 4 to 18, x = 2 to 30)
            for (int y = 4; y <= 18; y++)
            {
                for (int x = 2; x <= 30; x++)
                {
                    // Floor base
                    if (y <= 7)
                    {
                        pixels[y * width + x] = (y == 4 || y == 7) ? ironRim : woodBase;
                    }
                    // Reinforced side walls & cabin
                    else if (y <= 16)
                    {
                        // Front & rear ramparts (reinforced defensive shield)
                        bool isFrontShield = (x >= 25 && x <= 29);
                        bool isRearShield = (x >= 3 && x <= 7);
                        bool isMidFrame = (x == 15 || x == 16);

                        if (isFrontShield || isRearShield || isMidFrame)
                        {
                            pixels[y * width + x] = (x == 3 || x == 29 || y == 16) ? ironRim : woodHighlight;
                        }
                        else if (y == 8 || y == 12)
                        {
                            // Horizontal gold rune trim
                            pixels[y * width + x] = arcaneGold;
                        }
                        else
                        {
                            // Open passenger deck area with subtle wood slats
                            pixels[y * width + x] = (x % 3 == 0) ? woodHighlight : woodBase;
                        }
                    }
                    // Arcane Power Core Crystal mounted on roof/chassis center
                    else if (y >= 17 && y <= 18)
                    {
                        if (x >= 13 && x <= 18)
                        {
                            pixels[y * width + x] = arcaneCyan;
                        }
                    }
                }
            }

            // Front Lantern Light (x = 30, y = 10..12)
            for (int ly = 10; ly <= 12; ly++)
            {
                pixels[ly * width + 30] = lanternGlow;
                if (ly == 11 && width > 31) pixels[ly * width + 31] = lanternGlow;
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);

            _cachedChassisSprite = Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.35f), 16f);
            return _cachedChassisSprite;
        }

        public static Sprite GetOrCreateWheelSprite()
        {
            if (_cachedWheelSprite != null) return _cachedWheelSprite;
            var atlas = Utils.SpriteAtlasProvider.TryGetSprite("carriage_wheel");
            if (atlas != null) return _cachedWheelSprite = atlas;

            const int size = 12;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point
            };

            var clear = Color.clear;
            var ironRim = new Color(0.22f, 0.22f, 0.24f, 1f);
            var bronzeSpoke = new Color(0.65f, 0.48f, 0.25f, 1f);
            var goldHub = new Color(0.95f, 0.82f, 0.25f, 1f);
            var cyanRune = new Color(0.25f, 0.90f, 0.95f, 1f);

            var pixels = new Color[size * size];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = clear;

            float center = (size - 1) * 0.5f;
            float rOuter = 5.2f;
            float rInner = 3.6f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);

                    // Outer iron rim
                    if (dist >= rInner && dist <= rOuter)
                    {
                        pixels[y * size + x] = ironRim;
                    }
                    // 4-Spoke cross + diagonal runic accents
                    else if (dist < rInner)
                    {
                        bool isCross = (Mathf.Abs(dx) <= 0.6f || Mathf.Abs(dy) <= 0.6f);
                        bool isCenterHub = (dist <= 1.5f);

                        if (isCenterHub)
                        {
                            pixels[y * size + x] = goldHub;
                        }
                        else if (isCross)
                        {
                            pixels[y * size + x] = bronzeSpoke;
                        }
                        else if (dist <= 2.8f && (Mathf.Abs(dx - dy) < 0.8f || Mathf.Abs(dx + dy) < 0.8f))
                        {
                            pixels[y * size + x] = cyanRune;
                        }
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);

            _cachedWheelSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 16f);
            return _cachedWheelSprite;
        }

        public static Sprite GetOrCreateSpeedLineSprite()
        {
            if (_cachedSpeedLineSprite != null) return _cachedSpeedLineSprite;

            const int width = 32;
            const int height = 4;
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear
            };

            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float alpha = (float)x / (width - 1);
                    float yFactor = 1f - Mathf.Abs((y - 1.5f) / 1.5f);
                    pixels[y * width + x] = new Color(1f, 1f, 1f, alpha * yFactor * 0.7f);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);

            _cachedSpeedLineSprite = Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0f, 0.5f), 16f);
            return _cachedSpeedLineSprite;
        }
    }
}

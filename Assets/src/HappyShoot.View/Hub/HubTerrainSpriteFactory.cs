using UnityEngine;

namespace HappyShoot.View.Hub
{
    /// <summary>
    /// Generates cached, GPU-only (Apply(false, true)) crisp 2.5D pixel-art terrain sprites
    /// for Concept C: World-Tree Sky Sanctuary (floating forest island, satellite islets, starlight bridges, spirit trees).
    /// Zero runtime GC allocation after first cache build.
    /// </summary>
    public static class HubTerrainSpriteFactory
    {
        private static Sprite _mainIslandSprite;
        private static Sprite _constellationIsletSprite;
        private static Sprite _trainingIsletSprite;
        private static Sprite _starlightBridgeSprite;
        private static readonly Sprite[] _spiritTreeSprites = new Sprite[2];
        private static readonly Sprite[] _driftingRockSprites = new Sprite[3];
        private static Sprite _softGlowSprite;

        public static Sprite GetSanctuaryTerrainCompositeSprite()
        {
            return HubCustomArtLoader.SanctuaryTerrain;
        }

        public static Sprite GetMainIslandSprite()
        {
            if (_mainIslandSprite != null) return _mainIslandSprite;

            const int w = 304;
            const int h = 244;
            var tex = CreateTex(w, h, FilterMode.Point);
            var px = new Color[w * h];

            float cx = w * 0.5f;
            float topCy = h * 0.55f;
            float rx = 136f;
            float ry = 94f;

            // Palette: mossy forest island + cosmic violet cliff rim bounce + warm stone plaza
            Color cliffDark = new Color(0.14f, 0.13f, 0.22f, 1f);
            Color cliffMid = new Color(0.24f, 0.22f, 0.34f, 1f);
            Color cliffLight = new Color(0.36f, 0.34f, 0.46f, 1f);
            Color cosmicRim = new Color(0.46f, 0.38f, 0.72f, 1f);
            Color grassDeep = new Color(0.15f, 0.36f, 0.22f, 1f);
            Color grassMid = new Color(0.22f, 0.48f, 0.28f, 1f);
            Color grassBright = new Color(0.32f, 0.59f, 0.34f, 1f);
            Color dirtWarm = new Color(0.46f, 0.36f, 0.25f, 1f);
            Color stoneA = new Color(0.45f, 0.47f, 0.52f, 1f);
            Color stoneB = new Color(0.55f, 0.57f, 0.62f, 1f);
            Color stoneMortar = new Color(0.20f, 0.22f, 0.26f, 1f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = x - cx;
                    float dyTop = y - topCy;
                    float angle = Mathf.Atan2(dyTop, dx);
                    float edgeWave = Mathf.Sin(angle * 7f) * 0.032f + Mathf.Cos(angle * 13f) * 0.018f;

                    float nx = dx / (rx * (1f + edgeWave));
                    float ny = dyTop / (ry * (1f + edgeWave));
                    float topDist = Mathf.Sqrt(nx * nx + ny * ny);

                    // 1) Rocky cliff underside extending downward into deep space
                    float cliffDrop = 34f + Mathf.Sin(x * 0.14f) * 7f + Mathf.Cos(x * 0.29f) * 4f;
                    float dyBot = (y + cliffDrop) - topCy;
                    float nyBot = dyBot / (ry * (1f + edgeWave));
                    float botDist = Mathf.Sqrt(nx * nx + nyBot * nyBot);

                    if (topDist > 1.0f && dyTop < 8f && botDist <= 1.0f)
                    {
                        float depthT = Mathf.Clamp01((topDist - 1.0f) / 0.35f);
                        int facet = ((x / 9) + (y / 7)) & 3;
                        Color c = facet == 0 ? cliffLight : (facet == 1 ? cliffMid : cliffDark);
                        if (depthT > 0.72f) c = Color.Lerp(c, cosmicRim, 0.48f);
                        // Hanging moss vines near upper cliff lip
                        if (depthT < 0.24f && ((x * 37) % 11) < 3) c = grassDeep;
                        px[y * w + x] = c;
                        continue;
                    }

                    if (topDist > 1.0f) continue;

                    // 2) Top grassy meadow surface
                    int hash = (x * 73856093) ^ (y * 19349663);
                    float rnd = ((hash & 0xFF) / 255f);
                    Color col = topDist > 0.89f
                        ? grassDeep
                        : (rnd < 0.28f ? grassBright : (rnd < 0.72f ? grassMid : grassDeep));

                    // Subtle wildflowers on outer grass
                    if (topDist > 0.48f && topDist < 0.87f && (hash & 0x3FF) == 7)
                    {
                        col = ((hash & 0x400) != 0) ? new Color(0.98f, 0.86f, 0.36f, 1f) : new Color(0.55f, 0.90f, 0.98f, 1f);
                    }

                    // 3) Dirt & stone-slab walkways radiating from center (0, -0.2 => cx, topCy - 9)
                    float plazaCx = cx;
                    float plazaCy = topCy - 8f;
                    float pdx = x - plazaCx;
                    float pdy = y - plazaCy;
                    float plazaR = Mathf.Sqrt(pdx * pdx + (pdy * 1.18f) * (pdy * 1.18f));

                    bool onNorthPath = Mathf.Abs(pdx) < 15f && pdy > 20f && pdy < 76f;
                    bool onWestPath = Mathf.Abs(pdy - 10f) < 12f && pdx < -22f && pdx > -96f;
                    bool onEastPath = Mathf.Abs(pdy - 10f) < 12f && pdx > 22f && pdx < 96f;
                    bool onSouthPath = Mathf.Abs(pdx) < 13f && pdy < -24f && pdy > -72f;
                    bool onNeBridgePath = pdx > 34f && pdx < 126f && Mathf.Abs((pdy - (pdx * 0.34f - 2f))) < 11f;
                    bool onSeBridgePath = pdx > 34f && pdx < 126f && Mathf.Abs((pdy - (-pdx * 0.30f - 4f))) < 11f;

                    if (onNorthPath || onWestPath || onEastPath || onSouthPath || onNeBridgePath || onSeBridgePath)
                    {
                        col = Color.Lerp(col, dirtWarm, 0.72f);
                        // Stepping stones along paths
                        int sx = (x + 200) % 12;
                        int sy = (y + 200) % 10;
                        if (sx >= 2 && sx <= 9 && sy >= 2 && sy <= 7 && ((x / 12 + y / 10) & 1) == 0)
                        {
                            col = (sx == 2 || sy == 7) ? stoneB : stoneA;
                        }
                    }

                    // 4) Central circular concentric cobblestone campfire plaza
                    if (plazaR <= 40f)
                    {
                        float pAng = Mathf.Atan2(pdy * 1.18f, pdx);
                        int ring = Mathf.FloorToInt(plazaR / 8f);
                        float ringFrac = (plazaR % 8f);
                        int sector = Mathf.FloorToInt((pAng + Mathf.PI) / (Mathf.PI * 2f) * (6 + ring * 5));
                        float secFrac = Mathf.Repeat((pAng + Mathf.PI) / (Mathf.PI * 2f) * (6 + ring * 5), 1f);

                        if (ringFrac < 1.1f || secFrac < 0.08f || plazaR > 38.6f)
                        {
                            col = stoneMortar;
                        }
                        else
                        {
                            col = ((ring + sector) & 1) == 0 ? stoneA : stoneB;
                            if (plazaR < 15f)
                            {
                                // Warm campfire light bounce on central stones
                                col = Color.Lerp(col, new Color(0.88f, 0.62f, 0.34f, 1f), (1f - plazaR / 15f) * 0.42f);
                            }
                        }
                    }

                    px[y * w + x] = col;
                }
            }

            tex.SetPixels(px);
            tex.Apply(false, true);
            // 16 PPU => 304/16 = 19.0m wide x 15.25m tall (comfortably wraps walkable Rx=7.6, Ry=5.9 + cliff)
            _mainIslandSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.54f), 16f);
            return _mainIslandSprite;
        }

        public static Sprite GetSatelliteIsletSprite(bool isConstellationStyle)
        {
            if (isConstellationStyle && _constellationIsletSprite != null) return _constellationIsletSprite;
            if (!isConstellationStyle && _trainingIsletSprite != null) return _trainingIsletSprite;

            const int w = 136;
            const int h = 112;
            var tex = CreateTex(w, h, FilterMode.Point);
            var px = new Color[w * h];

            float cx = w * 0.5f;
            float topCy = h * 0.58f;
            float rx = 56f;
            float ry = 40f;

            Color cliffA = new Color(0.16f, 0.15f, 0.26f, 1f);
            Color cliffB = new Color(0.28f, 0.26f, 0.39f, 1f);
            Color rimGlow = isConstellationStyle ? new Color(0.45f, 0.72f, 0.98f, 1f) : new Color(0.54f, 0.40f, 0.75f, 1f);
            Color grassA = isConstellationStyle ? new Color(0.18f, 0.44f, 0.34f, 1f) : new Color(0.22f, 0.48f, 0.28f, 1f);
            Color grassB = isConstellationStyle ? new Color(0.26f, 0.56f, 0.42f, 1f) : new Color(0.32f, 0.56f, 0.33f, 1f);
            Color padColor = isConstellationStyle ? new Color(0.22f, 0.26f, 0.38f, 1f) : new Color(0.46f, 0.38f, 0.28f, 1f);
            Color runeCyan = new Color(0.48f, 0.88f, 1.0f, 1f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = x - cx;
                    float dyTop = y - topCy;
                    float ang = Mathf.Atan2(dyTop, dx);
                    float wave = Mathf.Sin(ang * 6f) * 0.045f;
                    float nx = dx / (rx * (1f + wave));
                    float ny = dyTop / (ry * (1f + wave));
                    float topDist = Mathf.Sqrt(nx * nx + ny * ny);

                    float cliffDrop = 22f + Mathf.Sin(x * 0.22f) * 4f;
                    float nyBot = (y + cliffDrop - topCy) / (ry * (1f + wave));
                    float botDist = Mathf.Sqrt(nx * nx + nyBot * nyBot);

                    if (topDist > 1.0f && dyTop < 4f && botDist <= 1.0f)
                    {
                        float dT = Mathf.Clamp01((topDist - 1.0f) / 0.4f);
                        Color c = (((x / 6) + (y / 5)) & 1) == 0 ? cliffA : cliffB;
                        if (dT > 0.7f) c = Color.Lerp(c, rimGlow, 0.45f);
                        px[y * w + x] = c;
                        continue;
                    }
                    if (topDist > 1.0f) continue;

                    int hash = (x * 492876847) ^ (y * 265443576);
                    Color col = ((hash & 3) == 0) ? grassB : grassA;

                    if (topDist < 0.62f)
                    {
                        col = Color.Lerp(col, padColor, 0.78f);
                        if (isConstellationStyle && Mathf.Abs(topDist - 0.56f) < 0.045f)
                        {
                            col = runeCyan;
                        }
                    }

                    px[y * w + x] = col;
                }
            }

            tex.SetPixels(px);
            tex.Apply(false, true);
            var sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.58f), 16f);
            if (isConstellationStyle) _constellationIsletSprite = sprite;
            else _trainingIsletSprite = sprite;
            return sprite;
        }

        public static Sprite GetStarlightBridgeSprite()
        {
            if (_starlightBridgeSprite != null) return _starlightBridgeSprite;

            const int w = 96;
            const int h = 48;
            var tex = CreateTex(w, h, FilterMode.Point);
            var px = new Color[w * h];

            Color railDark = new Color(0.24f, 0.27f, 0.36f, 1f);
            Color railTop = new Color(0.56f, 0.62f, 0.72f, 1f);
            Color deckA = new Color(0.32f, 0.66f, 0.88f, 0.92f);
            Color deckB = new Color(0.56f, 0.88f, 1.0f, 0.95f);
            Color starSpark = new Color(0.95f, 0.98f, 1.0f, 1f);
            Color lanternGold = new Color(1.0f, 0.82f, 0.32f, 1f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float nx = (x / (float)(w - 1)) * 2f - 1f;
                    float archOffset = (1f - nx * nx) * 4.5f;
                    float ay = y - archOffset;

                    if (ay < 8f || ay > 36f) continue;

                    // Stone bridge borders top & bottom
                    if (ay < 13f || ay > 31f)
                    {
                        bool isPost = x < 9 || x > w - 10;
                        if (isPost && ((ay > 32f && ay < 36f) || (ay > 8f && ay < 12f)))
                        {
                            px[y * w + x] = lanternGold;
                        }
                        else
                        {
                            px[y * w + x] = (ay > 33f || ay < 11f) ? railTop : railDark;
                        }
                        continue;
                    }

                    // Translucent starlight bridge floor with glowing diamond runes
                    int plank = (x / 8) & 1;
                    Color c = plank == 0 ? deckA : deckB;
                    if (x % 8 == 0) c = Color.Lerp(c, railDark, 0.35f);
                    if (Mathf.Abs(ay - 22f) < 2.2f && ((x % 16) >= 6 && (x % 16) <= 9))
                    {
                        c = starSpark;
                    }
                    px[y * w + x] = c;
                }
            }

            tex.SetPixels(px);
            tex.Apply(false, true);
            _starlightBridgeSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 20f);
            return _starlightBridgeSprite;
        }

        public static Sprite GetSpiritTreeSprite(int variant)
        {
            var custom = HubCustomArtLoader.SpiritTree;
            if (custom != null) return custom;

            int idx = Mathf.Abs(variant) % _spiritTreeSprites.Length;
            if (_spiritTreeSprites[idx] != null) return _spiritTreeSprites[idx];

            const int w = 56;
            const int h = 72;
            var tex = CreateTex(w, h, FilterMode.Point);
            var px = new Color[w * h];

            Color trunkDark = new Color(0.24f, 0.16f, 0.12f, 1f);
            Color trunkMid = new Color(0.38f, 0.25f, 0.17f, 1f);
            Color leafDeep = idx == 0 ? new Color(0.10f, 0.42f, 0.44f, 1f) : new Color(0.12f, 0.44f, 0.28f, 1f);
            Color leafMid = idx == 0 ? new Color(0.20f, 0.66f, 0.68f, 1f) : new Color(0.24f, 0.62f, 0.36f, 1f);
            Color leafGlow = idx == 0 ? new Color(0.48f, 0.90f, 0.88f, 1f) : new Color(0.46f, 0.84f, 0.48f, 1f);
            Color blossom = new Color(1.0f, 0.88f, 0.42f, 1f);

            int cx = w / 2;
            // Trunk
            for (int y = 4; y < 34; y++)
            {
                int halfW = y < 12 ? 6 - (y - 4) / 3 : 4;
                for (int x = cx - halfW; x <= cx + halfW; x++)
                {
                    px[y * w + x] = x < cx ? trunkDark : trunkMid;
                }
            }

            // Layered pixel canopy blobs
            DrawCanopyBlob(px, w, h, cx - 9, 41, 13, 12, leafDeep, leafMid, leafGlow, blossom, idx * 31 + 1);
            DrawCanopyBlob(px, w, h, cx + 9, 41, 13, 12, leafDeep, leafMid, leafGlow, blossom, idx * 31 + 2);
            DrawCanopyBlob(px, w, h, cx, 50, 16, 14, leafDeep, leafMid, leafGlow, blossom, idx * 31 + 3);

            tex.SetPixels(px);
            tex.Apply(false, true);
            _spiritTreeSprites[idx] = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.10f), 20f);
            return _spiritTreeSprites[idx];
        }

        public static Sprite GetDriftingRockSprite(int variant)
        {
            int idx = Mathf.Abs(variant) % _driftingRockSprites.Length;
            if (_driftingRockSprites[idx] != null) return _driftingRockSprites[idx];

            const int size = 28;
            var tex = CreateTex(size, size, FilterMode.Point);
            var px = new Color[size * size];
            float c = size * 0.5f;
            float rx = 10f - idx * 1.4f;
            float ry = 8f - idx * 0.9f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - c;
                    float dy = y - c;
                    float ang = Mathf.Atan2(dy, dx);
                    float d = Mathf.Sqrt((dx * dx) / (rx * rx) + (dy * dy) / (ry * ry)) + Mathf.Sin(ang * (4 + idx)) * 0.14f;
                    if (d > 1.0f) continue;

                    Color col = dy > 1.5f
                        ? new Color(0.42f, 0.44f, 0.58f, 1f)
                        : (dy < -2f ? new Color(0.18f, 0.16f, 0.30f, 1f) : new Color(0.28f, 0.28f, 0.42f, 1f));
                    if (idx == 0 && d < 0.42f && dy > 0f) col = new Color(0.26f, 0.52f, 0.34f, 1f);
                    px[y * size + x] = col;
                }
            }

            tex.SetPixels(px);
            tex.Apply(false, true);
            _driftingRockSprites[idx] = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 20f);
            return _driftingRockSprites[idx];
        }

        public static Sprite GetSoftGlowSprite()
        {
            if (_softGlowSprite != null) return _softGlowSprite;

            const int size = 32;
            var tex = CreateTex(size, size, FilterMode.Bilinear);
            var px = new Color[size * size];
            float c = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float t = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / c);
                    px[y * size + x] = new Color(1f, 1f, 1f, t * t);
                }
            }

            tex.SetPixels(px);
            tex.Apply(false, true);
            _softGlowSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 16f);
            return _softGlowSprite;
        }

        private static void DrawCanopyBlob(
            Color[] px, int w, int h, int cx, int cy, int rx, int ry,
            Color deep, Color mid, Color glow, Color blossom, int seed)
        {
            for (int y = Mathf.Max(0, cy - ry); y <= Mathf.Min(h - 1, cy + ry); y++)
            {
                for (int x = Mathf.Max(0, cx - rx); x <= Mathf.Min(w - 1, cx + rx); x++)
                {
                    float nx = (x - cx) / (float)rx;
                    float ny = (y - cy) / (float)ry;
                    float d = nx * nx + ny * ny;
                    if (d > 1.0f) continue;

                    int hash = (x * 19349663) ^ (y * 83492791) ^ (seed * 73856093);
                    Color c = ny < -0.25f ? deep : (ny > 0.35f ? glow : mid);
                    if ((hash & 31) == 3 && ny > -0.1f) c = blossom;
                    px[y * w + x] = c;
                }
            }
        }

        private static Texture2D CreateTex(int w, int h, FilterMode filter)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = filter,
                wrapMode = TextureWrapMode.Clamp
            };
            return tex;
        }
    }
}

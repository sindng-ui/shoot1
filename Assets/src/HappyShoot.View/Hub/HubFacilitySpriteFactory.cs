using UnityEngine;

namespace HappyShoot.View.Hub
{
    /// <summary>
    /// Generates cached, GPU-only (Apply(false, true)) crisp 2.5D pixel-art facility sprites
    /// for the World-Tree Sky Sanctuary (campfire, magic forge, supply wagon, constellation altar, trophy board, training yard, expansion dais).
    /// </summary>
    public static class HubFacilitySpriteFactory
    {
        private static Sprite _campfireBase;
        private static readonly Sprite[] _campfireFlames = new Sprite[3];
        private static Sprite _magicForge;
        private static Sprite _expeditionWagon;
        private static Sprite _constellationUnlocked;
        private static Sprite _constellationLocked;
        private static Sprite _trophyBoard;
        private static Sprite _trainingTarget;
        private static Sprite _expansionPedestal;
        private static Sprite _interactRing;
        private static Sprite _alertBadge;

        public static Sprite GetCampfireBaseSprite()
        {
            var custom = HubCustomArtLoader.Campfire;
            if (custom != null) return custom;
            if (_campfireBase != null) return _campfireBase;

            const int w = 48;
            const int h = 36;
            var tex = CreateTex(w, h, FilterMode.Point);
            var px = new Color[w * h];

            Color stoneA = new Color(0.44f, 0.46f, 0.52f, 1f);
            Color stoneB = new Color(0.28f, 0.30f, 0.36f, 1f);
            Color logA = new Color(0.44f, 0.26f, 0.14f, 1f);
            Color logB = new Color(0.30f, 0.18f, 0.10f, 1f);
            Color ember = new Color(0.92f, 0.36f, 0.10f, 1f);

            int cx = w / 2;
            int cy = 15;

            // Stone fire ring
            for (int deg = 0; deg < 360; deg += 24)
            {
                float rad = deg * Mathf.Deg2Rad;
                int sx = Mathf.RoundToInt(cx + Mathf.Cos(rad) * 14f);
                int sy = Mathf.RoundToInt(cy + Mathf.Sin(rad) * 9f);
                FillDisc(px, w, h, sx, sy, 3.3f, ((deg / 24) & 1) == 0 ? stoneA : stoneB);
            }

            // Crossed firewood logs & glowing embers
            FillRect(px, w, h, cx - 9, cy - 2, 18, 4, logA);
            FillRect(px, w, h, cx - 7, cy - 4, 14, 3, logB);
            FillDisc(px, w, h, cx, cy, 4.5f, ember);

            tex.SetPixels(px);
            tex.Apply(false, true);
            _campfireBase = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.38f), 20f);
            return _campfireBase;
        }

        public static Sprite GetCampfireFlameSprite(int frame)
        {
            int idx = Mathf.Abs(frame) % _campfireFlames.Length;
            if (_campfireFlames[idx] != null) return _campfireFlames[idx];

            const int w = 28;
            const int h = 36;
            var tex = CreateTex(w, h, FilterMode.Point);
            var px = new Color[w * h];

            Color outer = new Color(0.96f, 0.34f, 0.10f, 1f);
            Color mid = new Color(1.0f, 0.66f, 0.14f, 1f);
            Color core = new Color(1.0f, 0.94f, 0.56f, 1f);

            float sway = (idx - 1) * 1.8f;
            for (int y = 3; y < 31; y++)
            {
                float t = (y - 3f) / 28f;
                float halfW = (1f - t) * 8.5f + Mathf.Sin(t * 7f + idx * 1.9f) * 1.4f;
                float centerX = 14f + sway * t;
                for (int x = 0; x < w; x++)
                {
                    float dist = Mathf.Abs(x - centerX);
                    if (dist > halfW) continue;
                    Color c = dist < halfW * 0.36f && t < 0.62f ? core : (dist < halfW * 0.72f ? mid : outer);
                    px[y * w + x] = c;
                }
            }

            tex.SetPixels(px);
            tex.Apply(false, true);
            _campfireFlames[idx] = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.12f), 20f);
            return _campfireFlames[idx];
        }

        public static Sprite GetMagicForgeSprite()
        {
            var custom = HubCustomArtLoader.MagicForge;
            if (custom != null) return custom;
            if (_magicForge != null) return _magicForge;

            const int w = 84;
            const int h = 76;
            var tex = CreateTex(w, h, FilterMode.Point);
            var px = new Color[w * h];

            Color stoneDark = new Color(0.24f, 0.25f, 0.31f, 1f);
            Color stoneLight = new Color(0.42f, 0.44f, 0.50f, 1f);
            Color roofDark = new Color(0.32f, 0.20f, 0.14f, 1f);
            Color roofMid = new Color(0.48f, 0.30f, 0.19f, 1f);
            Color wood = new Color(0.40f, 0.26f, 0.15f, 1f);
            Color fireOrange = new Color(1.0f, 0.56f, 0.14f, 1f);
            Color fireCore = new Color(1.0f, 0.90f, 0.44f, 1f);
            Color iron = new Color(0.30f, 0.34f, 0.42f, 1f);
            Color ironHi = new Color(0.62f, 0.68f, 0.78f, 1f);

            // Stone chimney
            FillRect(px, w, h, 18, 46, 12, 24, stoneDark);
            FillRect(px, w, h, 17, 67, 14, 4, stoneLight);

            // Cabin walls
            FillRect(px, w, h, 12, 12, 52, 30, stoneDark);
            FillRect(px, w, h, 14, 14, 48, 26, stoneLight);

            // Slanted wooden shingle roof
            for (int y = 38; y < 58; y++)
            {
                int inset = (y - 38) / 2;
                Color rc = ((y / 3) & 1) == 0 ? roofMid : roofDark;
                FillRect(px, w, h, 8 + inset, y, 60 - inset * 2, 1, rc);
            }

            // Glowing furnace hearth mouth
            FillRect(px, w, h, 42, 14, 18, 16, stoneDark);
            FillDisc(px, w, h, 51, 20, 6.2f, fireOrange);
            FillDisc(px, w, h, 51, 19, 3.6f, fireCore);

            // Warm window on left
            FillRect(px, w, h, 20, 22, 12, 10, wood);
            FillRect(px, w, h, 22, 24, 8, 6, fireCore);

            // Iron anvil in foreground right
            FillRect(px, w, h, 62, 10, 14, 5, iron);
            FillRect(px, w, h, 65, 15, 8, 4, iron);
            FillRect(px, w, h, 60, 19, 18, 4, ironHi);

            // Weapon rack on far left
            FillRect(px, w, h, 4, 10, 8, 16, wood);
            FillRect(px, w, h, 6, 14, 2, 12, ironHi);
            FillRect(px, w, h, 9, 14, 2, 12, ironHi);

            tex.SetPixels(px);
            tex.Apply(false, true);
            _magicForge = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.16f), 20f);
            return _magicForge;
        }

        public static Sprite GetExpeditionWagonSprite()
        {
            var custom = HubCustomArtLoader.ExpeditionWagon;
            if (custom != null) return custom;
            if (_expeditionWagon != null) return _expeditionWagon;

            const int w = 84;
            const int h = 68;
            var tex = CreateTex(w, h, FilterMode.Point);
            var px = new Color[w * h];

            Color canvasLight = new Color(0.92f, 0.86f, 0.72f, 1f);
            Color canvasShade = new Color(0.72f, 0.64f, 0.50f, 1f);
            Color woodDark = new Color(0.34f, 0.21f, 0.11f, 1f);
            Color woodLight = new Color(0.54f, 0.35f, 0.19f, 1f);
            Color gold = new Color(1.0f, 0.84f, 0.24f, 1f);
            Color gemRuby = new Color(0.95f, 0.24f, 0.34f, 1f);
            Color gemCyan = new Color(0.28f, 0.88f, 0.96f, 1f);

            // Curved wagon canopy
            for (int y = 26; y < 56; y++)
            {
                float t = (y - 26f) / 30f;
                int inset = Mathf.RoundToInt(t * t * 10f);
                Color c = (y % 7 == 0) ? canvasShade : canvasLight;
                FillRect(px, w, h, 18 + inset, y, 48 - inset * 2, 1, c);
            }

            // Wooden cart bed
            FillRect(px, w, h, 16, 14, 52, 14, woodDark);
            FillRect(px, w, h, 18, 16, 48, 10, woodLight);

            // Two spoked wooden wheels
            FillDisc(px, w, h, 26, 12, 8f, woodDark);
            FillDisc(px, w, h, 26, 12, 5f, woodLight);
            FillDisc(px, w, h, 58, 12, 8f, woodDark);
            FillDisc(px, w, h, 58, 12, 5f, woodLight);

            // Gold treasure chest & gem crates in front
            FillRect(px, w, h, 6, 8, 14, 11, woodDark);
            FillRect(px, w, h, 8, 13, 10, 4, gold);
            FillRect(px, w, h, 64, 8, 13, 11, woodLight);
            FillDisc(px, w, h, 68, 20, 3f, gemRuby);
            FillDisc(px, w, h, 73, 20, 3f, gemCyan);

            tex.SetPixels(px);
            tex.Apply(false, true);
            _expeditionWagon = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.14f), 20f);
            return _expeditionWagon;
        }

        public static Sprite GetConstellationAltarSprite(bool unlocked)
        {
            var custom = HubCustomArtLoader.ConstellationAltar;
            if (custom != null) return custom;
            if (unlocked && _constellationUnlocked != null) return _constellationUnlocked;
            if (!unlocked && _constellationLocked != null) return _constellationLocked;

            const int w = 72;
            const int h = 76;
            var tex = CreateTex(w, h, FilterMode.Point);
            var px = new Color[w * h];

            Color stoneBase = unlocked ? new Color(0.38f, 0.42f, 0.56f, 1f) : new Color(0.24f, 0.25f, 0.30f, 1f);
            Color stoneHi = unlocked ? new Color(0.58f, 0.64f, 0.80f, 1f) : new Color(0.34f, 0.36f, 0.42f, 1f);
            Color runeGlow = unlocked ? new Color(0.40f, 0.88f, 1.0f, 1f) : new Color(0.30f, 0.34f, 0.42f, 1f);
            Color gold = unlocked ? new Color(1.0f, 0.84f, 0.30f, 1f) : new Color(0.45f, 0.42f, 0.38f, 1f);
            Color orbCore = unlocked ? new Color(0.68f, 0.52f, 1.0f, 1f) : new Color(0.22f, 0.22f, 0.28f, 1f);

            int cx = w / 2;
            // Stepped circular stone dais
            FillEllipse(px, w, h, cx, 16, 28, 12, stoneBase);
            FillEllipse(px, w, h, cx, 20, 22, 9, stoneHi);
            FillEllipse(px, w, h, cx, 22, 16, 6, runeGlow);
            FillEllipse(px, w, h, cx, 22, 12, 4, stoneBase);

            // Central pedestal column
            FillRect(px, w, h, cx - 5, 22, 10, 14, stoneHi);

            // Golden brass armillary astrolabe rings
            DrawRing(px, w, h, cx, 48, 16f, 16f, 2.2f, gold);
            DrawRing(px, w, h, cx, 48, 14f, 7f, 1.8f, gold);
            DrawRing(px, w, h, cx, 48, 7f, 14f, 1.8f, gold);
            FillDisc(px, w, h, cx, 48, 5.5f, orbCore);

            tex.SetPixels(px);
            tex.Apply(false, true);
            var sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.20f), 20f);
            if (unlocked) _constellationUnlocked = sprite;
            else _constellationLocked = sprite;
            return sprite;
        }

        public static Sprite GetTrophyBoardSprite()
        {
            var custom = HubCustomArtLoader.TrophyBoard;
            if (custom != null) return custom;
            if (_trophyBoard != null) return _trophyBoard;

            const int w = 52;
            const int h = 58;
            var tex = CreateTex(w, h, FilterMode.Point);
            var px = new Color[w * h];

            Color wood = new Color(0.38f, 0.24f, 0.14f, 1f);
            Color board = new Color(0.54f, 0.36f, 0.22f, 1f);
            Color parchment = new Color(0.95f, 0.89f, 0.72f, 1f);
            Color gold = new Color(1.0f, 0.82f, 0.24f, 1f);

            // Posts & roof beam
            FillRect(px, w, h, 10, 6, 5, 42, wood);
            FillRect(px, w, h, 37, 6, 5, 42, wood);
            FillRect(px, w, h, 6, 44, 40, 6, wood);
            FillRect(px, w, h, 13, 18, 26, 26, board);

            // Pinned bounty & trophy parchments
            FillRect(px, w, h, 16, 28, 9, 12, parchment);
            FillRect(px, w, h, 27, 24, 9, 14, parchment);
            FillDisc(px, w, h, 26, 51, 5f, gold);

            tex.SetPixels(px);
            tex.Apply(false, true);
            _trophyBoard = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.12f), 20f);
            return _trophyBoard;
        }

        public static Sprite GetTrainingTargetSprite()
        {
            var custom = HubCustomArtLoader.TrainingDummy;
            if (custom != null) return custom;
            if (_trainingTarget != null) return _trainingTarget;

            const int w = 44;
            const int h = 52;
            var tex = CreateTex(w, h, FilterMode.Point);
            var px = new Color[w * h];

            Color wood = new Color(0.42f, 0.26f, 0.14f, 1f);
            Color straw = new Color(0.86f, 0.74f, 0.38f, 1f);
            Color red = new Color(0.88f, 0.22f, 0.24f, 1f);
            Color white = new Color(0.96f, 0.94f, 0.90f, 1f);

            int cx = w / 2;
            FillRect(px, w, h, cx - 2, 4, 4, 34, wood);
            FillRect(px, w, h, cx - 14, 24, 28, 4, wood);
            FillDisc(px, w, h, cx, 38, 6.5f, straw);
            FillDisc(px, w, h, cx, 23, 8.5f, red);
            FillDisc(px, w, h, cx, 23, 5.5f, white);
            FillDisc(px, w, h, cx, 23, 2.5f, red);

            tex.SetPixels(px);
            tex.Apply(false, true);
            _trainingTarget = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.12f), 20f);
            return _trainingTarget;
        }

        public static Sprite GetExpansionPedestalSprite()
        {
            var custom = HubCustomArtLoader.ExpansionPedestal;
            if (custom != null) return custom;
            if (_expansionPedestal != null) return _expansionPedestal;

            const int w = 64;
            const int h = 44;
            var tex = CreateTex(w, h, FilterMode.Point);
            var px = new Color[w * h];

            Color stoneDark = new Color(0.26f, 0.29f, 0.38f, 1f);
            Color stoneLight = new Color(0.46f, 0.50f, 0.60f, 1f);
            Color rune = new Color(0.46f, 0.78f, 0.96f, 1f);

            FillEllipse(px, w, h, 32, 16, 26, 13, stoneDark);
            FillEllipse(px, w, h, 32, 21, 22, 11, stoneLight);
            DrawRing(px, w, h, 32, 21, 14f, 7f, 1.8f, rune);

            tex.SetPixels(px);
            tex.Apply(false, true);
            _expansionPedestal = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.42f), 20f);
            return _expansionPedestal;
        }

        public static Sprite GetInteractRingSprite()
        {
            if (_interactRing != null) return _interactRing;

            const int w = 64;
            const int h = 40;
            var tex = CreateTex(w, h, FilterMode.Bilinear);
            var px = new Color[w * h];
            DrawRing(px, w, h, 32, 20, 28f, 16f, 2.6f, new Color(0.55f, 0.94f, 1.0f, 0.95f));

            tex.SetPixels(px);
            tex.Apply(false, true);
            _interactRing = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 20f);
            return _interactRing;
        }

        public static Sprite GetAlertBadgeSprite()
        {
            if (_alertBadge != null) return _alertBadge;

            const int size = 24;
            var tex = CreateTex(size, size, FilterMode.Point);
            var px = new Color[size * size];

            Color gold = new Color(1.0f, 0.80f, 0.14f, 1f);
            Color border = new Color(0.42f, 0.18f, 0.04f, 1f);
            Color mark = new Color(0.14f, 0.08f, 0.02f, 1f);

            FillDisc(px, size, size, 12, 12, 10.5f, border);
            FillDisc(px, size, size, 12, 12, 8.8f, gold);
            FillRect(px, size, size, 10, 10, 4, 9, mark);
            FillRect(px, size, size, 10, 5, 4, 3, mark);

            tex.SetPixels(px);
            tex.Apply(false, true);
            _alertBadge = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 24f);
            return _alertBadge;
        }

        private static void FillRect(Color[] px, int w, int h, int x0, int y0, int rw, int rh, Color c)
        {
            int xMax = Mathf.Min(w, x0 + rw);
            int yMax = Mathf.Min(h, y0 + rh);
            for (int y = Mathf.Max(0, y0); y < yMax; y++)
            {
                for (int x = Mathf.Max(0, x0); x < xMax; x++) px[y * w + x] = c;
            }
        }

        private static void FillDisc(Color[] px, int w, int h, int cx, int cy, float r, Color c)
        {
            FillEllipse(px, w, h, cx, cy, r, r, c);
        }

        private static void FillEllipse(Color[] px, int w, int h, int cx, int cy, float rx, float ry, Color c)
        {
            int minX = Mathf.Max(0, Mathf.FloorToInt(cx - rx));
            int maxX = Mathf.Min(w - 1, Mathf.CeilToInt(cx + rx));
            int minY = Mathf.Max(0, Mathf.FloorToInt(cy - ry));
            int maxY = Mathf.Min(h - 1, Mathf.CeilToInt(cy + ry));
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    float nx = (x - cx) / rx;
                    float ny = (y - cy) / ry;
                    if (nx * nx + ny * ny <= 1f) px[y * w + x] = c;
                }
            }
        }

        private static void DrawRing(Color[] px, int w, int h, int cx, int cy, float rx, float ry, float thickness, Color c)
        {
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float nx = (x - cx) / rx;
                    float ny = (y - cy) / ry;
                    float dist = Mathf.Sqrt(nx * nx + ny * ny);
                    float edge = Mathf.Abs(dist - 1f) * Mathf.Min(rx, ry);
                    if (edge <= thickness * 0.5f) px[y * w + x] = c;
                }
            }
        }

        private static Texture2D CreateTex(int w, int h, FilterMode filter)
        {
            return new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = filter,
                wrapMode = TextureWrapMode.Clamp
            };
        }
    }
}

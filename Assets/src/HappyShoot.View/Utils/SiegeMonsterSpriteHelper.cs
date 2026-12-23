using UnityEngine;

namespace HappyShoot.View.Utils
{
    /// <summary>
    /// Procedural pixel-art sprite generator for Act 2 Bastion Siege Monsters:
    /// 1. Battering Ram Golem (공성 골렘) - Heavy reinforced stone with iron ram horns
    /// 2. Bomber Goblin (자폭 고블린) - Green runner carrying ticking dynamite barrel
    /// 3. Ironclad Phalanx (철갑 방패병) - Armored footman with massive tower shield
    /// 4. Bone Mortar (해골 박격포병) - Skeletal artillery unit with bone mortar cannon
    /// 5. Mortar Shell (박격포탄) - Heavy explosive siege projectile
    /// Strictly modular and under 400 lines (0-GC runtime caching).
    /// </summary>
    public static class SiegeMonsterSpriteHelper
    {
        private static Sprite _cachedGolemSprite;
        private static Sprite _cachedBomberSprite;
        private static Sprite _cachedPhalanxSprite;
        private static Sprite _cachedMortarSprite;
        private static Sprite _cachedShellSprite;

        /// <summary>
        /// 1. Battering Ram Golem: Dark granite stone titan with massive iron horns and glowing red magma core cracks.
        /// </summary>
        public static Sprite GetOrCreateBatteringRamGolemSprite()
        {
            if (_cachedGolemSprite != null) return _cachedGolemSprite;
            if (CustomMonsterSpriteLoader.TryGetCustomMonsterSprite(HappyShoot.Domain.Entities.MonsterType.BatteringRamGolem) is { } cg) return _cachedGolemSprite = cg;

            const int w = 20, h = 20;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var cols = new Color[w * h];
            for (int i = 0; i < cols.Length; i++) cols[i] = Color.clear;

            Color stoneDark = new Color(0.22f, 0.24f, 0.28f, 1.0f);
            Color stoneMid = new Color(0.38f, 0.40f, 0.46f, 1.0f);
            Color stoneLight = new Color(0.55f, 0.58f, 0.64f, 1.0f);
            Color ironSteel = new Color(0.72f, 0.78f, 0.85f, 1.0f);
            Color ironHighlight = new Color(0.90f, 0.94f, 1.0f, 1.0f);
            Color magmaGlow = new Color(1.0f, 0.35f, 0.10f, 1.0f);
            Color outline = new Color(0.12f, 0.12f, 0.15f, 1.0f);

            // Torso & Legs (x: 4..15, y: 2..16)
            for (int y = 2; y <= 16; y++)
            {
                for (int x = 4; x <= 15; x++)
                {
                    float dx = (x - 9.5f) / 5.5f;
                    float dy = (y - 9.0f) / 6.5f;
                    if (dx * dx + dy * dy <= 1.0f)
                    {
                        cols[y * w + x] = stoneMid;
                        if (dx * dx + dy * dy > 0.75f) cols[y * w + x] = outline;
                        else if (y >= 10 && x <= 8) cols[y * w + x] = stoneLight;
                        else if (y <= 5) cols[y * w + x] = stoneDark;
                    }
                }
            }

            // Magma cracks on chest
            cols[8 * w + 9] = magmaGlow;
            cols[8 * w + 10] = magmaGlow;
            cols[9 * w + 9] = magmaGlow;
            cols[9 * w + 10] = magmaGlow;
            cols[10 * w + 10] = magmaGlow;
            cols[7 * w + 8] = magmaGlow;

            // Massive Forward Iron Battering Ram (Horns/Battering plate at top-front)
            for (int y = 11; y <= 18; y++)
            {
                for (int x = 12; x <= 18; x++)
                {
                    if (y >= 12 && x >= 13)
                    {
                        cols[y * w + x] = ironSteel;
                        if (x == 18 || y == 18) cols[y * w + x] = outline;
                        else if (x == 16 && y >= 14) cols[y * w + x] = ironHighlight;
                    }
                }
            }

            // Golem Eyes (Red glowing slits)
            cols[13 * w + 7] = magmaGlow;
            cols[13 * w + 10] = magmaGlow;

            tex.SetPixels(cols);
            tex.Apply(false, true);
            _cachedGolemSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.45f), 16);
            return _cachedGolemSprite;
        }

        /// <summary>
        /// 2. Bomber Goblin: Agile emerald green goblin hunchback carrying a giant red dynamite keg with a smoking fuse.
        /// </summary>
        public static Sprite GetOrCreateBomberGoblinSprite()
        {
            if (_cachedBomberSprite != null) return _cachedBomberSprite;
            if (CustomMonsterSpriteLoader.TryGetCustomMonsterSprite(HappyShoot.Domain.Entities.MonsterType.BomberGoblin) is { } cb) return _cachedBomberSprite = cb;

            const int w = 16, h = 16;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var cols = new Color[w * h];
            for (int i = 0; i < cols.Length; i++) cols[i] = Color.clear;

            Color goblinSkin = new Color(0.30f, 0.72f, 0.25f, 1.0f);
            Color goblinDark = new Color(0.18f, 0.48f, 0.15f, 1.0f);
            Color kegRed = new Color(0.85f, 0.20f, 0.15f, 1.0f);
            Color kegBand = new Color(0.25f, 0.25f, 0.28f, 1.0f);
            Color fuseSpark = new Color(1.0f, 0.90f, 0.20f, 1.0f);
            Color eyeYellow = new Color(1.0f, 1.0f, 0.35f, 1.0f);
            Color outline = new Color(0.10f, 0.15f, 0.08f, 1.0f);

            // Giant Powder Keg on back (Left side, x: 2..8, y: 4..13)
            for (int y = 4; y <= 13; y++)
            {
                for (int x = 2; x <= 8; x++)
                {
                    cols[y * w + x] = kegRed;
                    if (x == 2 || x == 8 || y == 4 || y == 13) cols[y * w + x] = outline;
                    else if (y == 7 || y == 10) cols[y * w + x] = kegBand;
                }
            }

            // Fuse and glowing spark on top of keg
            cols[14 * w + 5] = kegBand;
            cols[15 * w + 6] = fuseSpark;
            cols[15 * w + 7] = new Color(1.0f, 0.5f, 0.1f, 1.0f); // Flame

            // Goblin Body & Head (Right side, x: 7..14, y: 2..12)
            for (int y = 2; y <= 12; y++)
            {
                for (int x = 7; x <= 14; x++)
                {
                    float dx = (x - 10.5f) / 3.5f;
                    float dy = (y - 7.0f) / 4.5f;
                    if (dx * dx + dy * dy <= 1.0f)
                    {
                        cols[y * w + x] = goblinSkin;
                        if (dx * dx + dy * dy > 0.75f) cols[y * w + x] = outline;
                        else if (y <= 4) cols[y * w + x] = goblinDark;
                    }
                }
            }

            // Goblin Ear & Face
            cols[10 * w + 14] = goblinSkin; // Big nose
            cols[11 * w + 12] = eyeYellow;  // Manic eye
            cols[12 * w + 9] = goblinDark;  // Long ear tip

            tex.SetPixels(cols);
            tex.Apply(false, true);
            _cachedBomberSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.45f), 16);
            return _cachedBomberSprite;
        }

        /// <summary>
        /// 3. Ironclad Phalanx: Heavy steel footman with an enormous silver & gold reinforced tower shield facing forward.
        /// </summary>
        public static Sprite GetOrCreateIroncladPhalanxSprite()
        {
            if (_cachedPhalanxSprite != null) return _cachedPhalanxSprite;
            if (CustomMonsterSpriteLoader.TryGetCustomMonsterSprite(HappyShoot.Domain.Entities.MonsterType.IroncladPhalanx) is { } cp) return _cachedPhalanxSprite = cp;

            const int w = 18, h = 18;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var cols = new Color[w * h];
            for (int i = 0; i < cols.Length; i++) cols[i] = Color.clear;

            Color plateDark = new Color(0.25f, 0.28f, 0.35f, 1.0f);
            Color plateMid = new Color(0.55f, 0.60f, 0.68f, 1.0f);
            Color plateLight = new Color(0.82f, 0.86f, 0.92f, 1.0f);
            Color goldTrim = new Color(0.92f, 0.75f, 0.25f, 1.0f);
            Color visorGlow = new Color(0.30f, 0.85f, 1.0f, 1.0f);
            Color outline = new Color(0.12f, 0.14f, 0.18f, 1.0f);

            // Knight Body behind shield (x: 4..10, y: 3..15)
            for (int y = 3; y <= 15; y++)
            {
                for (int x = 4; x <= 10; x++)
                {
                    cols[y * w + x] = plateDark;
                    if (x == 4 || y == 3) cols[y * w + x] = outline;
                }
            }
            // Helmet Visor
            cols[13 * w + 8] = visorGlow;
            cols[13 * w + 9] = visorGlow;

            // Massive Tower Shield in front (x: 9..16, y: 1..16)
            for (int y = 1; y <= 16; y++)
            {
                for (int x = 9; x <= 16; x++)
                {
                    // Shield curved top & bottom
                    if ((y == 1 || y == 16) && (x < 11 || x > 14)) continue;

                    cols[y * w + x] = plateMid;

                    // Gold cross / heraldic boss in center
                    if (x == 12 || x == 13 || y == 8 || y == 9)
                        cols[y * w + x] = goldTrim;
                    else if (x >= 10 && x <= 11 && y >= 4 && y <= 13)
                        cols[y * w + x] = plateLight;

                    // Shield border outline
                    if (x == 9 || x == 16 || y == 1 || y == 16)
                        cols[y * w + x] = outline;
                }
            }

            tex.SetPixels(cols);
            tex.Apply(false, true);
            _cachedPhalanxSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.45f), 16);
            return _cachedPhalanxSprite;
        }

        /// <summary>
        /// 4. Bone Mortar: Ivory skeleton artillery crew bearing an oversized bone cannon barrel angled skyward.
        /// </summary>
        public static Sprite GetOrCreateBoneMortarSprite()
        {
            if (_cachedMortarSprite != null) return _cachedMortarSprite;
            if (CustomMonsterSpriteLoader.TryGetCustomMonsterSprite(HappyShoot.Domain.Entities.MonsterType.BoneMortar) is { } cm) return _cachedMortarSprite = cm;

            const int w = 18, h = 18;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var cols = new Color[w * h];
            for (int i = 0; i < cols.Length; i++) cols[i] = Color.clear;

            Color boneIvory = new Color(0.92f, 0.90f, 0.82f, 1.0f);
            Color boneShadow = new Color(0.60f, 0.58f, 0.52f, 1.0f);
            Color cannonMouth = new Color(0.15f, 0.12f, 0.18f, 1.0f);
            Color eyeGlow = new Color(0.50f, 0.95f, 0.40f, 1.0f); // Necrotic green eye
            Color outline = new Color(0.18f, 0.16f, 0.14f, 1.0f);

            // Skeleton crew body (x: 4..10, y: 2..12)
            for (int y = 2; y <= 12; y++)
            {
                for (int x = 4; x <= 10; x++)
                {
                    if ((y >= 2 && y <= 5 && (x == 5 || x == 9)) || (y >= 6 && y <= 9 && (x == 7 || x == 8)))
                    {
                        cols[y * w + x] = boneIvory;
                    }
                }
            }
            // Skull
            for (int y = 10; y <= 14; y++)
            {
                for (int x = 5; x <= 9; x++)
                {
                    cols[y * w + x] = boneIvory;
                    if (y == 14 || x == 5 || x == 9) cols[y * w + x] = outline;
                }
            }
            cols[12 * w + 8] = eyeGlow; // Green eye

            // Oversized Bone Mortar Barrel (angled diagonal from x:7,y:5 to x:16,y:16)
            for (int y = 5; y <= 16; y++)
            {
                for (int x = 9; x <= 16; x++)
                {
                    float distFromAxis = Mathf.Abs((x - 9) - (y - 5) * 0.7f);
                    if (distFromAxis <= 2.2f)
                    {
                        cols[y * w + x] = boneIvory;
                        if (distFromAxis > 1.6f) cols[y * w + x] = outline;
                        else if (x < 12) cols[y * w + x] = boneShadow;
                    }
                }
            }
            // Cannon Muzzle opening at top-right
            cols[15 * w + 15] = cannonMouth;
            cols[16 * w + 15] = cannonMouth;
            cols[16 * w + 16] = cannonMouth;

            tex.SetPixels(cols);
            tex.Apply(false, true);
            _cachedMortarSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.45f), 16);
            return _cachedMortarSprite;
        }

        /// <summary>
        /// 5. Heavy Siege Mortar Shell: Flaming explosive iron sphere.
        /// </summary>
        public static Sprite GetOrCreateMortarShellSprite()
        {
            if (_cachedShellSprite != null) return _cachedShellSprite;

            const int w = 12, h = 12;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var cols = new Color[w * h];
            for (int i = 0; i < cols.Length; i++) cols[i] = Color.clear;

            Color ironBase = new Color(0.25f, 0.24f, 0.28f, 1.0f);
            Color flameCore = new Color(1.0f, 0.85f, 0.20f, 1.0f);
            Color flameEdge = new Color(0.95f, 0.35f, 0.10f, 1.0f);
            Color outline = new Color(0.10f, 0.10f, 0.12f, 1.0f);

            for (int y = 1; y <= 10; y++)
            {
                for (int x = 1; x <= 10; x++)
                {
                    float dx = (x - 5.5f) / 4.2f;
                    float dy = (y - 5.5f) / 4.2f;
                    if (dx * dx + dy * dy <= 1.0f)
                    {
                        cols[y * w + x] = ironBase;
                        if (dx * dx + dy * dy > 0.75f) cols[y * w + x] = outline;
                        else if (dx * dx + dy * dy < 0.25f) cols[y * w + x] = flameCore;
                        else if (y >= 6) cols[y * w + x] = flameEdge;
                    }
                }
            }

            tex.SetPixels(cols);
            tex.Apply(false, true);
            _cachedShellSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16);
            return _cachedShellSprite;
        }
    }
}

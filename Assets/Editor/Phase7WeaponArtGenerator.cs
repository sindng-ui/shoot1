#if UNITY_EDITOR
using System.IO;
using UnityEngine;

namespace HappyShoot.Editor
{
    /// <summary>
    /// Generates 19 hero-texel-matched crisp pixel-art weapon PNGs for Phase 7 Stage B:
    /// - Warrior Greatswords (Tier 1 Steel, Tier 2 Runic Gold, Tier 3 Blood Eater + 2 Smear Keyframes)
    /// - Wizard Arcane Staves (Tier 1 Wood, Tier 2 Arcane Gold, Tier 3 Inferno / Glacial / Gigastorm)
    /// - Ranger Bows (Tier 1 Hunter, Tier 2 Elven, Tier 3 Storm Bow x 3 Draw States: rest/half/full)
    /// </summary>
    public static class Phase7WeaponArtGenerator
    {
        public const string WeaponsFolder = "Assets/Art/Packs/DefaultFantasy/Weapons";

        public static int GenerateAll()
        {
            Directory.CreateDirectory(WeaponsFolder);
            int count = 0;

            // 1. Warrior Greatswords (5)
            GenerateSword("sword_t1_steel", tier: 1); count++;
            GenerateSword("sword_t2_runic_gold", tier: 2); count++;
            GenerateSword("sword_t3_bloodeater", tier: 3); count++;
            GenerateSwordSmear("sword_smear_gold", isBlood: false); count++;
            GenerateSwordSmear("sword_smear_blood", isBlood: true); count++;

            // 2. Wizard Arcane Staves (5)
            GenerateStaff("staff_t1_wood", variant: 0); count++;
            GenerateStaff("staff_t2_arcane_gold", variant: 1); count++;
            GenerateStaff("staff_t3_inferno", variant: 2); count++;
            GenerateStaff("staff_t3_glacial", variant: 3); count++;
            GenerateStaff("staff_t3_gigastorm", variant: 4); count++;

            // 3. Ranger Bows (3 tiers x 3 draw states = 9)
            string[] drawNames = { "rest", "half", "full" };
            for (int d = 0; d < 3; d++)
            {
                GenerateBow($"bow_t1_hunter_{drawNames[d]}", tier: 1, drawState: d); count++;
                GenerateBow($"bow_t2_elven_{drawNames[d]}", tier: 2, drawState: d); count++;
                GenerateBow($"bow_t3_stormbow_{drawNames[d]}", tier: 3, drawState: d); count++;
            }

            Debug.Log($"[Phase7WeaponArtGenerator] Generated {count} crisp pixel-art weapon sprites under {WeaponsFolder}.");
            return count;
        }

        private static void GenerateSword(string fileName, int tier)
        {
            var c = new Phase7PixelArtCanvas(64, 24);
            int cy = 12;

            Color bladeHi = tier == 3 ? new Color(1.0f, 0.80f, 0.88f) : (tier == 2 ? new Color(0.96f, 0.98f, 1.0f) : new Color(0.92f, 0.95f, 0.99f));
            Color bladeMid = tier == 3 ? new Color(0.92f, 0.20f, 0.36f) : (tier == 2 ? new Color(0.76f, 0.82f, 0.90f) : new Color(0.68f, 0.74f, 0.82f));
            Color bladeDark = tier == 3 ? new Color(0.48f, 0.06f, 0.16f) : (tier == 2 ? new Color(0.42f, 0.48f, 0.60f) : new Color(0.36f, 0.42f, 0.52f));
            Color fuller = tier == 3 ? new Color(1.0f, 0.52f, 0.64f) : (tier == 2 ? new Color(0.38f, 0.92f, 1.0f) : new Color(0.46f, 0.52f, 0.62f));

            Color guardLight = tier == 3 ? new Color(1.0f, 0.82f, 0.30f) : new Color(1.0f, 0.86f, 0.34f);
            Color guardDark = tier == 3 ? new Color(0.24f, 0.16f, 0.28f) : new Color(0.72f, 0.48f, 0.12f);
            Color gemCol = tier == 3 ? new Color(1.0f, 0.25f, 0.45f) : (tier == 2 ? new Color(0.32f, 0.94f, 1.0f) : new Color(0.95f, 0.24f, 0.30f));
            Color gripLight = tier == 3 ? new Color(0.42f, 0.14f, 0.22f) : new Color(0.56f, 0.34f, 0.18f);
            Color gripDark = tier == 3 ? new Color(0.22f, 0.08f, 0.14f) : new Color(0.34f, 0.18f, 0.10f);

            // Pommel
            c.FillCircle(5.5f, cy, 2.6f, guardDark);
            c.FillCircle(5.5f, cy + 0.5f, 1.7f, guardLight);
            c.SetPixel(5, cy + 1, Color.white);

            // Wrapped Handle
            for (int x = 8; x <= 16; x++)
            {
                bool band = (x % 2 == 0);
                c.SetPixel(x, cy + 1, band ? gripLight : gripDark);
                c.SetPixel(x, cy, band ? gripLight : gripDark);
                c.SetPixel(x, cy - 1, gripDark);
            }

            // Crossguard (wider winged guard for Tier 2/3)
            int guardHalfH = tier == 1 ? 6 : (tier == 2 ? 8 : 9);
            for (int y = cy - guardHalfH; y <= cy + guardHalfH; y++)
            {
                int dy = Mathf.Abs(y - cy);
                int xShift = (tier >= 2 && dy >= 4) ? (dy - 3) / 2 : 0;
                c.SetPixel(17 + xShift, y, guardDark);
                c.SetPixel(18 + xShift, y, dy <= 2 ? guardLight : guardDark);
                c.SetPixel(19 + xShift, y, guardLight);
                if (dy <= 3) c.SetPixel(20, y, guardLight);
            }
            // Center jewel in crossguard
            c.FillRect(18, cy - 1, 2, 3, gemCol);
            c.SetPixel(19, cy + 1, Color.white);

            // Chunky Heroic Broadsword Blade
            int maxX = tier == 1 ? 56 : (tier == 2 ? 59 : 61);
            int halfW = tier == 1 ? 3 : (tier == 2 ? 4 : 4);
            for (int x = 21; x <= maxX; x++)
            {
                int tipStart = maxX - 8;
                int curHalf = x >= tipStart ? Mathf.Max(0, Mathf.RoundToInt(halfW * (1f - (x - tipStart) / 8.5f))) : halfW;
                if (tier == 3 && x > 26 && x < tipStart && (x % 6 == 0)) curHalf += 1; // Cute fantasy jewel-serration

                for (int dy = -curHalf; dy <= curHalf; dy++)
                {
                    Color col;
                    if (dy >= curHalf - 1 && curHalf >= 1) col = bladeHi;
                    else if (dy <= -curHalf + 1 && curHalf >= 1) col = bladeDark;
                    else col = bladeMid;

                    // Center fuller / glowing runes
                    if (dy == 0 && x >= 23 && x <= maxX - 10)
                    {
                        bool runePulse = tier >= 2 && (x % 4 == 0 || x % 4 == 1);
                        col = runePulse ? fuller : Color.Lerp(bladeMid, fuller, 0.55f);
                    }
                    c.SetPixel(x, cy + dy, col);
                }
            }

            // Crisp specular sparkle near tip
            c.SetPixel(maxX - 9, cy + 2, Color.white);
            c.SetPixel(maxX - 8, cy + 2, Color.white);

            c.ApplyAutoOutline(Phase7PixelArtCanvas.DefaultOutline);
            c.SaveUpscaledPng($"{WeaponsFolder}/{fileName}.png", upscale: 4);
        }

        private static void GenerateSwordSmear(string fileName, bool isBlood)
        {
            var c = new Phase7PixelArtCanvas(64, 32);
            Color core = isBlood ? new Color(1.0f, 0.90f, 0.95f, 1f) : new Color(1.0f, 1.0f, 0.92f, 1f);
            Color mid = isBlood ? new Color(1.0f, 0.25f, 0.44f, 0.92f) : new Color(1.0f, 0.84f, 0.24f, 0.92f);
            Color tail = isBlood ? new Color(0.75f, 0.08f, 0.24f, 0.58f) : new Color(1.0f, 0.55f, 0.12f, 0.58f);

            // Swept crescent motion-smear blade
            for (int x = 14; x <= 60; x++)
            {
                float u = (x - 14f) / 46f;
                float topY = 20f + Mathf.Sin(u * Mathf.PI) * 7.5f;
                float botY = 12f - Mathf.Sin(u * Mathf.PI) * 5.5f;

                for (int y = Mathf.FloorToInt(botY); y <= Mathf.CeilToInt(topY); y++)
                {
                    float v = Mathf.InverseLerp(botY, topY, y);
                    Color col = v > 0.72f ? core : (v > 0.34f ? mid : tail);
                    c.SetPixel(x, y, col);
                }
            }

            // Golden hilt hint so hands grip cleanly even on smear frames
            c.FillRect(7, 14, 9, 3, new Color(0.50f, 0.30f, 0.16f));
            c.FillRect(16, 11, 3, 9, new Color(1.0f, 0.84f, 0.30f));

            c.SaveUpscaledPng($"{WeaponsFolder}/{fileName}.png", upscale: 4);
        }

        private static void GenerateStaff(string fileName, int variant)
        {
            var c = new Phase7PixelArtCanvas(28, 56);
            int cx = 14;

            Color shaftLight = variant == 0 ? new Color(0.68f, 0.44f, 0.24f) : (variant == 3 ? new Color(0.55f, 0.85f, 0.98f) : new Color(0.60f, 0.36f, 0.82f));
            Color shaftDark = variant == 0 ? new Color(0.38f, 0.22f, 0.11f) : (variant == 3 ? new Color(0.24f, 0.46f, 0.72f) : new Color(0.32f, 0.15f, 0.52f));
            Color goldLight = variant == 3 ? new Color(0.88f, 0.97f, 1.0f) : new Color(1.0f, 0.88f, 0.34f);
            Color goldDark = variant == 3 ? new Color(0.45f, 0.72f, 0.92f) : new Color(0.74f, 0.50f, 0.14f);

            Color gemCore = variant switch
            {
                2 => new Color(1.0f, 0.78f, 0.22f), // Inferno
                3 => new Color(0.68f, 0.96f, 1.0f), // Glacial
                4 => new Color(1.0f, 0.96f, 0.38f), // Gigastorm
                1 => new Color(0.55f, 0.95f, 1.0f), // Arcane Gold
                _ => new Color(0.42f, 0.90f, 1.0f)  // Wood
            };
            Color gemOuter = variant switch
            {
                2 => new Color(0.98f, 0.32f, 0.10f),
                3 => new Color(0.18f, 0.62f, 0.96f),
                4 => new Color(0.35f, 0.86f, 1.0f),
                1 => new Color(0.66f, 0.34f, 0.98f),
                _ => new Color(0.56f, 0.32f, 0.90f)
            };

            // Staff Shaft
            for (int y = 5; y <= 36; y++)
            {
                c.SetPixel(cx - 1, y, shaftLight);
                c.SetPixel(cx, y, shaftLight);
                c.SetPixel(cx + 1, y, shaftDark);
            }

            // Gold ferrules & grip bands
            int[] bands = { 6, 17, 26, 35 };
            for (int i = 0; i < bands.Length; i++)
            {
                int by = bands[i];
                c.FillRect(cx - 2, by, 5, 2, goldDark);
                c.FillRect(cx - 1, by, 3, 2, goldLight);
            }

            // Ornate Staff Head Cradle
            if (variant == 2)
            {
                // Inferno solar ring
                for (int a = 0; a < 36; a++)
                {
                    float rad = a * 10f * Mathf.Deg2Rad;
                    int rx = cx + Mathf.RoundToInt(Mathf.Cos(rad) * 7f);
                    int ry = 44 + Mathf.RoundToInt(Mathf.Sin(rad) * 7f);
                    c.FillCircle(rx, ry, 1.2f, (a % 3 == 0) ? goldLight : goldDark);
                }
            }
            else if (variant == 3)
            {
                // Glacial crystalline crown forks
                c.DrawLine(cx, 36, cx - 7, 46, goldLight, 2);
                c.DrawLine(cx, 36, cx + 7, 46, goldLight, 2);
                c.DrawLine(cx - 7, 46, cx - 4, 51, Color.white, 1);
                c.DrawLine(cx + 7, 46, cx + 4, 51, Color.white, 1);
            }
            else if (variant == 4)
            {
                // Gigastorm twin lightning coils
                c.DrawLine(cx - 2, 36, cx - 7, 42, goldLight, 2);
                c.DrawLine(cx - 7, 42, cx - 4, 49, goldLight, 2);
                c.DrawLine(cx + 2, 36, cx + 7, 42, goldLight, 2);
                c.DrawLine(cx + 7, 42, cx + 4, 49, goldLight, 2);
            }
            else
            {
                // Classic / Archmage golden crescent claws
                int spread = variant == 1 ? 7 : 5;
                c.DrawLine(cx, 36, cx - spread, 43, goldDark, 2);
                c.DrawLine(cx - spread, 43, cx - spread + 2, 49, goldLight, 2);
                c.DrawLine(cx, 36, cx + spread, 43, goldDark, 2);
                c.DrawLine(cx + spread, 43, cx + spread - 2, 49, goldLight, 2);
                if (variant == 1)
                {
                    c.FillTriangle(new Vector2(cx - 2, 36), new Vector2(cx - 9, 39), new Vector2(cx - 4, 41), goldLight);
                    c.FillTriangle(new Vector2(cx + 2, 36), new Vector2(cx + 9, 39), new Vector2(cx + 4, 41), goldLight);
                }
            }

            // Luminous Central Faceted Orb
            float orbR = variant >= 1 ? 4.3f : 3.6f;
            c.FillCircle(cx, 44.5f, orbR, gemOuter);
            c.FillCircle(cx - 0.5f, 45.0f, orbR * 0.65f, gemCore);
            c.FillRect(cx - 2, 46, 2, 2, Color.white);

            c.ApplyAutoOutline(Phase7PixelArtCanvas.DefaultOutline);
            c.SaveUpscaledPng($"{WeaponsFolder}/{fileName}.png", upscale: 4);
        }

        private static void GenerateBow(string fileName, int tier, int drawState)
        {
            var c = new Phase7PixelArtCanvas(36, 48);
            int cx = 19;
            int cy = 24;

            Color limbLight = tier == 3 ? new Color(0.55f, 0.95f, 1.0f) : (tier == 2 ? new Color(0.88f, 0.92f, 0.96f) : new Color(0.76f, 0.50f, 0.25f));
            Color limbMid = tier == 3 ? new Color(0.22f, 0.68f, 0.94f) : (tier == 2 ? new Color(0.62f, 0.72f, 0.80f) : new Color(0.54f, 0.32f, 0.14f));
            Color tipGold = tier == 3 ? new Color(1.0f, 0.92f, 0.36f) : new Color(0.98f, 0.82f, 0.28f);
            Color gripCol = tier == 3 ? new Color(0.20f, 0.45f, 0.85f) : new Color(0.18f, 0.76f, 0.38f);
            Color stringCol = new Color(0.95f, 0.97f, 1.0f, 0.92f);
            Color arrowCol = tier == 3 ? new Color(0.45f, 0.98f, 1.0f) : new Color(1.0f, 0.92f, 0.38f);

            // Flex bow limbs deeper as drawState progresses (0=rest, 1=half, 2=full)
            float flexBack = drawState == 0 ? 0f : (drawState == 1 ? 2.6f : 5.2f);
            int topTipX = 0, topTipY = 42;
            int botTipX = 0, botTipY = 6;

            for (int y = 6; y <= 42; y++)
            {
                float norm = (y - cy) / 18f; // -1 .. +1
                float curve = (1f - norm * norm) * 7.5f - (norm * norm) * flexBack;
                int x = cx + Mathf.RoundToInt(curve);

                if (y == 42) topTipX = x;
                if (y == 6) botTipX = x;

                bool isTip = Mathf.Abs(y - cy) >= 15;
                bool isGrip = Mathf.Abs(y - cy) <= 3;
                Color primary = isTip ? tipGold : (isGrip ? gripCol : limbLight);
                Color shade = isTip ? tipGold : (isGrip ? new Color(gripCol.r * 0.65f, gripCol.g * 0.65f, gripCol.b * 0.65f) : limbMid);

                c.SetPixel(x, y, primary);
                c.SetPixel(x + 1, y, primary);
                c.SetPixel(x - 1, y, shade);
                if (tier >= 2 && Mathf.Abs(y - cy) >= 9 && Mathf.Abs(y - cy) <= 13)
                {
                    c.SetPixel(x + 2, y, tipGold); // Decorative wing accent
                }
            }

            // Crisp Bowstring (straight at rest, V-pulled on half/full)
            int nockX = Mathf.RoundToInt(Mathf.Min(topTipX, botTipX) - (drawState == 0 ? 0f : (drawState == 1 ? 5.5f : 10.5f)));
            nockX = Mathf.Max(3, nockX);
            c.DrawLine(topTipX - 1, topTipY, nockX, cy, stringCol, 1);
            c.DrawLine(botTipX - 1, botTipY, nockX, cy, stringCol, 1);

            // Nocked Arrow on half & full draw states
            if (drawState >= 1)
            {
                int tipX = Mathf.Min(33, cx + 11);
                c.DrawLine(nockX, cy, tipX, cy, arrowCol, 1);
                // Arrowhead diamond
                c.SetPixel(tipX, cy, Color.white);
                c.SetPixel(tipX - 1, cy + 1, arrowCol);
                c.SetPixel(tipX - 1, cy - 1, arrowCol);
                c.SetPixel(tipX - 2, cy + 1, Color.white);
                c.SetPixel(tipX - 2, cy - 1, Color.white);
                // Fletching feathers at nock
                Color fletch = tier == 3 ? Color.white : new Color(0.95f, 0.28f, 0.28f);
                c.SetPixel(nockX + 1, cy + 1, fletch);
                c.SetPixel(nockX + 1, cy - 1, fletch);
                c.SetPixel(nockX, cy + 2, fletch);
                c.SetPixel(nockX, cy - 2, fletch);
            }

            c.ApplyAutoOutline(Phase7PixelArtCanvas.DefaultOutline);
            c.SaveUpscaledPng($"{WeaponsFolder}/{fileName}.png", upscale: 4);
        }
    }
}
#endif

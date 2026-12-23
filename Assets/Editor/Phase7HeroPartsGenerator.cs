#if UNITY_EDITOR
using System.IO;
using UnityEngine;

namespace HappyShoot.Editor
{
    /// <summary>
    /// Generates 42 articulated chibi hero part PNGs for Phase 7 Stage B:
    /// 1) Pixel-exact Head & Torso segmentation directly from the beloved 350x450 hero sprites
    ///    (100% preserving original hand-shaded pixel art, pivot & PPU with seamless collar overlap).
    /// 2) Matching-palette, matching-texel pixel-art Foot, FrontHand, BackHand & CapeTail per hero.
    /// </summary>
    public static class Phase7HeroPartsGenerator
    {
        public const string HeroesPartsFolder = "Assets/Art/Packs/DefaultFantasy/Heroes";

        private static readonly string[] Directions =
        {
            "front", "front_diagonal", "side", "back_diagonal", "back"
        };

        private struct HeroCutSpec
        {
            public string FolderName;
            public string Prefix;
            public int NeckY;
            public int FootTrimY;
            public int OverlapPx;
            public float EdgeCurvePx;
        }

        private static readonly HeroCutSpec[] Specs =
        {
            new HeroCutSpec { FolderName = "Warrior", Prefix = "warrior", NeckY = 258, FootTrimY = 74, OverlapPx = 8, EdgeCurvePx = 26f },
            new HeroCutSpec { FolderName = "Wizard", Prefix = "wizard", NeckY = 178, FootTrimY = 34, OverlapPx = 8, EdgeCurvePx = -16f },
            new HeroCutSpec { FolderName = "Ranger", Prefix = "ranger", NeckY = 166, FootTrimY = 56, OverlapPx = 6, EdgeCurvePx = 12f }
        };

        public static int GenerateAll()
        {
            Directory.CreateDirectory(HeroesPartsFolder);
            int count = 0;

            // 1. Segment existing 15 hero sprites into 30 seamless head + torso PNGs
            for (int h = 0; h < Specs.Length; h++)
            {
                var spec = Specs[h];
                for (int d = 0; d < Directions.Length; d++)
                {
                    string srcPath = $"Assets/Resources/Characters/{spec.FolderName}/{spec.Prefix}_{Directions[d]}.png";
                    if (SegmentHeroSprite(srcPath, spec, Directions[d]))
                    {
                        count += 2;
                    }
                }
            }

            // 2. Generate matching-texel articulated Foot, Hands (Front/Back) & CapeTail (12 PNGs)
            GenerateWarriorLimbs(); count += 4;
            GenerateWizardLimbs(); count += 4;
            GenerateRangerLimbs(); count += 4;

            Debug.Log($"[Phase7HeroPartsGenerator] Generated {count} articulated hero part PNGs under {HeroesPartsFolder}.");
            return count;
        }

        private static bool SegmentHeroSprite(string srcPath, HeroCutSpec spec, string dir)
        {
            if (!File.Exists(srcPath))
            {
                Debug.LogWarning($"[Phase7HeroPartsGenerator] Source hero sprite missing: {srcPath}");
                return false;
            }

            byte[] bytes = File.ReadAllBytes(srcPath);
            var srcTex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!srcTex.LoadImage(bytes))
            {
                UnityEngine.Object.DestroyImmediate(srcTex);
                return false;
            }

            int w = srcTex.width;
            int h = srcTex.height;
            Color[] srcPixels = srcTex.GetPixels();
            UnityEngine.Object.DestroyImmediate(srcTex);

            var headPixels = new Color[w * h];
            var torsoPixels = new Color[w * h];
            Color darkHem = new Color(0.10f, 0.11f, 0.16f, 1f);

            float cx = w * 0.5f;
            bool isBack = dir == "back" || dir == "back_diagonal";

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int idx = y * w + x;
                    Color px = srcPixels[idx];
                    if (px.a <= 0.05f) continue;

                    // Hero-tuned chin/brim curve so shoulders, hat brims, and chins stay cleanly on their own layer
                    float dxNorm = (x - cx) / (w * 0.35f);
                    int curvedNeck = spec.NeckY + Mathf.RoundToInt(dxNorm * dxNorm * spec.EdgeCurvePx);

                    if (y >= curvedNeck - (spec.OverlapPx / 2))
                    {
                        headPixels[idx] = px;
                    }

                    int trimY = isBack && spec.Prefix == "wizard" ? Mathf.Max(20, spec.FootTrimY - 8) : spec.FootTrimY;
                    if (y >= trimY && y <= curvedNeck + spec.OverlapPx)
                    {
                        // Seal trimmed hem cleanly with a crisp 6px dark pixel-art outline band
                        if (y < trimY + 6)
                        {
                            torsoPixels[idx] = Color.Lerp(px, darkHem, 0.72f);
                        }
                        else
                        {
                            torsoPixels[idx] = px;
                        }
                    }
                }
            }

            SaveRawRgbaPng($"{HeroesPartsFolder}/{spec.Prefix}_{dir}_head.png", w, h, headPixels);
            SaveRawRgbaPng($"{HeroesPartsFolder}/{spec.Prefix}_{dir}_torso.png", w, h, torsoPixels);
            return true;
        }

        private static void GenerateWarriorLimbs()
        {
            Color steelHi = new Color(0.84f, 0.88f, 0.94f);
            Color steelMid = new Color(0.56f, 0.62f, 0.72f);
            Color steelDark = new Color(0.32f, 0.36f, 0.46f);
            Color gold = new Color(0.96f, 0.78f, 0.24f);
            Color capeHi = new Color(0.86f, 0.24f, 0.22f);
            Color capeMid = new Color(0.68f, 0.14f, 0.15f);
            Color capeDark = new Color(0.42f, 0.08f, 0.10f);

            GenerateBoot("warrior_foot", steelHi, steelMid, steelDark);
            GenerateHand("warrior_hand_front", steelHi, steelMid, gold);
            GenerateHand("warrior_hand_back", steelMid, steelDark, gold);
            GenerateCape("warrior_cape_tail", capeHi, capeMid, capeDark, hasGoldTrim: false);
        }

        private static void GenerateWizardLimbs()
        {
            Color shoeHi = new Color(0.34f, 0.24f, 0.46f);
            Color shoeMid = new Color(0.22f, 0.15f, 0.32f);
            Color shoeDark = new Color(0.14f, 0.09f, 0.22f);
            Color gloveHi = new Color(0.42f, 0.32f, 0.56f);
            Color gloveMid = new Color(0.26f, 0.18f, 0.38f);
            Color gold = new Color(0.95f, 0.78f, 0.28f);
            Color robeHi = new Color(0.54f, 0.26f, 0.82f);
            Color robeMid = new Color(0.38f, 0.16f, 0.64f);
            Color robeDark = new Color(0.24f, 0.09f, 0.42f);

            GenerateBoot("wizard_foot", shoeHi, shoeMid, shoeDark);
            GenerateHand("wizard_hand_front", gloveHi, gloveMid, gold);
            GenerateHand("wizard_hand_back", gloveMid, shoeDark, gold);
            GenerateCape("wizard_cape_tail", robeHi, robeMid, robeDark, hasGoldTrim: true);
        }

        private static void GenerateRangerLimbs()
        {
            Color leatherHi = new Color(0.56f, 0.34f, 0.18f);
            Color leatherMid = new Color(0.38f, 0.22f, 0.12f);
            Color leatherDark = new Color(0.24f, 0.14f, 0.08f);
            Color gloveHi = new Color(0.20f, 0.68f, 0.36f);
            Color gloveMid = new Color(0.12f, 0.46f, 0.24f);
            Color cloakHi = new Color(0.18f, 0.68f, 0.38f);
            Color cloakMid = new Color(0.10f, 0.48f, 0.26f);
            Color cloakDark = new Color(0.06f, 0.30f, 0.16f);

            GenerateBoot("ranger_foot", leatherHi, leatherMid, leatherDark);
            GenerateHand("ranger_hand_front", gloveHi, gloveMid, leatherHi);
            GenerateHand("ranger_hand_back", gloveMid, cloakDark, leatherMid);
            GenerateCape("ranger_cape_tail", cloakHi, cloakMid, cloakDark, hasGoldTrim: false);
        }

        private static void GenerateBoot(string fileName, Color hi, Color mid, Color dark)
        {
            var c = new Phase7PixelArtCanvas(16, 14);
            c.FillEllipse(8f, 5.5f, 4.6f, 3.6f, dark);
            c.FillEllipse(7.8f, 6.3f, 3.8f, 2.8f, mid);
            c.FillRect(6, 7, 4, 2, hi);
            c.SetPixel(7, 8, Color.Lerp(hi, Color.white, 0.35f));
            c.ApplyAutoOutline(Phase7PixelArtCanvas.DefaultOutline);
            c.SaveUpscaledPng($"{HeroesPartsFolder}/{fileName}.png", upscale: 6);
        }

        private static void GenerateHand(string fileName, Color hi, Color mid, Color cuff)
        {
            var c = new Phase7PixelArtCanvas(14, 14);
            c.FillCircle(7f, 7f, 3.8f, mid);
            c.FillCircle(6.5f, 7.6f, 2.4f, hi);
            c.FillRect(4, 3, 6, 2, cuff);
            c.SetPixel(6, 8, Color.Lerp(hi, Color.white, 0.35f));
            c.ApplyAutoOutline(Phase7PixelArtCanvas.DefaultOutline);
            c.SaveUpscaledPng($"{HeroesPartsFolder}/{fileName}.png", upscale: 6);
        }

        private static void GenerateCape(string fileName, Color hi, Color mid, Color dark, bool hasGoldTrim)
        {
            var c = new Phase7PixelArtCanvas(24, 26);
            for (int y = 4; y <= 23; y++)
            {
                float t = (23f - y) / 19f; // 0 at shoulders, 1 at bottom hem
                int halfW = Mathf.RoundToInt(Mathf.Lerp(6.5f, 10.2f, t));
                for (int dx = -halfW; dx <= halfW; dx++)
                {
                    // Gentle scalloped hem
                    if (y <= 6 && Mathf.Abs(dx) < 3) continue;
                    Color col = Mathf.Abs(dx) >= halfW - 1 ? dark : (dx < 0 ? hi : mid);
                    if (hasGoldTrim && (y == 5 || (y == 7 && Mathf.Abs(dx) < 3))) col = new Color(0.95f, 0.78f, 0.28f);
                    c.SetPixel(12 + dx, y, col);
                }
            }
            c.ApplyAutoOutline(Phase7PixelArtCanvas.DefaultOutline);
            c.SaveUpscaledPng($"{HeroesPartsFolder}/{fileName}.png", upscale: 6);
        }

        private static void SaveRawRgbaPng(string assetPath, int w, int h, Color[] pixels)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.SetPixels(pixels);
            tex.Apply(false, false);
            File.WriteAllBytes(assetPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }
    }
}
#endif

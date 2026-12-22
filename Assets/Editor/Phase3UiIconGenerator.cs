#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using HappyShoot.View.UI.Core;
using static HappyShoot.Editor.Phase3UiIconDrawPrimitives;

namespace HappyShoot.Editor
{
    /// <summary>
    /// Deterministic pure-C# 64x64 Fantasy UI Icon generator using anti-aliased SDF primitives.
    /// Outputs individual icon PNGs under Assets/Art/Packs/DefaultFantasy/UiIcons/
    /// and a packed 512x512 sprite sheet under Assets/Resources/Fonts/HappyShootIcons_Sheet.png.
    /// </summary>
    public static class Phase3UiIconGenerator
    {
        public const int IconSize = 64;
        public const int SheetCols = 8;
        public const int SheetRows = 8;
        public const int SheetSize = IconSize * SheetCols; // 512x512

        public const string IconsFolder = "Assets/Art/Packs/DefaultFantasy/UiIcons";
        public const string SheetPath = "Assets/Resources/Fonts/HappyShootIcons_Sheet.png";

        public struct CellInfo
        {
            public string Key;
            public int Index;
            public int Col;
            public int RowFromBottom; // Unity Texture2D / TMP GlyphRect Y originates from bottom
        }

        public static List<CellInfo> GenerateAllIcons()
        {
            Directory.CreateDirectory(IconsFolder);
            Directory.CreateDirectory(Path.GetDirectoryName(SheetPath) ?? "Assets/Resources/Fonts");

            var sheetTex = new Texture2D(SheetSize, SheetSize, TextureFormat.RGBA32, false);
            var clearPixels = new Color32[SheetSize * SheetSize];
            sheetTex.SetPixels32(clearPixels);

            var cells = new List<CellInfo>(UiIconRichText.AllIconKeys.Length);
            var iconBuf = new Color[IconSize * IconSize];

            for (int i = 0; i < UiIconRichText.AllIconKeys.Length && i < SheetCols * SheetRows; i++)
            {
                string key = UiIconRichText.AllIconKeys[i];
                Array.Clear(iconBuf, 0, iconBuf.Length);

                RenderIcon(key, iconBuf);

                var tex = new Texture2D(IconSize, IconSize, TextureFormat.RGBA32, false);
                tex.SetPixels(iconBuf);
                tex.Apply(false, false);

                string pngPath = $"{IconsFolder}/ui_{key}.png";
                File.WriteAllBytes(pngPath, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);

                int col = i % SheetCols;
                int rowFromTop = i / SheetCols;
                int rowFromBottom = (SheetRows - 1) - rowFromTop;

                for (int y = 0; y < IconSize; y++)
                {
                    int sy = rowFromBottom * IconSize + y;
                    for (int x = 0; x < IconSize; x++)
                    {
                        sheetTex.SetPixel(col * IconSize + x, sy, iconBuf[y * IconSize + x]);
                    }
                }

                cells.Add(new CellInfo
                {
                    Key = key,
                    Index = i,
                    Col = col,
                    RowFromBottom = rowFromBottom
                });
            }

            sheetTex.Apply(false, false);
            File.WriteAllBytes(SheetPath, sheetTex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(sheetTex);

            Debug.Log($"[Phase3UiIconGenerator] Generated {cells.Count} 64x64 UI icons & 512x512 TMP sprite sheet.");
            return cells;
        }

        private static void RenderIcon(string key, Color[] buf)
        {
            GetIconColors(key, out Color primary, out Color accent, out Color badgeBg);

            // Subtle dark fantasy coin/badge backing for clean readability over any UI background
            DrawDisc(buf, 32f, 32f, 29f, badgeBg, new Color(0.05f, 0.06f, 0.10f, 0.96f), 2.2f);
            DrawRing(buf, 32f, 32f, 26.5f, 1.5f, new Color(primary.r, primary.g, primary.b, 0.55f));

            switch (key)
            {
                case UiIconRichText.Wizard:
                    DrawTriangle(buf, 32f, 52f, 16f, 22f, 48f, 22f, primary, Color.black, 2f);
                    DrawRect(buf, 12f, 18f, 40f, 6f, accent, Color.black, 1.5f);
                    DrawStar(buf, 32f, 34f, 8f, 3.5f, 4, Color.white);
                    break;
                case UiIconRichText.Warrior:
                case UiIconRichText.Shield:
                    DrawShield(buf, primary, accent);
                    break;
                case UiIconRichText.Ranger:
                case UiIconRichText.Bow:
                    DrawBow(buf, primary, accent);
                    break;
                case UiIconRichText.Party:
                    DrawDisc(buf, 22f, 36f, 7f, accent, Color.black, 1.5f);
                    DrawDisc(buf, 42f, 36f, 7f, accent, Color.black, 1.5f);
                    DrawDisc(buf, 32f, 41f, 8.5f, primary, Color.black, 1.8f);
                    DrawRect(buf, 16f, 17f, 32f, 13f, primary, Color.black, 1.8f);
                    break;
                case UiIconRichText.Crown:
                    DrawRect(buf, 16f, 20f, 32f, 10f, primary, Color.black, 1.8f);
                    DrawTriangle(buf, 17f, 44f, 16f, 28f, 28f, 28f, primary, Color.black, 1.5f);
                    DrawTriangle(buf, 32f, 48f, 24f, 28f, 40f, 28f, accent, Color.black, 1.5f);
                    DrawTriangle(buf, 47f, 44f, 36f, 28f, 48f, 28f, primary, Color.black, 1.5f);
                    break;
                case UiIconRichText.Lock:
                    DrawRing(buf, 32f, 40f, 9f, 3.5f, accent);
                    DrawRect(buf, 19f, 17f, 26f, 21f, primary, Color.black, 2f);
                    DrawDisc(buf, 32f, 27f, 3.5f, new Color(0.1f, 0.1f, 0.14f), Color.clear, 0f);
                    break;
                case UiIconRichText.Unlock:
                    DrawRing(buf, 36f, 42f, 9f, 3.2f, accent);
                    DrawRect(buf, 19f, 17f, 26f, 21f, primary, Color.black, 2f);
                    break;
                case UiIconRichText.Fire:
                    DrawFlame(buf, primary, accent);
                    break;
                case UiIconRichText.Ice:
                    DrawSnowflake(buf, primary, accent);
                    break;
                case UiIconRichText.Lightning:
                    DrawBolt(buf, primary, accent);
                    break;
                case UiIconRichText.Sword:
                    DrawLine(buf, 18f, 18f, 47f, 47f, 4.5f, primary);
                    DrawLine(buf, 22f, 34f, 34f, 22f, 4f, accent);
                    DrawDisc(buf, 17f, 17f, 4f, accent, Color.black, 1.2f);
                    break;
                case UiIconRichText.Crit:
                    DrawRing(buf, 32f, 32f, 16f, 3f, primary);
                    DrawLine(buf, 12f, 32f, 52f, 32f, 2.5f, accent);
                    DrawLine(buf, 32f, 12f, 32f, 52f, 2.5f, accent);
                    DrawDisc(buf, 32f, 32f, 5f, primary, Color.black, 1f);
                    break;
                case UiIconRichText.Explosion:
                    DrawStar(buf, 32f, 32f, 21f, 10f, 8, primary);
                    DrawStar(buf, 32f, 32f, 12f, 6f, 8, accent);
                    break;
                case UiIconRichText.Skull:
                    DrawDisc(buf, 32f, 36f, 13f, primary, Color.black, 2f);
                    DrawRect(buf, 24f, 17f, 16f, 11f, primary, Color.black, 1.8f);
                    DrawDisc(buf, 27f, 36f, 3.4f, new Color(0.08f, 0.04f, 0.08f), Color.clear, 0f);
                    DrawDisc(buf, 37f, 36f, 3.4f, new Color(0.08f, 0.04f, 0.08f), Color.clear, 0f);
                    break;
                case UiIconRichText.Magnet:
                    DrawRing(buf, 32f, 35f, 13f, 5f, primary);
                    DrawRect(buf, 17f, 18f, 8f, 16f, primary, Color.black, 1.2f);
                    DrawRect(buf, 39f, 18f, 8f, 16f, primary, Color.black, 1.2f);
                    DrawRect(buf, 17f, 17f, 8f, 6f, accent, Color.black, 1f);
                    DrawRect(buf, 39f, 17f, 8f, 6f, accent, Color.black, 1f);
                    break;
                case UiIconRichText.Dash:
                    DrawLine(buf, 14f, 40f, 36f, 40f, 3.5f, accent);
                    DrawLine(buf, 12f, 32f, 42f, 32f, 4f, primary);
                    DrawLine(buf, 16f, 24f, 36f, 24f, 3.5f, accent);
                    DrawTriangle(buf, 52f, 32f, 36f, 44f, 36f, 20f, primary, Color.black, 1.5f);
                    break;
                case UiIconRichText.Gold:
                    DrawDisc(buf, 32f, 32f, 17f, primary, Color.black, 2.2f);
                    DrawRing(buf, 32f, 32f, 12f, 2f, accent);
                    DrawDiamond(buf, 32f, 32f, 6f, 8f, accent);
                    break;
                case UiIconRichText.Ruby:
                case UiIconRichText.Emerald:
                case UiIconRichText.Amethyst:
                case UiIconRichText.Gem:
                    DrawDiamond(buf, 32f, 32f, 17f, 20f, primary);
                    DrawDiamond(buf, 32f, 34f, 9f, 11f, accent);
                    break;
                case UiIconRichText.Chest:
                    DrawRect(buf, 15f, 18f, 34f, 24f, primary, Color.black, 2f);
                    DrawRect(buf, 15f, 31f, 34f, 5f, accent, Color.black, 1.2f);
                    DrawRect(buf, 28f, 27f, 8f, 10f, accent, Color.black, 1.2f);
                    break;
                case UiIconRichText.Star:
                    DrawStar(buf, 32f, 32f, 20f, 8.5f, 5, primary);
                    DrawStar(buf, 32f, 32f, 10f, 4.5f, 5, accent);
                    break;
                case UiIconRichText.Trophy:
                    DrawRect(buf, 22f, 15f, 20f, 6f, accent, Color.black, 1.5f);
                    DrawRect(buf, 29f, 20f, 6f, 10f, primary, Color.black, 1.5f);
                    DrawDisc(buf, 32f, 38f, 13f, primary, Color.black, 2f);
                    DrawStar(buf, 32f, 38f, 7f, 3.5f, 5, accent);
                    break;
                case UiIconRichText.Reroll:
                    DrawRect(buf, 17f, 17f, 30f, 30f, primary, Color.black, 2f);
                    DrawDisc(buf, 24f, 24f, 3f, Color.black, Color.clear, 0f);
                    DrawDisc(buf, 40f, 24f, 3f, Color.black, Color.clear, 0f);
                    DrawDisc(buf, 32f, 32f, 3f, accent, Color.clear, 0f);
                    DrawDisc(buf, 24f, 40f, 3f, Color.black, Color.clear, 0f);
                    DrawDisc(buf, 40f, 40f, 3f, Color.black, Color.clear, 0f);
                    break;
                case UiIconRichText.Settings:
                    DrawStar(buf, 32f, 32f, 19f, 13f, 8, primary);
                    DrawDisc(buf, 32f, 32f, 7f, badgeBg, Color.black, 1.5f);
                    break;
                case UiIconRichText.Play:
                    DrawTriangle(buf, 48f, 32f, 22f, 48f, 22f, 16f, primary, Color.black, 2f);
                    break;
                case UiIconRichText.Pause:
                    DrawRect(buf, 20f, 17f, 9f, 30f, primary, Color.black, 1.8f);
                    DrawRect(buf, 35f, 17f, 9f, 30f, primary, Color.black, 1.8f);
                    break;
                case UiIconRichText.Restart:
                    DrawRing(buf, 32f, 32f, 14f, 4f, primary);
                    DrawTriangle(buf, 49f, 36f, 38f, 45f, 41f, 31f, accent, Color.black, 1.2f);
                    break;
                case UiIconRichText.Exit:
                    DrawRect(buf, 17f, 16f, 20f, 32f, primary, Color.black, 2f);
                    DrawLine(buf, 30f, 32f, 48f, 32f, 4f, accent);
                    DrawTriangle(buf, 52f, 32f, 42f, 40f, 42f, 24f, accent, Color.black, 1.2f);
                    break;
                case UiIconRichText.Save:
                    DrawRect(buf, 16f, 16f, 32f, 32f, primary, Color.black, 2f);
                    DrawRect(buf, 22f, 34f, 20f, 12f, accent, Color.black, 1.2f);
                    DrawRect(buf, 22f, 18f, 20f, 11f, Color.white, Color.black, 1.2f);
                    break;
                case UiIconRichText.SoundOn:
                    DrawRect(buf, 15f, 25f, 10f, 14f, primary, Color.black, 1.5f);
                    DrawTriangle(buf, 34f, 46f, 22f, 32f, 34f, 18f, primary, Color.black, 1.5f);
                    DrawRing(buf, 38f, 32f, 8f, 2.5f, accent);
                    break;
                case UiIconRichText.SoundOff:
                    DrawRect(buf, 15f, 25f, 10f, 14f, primary, Color.black, 1.5f);
                    DrawTriangle(buf, 34f, 46f, 22f, 32f, 34f, 18f, primary, Color.black, 1.5f);
                    DrawLine(buf, 36f, 22f, 50f, 42f, 3.5f, accent);
                    DrawLine(buf, 36f, 42f, 50f, 22f, 3.5f, accent);
                    break;
                case UiIconRichText.Music:
                    DrawDisc(buf, 22f, 21f, 6f, primary, Color.black, 1.5f);
                    DrawDisc(buf, 40f, 24f, 6f, primary, Color.black, 1.5f);
                    DrawLine(buf, 26f, 23f, 26f, 45f, 3.5f, accent);
                    DrawLine(buf, 44f, 26f, 44f, 47f, 3.5f, accent);
                    DrawLine(buf, 26f, 45f, 44f, 47f, 4.5f, primary);
                    break;
                case UiIconRichText.Display:
                    DrawRect(buf, 14f, 22f, 36f, 24f, primary, Color.black, 2f);
                    DrawRect(buf, 18f, 26f, 28f, 16f, accent, Color.clear, 0f);
                    DrawRect(buf, 26f, 15f, 12f, 6f, primary, Color.black, 1.5f);
                    break;
                case UiIconRichText.Gamepad:
                    DrawRect(buf, 14f, 22f, 36f, 20f, primary, Color.black, 2f);
                    DrawLine(buf, 20f, 32f, 28f, 32f, 3f, Color.white);
                    DrawLine(buf, 24f, 28f, 24f, 36f, 3f, Color.white);
                    DrawDisc(buf, 40f, 35f, 3f, accent, Color.clear, 0f);
                    DrawDisc(buf, 45f, 30f, 3f, accent, Color.clear, 0f);
                    break;
                case UiIconRichText.Bastion:
                    DrawRect(buf, 17f, 16f, 30f, 26f, primary, Color.black, 2f);
                    DrawRect(buf, 16f, 40f, 8f, 8f, accent, Color.black, 1.2f);
                    DrawRect(buf, 28f, 40f, 8f, 8f, accent, Color.black, 1.2f);
                    DrawRect(buf, 40f, 40f, 8f, 8f, accent, Color.black, 1.2f);
                    DrawRect(buf, 27f, 16f, 10f, 14f, badgeBg, Color.black, 1.2f);
                    break;
                case UiIconRichText.Carriage:
                    DrawRect(buf, 14f, 26f, 36f, 18f, primary, Color.black, 2f);
                    DrawDisc(buf, 22f, 21f, 6f, accent, Color.black, 1.8f);
                    DrawDisc(buf, 42f, 21f, 6f, accent, Color.black, 1.8f);
                    break;
                case UiIconRichText.Portal:
                    DrawRing(buf, 32f, 32f, 18f, 4.5f, primary);
                    DrawRing(buf, 32f, 32f, 11f, 3.5f, accent);
                    DrawDisc(buf, 32f, 32f, 5f, Color.white, Color.clear, 0f);
                    break;
                case UiIconRichText.Forge:
                    DrawRect(buf, 15f, 22f, 34f, 12f, primary, Color.black, 2f);
                    DrawRect(buf, 23f, 16f, 18f, 8f, primary, Color.black, 1.5f);
                    DrawLine(buf, 24f, 38f, 44f, 48f, 4f, accent);
                    DrawRect(buf, 36f, 42f, 12f, 8f, accent, Color.black, 1.2f);
                    break;
                case UiIconRichText.Shop:
                    DrawTriangle(buf, 32f, 50f, 14f, 38f, 50f, 38f, accent, Color.black, 1.8f);
                    DrawRect(buf, 18f, 18f, 6f, 20f, primary, Color.black, 1.2f);
                    DrawRect(buf, 29f, 18f, 6f, 20f, primary, Color.black, 1.2f);
                    DrawRect(buf, 40f, 18f, 6f, 20f, primary, Color.black, 1.2f);
                    DrawRect(buf, 14f, 15f, 36f, 5f, accent, Color.black, 1.2f);
                    break;
                case UiIconRichText.Check:
                    DrawLine(buf, 18f, 31f, 28f, 21f, 5f, primary);
                    DrawLine(buf, 28f, 21f, 47f, 43f, 5f, primary);
                    break;
                case UiIconRichText.Cross:
                    DrawLine(buf, 19f, 19f, 45f, 45f, 5f, primary);
                    DrawLine(buf, 19f, 45f, 45f, 19f, 5f, primary);
                    break;
                case UiIconRichText.Info:
                    DrawDisc(buf, 32f, 44f, 4.5f, accent, Color.black, 1.2f);
                    DrawRect(buf, 28f, 17f, 8f, 20f, primary, Color.black, 1.5f);
                    break;
                case UiIconRichText.Warning:
                    DrawTriangle(buf, 32f, 50f, 14f, 17f, 50f, 17f, primary, Color.black, 2f);
                    DrawRect(buf, 30f, 27f, 4f, 13f, Color.black, Color.clear, 0f);
                    DrawDisc(buf, 32f, 22f, 2.5f, Color.black, Color.clear, 0f);
                    break;
                case UiIconRichText.Heart:
                    DrawHeart(buf, primary, false);
                    break;
                case UiIconRichText.HeartBroken:
                    DrawHeart(buf, primary, true);
                    break;
                case UiIconRichText.Timer:
                    DrawRing(buf, 32f, 31f, 16f, 3.5f, primary);
                    DrawLine(buf, 32f, 31f, 32f, 42f, 3f, accent);
                    DrawLine(buf, 32f, 31f, 41f, 31f, 3f, accent);
                    DrawRect(buf, 27f, 48f, 10f, 4f, primary, Color.black, 1f);
                    break;
                case UiIconRichText.Exchange:
                    DrawLine(buf, 16f, 38f, 44f, 38f, 3.5f, primary);
                    DrawTriangle(buf, 50f, 38f, 40f, 45f, 40f, 31f, primary, Color.black, 1f);
                    DrawLine(buf, 20f, 26f, 48f, 26f, 3.5f, accent);
                    DrawTriangle(buf, 14f, 26f, 24f, 33f, 24f, 19f, accent, Color.black, 1f);
                    break;
                case UiIconRichText.Shake:
                    DrawRect(buf, 24f, 17f, 16f, 30f, primary, Color.black, 2f);
                    DrawLine(buf, 15f, 24f, 19f, 32f, 3f, accent);
                    DrawLine(buf, 19f, 32f, 15f, 40f, 3f, accent);
                    DrawLine(buf, 49f, 24f, 45f, 32f, 3f, accent);
                    DrawLine(buf, 45f, 32f, 49f, 40f, 3f, accent);
                    break;
                default:
                    DrawStar(buf, 32f, 32f, 16f, 8f, 5, primary);
                    break;
            }
        }

        private static void GetIconColors(string key, out Color primary, out Color accent, out Color bg)
        {
            bg = new Color(0.09f, 0.11f, 0.17f, 0.94f);
            switch (key)
            {
                case UiIconRichText.Wizard: primary = new Color(0.62f, 0.36f, 0.98f); accent = new Color(1f, 0.86f, 0.35f); break;
                case UiIconRichText.Warrior: primary = new Color(0.95f, 0.56f, 0.22f); accent = new Color(1f, 0.88f, 0.55f); break;
                case UiIconRichText.Ranger: primary = new Color(0.24f, 0.86f, 0.55f); accent = new Color(0.85f, 1f, 0.65f); break;
                case UiIconRichText.Fire: primary = new Color(1.0f, 0.42f, 0.14f); accent = new Color(1.0f, 0.90f, 0.28f); break;
                case UiIconRichText.Ice: primary = new Color(0.35f, 0.86f, 1.0f); accent = Color.white; break;
                case UiIconRichText.Lightning: primary = new Color(1.0f, 0.92f, 0.25f); accent = new Color(0.55f, 0.95f, 1.0f); break;
                case UiIconRichText.Ruby: primary = new Color(0.96f, 0.22f, 0.34f); accent = new Color(1.0f, 0.68f, 0.74f); break;
                case UiIconRichText.Emerald: primary = new Color(0.20f, 0.88f, 0.45f); accent = new Color(0.70f, 1.0f, 0.80f); break;
                case UiIconRichText.Amethyst: primary = new Color(0.74f, 0.34f, 0.98f); accent = new Color(0.92f, 0.72f, 1.0f); break;
                case UiIconRichText.Gold:
                case UiIconRichText.Crown:
                case UiIconRichText.Trophy:
                case UiIconRichText.Star:
                case UiIconRichText.Chest: primary = new Color(1.0f, 0.82f, 0.22f); accent = new Color(1.0f, 0.96f, 0.72f); break;
                case UiIconRichText.Heart: primary = new Color(0.96f, 0.22f, 0.30f); accent = new Color(1f, 0.65f, 0.70f); break;
                case UiIconRichText.HeartBroken: primary = new Color(0.55f, 0.22f, 0.26f); accent = new Color(0.8f, 0.4f, 0.4f); break;
                case UiIconRichText.Check:
                case UiIconRichText.Play:
                case UiIconRichText.Save: primary = new Color(0.28f, 0.90f, 0.48f); accent = new Color(0.82f, 1.0f, 0.88f); break;
                case UiIconRichText.Cross:
                case UiIconRichText.Exit:
                case UiIconRichText.SoundOff: primary = new Color(0.95f, 0.28f, 0.30f); accent = new Color(1f, 0.65f, 0.65f); break;
                case UiIconRichText.Warning: primary = new Color(1.0f, 0.76f, 0.18f); accent = Color.black; break;
                case UiIconRichText.Portal:
                case UiIconRichText.Gem: primary = new Color(0.32f, 0.88f, 1.0f); accent = new Color(0.75f, 0.45f, 1.0f); break;
                case UiIconRichText.Skull: primary = new Color(0.92f, 0.92f, 0.96f); accent = new Color(1.0f, 0.35f, 0.35f); break;
                case UiIconRichText.Lock: primary = new Color(0.65f, 0.68f, 0.74f); accent = new Color(0.88f, 0.90f, 0.95f); break;
                default: primary = new Color(0.42f, 0.80f, 1.0f); accent = new Color(1.0f, 0.88f, 0.45f); break;
            }
        }
    }
}
#endif

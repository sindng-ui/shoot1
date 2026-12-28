using UnityEngine;
using HappyShoot.Domain.Events;
using HappyShoot.View.Assets;

namespace HappyShoot.View.World
{
    /// <summary>
    /// Static zero-GC procedural pixel-art sprite cache for the 4 tactical Field Objects.
    /// </summary>
    public static class FieldObjectSpriteHelper
    {
        private static Sprite _barrelSprite;
        private static Sprite _shrineSprite;
        private static Sprite _pylonSprite;
        private static Sprite _obeliskSprite;
        private static Sprite _lightningRodSprite;
        private static Sprite _repairKitSprite;
        private static Sprite _coolingCrystalSprite;
        private static Sprite _stabilizerSprite;

        public static Sprite GetSprite(FieldObjectType type)
        {
            var custom = BattleVfxArtCatalog.TryGetFieldObject(type);
            if (custom != null) return custom;

            return type switch
            {
                FieldObjectType.ExplosiveBarrel => _barrelSprite ??= CreateBarrelSprite(),
                FieldObjectType.HealingShrine => _shrineSprite ??= CreateShrineSprite(),
                FieldObjectType.PowerPylon => _pylonSprite ??= CreatePylonSprite(),
                FieldObjectType.GoldMagnetObelisk => _obeliskSprite ??= CreateObeliskSprite(),
                FieldObjectType.AncientLightningRod => _lightningRodSprite ??= CreateTintedBeaconSprite(new Color(0.25f, 0.85f, 1.0f), new Color(1.0f, 0.95f, 0.35f)),
                FieldObjectType.CoreRepairKit => _repairKitSprite ??= CreateTintedBeaconSprite(new Color(0.20f, 0.88f, 0.56f), new Color(1.0f, 0.92f, 0.42f)),
                FieldObjectType.CoolingCrystal => _coolingCrystalSprite ??= CreateTintedBeaconSprite(new Color(0.32f, 0.86f, 1.0f), new Color(0.84f, 0.98f, 1.0f)),
                FieldObjectType.DimensionalStabilizer => _stabilizerSprite ??= CreateTintedBeaconSprite(new Color(0.64f, 0.36f, 1.0f), new Color(0.42f, 0.96f, 1.0f)),
                _ => _barrelSprite ??= CreateBarrelSprite()
            };
        }

        public static Color GetAccentColor(FieldObjectType type) => type switch
        {
            FieldObjectType.ExplosiveBarrel => new Color(1.0f, 0.32f, 0.16f, 0.90f),
            FieldObjectType.HealingShrine => new Color(0.28f, 0.95f, 0.48f, 0.90f),
            FieldObjectType.PowerPylon => new Color(0.82f, 0.42f, 1.0f, 0.90f),
            FieldObjectType.GoldMagnetObelisk => new Color(1.0f, 0.85f, 0.22f, 0.90f),
            FieldObjectType.AncientLightningRod => new Color(0.32f, 0.90f, 1.0f, 0.92f),
            FieldObjectType.CoreRepairKit => new Color(0.24f, 0.96f, 0.62f, 0.92f),
            FieldObjectType.CoolingCrystal => new Color(0.45f, 0.92f, 1.0f, 0.92f),
            FieldObjectType.DimensionalStabilizer => new Color(0.72f, 0.45f, 1.0f, 0.92f),
            _ => Color.white
        };

        private static Sprite CreateBarrelSprite()
        {
            const int s = 16;
            var tex = NewTex(s);
            Color outline = new Color(0.14f, 0.05f, 0.04f, 1f);
            Color redBody = new Color(0.78f, 0.18f, 0.12f, 1f);
            Color hiRed = new Color(0.96f, 0.35f, 0.20f, 1f);
            Color band = new Color(0.28f, 0.30f, 0.36f, 1f);
            Color spark = new Color(1.0f, 0.92f, 0.30f, 1f);

            for (int y = 2; y <= 13; y++)
            {
                for (int x = 3; x <= 12; x++)
                {
                    bool edge = x == 3 || x == 12 || y == 2 || y == 13;
                    if (edge) tex.SetPixel(x, y, outline);
                    else if (y == 5 || y == 10) tex.SetPixel(x, y, band);
                    else tex.SetPixel(x, y, x <= 6 ? hiRed : redBody);
                }
            }
            // Warning diamond & fuse
            tex.SetPixel(7, 7, spark); tex.SetPixel(8, 7, spark);
            tex.SetPixel(7, 8, spark); tex.SetPixel(8, 8, spark);
            tex.SetPixel(8, 14, band); tex.SetPixel(9, 15, spark);
            return Finalize(tex, s);
        }

        private static Sprite CreateShrineSprite()
        {
            const int s = 16;
            var tex = NewTex(s);
            Color stone = new Color(0.76f, 0.84f, 0.80f, 1f);
            Color darkStone = new Color(0.36f, 0.46f, 0.44f, 1f);
            Color glow = new Color(0.24f, 0.98f, 0.56f, 1f);
            Color core = new Color(0.80f, 1.0f, 0.88f, 1f);

            // Pedestal
            for (int y = 1; y <= 4; y++)
                for (int x = 3; x <= 12; x++)
                    tex.SetPixel(x, y, y == 4 ? stone : darkStone);
            // Arch pillars
            for (int y = 5; y <= 13; y++)
            {
                tex.SetPixel(4, y, stone); tex.SetPixel(5, y, darkStone);
                tex.SetPixel(10, y, darkStone); tex.SetPixel(11, y, stone);
            }
            // Top beam
            for (int x = 3; x <= 12; x++) { tex.SetPixel(x, 13, stone); tex.SetPixel(x, 14, darkStone); }
            // Floating healing cross/orb
            for (int y = 7; y <= 11; y++) tex.SetPixel(7, y, glow);
            for (int y = 7; y <= 11; y++) tex.SetPixel(8, y, glow);
            for (int x = 6; x <= 9; x++) { tex.SetPixel(x, 9, core); }
            return Finalize(tex, s);
        }

        private static Sprite CreatePylonSprite()
        {
            const int s = 16;
            var tex = NewTex(s);
            Color baseCol = new Color(0.26f, 0.22f, 0.36f, 1f);
            Color violet = new Color(0.68f, 0.30f, 0.98f, 1f);
            Color bright = new Color(0.92f, 0.72f, 1.0f, 1f);

            for (int y = 1; y <= 3; y++)
                for (int x = 4; x <= 11; x++)
                    tex.SetPixel(x, y, baseCol);

            for (int y = 4; y <= 14; y++)
            {
                int halfW = y < 9 ? 3 : (15 - y) / 2;
                for (int x = 8 - halfW; x <= 7 + halfW; x++)
                {
                    if (x >= 0 && x < s)
                        tex.SetPixel(x, y, (x == 7 || x == 8) ? bright : violet);
                }
            }
            return Finalize(tex, s);
        }

        private static Sprite CreateObeliskSprite()
        {
            const int s = 16;
            var tex = NewTex(s);
            Color bronze = new Color(0.45f, 0.32f, 0.12f, 1f);
            Color gold = new Color(0.98f, 0.80f, 0.20f, 1f);
            Color shine = new Color(1.0f, 0.97f, 0.65f, 1f);

            for (int y = 1; y <= 3; y++)
                for (int x = 3; x <= 12; x++)
                    tex.SetPixel(x, y, bronze);

            for (int y = 4; y <= 13; y++)
            {
                for (int x = 5; x <= 10; x++)
                {
                    tex.SetPixel(x, y, (x == 6 || x == 7) ? shine : gold);
                }
            }
            for (int x = 6; x <= 9; x++) tex.SetPixel(x, 14, shine);
            tex.SetPixel(7, 15, shine); tex.SetPixel(8, 15, shine);
            return Finalize(tex, s);
        }

        private static Sprite CreateTintedBeaconSprite(Color primary, Color core)
        {
            const int s = 16;
            var tex = NewTex(s);
            Color baseCol = new Color(0.22f, 0.24f, 0.32f, 1f);
            for (int y = 1; y <= 3; y++)
                for (int x = 3; x <= 12; x++)
                    tex.SetPixel(x, y, baseCol);
            for (int y = 4; y <= 14; y++)
            {
                int hw = y < 10 ? 3 : (15 - y) / 2;
                for (int x = 8 - hw; x <= 7 + hw; x++)
                    if (x >= 0 && x < s)
                        tex.SetPixel(x, y, (x == 7 || x == 8) ? core : primary);
            }
            return Finalize(tex, s);
        }

        private static Texture2D NewTex(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var clear = new Color[size * size];
            tex.SetPixels(clear);
            return tex;
        }

        private static Sprite Finalize(Texture2D tex, int size)
        {
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.25f), size);
        }
    }
}

using UnityEngine;

namespace HappyShoot.View.Effects
{
    /// <summary>
    /// Static GPU-only (Apply(false, true)) procedural crisp VFX sprite factory for the 3 Elemental Reactions:
    /// - Melt (Fire+Ice): Steam burst ring &amp; rising steam puffs
    /// - Overload (Fire+Lightning): Jagged 8-point explosion starburst &amp; blast sparks
    /// - Superconduct (Ice+Lightning): 6-point crystalline frost nova star &amp; electric arc bolts
    /// </summary>
    public static class ElementalReactionSpriteFactory
    {
        private static Sprite _meltRing;
        private static Sprite _steamPuff;
        private static Sprite _overloadStar;
        private static Sprite _sparkShard;
        private static Sprite _superconductCrystal;
        private static Sprite _arcShard;

        public static Sprite GetMeltRingSprite() => _meltRing ??= BuildMeltRing();
        public static Sprite GetSteamPuffSprite() => _steamPuff ??= BuildSteamPuff();
        public static Sprite GetOverloadStarSprite() => _overloadStar ??= BuildOverloadStar();
        public static Sprite GetSparkShardSprite() => _sparkShard ??= BuildSparkShard();
        public static Sprite GetSuperconductCrystalSprite() => _superconductCrystal ??= BuildSuperconductCrystal();
        public static Sprite GetArcShardSprite() => _arcShard ??= BuildArcShard();

        private static Sprite BuildMeltRing()
        {
            const int s = 64;
            return Build(s, s, FilterMode.Bilinear, 64f, (x, y, cx, cy) =>
            {
                float dx = (x - cx) / cx;
                float dy = (y - cy) / cy;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float ang = Mathf.Atan2(dy, dx);
                float wave = 0.80f + 0.08f * Mathf.Sin(ang * 6f);
                float band = 1f - Mathf.Clamp01(Mathf.Abs(r - wave) / 0.18f);
                float innerMist = r < wave ? (1f - r / wave) * 0.25f : 0f;
                float a = Mathf.Clamp01(band * band * 0.92f + innerMist);
                return new Color(1f, 0.96f, 0.88f, a);
            });
        }

        private static Sprite BuildSteamPuff()
        {
            const int s = 24;
            return Build(s, s, FilterMode.Bilinear, 24f, (x, y, cx, cy) =>
            {
                float d1 = Vector2.Distance(new Vector2(x, y), new Vector2(cx - 3f, cy - 1f)) / 7.5f;
                float d2 = Vector2.Distance(new Vector2(x, y), new Vector2(cx + 3f, cy - 1f)) / 7.0f;
                float d3 = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy + 2.5f)) / 7.5f;
                float d = Mathf.Min(d1, Mathf.Min(d2, d3));
                float a = Mathf.Clamp01(1f - d);
                return new Color(1f, 1f, 1f, a * a * 0.92f);
            });
        }

        private static Sprite BuildOverloadStar()
        {
            const int s = 64;
            return Build(s, s, FilterMode.Point, 64f, (x, y, cx, cy) =>
            {
                float dx = (x - cx) / cx;
                float dy = (y - cy) / cy;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float ang = Mathf.Atan2(dy, dx);
                float spike = 0.56f + 0.36f * Mathf.Pow(Mathf.Abs(Mathf.Cos(ang * 4f)), 2.2f);
                if (r > spike) return Color.clear;
                float edge = r > spike - 0.15f ? 1.0f : 0.42f;
                return new Color(1f, 0.96f, 0.82f, edge);
            });
        }

        private static Sprite BuildSparkShard()
        {
            const int s = 20;
            return Build(s, s, FilterMode.Point, 20f, (x, y, cx, cy) =>
            {
                float nx = Mathf.Abs(x - cx) / 8.5f;
                float ny = Mathf.Abs(y - cy) / 3.4f;
                return (nx + ny <= 1.0f) ? Color.white : Color.clear;
            });
        }

        private static Sprite BuildSuperconductCrystal()
        {
            const int s = 64;
            return Build(s, s, FilterMode.Point, 64f, (x, y, cx, cy) =>
            {
                float dx = (x - cx) / cx;
                float dy = (y - cy) / cy;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float ang = Mathf.Atan2(dy, dx);
                float hexRay = Mathf.Pow(Mathf.Abs(Mathf.Cos(ang * 3f)), 5f);
                float radiusLimit = 0.44f + 0.52f * hexRay;
                bool ring = Mathf.Abs(r - 0.62f) < 0.055f;
                if (ring) return new Color(0.88f, 0.98f, 1f, 0.95f);
                if (r <= radiusLimit && r >= 0.14f) return new Color(0.92f, 0.98f, 1f, 0.88f);
                return Color.clear;
            });
        }

        private static Sprite BuildArcShard()
        {
            const int s = 24;
            return Build(s, s, FilterMode.Point, 24f, (x, y, cx, cy) =>
            {
                float targetX = cx + ((y < cy) ? (y - cy) * 0.45f - 2f : (y - cy) * 0.45f + 2f);
                if (Mathf.Abs(x - targetX) <= 1.6f && y >= 2 && y <= s - 3)
                {
                    return Color.white;
                }
                return Color.clear;
            });
        }

        private static Sprite Build(int w, int h, FilterMode filter, float ppu, System.Func<int, int, float, float, Color> fn)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = filter,
                wrapMode = TextureWrapMode.Clamp
            };
            float cx = (w - 1) * 0.5f;
            float cy = (h - 1) * 0.5f;
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = fn(x, y, cx, cy);
            tex.SetPixels(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), ppu);
        }
    }
}

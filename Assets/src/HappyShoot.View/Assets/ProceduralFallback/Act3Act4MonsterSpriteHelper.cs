using UnityEngine;
using HappyShoot.Domain.Entities;
using HappyShoot.View.Assets;

namespace HappyShoot.View.Monsters
{
    /// <summary>
    /// Static zero-GC procedural pixel-art sprite cache for Act 3 (Volcanic Caldera) & Act 4 (Void Citadel)
    /// monsters and final bosses (8 archetypes).
    /// </summary>
    public static class Act3Act4MonsterSpriteHelper
    {
        private static Sprite _magmaSlime;
        private static Sprite _obsidianGolem;
        private static Sprite _cinderWyvern;
        private static Sprite _bossIgnis;
        private static Sprite _voidStalker;
        private static Sprite _riftWeaver;
        private static Sprite _abyssalKnight;
        private static Sprite _bossOblivion;

        public static Sprite GetSprite(MonsterType type)
        {
            var custom = BattleVfxArtCatalog.TryGetAct34Monster(type);
            if (custom != null) return custom;
            return GetProceduralFallback(type);
        }

        internal static Sprite GetProceduralFallback(MonsterType type)
        {
            return type switch
            {
                MonsterType.MagmaSlime => _magmaSlime ??= CreateMagmaSlime(),
                MonsterType.ObsidianGolem => _obsidianGolem ??= CreateObsidianGolem(),
                MonsterType.CinderWyvern => _cinderWyvern ??= CreateCinderWyvern(),
                MonsterType.BossIgnisLord => _bossIgnis ??= CreateBossIgnis(),
                MonsterType.VoidStalker => _voidStalker ??= CreateVoidStalker(),
                MonsterType.RiftWeaver => _riftWeaver ??= CreateRiftWeaver(),
                MonsterType.AbyssalKnight => _abyssalKnight ??= CreateAbyssalKnight(),
                MonsterType.BossOblivionEmperor => _bossOblivion ??= CreateBossOblivion(),
                _ => _magmaSlime ??= CreateMagmaSlime()
            };
        }

        private static Sprite CreateMagmaSlime()
        {
            return BuildBlob(16,
                outer: new Color(0.32f, 0.08f, 0.04f, 1f),
                body: new Color(0.95f, 0.34f, 0.08f, 1f),
                core: new Color(1.0f, 0.86f, 0.24f, 1f),
                eye: new Color(1.0f, 1.0f, 0.78f, 1f));
        }

        private static Sprite CreateObsidianGolem()
        {
            return BuildColossus(20,
                armor: new Color(0.14f, 0.12f, 0.18f, 1f),
                trim: new Color(0.30f, 0.24f, 0.34f, 1f),
                glow: new Color(1.0f, 0.42f, 0.10f, 1f));
        }

        private static Sprite CreateCinderWyvern()
        {
            return BuildFlyer(18,
                wing: new Color(0.62f, 0.16f, 0.08f, 1f),
                body: new Color(0.95f, 0.45f, 0.12f, 1f),
                eye: new Color(1.0f, 0.96f, 0.45f, 1f));
        }

        private static Sprite CreateBossIgnis()
        {
            return BuildBossCrown(28,
                armor: new Color(0.26f, 0.06f, 0.05f, 1f),
                flame: new Color(1.0f, 0.40f, 0.08f, 1f),
                core: new Color(1.0f, 0.92f, 0.32f, 1f));
        }

        private static Sprite CreateVoidStalker()
        {
            return BuildFlyer(16,
                wing: new Color(0.24f, 0.08f, 0.44f, 1f),
                body: new Color(0.56f, 0.20f, 0.88f, 1f),
                eye: new Color(0.40f, 0.95f, 1.0f, 1f));
        }

        private static Sprite CreateRiftWeaver()
        {
            return BuildBlob(18,
                outer: new Color(0.16f, 0.06f, 0.30f, 1f),
                body: new Color(0.42f, 0.16f, 0.76f, 1f),
                core: new Color(0.75f, 0.45f, 1.0f, 1f),
                eye: new Color(0.35f, 0.98f, 1.0f, 1f));
        }

        private static Sprite CreateAbyssalKnight()
        {
            return BuildColossus(20,
                armor: new Color(0.12f, 0.08f, 0.24f, 1f),
                trim: new Color(0.38f, 0.22f, 0.66f, 1f),
                glow: new Color(0.36f, 0.92f, 1.0f, 1f));
        }

        private static Sprite CreateBossOblivion()
        {
            return BuildBossCrown(28,
                armor: new Color(0.10f, 0.04f, 0.22f, 1f),
                flame: new Color(0.62f, 0.20f, 0.98f, 1f),
                core: new Color(0.40f, 0.96f, 1.0f, 1f));
        }

        private static Sprite BuildBlob(int s, Color outer, Color body, Color core, Color eye)
        {
            var tex = NewTex(s);
            float cx = (s - 1) * 0.5f;
            float cy = s * 0.45f;
            float rx = s * 0.40f;
            float ry = s * 0.34f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float nx = (x - cx) / rx;
                    float ny = (y - cy) / ry;
                    float d = nx * nx + ny * ny;
                    if (d <= 1.0f)
                        tex.SetPixel(x, y, d > 0.72f ? outer : (d < 0.25f ? core : body));
                }
            }
            int ey = (int)(s * 0.52f);
            tex.SetPixel(s / 2 - 2, ey, eye);
            tex.SetPixel(s / 2 + 2, ey, eye);
            return Finalize(tex, s);
        }

        private static Sprite BuildColossus(int s, Color armor, Color trim, Color glow)
        {
            var tex = NewTex(s);
            for (int y = 2; y < s - 2; y++)
            {
                for (int x = 3; x < s - 3; x++)
                {
                    bool border = x == 3 || x == s - 4 || y == 2 || y == s - 3;
                    tex.SetPixel(x, y, border ? trim : armor);
                }
            }
            // Glowing chest runes & visor
            for (int x = s / 2 - 3; x <= s / 2 + 3; x++) tex.SetPixel(x, s - 6, glow);
            for (int y = 6; y <= 11; y++) { tex.SetPixel(s / 2, y, glow); tex.SetPixel(s / 2 - 1, y, glow); }
            return Finalize(tex, s);
        }

        private static Sprite BuildFlyer(int s, Color wing, Color body, Color eye)
        {
            var tex = NewTex(s);
            int mid = s / 2;
            for (int y = 3; y < s - 3; y++)
            {
                for (int x = 1; x < s - 1; x++)
                {
                    int dx = Mathf.Abs(x - mid);
                    int dy = Mathf.Abs(y - mid);
                    if (dx <= 2 && dy <= 4) tex.SetPixel(x, y, body);
                    else if (dx >= 2 && dx <= mid - 1 && y >= mid - 2 && y <= mid + 3 - (dx / 2)) tex.SetPixel(x, y, wing);
                }
            }
            tex.SetPixel(mid - 1, mid + 2, eye);
            tex.SetPixel(mid + 1, mid + 2, eye);
            return Finalize(tex, s);
        }

        private static Sprite BuildBossCrown(int s, Color armor, Color flame, Color core)
        {
            var tex = NewTex(s);
            int mid = s / 2;
            for (int y = 3; y < s - 5; y++)
            {
                for (int x = 4; x < s - 4; x++)
                {
                    bool edge = x <= 5 || x >= s - 6 || y <= 4 || y >= s - 7;
                    tex.SetPixel(x, y, edge ? flame : armor);
                }
            }
            // Crown horns
            for (int h = 0; h < 5; h++)
            {
                tex.SetPixel(6 + h / 2, s - 6 + h, flame);
                tex.SetPixel(s - 7 - h / 2, s - 6 + h, flame);
                tex.SetPixel(mid, s - 6 + h, core);
            }
            // Radiant boss core & eyes
            for (int y = 9; y <= 15; y++)
                for (int x = mid - 2; x <= mid + 2; x++)
                    tex.SetPixel(x, y, core);
            for (int x = mid - 5; x <= mid - 2; x++) tex.SetPixel(x, s - 9, core);
            for (int x = mid + 2; x <= mid + 5; x++) tex.SetPixel(x, s - 9, core);
            return Finalize(tex, s);
        }

        private static Texture2D NewTex(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            tex.SetPixels(new Color[size * size]);
            return tex;
        }

        private static Sprite Finalize(Texture2D tex, int size)
        {
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }
    }
}

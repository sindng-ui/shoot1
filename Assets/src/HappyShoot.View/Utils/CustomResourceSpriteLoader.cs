using System.Collections.Generic;
using UnityEngine;
using HappyShoot.Domain.Progression;
using HappyShoot.View.Assets;

namespace HappyShoot.View.Utils
{
    /// <summary>
    /// High-resolution custom sprite loader for gems, experience orbs, gold coins, portals, and vacuum orbs.
    /// Delegates 4-tier asset resolution and Editor disk texture ownership to UnifiedSpriteLoader.
    /// </summary>
    public static class CustomResourceSpriteLoader
    {
        private static readonly Dictionary<string, Sprite> _cache = new Dictionary<string, Sprite>(16);

        private const float GemPPU = 500f;
        private const float ExpPPU = 650f;
        private const float CoinPPU = 500f;

        private static readonly Vector2 CenterPivot = new Vector2(0.5f, 0.5f);

        public static Sprite TryGetRubySprite() => GetOrLoad("Ruby", "ruby", CenterPivot, GemPPU);
        public static Sprite TryGetEmeraldSprite() => GetOrLoad("Emerald", "emerald", CenterPivot, GemPPU);
        public static Sprite TryGetAmethystSprite() => GetOrLoad("Amethyst", "amethyst", CenterPivot, GemPPU);
        public static Sprite TryGetExp1Sprite() => GetOrLoad("Exp1", "exp1", CenterPivot, ExpPPU);
        public static Sprite TryGetExp2Sprite() => GetOrLoad("Exp2", "exp2", CenterPivot, ExpPPU * 0.95f);
        public static Sprite TryGetGoldCoinSprite() => GetOrLoad("goldcoin", "goldcoin", CenterPivot, CoinPPU);
        public static Sprite TryGetPortalSprite() => GetOrLoad("Portal", "portal", CenterPivot, 500f);
        public static Sprite TryGetPortalFrameSprite() => GetOrLoad("Portal", "portal_frame", CenterPivot, 500f);
        public static Sprite TryGetPortalCoreSprite() => GetOrLoad("Portal", "portal_core", CenterPivot, 500f);
        public static Sprite TryGetVacuumOrbSprite() => GetOrLoad("VacuumOrb", "vacuum_orb", CenterPivot, 580f);

        public static Sprite TryGetGemSprite(GemType type)
        {
            switch (type)
            {
                case GemType.Ruby: return TryGetRubySprite();
                case GemType.Emerald: return TryGetEmeraldSprite();
                case GemType.Amethyst: return TryGetAmethystSprite();
                default: return TryGetRubySprite();
            }
        }

        private static Sprite GetOrLoad(string subFolder, string fileName, Vector2 pivot, float ppu)
        {
            string key = $"{subFolder}/{fileName}";
            if (_cache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            var req = new SpriteLoadRequest(
                atlasKey: fileName,
                resourcePath: $"Drops/{subFolder}/{fileName}",
                pivot: pivot,
                ppu: ppu,
                filterMode: FilterMode.Bilinear,
                anisoLevel: 2,
                wrapMode: TextureWrapMode.Clamp,
                overrideTextureSettings: true);

            Sprite sprite = UnifiedSpriteLoader.ResolveSprite(in req);
            if (sprite != null)
            {
                _cache[key] = sprite;
            }
            return sprite;
        }

        public static void ClearCache()
        {
            _cache.Clear();
        }
    }
}

using UnityEngine;
using HappyShoot.Domain.Entities;
using HappyShoot.View.Assets;

namespace HappyShoot.View.Utils
{
    /// <summary>
    /// Loads and manages high-resolution custom hero sprites (Warrior, Ranger &amp; Wizard) with 0-GC array caching
    /// and explicit class-tuned PPU and Pivot via UnifiedSpriteLoader.
    /// </summary>
    public static class CustomHeroSpriteLoader
    {
        private static readonly Sprite[,] _cache = new Sprite[3, 5];

        // Class-specific high-res PPU tuning:
        private const float WarriorPPU = 420f;
        private const float RangerPPU = 320f;
        private const float WizardPPU = 360f;

        // Shared bottom-aligned pivot: places feet precisely at Y = -0.33m, directly on top of BlobShadow (Y = -0.36m)
        private static readonly Vector2 DefaultPivot = new Vector2(0.5f, 0.30f);

        private static readonly string[] SubFolders =
        {
            "Characters/Warrior",
            "Characters/Ranger",
            "Characters/Wizard"
        };

        private static readonly string[] Prefixes = { "warrior", "ranger", "wizard" };
        private static readonly float[] ClassPpus = { WarriorPPU, RangerPPU, WizardPPU };
        private static readonly string[] DirSuffixes = { "front", "front_diagonal", "side", "back_diagonal", "back" };

        public static Sprite TryGetCustomHeroSprite(CharacterClassType classType, HeroSpriteHelper.ViewDirection dir)
        {
            int cIdx = ToClassIndex(classType);
            if (cIdx < 0) return null;

            int dIdx = (int)dir;
            if ((uint)dIdx >= (uint)DirSuffixes.Length) dIdx = 0;

            Sprite cached = _cache[cIdx, dIdx];
            if (cached != null) return cached;

            string fileName = $"{Prefixes[cIdx]}_{DirSuffixes[dIdx]}";
            string resourcePath = $"{SubFolders[cIdx]}/{fileName}";

            var req = new SpriteLoadRequest(
                atlasKey: fileName,
                resourcePath: resourcePath,
                pivot: DefaultPivot,
                ppu: ClassPpus[cIdx],
                filterMode: FilterMode.Point,
                anisoLevel: 0,
                wrapMode: TextureWrapMode.Clamp,
                overrideTextureSettings: true);

            Sprite result = UnifiedSpriteLoader.ResolveSprite(in req);
            if (result != null)
            {
                _cache[cIdx, dIdx] = result;
            }
            return result;
        }

        public static void ClearCache()
        {
            for (int c = 0; c < 3; c++)
            {
                for (int d = 0; d < 5; d++)
                {
                    _cache[c, d] = null;
                }
            }
            EditorDiskTextureLoader.ClearCache();
        }

        private static int ToClassIndex(CharacterClassType classType)
        {
            switch (classType)
            {
                case CharacterClassType.Warrior: return 0;
                case CharacterClassType.Ranger: return 1;
                case CharacterClassType.Wizard: return 2;
                default: return -1;
            }
        }
    }
}

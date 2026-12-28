using System;
using UnityEngine;
using HappyShoot.Domain.Entities;
using HappyShoot.View.Monsters;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Assets
{
    /// <summary>
    /// Immutable visual specification for a MonsterType archetype:
    /// Atlas key, Resources path, PPU/Pivot, world BaseScale, BlobShadow placement, native facing,
    /// articulated part accent color, death burst particle color, and pure procedural fallback.
    /// </summary>
    public readonly struct MonsterVisualSpec
    {
        public readonly MonsterType Type;
        public readonly string AtlasKey;
        public readonly string ResourcePath;
        public readonly Vector2 Pivot;
        public readonly float Ppu;
        public readonly float BaseScale;
        public readonly Vector3 ShadowLocalPosition;
        public readonly Vector3 ShadowLocalScale;
        public readonly bool NativeFacingRight;
        public readonly bool UseBattleVfxAct34Catalog;
        public readonly Color AccentPartColor;
        public readonly Color DeathBurstColor;
        public readonly Func<Sprite> ProceduralFallback;

        public MonsterVisualSpec(
            MonsterType type,
            string atlasKey,
            string resourcePath,
            Vector2 pivot,
            float ppu,
            float baseScale,
            float shadowY,
            float shadowScaleX,
            float shadowScaleY,
            bool nativeFacingRight,
            Func<Sprite> proceduralFallback,
            bool useBattleVfxAct34Catalog = false,
            Color? accentPartColor = null,
            Color? deathBurstColor = null)
        {
            Type = type;
            AtlasKey = atlasKey;
            ResourcePath = resourcePath;
            Pivot = pivot;
            Ppu = ppu;
            BaseScale = baseScale;
            ShadowLocalPosition = new Vector3(0f, shadowY, 0f);
            ShadowLocalScale = new Vector3(shadowScaleX, shadowScaleY, 1f);
            NativeFacingRight = nativeFacingRight;
            UseBattleVfxAct34Catalog = useBattleVfxAct34Catalog;
            AccentPartColor = accentPartColor ?? new Color(0.96f, 0.78f, 0.28f, 0.92f);
            DeathBurstColor = deathBurstColor ?? new Color(0.35f, 0.95f, 0.45f, 1.0f);
            ProceduralFallback = proceduralFallback;
        }
    }

    /// <summary>
    /// O(1) array-backed Single Source of Truth for all 29 MonsterType visual specs and resolved sprites.
    /// Guarantees 0-GC warm lookups, exact PPU/Pivot/Shadow fidelity, reference identity with BattleVfxArtCatalog
    /// for Act 3-4 monsters, and unidirectional Registry -> PureFallback calls (zero recursion).
    /// </summary>
    public static class MonsterVisualRegistry
    {
        private const int MonsterTypeCount = 29;

        private static readonly MonsterVisualSpec[] _specs = new MonsterVisualSpec[MonsterTypeCount];
        private static readonly Sprite[] _customCache = new Sprite[MonsterTypeCount];
        private static readonly bool[] _customAttempted = new bool[MonsterTypeCount];
        private static readonly Sprite[] _resolvedCache = new Sprite[MonsterTypeCount];

        public static int SpecCount => _specs.Length;

        static MonsterVisualRegistry()
        {
            Vector2 p20 = new Vector2(0.5f, 0.20f);
            Vector2 p15 = new Vector2(0.5f, 0.15f);
            Vector2 p50 = new Vector2(0.5f, 0.50f);

            Color defaultWing = new Color(0.42f, 0.26f, 0.56f, 0.92f);
            Color defaultBossPart = new Color(0.96f, 0.78f, 0.28f, 0.92f);
            Color balthazarPart = new Color(1.00f, 0.48f, 0.20f, 0.94f);

            Register(new MonsterVisualSpec(MonsterType.Slime, "slime", "Monsters/Slime/slime", p20, 1400f, 1.4f, -0.32f, 1.2f, 0.6f, false, () => MonsterSpriteHelper.GetOrCreateSlimeFallback(),
                accentPartColor: defaultWing, deathBurstColor: new Color(0.35f, 0.95f, 0.45f, 1.0f)));
            Register(new MonsterVisualSpec(MonsterType.Bat, "vampirebat", "Monsters/VampireBat/vampirebat", p50, 650f, 1.2f, -0.45f, 0.9f, 0.45f, false, () => MonsterSpriteHelper.GetOrCreateBatFallback(),
                accentPartColor: defaultWing, deathBurstColor: new Color(0.85f, 0.30f, 0.95f, 1.0f)));
            Register(new MonsterVisualSpec(MonsterType.Skeleton, "skeleton", "Monsters/Skeleton/skeleton", p15, 750f, 1.4f, -0.36f, 1.2f, 0.6f, true, () => MonsterSpriteHelper.GetOrCreateSkeletonFallback(),
                accentPartColor: defaultWing, deathBurstColor: new Color(0.95f, 0.92f, 0.85f, 1.0f)));
            Register(new MonsterVisualSpec(MonsterType.Golem, "ancientrockgolem", "Monsters/AncientRockGolem/ancientrockgolem", new Vector2(0.5f, 0.12f), 650f, 2.0f, -0.55f, 2.0f, 0.95f, true, () => MonsterSpriteHelper.GetOrCreateGolemFallback(),
                accentPartColor: defaultBossPart, deathBurstColor: new Color(1.0f, 0.80f, 0.30f, 1.0f)));
            Register(new MonsterVisualSpec(MonsterType.Boss, "boss1", "Monsters/Boss1/boss1", p15, 550f, 3.2f, -0.85f, 3.2f, 1.4f, false, () => BossSpriteHelper.GetOrCreateBoss1Fallback(),
                accentPartColor: defaultBossPart, deathBurstColor: new Color(1.0f, 0.20f, 0.35f, 1.0f)));
            Register(new MonsterVisualSpec(MonsterType.FireImp, "fireimp", "Monsters/FireImp/fireimp", p20, 650f, 1.5f, -0.35f, 1.1f, 0.55f, true, () => MonsterSpriteHelper.GetOrCreateFireImpFallback(),
                accentPartColor: defaultWing, deathBurstColor: new Color(1.0f, 0.45f, 0.15f, 1.0f)));
            Register(new MonsterVisualSpec(MonsterType.ToxicSpider, "toxicspider", "Monsters/ToxicSpider/toxicspider", p20, 650f, 1.8f, -0.40f, 2.0f, 0.80f, false, () => MonsterSpriteHelper.GetOrCreateToxicSpiderFallback(),
                accentPartColor: defaultWing, deathBurstColor: new Color(0.65f, 1.0f, 0.20f, 1.0f)));
            Register(new MonsterVisualSpec(MonsterType.DarkKnight, "darknight", "Monsters/DarkKnight/darknight", new Vector2(0.5f, 0.22f), 600f, 2.4f, -0.60f, 2.2f, 1.0f, false, () => MonsterSpriteHelper.GetOrCreateDarkKnightFallback(),
                accentPartColor: defaultBossPart, deathBurstColor: new Color(0.75f, 0.35f, 1.0f, 1.0f)));

            Register(new MonsterVisualSpec(MonsterType.Wraith, "wraith", null, p20, 0f, 1.4f, -0.35f, 1.1f, 0.5f, false, Phase3MonsterSpriteHelper.GetOrCreateWraithFallback,
                accentPartColor: new Color(0.46f, 0.88f, 1.00f, 0.78f), deathBurstColor: new Color(0.35f, 0.85f, 0.95f, 1.0f)));
            Register(new MonsterVisualSpec(MonsterType.Necromancer, "necromancer", null, p20, 0f, 1.6f, -0.40f, 1.3f, 0.6f, false, Phase3MonsterSpriteHelper.GetOrCreateNecromancerFallback,
                accentPartColor: defaultWing, deathBurstColor: new Color(0.60f, 0.20f, 0.85f, 1.0f)));
            Register(new MonsterVisualSpec(MonsterType.Abomination, "abomination", null, p20, 0f, 2.3f, -0.60f, 2.2f, 1.0f, false, Phase3MonsterSpriteHelper.GetOrCreateAbominationFallback,
                accentPartColor: defaultBossPart, deathBurstColor: new Color(0.40f, 0.55f, 0.30f, 1.0f)));
            Register(new MonsterVisualSpec(MonsterType.Reaper, "reaper", null, p20, 0f, 1.8f, -0.45f, 1.5f, 0.7f, false, Phase3MonsterSpriteHelper.GetOrCreateReaperFallback,
                accentPartColor: defaultBossPart, deathBurstColor: new Color(0.85f, 0.10f, 0.20f, 1.0f)));
            Register(new MonsterVisualSpec(MonsterType.Boss3, "lichking", "Monsters/LichKing/lichking", p15, 650f, 3.6f, -0.90f, 3.6f, 1.5f, false, Phase3MonsterSpriteHelper.GetOrCreateLichKingFallback,
                accentPartColor: new Color(0.68f, 0.38f, 1.00f, 0.92f), deathBurstColor: new Color(0.20f, 0.85f, 1.0f, 1.0f)));
            Register(new MonsterVisualSpec(MonsterType.Boss2, "boss2", "Monsters/Boss2/boss2", p15, 550f, 3.2f, -0.85f, 3.2f, 1.4f, false, () => BossSpriteHelper.GetOrCreateBoss1Fallback(),
                accentPartColor: defaultBossPart, deathBurstColor: new Color(0.95f, 0.30f, 0.20f, 1.0f)));

            Register(new MonsterVisualSpec(MonsterType.BatteringRamGolem, "battering_ram_golem", null, p20, 0f, 2.4f, -0.65f, 2.4f, 1.1f, true, SiegeMonsterSpriteHelper.GetOrCreateBatteringRamGolemFallback,
                accentPartColor: balthazarPart, deathBurstColor: new Color(0.82f, 0.65f, 0.35f, 1.0f)));
            Register(new MonsterVisualSpec(MonsterType.BomberGoblin, "bomber_goblin", null, p20, 0f, 1.3f, -0.32f, 1.2f, 0.55f, true, SiegeMonsterSpriteHelper.GetOrCreateBomberGoblinFallback,
                accentPartColor: balthazarPart, deathBurstColor: new Color(1.0f, 0.42f, 0.15f, 1.0f)));
            Register(new MonsterVisualSpec(MonsterType.IroncladPhalanx, "ironclad_phalanx", null, p20, 0f, 1.8f, -0.45f, 1.7f, 0.75f, true, SiegeMonsterSpriteHelper.GetOrCreateIroncladPhalanxFallback,
                accentPartColor: balthazarPart, deathBurstColor: new Color(0.75f, 0.84f, 0.95f, 1.0f)));
            Register(new MonsterVisualSpec(MonsterType.BoneMortar, "bone_mortar", null, p20, 0f, 1.6f, -0.40f, 1.5f, 0.65f, true, SiegeMonsterSpriteHelper.GetOrCreateBoneMortarFallback,
                accentPartColor: balthazarPart, deathBurstColor: new Color(0.92f, 0.86f, 0.74f, 1.0f)));
            Register(new MonsterVisualSpec(MonsterType.BossDreadJuggernaut, "boss_dread_juggernaut", null, p20, 0f, 4.0f, -0.95f, 4.2f, 1.8f, false, BalthazarSpriteHelper.GetDreadJuggernautFallback,
                accentPartColor: balthazarPart, deathBurstColor: new Color(1.0f, 0.45f, 0.18f, 1.0f)));
            Register(new MonsterVisualSpec(MonsterType.BossBerserkBalthazar, "boss_berserk_balthazar", null, p20, 0f, 3.2f, -0.75f, 3.2f, 1.4f, false, BalthazarSpriteHelper.GetBerserkBalthazarFallback,
                accentPartColor: balthazarPart, deathBurstColor: new Color(1.0f, 0.25f, 0.22f, 1.0f)));
            Register(new MonsterVisualSpec(MonsterType.PursuitGargoyle, "pursuit_gargoyle", null, p50, 0f, 1.65f, -0.45f, 1.5f, 0.7f, false, Phase3MonsterSpriteHelper.GetOrCreateWraithFallback,
                accentPartColor: new Color(0.56f, 0.48f, 0.72f, 0.90f), deathBurstColor: new Color(0.68f, 0.56f, 0.88f, 1.0f)));

            Register(new MonsterVisualSpec(MonsterType.MagmaSlime, null, null, p50, 0f, 1.6f, -0.35f, 1.3f, 0.65f, false, () => Act3Act4MonsterSpriteHelper.GetProceduralFallback(MonsterType.MagmaSlime), useBattleVfxAct34Catalog: true,
                accentPartColor: new Color(1.0f, 0.48f, 0.14f, 0.92f), deathBurstColor: new Color(1.0f, 0.44f, 0.12f, 1.0f)));
            Register(new MonsterVisualSpec(MonsterType.ObsidianGolem, null, null, p50, 0f, 2.4f, -0.60f, 2.3f, 1.05f, false, () => Act3Act4MonsterSpriteHelper.GetProceduralFallback(MonsterType.ObsidianGolem), useBattleVfxAct34Catalog: true,
                accentPartColor: new Color(1.0f, 0.42f, 0.12f, 0.92f), deathBurstColor: new Color(0.95f, 0.35f, 0.14f, 1.0f)));
            Register(new MonsterVisualSpec(MonsterType.CinderWyvern, null, null, p50, 0f, 1.85f, -0.50f, 1.6f, 0.7f, false, () => Act3Act4MonsterSpriteHelper.GetProceduralFallback(MonsterType.CinderWyvern), useBattleVfxAct34Catalog: true,
                accentPartColor: new Color(0.95f, 0.36f, 0.18f, 0.92f), deathBurstColor: new Color(1.0f, 0.48f, 0.18f, 1.0f)));
            Register(new MonsterVisualSpec(MonsterType.BossIgnisLord, null, null, p50, 0f, 3.9f, -0.95f, 3.8f, 1.6f, false, () => Act3Act4MonsterSpriteHelper.GetProceduralFallback(MonsterType.BossIgnisLord), useBattleVfxAct34Catalog: true,
                accentPartColor: new Color(1.00f, 0.62f, 0.16f, 0.95f), deathBurstColor: new Color(1.0f, 0.56f, 0.16f, 1.0f)));
            Register(new MonsterVisualSpec(MonsterType.VoidStalker, null, null, p50, 0f, 1.65f, -0.40f, 1.35f, 0.65f, false, () => Act3Act4MonsterSpriteHelper.GetProceduralFallback(MonsterType.VoidStalker), useBattleVfxAct34Catalog: true,
                accentPartColor: new Color(0.74f, 0.38f, 1.00f, 0.92f), deathBurstColor: new Color(0.72f, 0.32f, 1.0f, 1.0f)));
            Register(new MonsterVisualSpec(MonsterType.RiftWeaver, null, null, p50, 0f, 1.75f, -0.42f, 1.45f, 0.68f, false, () => Act3Act4MonsterSpriteHelper.GetProceduralFallback(MonsterType.RiftWeaver), useBattleVfxAct34Catalog: true,
                accentPartColor: new Color(0.78f, 0.40f, 1.00f, 0.92f), deathBurstColor: new Color(0.80f, 0.38f, 1.0f, 1.0f)));
            Register(new MonsterVisualSpec(MonsterType.AbyssalKnight, null, null, p50, 0f, 2.45f, -0.62f, 2.3f, 1.05f, false, () => Act3Act4MonsterSpriteHelper.GetProceduralFallback(MonsterType.AbyssalKnight), useBattleVfxAct34Catalog: true,
                accentPartColor: new Color(0.82f, 0.36f, 1.00f, 0.92f), deathBurstColor: new Color(0.68f, 0.28f, 0.95f, 1.0f)));
            Register(new MonsterVisualSpec(MonsterType.BossOblivionEmperor, null, null, p50, 0f, 4.2f, -1.0f, 4.0f, 1.7f, false, () => Act3Act4MonsterSpriteHelper.GetProceduralFallback(MonsterType.BossOblivionEmperor), useBattleVfxAct34Catalog: true,
                accentPartColor: new Color(0.84f, 0.38f, 1.00f, 0.95f), deathBurstColor: new Color(0.86f, 0.36f, 1.0f, 1.0f)));
        }

        private static void Register(in MonsterVisualSpec spec)
        {
            int idx = (int)spec.Type;
            if ((uint)idx < (uint)_specs.Length)
            {
                _specs[idx] = spec;
            }
        }

        public static ref readonly MonsterVisualSpec GetSpec(MonsterType type)
        {
            int idx = (int)type;
            if ((uint)idx >= (uint)_specs.Length) idx = 0;
            return ref _specs[idx];
        }

        public static Sprite TryGetCustomSprite(MonsterType type)
        {
            int idx = (int)type;
            if ((uint)idx >= (uint)_specs.Length) return null;

            ref readonly MonsterVisualSpec spec = ref _specs[idx];
            if (spec.UseBattleVfxAct34Catalog)
            {
                return BattleVfxArtCatalog.TryGetAct34Monster(type);
            }

            Sprite cached = _customCache[idx];
            if (cached != null) return cached;
            if (_customAttempted[idx]) return null;
            _customAttempted[idx] = true;

            var req = new SpriteLoadRequest(
                atlasKey: spec.AtlasKey,
                resourcePath: spec.ResourcePath,
                pivot: spec.Pivot,
                ppu: spec.Ppu > 0f ? spec.Ppu : 100f,
                filterMode: FilterMode.Bilinear,
                anisoLevel: 2,
                wrapMode: TextureWrapMode.Clamp,
                overrideTextureSettings: true);

            Sprite result = UnifiedSpriteLoader.ResolveSprite(in req);
            if (result != null)
            {
                _customCache[idx] = result;
            }
            return result;
        }

        public static Sprite GetSprite(MonsterType type)
        {
            int idx = (int)type;
            if ((uint)idx >= (uint)_specs.Length) idx = 0;

            Sprite cached = _resolvedCache[idx];
            if (cached != null) return cached;

            Sprite custom = TryGetCustomSprite(type);
            Sprite resolved = custom ?? _specs[idx].ProceduralFallback?.Invoke();
            if (resolved != null)
            {
                _resolvedCache[idx] = resolved;
            }
            return resolved;
        }

        public static void ClearCache()
        {
            for (int i = 0; i < _specs.Length; i++)
            {
                _customCache[i] = null;
                _customAttempted[i] = false;
                _resolvedCache[i] = null;
            }
        }
    }
}

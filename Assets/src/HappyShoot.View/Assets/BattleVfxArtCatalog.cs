using UnityEngine;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.LevelDesign;

namespace HappyShoot.View.Assets
{
    /// <summary>
    /// Role-based 0-GC catalog for high-resolution Concept C combat art assets (20 PNGs):
    /// - 8 Act 3-4 Monsters &amp; Bosses (Resources/Monsters/Act34/)
    /// - 4 Tactical Field Objects (Resources/World/FieldObjects/)
    /// - 8 Rule-Breaker Orbs, Shield/Vortex Rings, and Act 3-4 Hazard Surfaces (Resources/Vfx/Battle/)
    /// Delegates texture loading to UnifiedSpriteLoader and gracefully returns null for missing assets.
    /// </summary>
    public static class BattleVfxArtCatalog
    {
        private static bool _loaded;

        // Act 3-4 Monsters (8)
        private static Sprite _magmaSlime;
        private static Sprite _obsidianGolem;
        private static Sprite _cinderWyvern;
        private static Sprite _bossIgnis;
        private static Sprite _voidStalker;
        private static Sprite _riftWeaver;
        private static Sprite _abyssalKnight;
        private static Sprite _bossOblivion;

        // Field Objects (4)
        private static Sprite _explosiveBarrel;
        private static Sprite _healingShrine;
        private static Sprite _powerPylon;
        private static Sprite _magnetObelisk;

        // Rule-Breaker Orbs & Special VFX (8 PNGs -> 9 sprites due to orb/unit dual scale for singularity)
        private static Sprite _orbMirrorPrism;
        private static Sprite _orbOverdriveCore;
        private static Sprite _orbChronoHourglass;
        private static Sprite _orbSingularityVortex;
        private static Sprite _orbCursedShrine;
        private static Sprite _vfxMirrorShieldRing;
        private static Sprite _vfxSingularityVortexUnit;
        private static Sprite _vfxVoidRiftPortal;
        private static Sprite _vfxMagmaPoolSurface;

        public static Sprite MirrorShieldRing { get { EnsureLoaded(); return _vfxMirrorShieldRing; } }
        public static Sprite SingularityVortex { get { EnsureLoaded(); return _vfxSingularityVortexUnit; } }
        public static Sprite VoidRiftPortal { get { EnsureLoaded(); return _vfxVoidRiftPortal; } }
        public static Sprite MagmaPoolSurface { get { EnsureLoaded(); return _vfxMagmaPoolSurface; } }

        public static void ClearCache()
        {
            _loaded = false;
            _magmaSlime = _obsidianGolem = _cinderWyvern = _bossIgnis = null;
            _voidStalker = _riftWeaver = _abyssalKnight = _bossOblivion = null;
            _explosiveBarrel = _healingShrine = _powerPylon = _magnetObelisk = null;
            _orbMirrorPrism = _orbOverdriveCore = _orbChronoHourglass = _orbSingularityVortex = _orbCursedShrine = null;
            _vfxMirrorShieldRing = _vfxSingularityVortexUnit = _vfxVoidRiftPortal = _vfxMagmaPoolSurface = null;
        }

        public static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;

            Vector2 center = new Vector2(0.5f, 0.5f);
            Vector2 fieldPivot = new Vector2(0.5f, 0.25f);

            // Act 3-4 Monsters & Bosses (normalized so MonsterVisualRegistry baseScale aligns 1:1)
            _magmaSlime = UnifiedSpriteLoader.ResolveNormalizedSprite("Monsters/Act34/mob_magma_slime", center, 0.90f);
            _obsidianGolem = UnifiedSpriteLoader.ResolveNormalizedSprite("Monsters/Act34/mob_obsidian_golem", center, 0.90f);
            _cinderWyvern = UnifiedSpriteLoader.ResolveNormalizedSprite("Monsters/Act34/mob_cinder_wyvern", center, 0.90f);
            _bossIgnis = UnifiedSpriteLoader.ResolveNormalizedSprite("Monsters/Act34/boss_ignis_lord", center, 0.90f);
            _voidStalker = UnifiedSpriteLoader.ResolveNormalizedSprite("Monsters/Act34/mob_void_stalker", center, 0.90f);
            _riftWeaver = UnifiedSpriteLoader.ResolveNormalizedSprite("Monsters/Act34/mob_rift_weaver", center, 0.90f);
            _abyssalKnight = UnifiedSpriteLoader.ResolveNormalizedSprite("Monsters/Act34/mob_abyssal_knight", center, 0.90f);
            _bossOblivion = UnifiedSpriteLoader.ResolveNormalizedSprite("Monsters/Act34/boss_oblivion_emperor", center, 0.90f);

            // Tactical Field Objects (foot anchor 0.25f matching FieldObjectSpriteHelper)
            _explosiveBarrel = UnifiedSpriteLoader.ResolveNormalizedSprite("World/FieldObjects/field_explosive_barrel", fieldPivot, 0.92f);
            _healingShrine = UnifiedSpriteLoader.ResolveNormalizedSprite("World/FieldObjects/field_healing_shrine", fieldPivot, 0.92f);
            _powerPylon = UnifiedSpriteLoader.ResolveNormalizedSprite("World/FieldObjects/field_power_pylon", fieldPivot, 0.92f);
            _magnetObelisk = UnifiedSpriteLoader.ResolveNormalizedSprite("World/FieldObjects/field_magnet_obelisk", fieldPivot, 0.92f);

            // Rule-Breaker Orbs (~1.28m crisp floating icons)
            _orbMirrorPrism = UnifiedSpriteLoader.ResolveNormalizedSprite("Vfx/Battle/orb_mirror_prism", center, 0.78f);
            _orbOverdriveCore = UnifiedSpriteLoader.ResolveNormalizedSprite("Vfx/Battle/orb_overdrive_core", center, 0.78f);
            _orbChronoHourglass = UnifiedSpriteLoader.ResolveNormalizedSprite("Vfx/Battle/orb_chrono_hourglass", center, 0.78f);
            _orbSingularityVortex = UnifiedSpriteLoader.ResolveNormalizedSprite("Vfx/Battle/orb_singularity_vortex", center, 0.78f);
            _orbCursedShrine = UnifiedSpriteLoader.ResolveNormalizedSprite("Vfx/Battle/orb_cursed_shrine", center, 0.78f);

            // Unit 1.0m diameter VFX sprites (scale directly by radius * 2f)
            _vfxMirrorShieldRing = UnifiedSpriteLoader.ResolveNormalizedSprite("Vfx/Battle/vfx_mirror_shield_ring", center, 1.00f);
            _vfxSingularityVortexUnit = UnifiedSpriteLoader.ResolveNormalizedSprite("Vfx/Battle/orb_singularity_vortex", center, 1.00f);
            _vfxVoidRiftPortal = UnifiedSpriteLoader.ResolveNormalizedSprite("Vfx/Battle/vfx_void_rift_portal", center, 1.00f);
            _vfxMagmaPoolSurface = UnifiedSpriteLoader.ResolveNormalizedSprite("Vfx/Battle/vfx_magma_pool_surface", center, 1.00f);
        }

        public static Sprite TryGetAct34Monster(MonsterType type)
        {
            EnsureLoaded();
            switch (type)
            {
                case MonsterType.MagmaSlime: return _magmaSlime;
                case MonsterType.ObsidianGolem: return _obsidianGolem;
                case MonsterType.CinderWyvern: return _cinderWyvern;
                case MonsterType.BossIgnisLord: return _bossIgnis;
                case MonsterType.VoidStalker: return _voidStalker;
                case MonsterType.RiftWeaver: return _riftWeaver;
                case MonsterType.AbyssalKnight: return _abyssalKnight;
                case MonsterType.BossOblivionEmperor: return _bossOblivion;
                default: return null;
            }
        }

        public static Sprite TryGetFieldObject(FieldObjectType type)
        {
            EnsureLoaded();
            switch (type)
            {
                case FieldObjectType.ExplosiveBarrel: return _explosiveBarrel;
                case FieldObjectType.HealingShrine: return _healingShrine;
                case FieldObjectType.PowerPylon: return _powerPylon;
                case FieldObjectType.GoldMagnetObelisk: return _magnetObelisk;
                default: return null;
            }
        }

        public static Sprite TryGetRuleBreakerOrb(BattleRuleBreakerType type)
        {
            EnsureLoaded();
            switch (type)
            {
                case BattleRuleBreakerType.MirrorReflector: return _orbMirrorPrism;
                case BattleRuleBreakerType.OverdriveFrenzy: return _orbOverdriveCore;
                case BattleRuleBreakerType.ChronoStasis: return _orbChronoHourglass;
                case BattleRuleBreakerType.SingularityCore: return _orbSingularityVortex;
                case BattleRuleBreakerType.CursedShrine: return _orbCursedShrine;
                default: return _orbOverdriveCore;
            }
        }
    }
}

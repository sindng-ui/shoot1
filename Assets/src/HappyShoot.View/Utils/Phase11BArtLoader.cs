using UnityEngine;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.LevelDesign;

namespace HappyShoot.View.Utils
{
    /// <summary>
    /// Static 0-GC loader for Phase 11B high-resolution Concept C pixel-art PNG assets (20 assets total):
    /// - 8 Act 3-4 Monsters &amp; Bosses (Resources/Monsters/Act34/)
    /// - 4 Tactical Field Objects (Resources/World/FieldObjects/)
    /// - 8 Rule-Breaker Orbs, Shield/Vortex Rings, and Act 3-4 Hazard Surfaces (Resources/Vfx/Phase11B/)
    /// Gracefully returns null for missing assets so procedural factories remain safe fallbacks.
    /// </summary>
    public static class Phase11BArtLoader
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

        // Rule-Breaker Orbs & Special VFX (8)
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

            // Act 3-4 Monsters & Bosses (unit ~1.11m normalized so existing MonsterVisualPresetHelper baseScale aligns 1:1)
            _magmaSlime = LoadNormalized("Monsters/Act34/mob_magma_slime", new Vector2(0.5f, 0.5f), 0.90f);
            _obsidianGolem = LoadNormalized("Monsters/Act34/mob_obsidian_golem", new Vector2(0.5f, 0.5f), 0.90f);
            _cinderWyvern = LoadNormalized("Monsters/Act34/mob_cinder_wyvern", new Vector2(0.5f, 0.5f), 0.90f);
            _bossIgnis = LoadNormalized("Monsters/Act34/boss_ignis_lord", new Vector2(0.5f, 0.5f), 0.90f);
            _voidStalker = LoadNormalized("Monsters/Act34/mob_void_stalker", new Vector2(0.5f, 0.5f), 0.90f);
            _riftWeaver = LoadNormalized("Monsters/Act34/mob_rift_weaver", new Vector2(0.5f, 0.5f), 0.90f);
            _abyssalKnight = LoadNormalized("Monsters/Act34/mob_abyssal_knight", new Vector2(0.5f, 0.5f), 0.90f);
            _bossOblivion = LoadNormalized("Monsters/Act34/boss_oblivion_emperor", new Vector2(0.5f, 0.5f), 0.90f);

            // Tactical Field Objects (pivot matches legacy FieldObjectSpriteHelper 0.25f foot anchor)
            _explosiveBarrel = LoadNormalized("World/FieldObjects/field_explosive_barrel", new Vector2(0.5f, 0.25f), 0.92f);
            _healingShrine = LoadNormalized("World/FieldObjects/field_healing_shrine", new Vector2(0.5f, 0.25f), 0.92f);
            _powerPylon = LoadNormalized("World/FieldObjects/field_power_pylon", new Vector2(0.5f, 0.25f), 0.92f);
            _magnetObelisk = LoadNormalized("World/FieldObjects/field_magnet_obelisk", new Vector2(0.5f, 0.25f), 0.92f);

            // Rule-Breaker Orbs (~1.28m crisp floating icons)
            _orbMirrorPrism = LoadNormalized("Vfx/Phase11B/orb_mirror_prism", new Vector2(0.5f, 0.5f), 0.78f);
            _orbOverdriveCore = LoadNormalized("Vfx/Phase11B/orb_overdrive_core", new Vector2(0.5f, 0.5f), 0.78f);
            _orbChronoHourglass = LoadNormalized("Vfx/Phase11B/orb_chrono_hourglass", new Vector2(0.5f, 0.5f), 0.78f);
            _orbSingularityVortex = LoadNormalized("Vfx/Phase11B/orb_singularity_vortex", new Vector2(0.5f, 0.5f), 0.78f);
            _orbCursedShrine = LoadNormalized("Vfx/Phase11B/orb_cursed_shrine", new Vector2(0.5f, 0.5f), 0.78f);

            // Unit 1.0m diameter VFX sprites (scale directly by radius * 2f)
            _vfxMirrorShieldRing = LoadNormalized("Vfx/Phase11B/vfx_mirror_shield_ring", new Vector2(0.5f, 0.5f), 1.00f);
            _vfxSingularityVortexUnit = LoadNormalized("Vfx/Phase11B/orb_singularity_vortex", new Vector2(0.5f, 0.5f), 1.00f);
            _vfxVoidRiftPortal = LoadNormalized("Vfx/Phase11B/vfx_void_rift_portal", new Vector2(0.5f, 0.5f), 1.00f);
            _vfxMagmaPoolSurface = LoadNormalized("Vfx/Phase11B/vfx_magma_pool_surface", new Vector2(0.5f, 0.5f), 1.00f);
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

        private static Sprite LoadNormalized(string resourcePath, Vector2 pivot, float ppuScale)
        {
            var tex = Resources.Load<Texture2D>(resourcePath);
            if (tex != null)
            {
                float maxDim = Mathf.Max(1, Mathf.Max(tex.width, tex.height));
                float ppu = maxDim * ppuScale;
                return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot, ppu);
            }
            return Resources.Load<Sprite>(resourcePath);
        }
    }
}

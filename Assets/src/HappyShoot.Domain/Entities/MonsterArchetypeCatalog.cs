using HappyShoot.Domain.Combat;

namespace HappyShoot.Domain.Entities
{
    /// <summary>
    /// O(1) array-backed Single Source of Truth catalog for all 29 MonsterType archetypes.
    /// Guarantees 0-GC warm lookups, exact dual golden snapshot fidelity (null vs tuned config),
    /// and full JSON Override support across Act 1~4 species while preserving DefaultTargetType.
    /// </summary>
    public static class MonsterArchetypeCatalog
    {
        public const int ArchetypeCount = 29;

        private const float LightWeight = 1.0f;
        private const float MediumWeight = 0.72f;
        private const float HeavyWeight = 0.38f;
        private const float BossWeight = 0.10f;

        private const float LightPoise = 0f;
        private const float MediumPoise = 28f;
        private const float HeavyPoise = 75f;
        private const float BossPoise = 220f;

        private static readonly RangedAttackProfile SkeletonRanged = new RangedAttackProfile(
            MonsterRangedProjectileKind.Bone, 2.75f, 0f, 0.8f, maxFireDistance: 11.5f, tuningBinding: RangedTuningBinding.Skeleton);
        private static readonly RangedAttackProfile BossFallbackRanged = new RangedAttackProfile(
            MonsterRangedProjectileKind.Bone, 2.75f, 0f, 0.8f, maxFireDistance: 15.5f, tuningBinding: RangedTuningBinding.Skeleton);
        private static readonly RangedAttackProfile DarkKnightRanged = new RangedAttackProfile(
            MonsterRangedProjectileKind.DarkSlash, 4.4f, 20f, 0f, maxFireDistance: 11.5f, tuningBinding: RangedTuningBinding.DarkKnight);
        private static readonly RangedAttackProfile NecromancerRanged = new RangedAttackProfile(
            MonsterRangedProjectileKind.SoulOrb, 3.2f, 28f, 0f, maxFireDistance: 11.5f);
        private static readonly RangedAttackProfile BoneMortarRanged = new RangedAttackProfile(
            MonsterRangedProjectileKind.MortarShell, 3.2f, 0f, 1.5f, targetCoreFirst: true, bypassNonBossBudget: true, maxFireDistance: 15.5f);
        private static readonly RangedAttackProfile CinderWyvernRanged = new RangedAttackProfile(
            MonsterRangedProjectileKind.BossFlame, 4.5f, 0f, 1.0f, burstCount: 3, spreadStepRadians: 0.26f, maxFireDistance: 11.5f);
        private static readonly RangedAttackProfile RiftWeaverRanged = new RangedAttackProfile(
            MonsterRangedProjectileKind.SoulOrb, 4.2f, 0f, 0.85f, burstCount: 3, spreadStepRadians: 0.24f, maxFireDistance: 11.5f);

        private static readonly MonsterArchetypeSpec[] _specs = new MonsterArchetypeSpec[ArchetypeCount];
        private static readonly MonsterDefinition[] _tuningCache = new MonsterDefinition[ArchetypeCount];

        static MonsterArchetypeCatalog()
        {
            // Act 1 Phase 1
            Register(new MonsterArchetypeSpec(
                new MonsterDefinition(MonsterType.Slime, "Slime", 30f, 2.5f, 8f, 0.4f, 1, 1),
                null, MonsterMovementArchetype.DirectChase, MonsterMotionArchetype.SlimeHop,
                RangedAttackProfile.None, isBoss: false, isEliteTier: false, LightWeight, LightPoise,
                tacticalRole: MonsterTacticalRole.Swarmer));

            Register(new MonsterArchetypeSpec(
                new MonsterDefinition(MonsterType.Bat, "Bat", 15f, 4.05f, 5f, 0.3f, 1, 1),
                new MonsterDefinition(MonsterType.Bat, "Bat", 15f, 3.2f, 8f, 0.3f, 1, 1),
                MonsterMovementArchetype.DirectChase, MonsterMotionArchetype.WingedFlap,
                RangedAttackProfile.None, isBoss: false, isEliteTier: false, LightWeight, LightPoise,
                tacticalRole: MonsterTacticalRole.Swarmer));

            Register(new MonsterArchetypeSpec(
                new MonsterDefinition(MonsterType.Skeleton, "Skeleton", 45f, 1.8f, 12f, 0.45f, 2, 2, isRanged: true, preferredDistance: 4.5f, attackInterval: 2.0f),
                new MonsterDefinition(MonsterType.Skeleton, "Skeleton", 35f, 1.4f, 12f, 0.45f, 2, 2, isRanged: true, preferredDistance: 4.5f, attackInterval: 2.0f),
                MonsterMovementArchetype.RangedKite, MonsterMotionArchetype.ArmedMelee,
                SkeletonRanged, isBoss: false, isEliteTier: false, LightWeight, LightPoise,
                tacticalRole: MonsterTacticalRole.Ranged));

            Register(new MonsterArchetypeSpec(
                new MonsterDefinition(MonsterType.Golem, "Golem", 160f, 1.2f, 22f, 0.7f, 4, 5),
                new MonsterDefinition(MonsterType.Golem, "Golem", 120f, 0.9f, 20f, 0.7f, 5, 5),
                MonsterMovementArchetype.DirectChase, MonsterMotionArchetype.HeavyBrute,
                RangedAttackProfile.None, isBoss: false, isEliteTier: true, HeavyWeight, HeavyPoise,
                tacticalRole: MonsterTacticalRole.Bruiser));

            Register(new MonsterArchetypeSpec(
                new MonsterDefinition(MonsterType.Boss, "Goblin King", 800f, 2.2f, 25f, 1.0f, 30, 100, isRanged: false, preferredDistance: 0f, attackInterval: 1.2f),
                new MonsterDefinition(MonsterType.Boss, "Goblin King", 1200f, 2.0f, 25f, 1.0f, 40, 100, isRanged: false, preferredDistance: 0f, attackInterval: 1.2f),
                MonsterMovementArchetype.DirectChase, MonsterMotionArchetype.BossOverlord,
                RangedAttackProfile.None, isBoss: true, isEliteTier: true, BossWeight, BossPoise,
                tacticalRole: MonsterTacticalRole.Boss));

            // Act 1 Phase 2
            Register(new MonsterArchetypeSpec(
                new MonsterDefinition(MonsterType.FireImp, "Fire Imp", 150f, 3.8f, 18f, 0.38f, 5, 6),
                new MonsterDefinition(MonsterType.FireImp, "Fire Imp", 50f, 2.4f, 15f, 0.38f, 3, 3),
                MonsterMovementArchetype.SmoothSteer, MonsterMotionArchetype.Standard,
                RangedAttackProfile.None, isBoss: false, isEliteTier: false, LightWeight, LightPoise,
                tacticalRole: MonsterTacticalRole.Charger, specialBehavior: MonsterSpecialBehaviorKind.ChargerDash));

            Register(new MonsterArchetypeSpec(
                new MonsterDefinition(MonsterType.ToxicSpider, "Toxic Spider", 280f, 2.2f, 20f, 0.52f, 8, 9),
                new MonsterDefinition(MonsterType.ToxicSpider, "Toxic Spider", 90f, 1.8f, 18f, 0.52f, 4, 4),
                MonsterMovementArchetype.SmoothSteer, MonsterMotionArchetype.Standard,
                RangedAttackProfile.None, isBoss: false, isEliteTier: false, MediumWeight, MediumPoise,
                tacticalRole: MonsterTacticalRole.AreaDenier, specialBehavior: MonsterSpecialBehaviorKind.PoisonTrailDenier));

            Register(new MonsterArchetypeSpec(
                new MonsterDefinition(MonsterType.DarkKnight, "Dark Knight", 600f, 1.5f, 35f, 0.75f, 14, 18, isRanged: true, preferredDistance: 4.8f, attackInterval: 3.4f),
                new MonsterDefinition(MonsterType.DarkKnight, "Dark Knight", 220f, 1.2f, 30f, 0.75f, 8, 8, isRanged: true, preferredDistance: 4.8f, attackInterval: 3.4f),
                MonsterMovementArchetype.SmoothSteer, MonsterMotionArchetype.ArmedMelee,
                DarkKnightRanged, isBoss: false, isEliteTier: true, HeavyWeight, HeavyPoise,
                tacticalRole: MonsterTacticalRole.Ranged));

            // Act 1 Phase 3 & Bosses 2~3
            Register(new MonsterArchetypeSpec(
                new MonsterDefinition(MonsterType.Wraith, "Wraith", 450f, 3.6f, 25f, 0.42f, 18, 20),
                null, MonsterMovementArchetype.DirectChase, MonsterMotionArchetype.WingedFlap,
                RangedAttackProfile.None, isBoss: false, isEliteTier: false, LightWeight, LightPoise,
                tacticalRole: MonsterTacticalRole.Charger));

            Register(new MonsterArchetypeSpec(
                new MonsterDefinition(MonsterType.Necromancer, "Necromancer", 700f, 1.8f, 30f, 0.50f, 25, 30, isRanged: true, preferredDistance: 5.0f, attackInterval: 3.2f),
                null, MonsterMovementArchetype.RangedKite, MonsterMotionArchetype.Standard,
                NecromancerRanged, isBoss: false, isEliteTier: false, MediumWeight, MediumPoise,
                tacticalRole: MonsterTacticalRole.Summoner, specialBehavior: MonsterSpecialBehaviorKind.NecroSummoner));

            Register(new MonsterArchetypeSpec(
                new MonsterDefinition(MonsterType.Abomination, "Abomination", 1500f, 1.3f, 55f, 0.85f, 40, 50),
                null, MonsterMovementArchetype.DirectChase, MonsterMotionArchetype.HeavyBrute,
                RangedAttackProfile.None, isBoss: false, isEliteTier: true, HeavyWeight, HeavyPoise,
                tacticalRole: MonsterTacticalRole.Bruiser));

            Register(new MonsterArchetypeSpec(
                new MonsterDefinition(MonsterType.Reaper, "Reaper", 950f, 3.8f, 60f, 0.55f, 45, 55),
                null, MonsterMovementArchetype.DirectChase, MonsterMotionArchetype.ArmedMelee,
                RangedAttackProfile.None, isBoss: false, isEliteTier: true, MediumWeight, MediumPoise,
                tacticalRole: MonsterTacticalRole.Charger, specialBehavior: MonsterSpecialBehaviorKind.ChargerDash));

            Register(new MonsterArchetypeSpec(
                new MonsterDefinition(MonsterType.Boss3, "Arch-Lich Malakar", 45000f, 2.8f, 80f, 1.25f, 800, 3000, isRanged: true, preferredDistance: 5.5f, attackInterval: 1.8f),
                null, MonsterMovementArchetype.RangedKite, MonsterMotionArchetype.BossOverlord,
                BossFallbackRanged, isBoss: true, isEliteTier: true, BossWeight, BossPoise,
                tacticalRole: MonsterTacticalRole.Boss));

            Register(new MonsterArchetypeSpec(
                new MonsterDefinition(MonsterType.Boss2, "Dragon Fiend", 7500f, 2.6f, 50f, 1.1f, 200, 800, isRanged: false, preferredDistance: 0f, attackInterval: 1.0f),
                null, MonsterMovementArchetype.DirectChase, MonsterMotionArchetype.BossOverlord,
                RangedAttackProfile.None, isBoss: true, isEliteTier: true, BossWeight, BossPoise,
                tacticalRole: MonsterTacticalRole.Boss));

            // Act 2 Bastion Siege & Boss Balthazar & Rail Escape
            Register(new MonsterArchetypeSpec(
                new MonsterDefinition(MonsterType.BatteringRamGolem, "Battering Ram Golem", 3500f, 1.1f, 50f, 0.85f, 60, 80, defaultTargetType: MonsterTargetType.Core),
                null, MonsterMovementArchetype.DirectChase, MonsterMotionArchetype.HeavyBrute,
                RangedAttackProfile.None, isBoss: false, isEliteTier: true, HeavyWeight, HeavyPoise, coreDamageMultiplier: 2.0f,
                tacticalRole: MonsterTacticalRole.Siege));

            Register(new MonsterArchetypeSpec(
                new MonsterDefinition(MonsterType.BomberGoblin, "Bomber Goblin", 450f, 4.0f, 0f, 0.45f, 20, 30, defaultTargetType: MonsterTargetType.Core),
                null, MonsterMovementArchetype.DirectChase, MonsterMotionArchetype.Standard,
                RangedAttackProfile.None, isBoss: false, isEliteTier: false, LightWeight, LightPoise, isSuicideBomber: true,
                tacticalRole: MonsterTacticalRole.Siege));

            Register(new MonsterArchetypeSpec(
                new MonsterDefinition(MonsterType.IroncladPhalanx, "Ironclad Phalanx", 1800f, 1.6f, 25f, 0.65f, 40, 50, defaultTargetType: MonsterTargetType.HybridClosest),
                null, MonsterMovementArchetype.DirectChase, MonsterMotionArchetype.ArmedMelee,
                RangedAttackProfile.None, isBoss: false, isEliteTier: true, HeavyWeight, HeavyPoise, hasFrontalShield: true,
                tacticalRole: MonsterTacticalRole.Bruiser));

            Register(new MonsterArchetypeSpec(
                new MonsterDefinition(MonsterType.BoneMortar, "Bone Mortar", 800f, 0.9f, 35f, 0.50f, 35, 45, isRanged: true, preferredDistance: 10.0f, attackInterval: 3.5f, defaultTargetType: MonsterTargetType.Core),
                null, MonsterMovementArchetype.RangedKite, MonsterMotionArchetype.HeavyBrute,
                BoneMortarRanged, isBoss: false, isEliteTier: false, MediumWeight, MediumPoise,
                tacticalRole: MonsterTacticalRole.Ranged));

            Register(new MonsterArchetypeSpec(
                new MonsterDefinition(MonsterType.BossDreadJuggernaut, "Dread Juggernaut", 65000f, 1.4f, 55f, 1.6f, 1500, 5000, isRanged: true, preferredDistance: 6.0f, attackInterval: 2.5f, defaultTargetType: MonsterTargetType.Core),
                null, MonsterMovementArchetype.RangedKite, MonsterMotionArchetype.BossOverlord,
                BossFallbackRanged, isBoss: true, isEliteTier: true, BossWeight, BossPoise,
                tacticalRole: MonsterTacticalRole.Boss));

            Register(new MonsterArchetypeSpec(
                new MonsterDefinition(MonsterType.BossBerserkBalthazar, "Iron Warlord Balthazar", 40000f, 3.8f, 70f, 1.1f, 2500, 10000, isRanged: false, preferredDistance: 0f, attackInterval: 0.8f, defaultTargetType: MonsterTargetType.HybridClosest),
                null, MonsterMovementArchetype.DirectChase, MonsterMotionArchetype.BossOverlord,
                RangedAttackProfile.None, isBoss: true, isEliteTier: true, BossWeight, BossPoise,
                tacticalRole: MonsterTacticalRole.Boss));

            Register(new MonsterArchetypeSpec(
                new MonsterDefinition(MonsterType.PursuitGargoyle, "Pursuit Gargoyle", 450f, 5.0f, 25f, 0.45f, 25, 35, defaultTargetType: MonsterTargetType.HybridClosest),
                null, MonsterMovementArchetype.DirectChase, MonsterMotionArchetype.WingedFlap,
                RangedAttackProfile.None, isBoss: false, isEliteTier: false, LightWeight, LightPoise,
                tacticalRole: MonsterTacticalRole.Charger));

            // Act 3 Volcanic Caldera
            Register(new MonsterArchetypeSpec(
                new MonsterDefinition(MonsterType.MagmaSlime, "Magma Slime", 550f, 2.7f, 26f, 0.45f, 20, 24),
                null, MonsterMovementArchetype.DirectChase, MonsterMotionArchetype.SlimeHop,
                RangedAttackProfile.None, isBoss: false, isEliteTier: false, LightWeight, LightPoise,
                tacticalRole: MonsterTacticalRole.Swarmer, specialBehavior: MonsterSpecialBehaviorKind.MagmaEmberDeath));

            Register(new MonsterArchetypeSpec(
                new MonsterDefinition(MonsterType.ObsidianGolem, "Obsidian Golem", 2200f, 1.2f, 44f, 0.78f, 45, 60),
                null, MonsterMovementArchetype.DirectChase, MonsterMotionArchetype.HeavyBrute,
                RangedAttackProfile.None, isBoss: false, isEliteTier: true, HeavyWeight, HeavyPoise,
                tacticalRole: MonsterTacticalRole.Bruiser, specialBehavior: MonsterSpecialBehaviorKind.ObsidianShardBurst));

            Register(new MonsterArchetypeSpec(
                new MonsterDefinition(MonsterType.CinderWyvern, "Cinder Wyvern", 900f, 3.3f, 34f, 0.52f, 35, 45, isRanged: true, preferredDistance: 6.2f, attackInterval: 2.3f),
                null, MonsterMovementArchetype.RangedKite, MonsterMotionArchetype.WingedFlap,
                CinderWyvernRanged, isBoss: false, isEliteTier: false, MediumWeight, MediumPoise,
                tacticalRole: MonsterTacticalRole.Ranged));

            Register(new MonsterArchetypeSpec(
                new MonsterDefinition(MonsterType.BossIgnisLord, "Volcanic Lord Ignis", 85000f, 2.3f, 72f, 1.45f, 2200, 6000, isRanged: true, preferredDistance: 5.5f, attackInterval: 2.0f),
                null, MonsterMovementArchetype.RangedKite, MonsterMotionArchetype.BossOverlord,
                BossFallbackRanged, isBoss: true, isEliteTier: true, BossWeight, BossPoise,
                tacticalRole: MonsterTacticalRole.Boss));

            // Act 4 Void Citadel
            Register(new MonsterArchetypeSpec(
                new MonsterDefinition(MonsterType.VoidStalker, "Void Stalker", 1100f, 4.3f, 38f, 0.44f, 40, 55),
                null, MonsterMovementArchetype.DirectChase, MonsterMotionArchetype.ArmedMelee,
                RangedAttackProfile.None, isBoss: false, isEliteTier: false, LightWeight, LightPoise,
                tacticalRole: MonsterTacticalRole.Charger, specialBehavior: MonsterSpecialBehaviorKind.PhaseBlink));

            Register(new MonsterArchetypeSpec(
                new MonsterDefinition(MonsterType.RiftWeaver, "Rift Weaver", 1350f, 2.0f, 42f, 0.50f, 50, 65, isRanged: true, preferredDistance: 6.5f, attackInterval: 2.1f),
                null, MonsterMovementArchetype.RangedKite, MonsterMotionArchetype.Standard,
                RiftWeaverRanged, isBoss: false, isEliteTier: false, MediumWeight, MediumPoise,
                tacticalRole: MonsterTacticalRole.Ranged, specialBehavior: MonsterSpecialBehaviorKind.EvasiveBlink));

            Register(new MonsterArchetypeSpec(
                new MonsterDefinition(MonsterType.AbyssalKnight, "Abyssal Knight", 3200f, 1.7f, 58f, 0.80f, 70, 90),
                null, MonsterMovementArchetype.DirectChase, MonsterMotionArchetype.ArmedMelee,
                RangedAttackProfile.None, isBoss: false, isEliteTier: true, HeavyWeight, HeavyPoise,
                tacticalRole: MonsterTacticalRole.Bruiser, specialBehavior: MonsterSpecialBehaviorKind.AbyssalGuard));

            Register(new MonsterArchetypeSpec(
                new MonsterDefinition(MonsterType.BossOblivionEmperor, "Void Emperor Oblivion", 130000f, 2.5f, 85f, 1.55f, 4000, 12000, isRanged: true, preferredDistance: 6.0f, attackInterval: 1.8f),
                null, MonsterMovementArchetype.RangedKite, MonsterMotionArchetype.BossOverlord,
                BossFallbackRanged, isBoss: true, isEliteTier: true, BossWeight, BossPoise,
                tacticalRole: MonsterTacticalRole.Boss));
        }

        private static void Register(in MonsterArchetypeSpec spec)
        {
            int idx = (int)spec.Type;
            if ((uint)idx < (uint)_specs.Length)
            {
                _specs[idx] = spec;
            }
        }

        public static ref readonly MonsterArchetypeSpec Get(MonsterType type)
        {
            int idx = (int)type;
            if ((uint)idx >= (uint)_specs.Length) idx = 0;
            return ref _specs[idx];
        }

        public static MonsterDefinition GetBaseDefinition(MonsterType type) => Get(type).BaseDefinition;

        public static MonsterDefinition GetNullConfigDefinition(MonsterType type) => Get(type).NullConfigDefinition;

        public static MonsterDefinition ResolveFromConfig(MonsterType type, MonsterTuningConfigData cfg)
        {
            ref readonly MonsterArchetypeSpec spec = ref Get(type);
            if (cfg == null)
            {
                return spec.NullConfigDefinition;
            }

            bool hasLegacy = cfg.TryGetLegacyAct1Stat(type, out MonsterStatConfig legacy) && legacy != null;
            bool hasOverride = cfg.TryGetOverride(type, out MonsterTuningOverrideEntry ov) && ov != null;
            if (!hasLegacy && !hasOverride)
            {
                return spec.BaseDefinition;
            }

            var baseDef = spec.BaseDefinition;
            float hp = hasLegacy ? legacy.MaxHealth : baseDef.BaseMaxHealth;
            float speed = hasLegacy ? legacy.MoveSpeed : baseDef.BaseMoveSpeed;
            float damage = hasLegacy ? legacy.ContactDamage : baseDef.BaseDamage;
            int exp = hasLegacy ? legacy.ExpValue : baseDef.ExpValue;
            int gold = hasLegacy ? legacy.GoldValue : baseDef.GoldValue;

            if (hasOverride)
            {
                if (ov.MaxHealth > 0f) hp = ov.MaxHealth;
                if (ov.MoveSpeed > 0f) speed = ov.MoveSpeed;
                if (ov.ContactDamage >= 0f) damage = ov.ContactDamage;
                if (ov.ExpValue >= 0) exp = ov.ExpValue;
                if (ov.GoldValue >= 0) gold = ov.GoldValue;
            }

            return GetOrUpdateCached(in spec, hp, speed, damage, exp, gold);
        }

        private static MonsterDefinition GetOrUpdateCached(
            in MonsterArchetypeSpec spec,
            float hp,
            float speed,
            float damage,
            int exp,
            int gold)
        {
            int idx = (int)spec.Type;
            if ((uint)idx < (uint)_tuningCache.Length)
            {
                var cached = _tuningCache[idx];
                if (cached != null &&
                    cached.BaseMaxHealth == hp &&
                    cached.BaseMoveSpeed == speed &&
                    cached.BaseDamage == damage &&
                    cached.ExpValue == exp &&
                    cached.GoldValue == gold &&
                    cached.DefaultTargetType == spec.DefaultTargetType)
                {
                    return cached;
                }

                var created = new MonsterDefinition(
                    spec.Type, spec.DefaultName, hp, speed, damage,
                    spec.Radius, exp, gold,
                    spec.IsRanged, spec.PreferredDistance, spec.AttackInterval, spec.DefaultTargetType);
                _tuningCache[idx] = created;
                return created;
            }

            return new MonsterDefinition(
                spec.Type, spec.DefaultName, hp, speed, damage,
                spec.Radius, exp, gold,
                spec.IsRanged, spec.PreferredDistance, spec.AttackInterval, spec.DefaultTargetType);
        }
    }
}

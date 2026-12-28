using System;
using System.Collections.Generic;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Skills.Effects;
using HappyShoot.Domain.Skills.Targeters;
using HappyShoot.Domain.Skills.Triggers;

namespace HappyShoot.Domain.Entities
{
    public enum HeroTagInKind
    {
        RadialChillNova = 0,
        RadialFreezeSlam = 1,
        PiercingFanVolley = 2
    }

    /// <summary>
    /// Immutable specification for a hero class's Tag-In entrance skill and 3-second Tag Synergy buff.
    /// </summary>
    public readonly struct HeroTagInSpec
    {
        public readonly string SkillName;
        public readonly string TagSkillId;
        public readonly float BaseDamage;
        public readonly float BaseRadius;
        public readonly int ArrowCount;
        public readonly float SpreadAngleDeg;
        public readonly float ProjectileSpeed;
        public readonly float StatusDuration;
        public readonly float StatusSlowFactor;
        public readonly float CdrBonus;
        public readonly float ArmorBonus;
        public readonly float MoveSpeedBonus;
        public readonly float CritBonus;
        public readonly SoundEffectType SoundType;
        public readonly float SoundVolume;
        public readonly HeroTagInKind Kind;

        public HeroTagInSpec(
            string skillName,
            string tagSkillId,
            float baseDamage,
            float baseRadius,
            int arrowCount,
            float spreadAngleDeg,
            float projectileSpeed,
            float statusDuration,
            float statusSlowFactor,
            float cdrBonus,
            float armorBonus,
            float moveSpeedBonus,
            float critBonus,
            SoundEffectType soundType,
            float soundVolume,
            HeroTagInKind kind)
        {
            SkillName = skillName;
            TagSkillId = tagSkillId;
            BaseDamage = baseDamage;
            BaseRadius = baseRadius;
            ArrowCount = arrowCount;
            SpreadAngleDeg = spreadAngleDeg;
            ProjectileSpeed = projectileSpeed;
            StatusDuration = statusDuration;
            StatusSlowFactor = statusSlowFactor;
            CdrBonus = cdrBonus;
            ArmorBonus = armorBonus;
            MoveSpeedBonus = moveSpeedBonus;
            CritBonus = critBonus;
            SoundType = soundType;
            SoundVolume = soundVolume;
            Kind = kind;
        }
    }

    /// <summary>
    /// Immutable data-driven definition for a playable hero class.
    /// Centralizes base stats, starting skills, companion kit, Tag-In specs, and visual profile key.
    /// </summary>
    public sealed class HeroClassDefinition
    {
        public CharacterClassType ClassType { get; }
        public int DefaultPartySlotOrder { get; }
        public bool UnlockedByDefault { get; }
        public CharacterStats BaseStats { get; }
        public float HitInvincibilityDuration { get; }
        public string DefaultStartSkillId { get; }
        public IReadOnlyList<string> SelectableStartSkillIds { get; }
        public string[] CompanionSkillPool { get; }
        public CompanionRole DefaultCompanionRole { get; }
        public string VisualProfileKey { get; }
        public HeroTagInSpec TagInSpec { get; }
        private readonly Func<string, ISkill> _startingSkillFactory;

        public HeroClassDefinition(
            CharacterClassType classType,
            int defaultPartySlotOrder,
            bool unlockedByDefault,
            CharacterStats baseStats,
            float hitInvincibilityDuration,
            string defaultStartSkillId,
            string[] selectableStartSkillIds,
            string[] companionSkillPool,
            CompanionRole defaultCompanionRole,
            string visualProfileKey,
            HeroTagInSpec tagInSpec,
            Func<string, ISkill> startingSkillFactory)
        {
            ClassType = classType;
            DefaultPartySlotOrder = defaultPartySlotOrder;
            UnlockedByDefault = unlockedByDefault;
            BaseStats = baseStats;
            HitInvincibilityDuration = hitInvincibilityDuration;
            DefaultStartSkillId = defaultStartSkillId;
            SelectableStartSkillIds = selectableStartSkillIds;
            CompanionSkillPool = companionSkillPool;
            DefaultCompanionRole = defaultCompanionRole;
            VisualProfileKey = visualProfileKey;
            TagInSpec = tagInSpec;
            _startingSkillFactory = startingSkillFactory ?? throw new ArgumentNullException(nameof(startingSkillFactory));
        }

        public ISkill CreateStartingSkill(string startSkillId = null)
        {
            return _startingSkillFactory(startSkillId);
        }
    }

    /// <summary>
    /// Zero-GC O(1) static catalog for all HeroClassDefinition entries.
    /// Adding a new playable hero requires adding one entry here instead of patching switch statements across the codebase.
    /// </summary>
    public static class HeroClassCatalog
    {
        private static readonly HeroClassDefinition WarriorDef = new HeroClassDefinition(
            classType: CharacterClassType.Warrior,
            defaultPartySlotOrder: 1,
            unlockedByDefault: false,
            baseStats: new CharacterStats(
                maxHealth: 125f,
                healthRegen: 0.5f,
                moveSpeed: 4.8f,
                attackPowerMultiplier: 1.1f,
                armor: 15f,
                critChance: 0.10f,
                critDamageMultiplier: 1.5f,
                cooldownReduction: 0f,
                areaMultiplier: 1.15f,
                projectileSpeedMultiplier: 1.0f,
                extraProjectiles: 0,
                pickupRadius: 2.0f),
            hitInvincibilityDuration: 0.45f,
            defaultStartSkillId: SkillIds.Slash,
            selectableStartSkillIds: new[] { SkillIds.Slash, SkillIds.GroundStomp, SkillIds.Whirlwind },
            companionSkillPool: new[] { SkillIds.Slash, SkillIds.GroundStomp, SkillIds.Whirlwind },
            defaultCompanionRole: CompanionRole.Tank,
            visualProfileKey: "warrior",
            tagInSpec: new HeroTagInSpec(
                skillName: "수호의 강타",
                tagSkillId: SkillIds.TagWarrior,
                baseDamage: 75f,
                baseRadius: 3.8f,
                arrowCount: 0,
                spreadAngleDeg: 0f,
                projectileSpeed: 0f,
                statusDuration: 1.0f,
                statusSlowFactor: 0f,
                cdrBonus: 0f,
                armorBonus: 15f,
                moveSpeedBonus: 0f,
                critBonus: 0f,
                soundType: SoundEffectType.SlashAttack,
                soundVolume: 0.95f,
                kind: HeroTagInKind.RadialFreezeSlam),
            startingSkillFactory: CreateWarriorStartingSkill);

        private static readonly HeroClassDefinition RangerDef = new HeroClassDefinition(
            classType: CharacterClassType.Ranger,
            defaultPartySlotOrder: 2,
            unlockedByDefault: false,
            baseStats: new CharacterStats(
                maxHealth: 90f,
                healthRegen: 0f,
                moveSpeed: 6.0f,
                attackPowerMultiplier: 1.0f,
                armor: 0f,
                critChance: 0.20f,
                critDamageMultiplier: 1.75f,
                cooldownReduction: 0f,
                areaMultiplier: 1.0f,
                projectileSpeedMultiplier: 1.3f,
                extraProjectiles: 0,
                pickupRadius: 2.5f),
            hitInvincibilityDuration: 0.45f,
            defaultStartSkillId: SkillIds.Bow,
            selectableStartSkillIds: new[] { SkillIds.Bow, SkillIds.Glaive, SkillIds.ArrowRain },
            companionSkillPool: new[] { SkillIds.Bow, SkillIds.Glaive, SkillIds.ArrowRain },
            defaultCompanionRole: CompanionRole.Dps,
            visualProfileKey: "ranger",
            tagInSpec: new HeroTagInSpec(
                skillName: "질풍 사격",
                tagSkillId: SkillIds.TagRanger,
                baseDamage: 40f,
                baseRadius: 6.0f,
                arrowCount: 7,
                spreadAngleDeg: 70f,
                projectileSpeed: 19f,
                statusDuration: 0f,
                statusSlowFactor: 0f,
                cdrBonus: 0f,
                armorBonus: 0f,
                moveSpeedBonus: 0.25f,
                critBonus: 0.15f,
                soundType: SoundEffectType.BowShoot,
                soundVolume: 0.95f,
                kind: HeroTagInKind.PiercingFanVolley),
            startingSkillFactory: CreateRangerStartingSkill);

        private static readonly HeroClassDefinition WizardDef = new HeroClassDefinition(
            classType: CharacterClassType.Wizard,
            defaultPartySlotOrder: 0,
            unlockedByDefault: true,
            baseStats: new CharacterStats(
                maxHealth: 85f,
                healthRegen: 0f,
                moveSpeed: 5.0f,
                attackPowerMultiplier: 1.25f,
                armor: 0f,
                critChance: 0.10f,
                critDamageMultiplier: 1.5f,
                cooldownReduction: 0.15f,
                areaMultiplier: 1.2f,
                projectileSpeedMultiplier: 1.0f,
                extraProjectiles: 0,
                pickupRadius: 3.0f),
            hitInvincibilityDuration: 0.45f,
            defaultStartSkillId: SkillIds.Fireball,
            selectableStartSkillIds: new[]
            {
                SkillIds.Fireball, SkillIds.Blizzard, SkillIds.FrostNova, SkillIds.ChainLightning
            },
            companionSkillPool: new[] { SkillIds.Fireball, SkillIds.Blizzard, SkillIds.ChainLightning },
            defaultCompanionRole: CompanionRole.Support,
            visualProfileKey: "wizard",
            tagInSpec: new HeroTagInSpec(
                skillName: "비전 폭발",
                tagSkillId: SkillIds.TagWizard,
                baseDamage: 60f,
                baseRadius: 4.0f,
                arrowCount: 0,
                spreadAngleDeg: 0f,
                projectileSpeed: 0f,
                statusDuration: 2.5f,
                statusSlowFactor: 0.50f,
                cdrBonus: 0.20f,
                armorBonus: 0f,
                moveSpeedBonus: 0f,
                critBonus: 0f,
                soundType: SoundEffectType.MagicExplosion,
                soundVolume: 0.90f,
                kind: HeroTagInKind.RadialChillNova),
            startingSkillFactory: CreateWizardStartingSkill);

        // Indexed directly by (int)CharacterClassType: 0=Warrior, 1=Ranger, 2=Wizard
        private static readonly HeroClassDefinition[] ByClassEnum =
        {
            WarriorDef,
            RangerDef,
            WizardDef
        };

        // Ordered by DefaultPartySlotOrder: 0=Wizard, 1=Warrior, 2=Ranger
        private static readonly HeroClassDefinition[] OrderedPartyDefinitions =
        {
            WizardDef,
            WarriorDef,
            RangerDef
        };

        public static IReadOnlyList<HeroClassDefinition> AllDefinitions => OrderedPartyDefinitions;
        public static int Count => OrderedPartyDefinitions.Length;

        public static HeroClassDefinition Get(CharacterClassType classType)
        {
            int idx = (int)classType;
            if ((uint)idx < (uint)ByClassEnum.Length)
            {
                return ByClassEnum[idx];
            }
            return WizardDef;
        }

        public static HeroClassDefinition GetForCompanion(CompanionType companionType)
        {
            int idx = (int)companionType;
            if ((uint)idx < (uint)ByClassEnum.Length)
            {
                return ByClassEnum[idx];
            }
            return WarriorDef;
        }

        public static ISkill CreateStartingSkill(CharacterClassType classType, string startSkillId = null)
        {
            return Get(classType).CreateStartingSkill(startSkillId);
        }

        public static bool IsValidStartSkillForClass(CharacterClassType classType, string skillId)
        {
            if (string.IsNullOrEmpty(skillId)) return false;
            var list = Get(classType).SelectableStartSkillIds;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] == skillId) return true;
            }
            return false;
        }

        private static ISkill CreateWarriorStartingSkill(string startSkillId)
        {
            switch (startSkillId)
            {
                case SkillIds.GroundStomp:
                    return new CompositeSkill(
                        SkillIds.GroundStomp, "지면 강타",
                        new CooldownTrigger(2.0f),
                        new ClosestEnemyTargeter(),
                        new GroundStompEffect(34f, 5.2f, 2.0f, 1),
                        range: 5.2f);

                case SkillIds.Whirlwind:
                    return new CompositeSkill(
                        SkillIds.Whirlwind, "휠윈드",
                        new CooldownTrigger(1.8f),
                        new ClosestEnemyTargeter(),
                        new WhirlwindEffect(baseDamage: 30f, radius: 3.8f),
                        range: 4.1f);

                case SkillIds.Slash:
                default:
                    return new CompositeSkill(
                        SkillIds.Slash, "Greatsword Slash",
                        new CooldownTrigger(1.2f),
                        new ClosestEnemyTargeter(),
                        new GreatswordSlashEffect(baseDamage: 35f, radius: 2.5f),
                        range: 2.8f);
            }
        }

        private static ISkill CreateRangerStartingSkill(string startSkillId)
        {
            switch (startSkillId)
            {
                case SkillIds.Glaive:
                    return new CompositeSkill(
                        SkillIds.Glaive, "칼바람 글레이브",
                        new CooldownTrigger(1.85f),
                        new ClosestEnemyTargeter(),
                        new WindGlaiveEffect(baseDamage: 32f, maxDistance: 8.5f, speed: 16f, glaiveCount: 1),
                        range: 8.5f);

                case SkillIds.ArrowRain:
                    return new CompositeSkill(
                        SkillIds.ArrowRain, "화살비",
                        new CooldownTrigger(2.9f),
                        new ClosestEnemyTargeter(),
                        new ArrowRainEffect(baseDamage: 22f, radius: 3.1f, duration: 2.0f, arrowCount: 22),
                        range: 8.0f);

                case SkillIds.Bow:
                default:
                    return new CompositeSkill(
                        SkillIds.Bow, "Piercing Bow",
                        new CooldownTrigger(0.62f),
                        new ClosestEnemyTargeter(),
                        new PiercingArrowEffect(baseDamage: 33f, speed: 17f, pierceCount: 999),
                        range: 12.0f);
            }
        }

        private static ISkill CreateWizardStartingSkill(string startSkillId)
        {
            switch (startSkillId)
            {
                case SkillIds.Blizzard:
                    return new CompositeSkill(
                        SkillIds.Blizzard, "블리자드",
                        new CooldownTrigger(3.0f),
                        new ClosestEnemyTargeter(),
                        new BlizzardEffect(baseDamage: 18f, radius: 3.2f, duration: 3.0f, tickInterval: 0.30f, slowFactor: 0.40f, chillDuration: 2.5f),
                        range: 8.0f);

                case SkillIds.FrostNova:
                    return new CompositeSkill(
                        SkillIds.FrostNova, "서리 폭발",
                        new CooldownTrigger(2.5f),
                        new ClosestEnemyTargeter(),
                        new FrostNovaEffect(baseDamage: 25f, radius: 4.0f, chillDuration: 3.0f),
                        range: 4.0f);

                case SkillIds.ChainLightning:
                    return new CompositeSkill(
                        SkillIds.ChainLightning, "연쇄 번개",
                        new CooldownTrigger(1.5f),
                        new ClosestEnemyTargeter(),
                        new ChainLightningEffect(baseDamage: 28f, chainCount: 4, jumpRadius: 5.0f),
                        range: 8.0f);

                case SkillIds.Fireball:
                default:
                    return new CompositeSkill(
                        SkillIds.Fireball, "화염구",
                        new CooldownTrigger(1.2f),
                        new ClosestEnemyTargeter(),
                        new FireballEffect(baseDamage: 35f, radius: 1.6f, speed: 14f),
                        range: 9.0f);
            }
        }
    }
}

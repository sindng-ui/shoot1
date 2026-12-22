namespace HappyShoot.Domain.Entities
{
    public enum MonsterType
    {
        Slime = 0,       // Standard melee (balanced HP, balanced speed)
        Bat = 1,         // Swarm flyer (low HP, very fast speed)
        Skeleton = 2,    // Ranged shooter (medium HP, keeps distance, shoots bones)
        Golem = 3,       // Heavy tank (very high HP, slow speed, high contact damage)
        Boss = 4,        // Epic Boss (massive HP, rush patterns, barrage)
        FireImp = 5,     // Phase 2 wave 1: fast flame imp (medium HP, fast, aggressive)
        ToxicSpider = 6, // Phase 2 wave 2: toxic spider (high HP, pack tactics)
        DarkKnight = 7,  // Phase 2 wave 3: armored dark knight (very high HP, slow, lethal)
        Wraith = 8,      // Phase 3 wave 1: ethereal ghost (fast speed, stealth zigzag)
        Necromancer = 9, // Phase 3 wave 2: death mage (shoots cursed soul orbs)
        Abomination = 10,// Phase 3 wave 3: flesh colossus (colossal HP & high damage)
        Reaper = 11,     // Phase 3 wave 4: scythe reaper (high speed dash & lethal damage)
        Boss3 = 12,      // Final Boss: Arch-Lich King
        Boss2 = 13,      // Phase 2 Boss: Venom Queen Arachne
        // Act 2: Bastion Siege Monsters
        BatteringRamGolem = 14, // Massive siege golem, marches directly to the Core
        BomberGoblin = 15,      // Fast suicide bomber goblin, primes and explodes at Core
        IroncladPhalanx = 16,   // Heavy armored shieldbearer, guards frontal 160° from projectiles
        BoneMortar = 17,        // Long-range skeletal artillery, bombards Core from afar
        // Act 2: Boss Balthazar & Rail Shooter Escape
        BossDreadJuggernaut = 18,  // Phase 1: Colossal dread siege tank targeting the Core
        BossBerserkBalthazar = 19, // Phase 2: Dual-axe berserk iron warlord
        PursuitGargoyle = 20,      // Step 5: Fast aerial predator pursuing the Dimensional Carriage
        // Act 3: Volcanic Caldera
        MagmaSlime = 21,           // Splits lava splash on death
        ObsidianGolem = 22,        // Heavy volcanic armor colossus
        CinderWyvern = 23,         // Fast flying flame-spitter
        BossIgnisLord = 24,        // Act 3 Boss: Volcanic Lord Ignis
        // Act 4: Void Citadel
        VoidStalker = 25,          // High-speed void hunter
        RiftWeaver = 26,           // Ranged 3-way void orb caster
        AbyssalKnight = 27,        // Heavy armored void vanguard
        BossOblivionEmperor = 28   // Act 4 Final True Boss: Void Emperor Oblivion
    }

    /// <summary>
    /// Target preference for monster AI in Act 2 Bastion defense.
    /// </summary>
    public enum MonsterTargetType
    {
        Player = 0,        // Prioritizes attacking the player
        Core = 1,          // Ignores player and rushes the Arcane Core
        HybridClosest = 2  // Targets whichever is closer (Player or Core)
    }

    /// <summary>
    /// Pure C# configuration data describing a monster archetype.
    /// </summary>
    public class MonsterDefinition
    {
        public MonsterType Type { get; }
        public string Name { get; }
        public float BaseMaxHealth { get; }
        public float BaseMoveSpeed { get; }
        public float BaseDamage { get; }
        public float Radius { get; }
        public int ExpValue { get; }
        public int GoldValue { get; }
        public bool IsRanged { get; }
        public float PreferredDistance { get; }
        public float AttackInterval { get; }
        public MonsterTargetType DefaultTargetType { get; }

        public MonsterDefinition(
            MonsterType type,
            string name,
            float baseMaxHealth,
            float baseMoveSpeed,
            float baseDamage,
            float radius,
            int expValue,
            int goldValue,
            bool isRanged = false,
            float preferredDistance = 0f,
            float attackInterval = 1.5f,
            MonsterTargetType defaultTargetType = MonsterTargetType.Player)
        {
            Type = type;
            Name = name;
            BaseMaxHealth = baseMaxHealth;
            BaseMoveSpeed = baseMoveSpeed;
            BaseDamage = baseDamage;
            Radius = radius;
            ExpValue = expValue;
            GoldValue = goldValue;
            IsRanged = isRanged;
            PreferredDistance = preferredDistance;
            AttackInterval = attackInterval;
            DefaultTargetType = defaultTargetType;
        }

        public static MonsterDefinition Slime => new MonsterDefinition(
            MonsterType.Slime, "Slime", baseMaxHealth: 30f, baseMoveSpeed: 2.5f, baseDamage: 8f, radius: 0.4f, expValue: 1, goldValue: 1);

        public static MonsterDefinition Bat => new MonsterDefinition(
            MonsterType.Bat, "Bat", baseMaxHealth: 15f, baseMoveSpeed: 4.05f, baseDamage: 5f, radius: 0.3f, expValue: 1, goldValue: 1);

        public static MonsterDefinition Skeleton => new MonsterDefinition(
            MonsterType.Skeleton, "Skeleton", baseMaxHealth: 45f, baseMoveSpeed: 1.8f, baseDamage: 12f, radius: 0.45f, expValue: 2, goldValue: 2, isRanged: true, preferredDistance: 4.5f, attackInterval: 2.0f);

        public static MonsterDefinition Golem => new MonsterDefinition(
            MonsterType.Golem, "Golem", baseMaxHealth: 160f, baseMoveSpeed: 1.2f, baseDamage: 22f, radius: 0.7f, expValue: 4, goldValue: 5);

        // Phase 2 Wave 1: Fast flame imp - medium HP, very fast, aggressive
        public static MonsterDefinition FireImp => new MonsterDefinition(
            MonsterType.FireImp, "Fire Imp", baseMaxHealth: 150f, baseMoveSpeed: 3.8f, baseDamage: 18f, radius: 0.38f, expValue: 5, goldValue: 6);

        // Phase 2 Wave 2: Toxic spider - high HP, slower, comes in packs
        public static MonsterDefinition ToxicSpider => new MonsterDefinition(
            MonsterType.ToxicSpider, "Toxic Spider", baseMaxHealth: 280f, baseMoveSpeed: 2.2f, baseDamage: 20f, radius: 0.52f, expValue: 8, goldValue: 9);

        // Phase 2 Wave 3: Dark Knight - very high HP, armored, shoots dark slashes
        public static MonsterDefinition DarkKnight => new MonsterDefinition(
            MonsterType.DarkKnight, "Dark Knight", baseMaxHealth: 600f, baseMoveSpeed: 1.5f, baseDamage: 35f, radius: 0.75f, expValue: 14, goldValue: 18, isRanged: true, preferredDistance: 4.8f, attackInterval: 2.5f);

        // Phase 3 Wave 1: Wraith - ethereal ghost, fast speed, stealth zigzag
        public static MonsterDefinition Wraith => new MonsterDefinition(
            MonsterType.Wraith, "Wraith", baseMaxHealth: 450f, baseMoveSpeed: 3.6f, baseDamage: 25f, radius: 0.42f, expValue: 18, goldValue: 20);

        // Phase 3 Wave 2: Necromancer - death mage, shoots cursed soul orbs
        public static MonsterDefinition Necromancer => new MonsterDefinition(
            MonsterType.Necromancer, "Necromancer", baseMaxHealth: 700f, baseMoveSpeed: 1.8f, baseDamage: 30f, radius: 0.50f, expValue: 25, goldValue: 30, isRanged: true, preferredDistance: 5.0f, attackInterval: 2.2f);

        // Phase 3 Wave 3: Abomination - flesh colossus, colossal HP & high damage
        public static MonsterDefinition Abomination => new MonsterDefinition(
            MonsterType.Abomination, "Abomination", baseMaxHealth: 1500f, baseMoveSpeed: 1.3f, baseDamage: 55f, radius: 0.85f, expValue: 40, goldValue: 50);

        // Phase 3 Wave 4: Reaper - scythe reaper, high speed dash & lethal damage
        public static MonsterDefinition Reaper => new MonsterDefinition(
            MonsterType.Reaper, "Reaper", baseMaxHealth: 950f, baseMoveSpeed: 3.8f, baseDamage: 60f, radius: 0.55f, expValue: 45, goldValue: 55);

        // Act 2 Bastion Siege Monsters
        public static MonsterDefinition BatteringRamGolem => new MonsterDefinition(
            MonsterType.BatteringRamGolem, "Battering Ram Golem", baseMaxHealth: 3500f, baseMoveSpeed: 1.1f, baseDamage: 50f, radius: 0.85f, expValue: 60, goldValue: 80, defaultTargetType: MonsterTargetType.Core);

        public static MonsterDefinition BomberGoblin => new MonsterDefinition(
            MonsterType.BomberGoblin, "Bomber Goblin", baseMaxHealth: 450f, baseMoveSpeed: 4.0f, baseDamage: 0f, radius: 0.45f, expValue: 20, goldValue: 30, defaultTargetType: MonsterTargetType.Core);

        public static MonsterDefinition IroncladPhalanx => new MonsterDefinition(
            MonsterType.IroncladPhalanx, "Ironclad Phalanx", baseMaxHealth: 1800f, baseMoveSpeed: 1.6f, baseDamage: 25f, radius: 0.65f, expValue: 40, goldValue: 50, defaultTargetType: MonsterTargetType.HybridClosest);

        public static MonsterDefinition BoneMortar => new MonsterDefinition(
            MonsterType.BoneMortar, "Bone Mortar", baseMaxHealth: 800f, baseMoveSpeed: 0.9f, baseDamage: 35f, radius: 0.50f, expValue: 35, goldValue: 45, isRanged: true, preferredDistance: 10.0f, attackInterval: 3.5f, defaultTargetType: MonsterTargetType.Core);

        // Act 2 Boss Balthazar
        public static MonsterDefinition BossDreadJuggernaut => new MonsterDefinition(
            MonsterType.BossDreadJuggernaut, "Dread Juggernaut", baseMaxHealth: 65000f, baseMoveSpeed: 1.4f, baseDamage: 55f, radius: 1.6f, expValue: 1500, goldValue: 5000, isRanged: true, preferredDistance: 6.0f, attackInterval: 2.5f, defaultTargetType: MonsterTargetType.Core);

        public static MonsterDefinition BossBerserkBalthazar => new MonsterDefinition(
            MonsterType.BossBerserkBalthazar, "Iron Warlord Balthazar", baseMaxHealth: 40000f, baseMoveSpeed: 3.8f, baseDamage: 70f, radius: 1.1f, expValue: 2500, goldValue: 10000, isRanged: false, preferredDistance: 0f, attackInterval: 0.8f, defaultTargetType: MonsterTargetType.HybridClosest);

        // Act 2 Step 5 Rail Shooter Pursuit Monster
        public static MonsterDefinition PursuitGargoyle => new MonsterDefinition(
            MonsterType.PursuitGargoyle, "Pursuit Gargoyle", baseMaxHealth: 450f, baseMoveSpeed: 5.0f, baseDamage: 25f, radius: 0.45f, expValue: 25, goldValue: 35, defaultTargetType: MonsterTargetType.HybridClosest);

        // Act 3: Volcanic Caldera Monsters & Boss
        public static MonsterDefinition MagmaSlime => new MonsterDefinition(
            MonsterType.MagmaSlime, "Magma Slime", baseMaxHealth: 550f, baseMoveSpeed: 2.7f, baseDamage: 26f, radius: 0.45f, expValue: 20, goldValue: 24);

        public static MonsterDefinition ObsidianGolem => new MonsterDefinition(
            MonsterType.ObsidianGolem, "Obsidian Golem", baseMaxHealth: 2200f, baseMoveSpeed: 1.2f, baseDamage: 44f, radius: 0.78f, expValue: 45, goldValue: 60);

        public static MonsterDefinition CinderWyvern => new MonsterDefinition(
            MonsterType.CinderWyvern, "Cinder Wyvern", baseMaxHealth: 900f, baseMoveSpeed: 3.3f, baseDamage: 34f, radius: 0.52f, expValue: 35, goldValue: 45, isRanged: true, preferredDistance: 6.2f, attackInterval: 2.3f);

        public static MonsterDefinition BossIgnisLord => new MonsterDefinition(
            MonsterType.BossIgnisLord, "Volcanic Lord Ignis", baseMaxHealth: 85000f, baseMoveSpeed: 2.3f, baseDamage: 72f, radius: 1.45f, expValue: 2200, goldValue: 6000, isRanged: true, preferredDistance: 5.5f, attackInterval: 2.0f);

        // Act 4: Void Citadel Monsters & Final True Boss
        public static MonsterDefinition VoidStalker => new MonsterDefinition(
            MonsterType.VoidStalker, "Void Stalker", baseMaxHealth: 1100f, baseMoveSpeed: 4.3f, baseDamage: 38f, radius: 0.44f, expValue: 40, goldValue: 55);

        public static MonsterDefinition RiftWeaver => new MonsterDefinition(
            MonsterType.RiftWeaver, "Rift Weaver", baseMaxHealth: 1350f, baseMoveSpeed: 2.0f, baseDamage: 42f, radius: 0.50f, expValue: 50, goldValue: 65, isRanged: true, preferredDistance: 6.5f, attackInterval: 2.1f);

        public static MonsterDefinition AbyssalKnight => new MonsterDefinition(
            MonsterType.AbyssalKnight, "Abyssal Knight", baseMaxHealth: 3200f, baseMoveSpeed: 1.7f, baseDamage: 58f, radius: 0.80f, expValue: 70, goldValue: 90);

        public static MonsterDefinition BossOblivionEmperor => new MonsterDefinition(
            MonsterType.BossOblivionEmperor, "Void Emperor Oblivion", baseMaxHealth: 130000f, baseMoveSpeed: 2.5f, baseDamage: 85f, radius: 1.55f, expValue: 4000, goldValue: 12000, isRanged: true, preferredDistance: 6.0f, attackInterval: 1.8f);

        public static MonsterDefinition GetDefinition(MonsterType type) => FromConfig(type, null);

        public static MonsterDefinition CreateBoss(string name, float hp, float speed, float damage, int exp, int gold)
        {
            return new MonsterDefinition(MonsterType.Boss, name, hp, speed, damage, radius: 1.0f, exp, gold, isRanged: false, preferredDistance: 0f, attackInterval: 1.2f);
        }

        public static MonsterDefinition CreateBoss3(string name, float hp, float speed, float damage, int exp, int gold)
        {
            return new MonsterDefinition(MonsterType.Boss3, name, hp, speed, damage, radius: 1.25f, exp, gold, isRanged: true, preferredDistance: 5.5f, attackInterval: 1.8f);
        }

        public static MonsterDefinition CreateBoss2(string name, float hp, float speed, float damage, int exp, int gold)
        {
            return new MonsterDefinition(MonsterType.Boss2, name, hp, speed, damage, radius: 1.1f, exp, gold, isRanged: false, preferredDistance: 0f, attackInterval: 1.0f);
        }

        public static MonsterDefinition FromConfig(MonsterType type, MonsterTuningConfigData cfg)
        {
            if (cfg == null)
            {
                switch (type)
                {
                    case MonsterType.Boss: return CreateBoss("Goblin King", 1200f, 2.0f, 25f, 40, 100);
                    case MonsterType.Boss2: return CreateBoss2("Dragon Fiend", 7500f, 2.6f, 50f, 200, 800);
                    case MonsterType.Boss3: return CreateBoss3("Arch-Lich Malakar", 45000f, 2.8f, 80f, 800, 3000);
                    case MonsterType.BossDreadJuggernaut: return BossDreadJuggernaut;
                    case MonsterType.BossBerserkBalthazar: return BossBerserkBalthazar;
                    case MonsterType.Bat: return new MonsterDefinition(MonsterType.Bat, "Bat", 15f, 3.2f, 8f, 0.3f, 1, 1);
                    case MonsterType.Skeleton: return new MonsterDefinition(MonsterType.Skeleton, "Skeleton", 35f, 1.4f, 12f, 0.45f, 2, 2, isRanged: true, preferredDistance: 4.5f, attackInterval: 2.0f);
                    case MonsterType.Golem: return new MonsterDefinition(MonsterType.Golem, "Golem", 120f, 0.9f, 20f, 0.7f, 5, 5);
                    case MonsterType.FireImp: return new MonsterDefinition(MonsterType.FireImp, "Fire Imp", 50f, 2.4f, 15f, 0.38f, 3, 3);
                    case MonsterType.ToxicSpider: return new MonsterDefinition(MonsterType.ToxicSpider, "Toxic Spider", 90f, 1.8f, 18f, 0.52f, 4, 4);
                    case MonsterType.DarkKnight: return new MonsterDefinition(MonsterType.DarkKnight, "Dark Knight", 220f, 1.2f, 30f, 0.75f, 8, 8, isRanged: true, preferredDistance: 4.8f, attackInterval: 2.5f);
                    case MonsterType.Wraith: return Wraith;
                    case MonsterType.Necromancer: return Necromancer;
                    case MonsterType.Abomination: return Abomination;
                    case MonsterType.Reaper: return Reaper;
                    case MonsterType.BatteringRamGolem: return BatteringRamGolem;
                    case MonsterType.BomberGoblin: return BomberGoblin;
                    case MonsterType.IroncladPhalanx: return IroncladPhalanx;
                    case MonsterType.BoneMortar: return BoneMortar;
                    case MonsterType.PursuitGargoyle: return PursuitGargoyle;
                    case MonsterType.MagmaSlime: return MagmaSlime;
                    case MonsterType.ObsidianGolem: return ObsidianGolem;
                    case MonsterType.CinderWyvern: return CinderWyvern;
                    case MonsterType.BossIgnisLord: return BossIgnisLord;
                    case MonsterType.VoidStalker: return VoidStalker;
                    case MonsterType.RiftWeaver: return RiftWeaver;
                    case MonsterType.AbyssalKnight: return AbyssalKnight;
                    case MonsterType.BossOblivionEmperor: return BossOblivionEmperor;
                    default: return Slime;
                }
            }

            switch (type)
            {
                case MonsterType.Bat:
                    return new MonsterDefinition(MonsterType.Bat, "Bat", cfg.Bat.MaxHealth, cfg.Bat.MoveSpeed, cfg.Bat.ContactDamage, 0.3f, cfg.Bat.ExpValue, cfg.Bat.GoldValue);
                case MonsterType.Skeleton:
                    return new MonsterDefinition(MonsterType.Skeleton, "Skeleton", cfg.Skeleton.MaxHealth, cfg.Skeleton.MoveSpeed, cfg.Skeleton.ContactDamage, 0.45f, cfg.Skeleton.ExpValue, cfg.Skeleton.GoldValue, isRanged: true, preferredDistance: 4.5f, attackInterval: 2.0f);
                case MonsterType.Golem:
                    return new MonsterDefinition(MonsterType.Golem, "Golem", cfg.Golem.MaxHealth, cfg.Golem.MoveSpeed, cfg.Golem.ContactDamage, 0.7f, cfg.Golem.ExpValue, cfg.Golem.GoldValue);
                case MonsterType.FireImp:
                    return new MonsterDefinition(MonsterType.FireImp, "Fire Imp", cfg.FireImp.MaxHealth, cfg.FireImp.MoveSpeed, cfg.FireImp.ContactDamage, 0.38f, cfg.FireImp.ExpValue, cfg.FireImp.GoldValue);
                case MonsterType.ToxicSpider:
                    return new MonsterDefinition(MonsterType.ToxicSpider, "Toxic Spider", cfg.ToxicSpider.MaxHealth, cfg.ToxicSpider.MoveSpeed, cfg.ToxicSpider.ContactDamage, 0.52f, cfg.ToxicSpider.ExpValue, cfg.ToxicSpider.GoldValue);
                case MonsterType.DarkKnight:
                    return new MonsterDefinition(MonsterType.DarkKnight, "Dark Knight", cfg.DarkKnight.MaxHealth, cfg.DarkKnight.MoveSpeed, cfg.DarkKnight.ContactDamage, 0.75f, cfg.DarkKnight.ExpValue, cfg.DarkKnight.GoldValue, isRanged: true, preferredDistance: 4.8f, attackInterval: 2.5f);
                case MonsterType.Boss:
                    return CreateBoss("Goblin King", cfg.Boss.MaxHealth, cfg.Boss.MoveSpeed, cfg.Boss.ContactDamage, cfg.Boss.ExpValue, cfg.Boss.GoldValue);
                case MonsterType.Boss2:
                    return CreateBoss2("Dragon Fiend", cfg.Boss2 != null ? cfg.Boss2.MaxHealth : 7500f, cfg.Boss2 != null ? cfg.Boss2.MoveSpeed : 2.6f, cfg.Boss2 != null ? cfg.Boss2.ContactDamage : 50f, cfg.Boss2 != null ? cfg.Boss2.ExpValue : 200, cfg.Boss2 != null ? cfg.Boss2.GoldValue : 800);
                case MonsterType.Boss3:
                    return CreateBoss3("Arch-Lich Malakar", cfg.Boss3 != null ? cfg.Boss3.MaxHealth : 45000f, cfg.Boss3 != null ? cfg.Boss3.MoveSpeed : 2.8f, cfg.Boss3 != null ? cfg.Boss3.ContactDamage : 80f, cfg.Boss3 != null ? cfg.Boss3.ExpValue : 800, cfg.Boss3 != null ? cfg.Boss3.GoldValue : 3000);
                case MonsterType.BossDreadJuggernaut:
                    return BossDreadJuggernaut;
                case MonsterType.BossBerserkBalthazar:
                    return BossBerserkBalthazar;
                case MonsterType.BatteringRamGolem:
                    return BatteringRamGolem;
                case MonsterType.BomberGoblin:
                    return BomberGoblin;
                case MonsterType.IroncladPhalanx:
                    return IroncladPhalanx;
                case MonsterType.BoneMortar:
                    return BoneMortar;
                case MonsterType.Wraith:
                    return Wraith;
                case MonsterType.Necromancer:
                    return Necromancer;
                case MonsterType.Abomination:
                    return Abomination;
                case MonsterType.Reaper:
                    return Reaper;
                case MonsterType.PursuitGargoyle:
                    return PursuitGargoyle;
                case MonsterType.MagmaSlime:
                    return MagmaSlime;
                case MonsterType.ObsidianGolem:
                    return ObsidianGolem;
                case MonsterType.CinderWyvern:
                    return CinderWyvern;
                case MonsterType.BossIgnisLord:
                    return BossIgnisLord;
                case MonsterType.VoidStalker:
                    return VoidStalker;
                case MonsterType.RiftWeaver:
                    return RiftWeaver;
                case MonsterType.AbyssalKnight:
                    return AbyssalKnight;
                case MonsterType.BossOblivionEmperor:
                    return BossOblivionEmperor;
                case MonsterType.Slime:
                default:
                    return new MonsterDefinition(MonsterType.Slime, "Slime", cfg.Slime.MaxHealth, cfg.Slime.MoveSpeed, cfg.Slime.ContactDamage, 0.4f, cfg.Slime.ExpValue, cfg.Slime.GoldValue);
            }
        }
    }
}

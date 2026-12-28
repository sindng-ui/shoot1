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
    /// All 29 species lookups delegate to O(1) MonsterArchetypeCatalog with zero MonsterType switches.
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

        public static MonsterDefinition Slime => MonsterArchetypeCatalog.GetBaseDefinition(MonsterType.Slime);
        public static MonsterDefinition Bat => MonsterArchetypeCatalog.GetBaseDefinition(MonsterType.Bat);
        public static MonsterDefinition Skeleton => MonsterArchetypeCatalog.GetBaseDefinition(MonsterType.Skeleton);
        public static MonsterDefinition Golem => MonsterArchetypeCatalog.GetBaseDefinition(MonsterType.Golem);
        public static MonsterDefinition FireImp => MonsterArchetypeCatalog.GetBaseDefinition(MonsterType.FireImp);
        public static MonsterDefinition ToxicSpider => MonsterArchetypeCatalog.GetBaseDefinition(MonsterType.ToxicSpider);
        public static MonsterDefinition DarkKnight => MonsterArchetypeCatalog.GetBaseDefinition(MonsterType.DarkKnight);
        public static MonsterDefinition Wraith => MonsterArchetypeCatalog.GetBaseDefinition(MonsterType.Wraith);
        public static MonsterDefinition Necromancer => MonsterArchetypeCatalog.GetBaseDefinition(MonsterType.Necromancer);
        public static MonsterDefinition Abomination => MonsterArchetypeCatalog.GetBaseDefinition(MonsterType.Abomination);
        public static MonsterDefinition Reaper => MonsterArchetypeCatalog.GetBaseDefinition(MonsterType.Reaper);
        public static MonsterDefinition BatteringRamGolem => MonsterArchetypeCatalog.GetBaseDefinition(MonsterType.BatteringRamGolem);
        public static MonsterDefinition BomberGoblin => MonsterArchetypeCatalog.GetBaseDefinition(MonsterType.BomberGoblin);
        public static MonsterDefinition IroncladPhalanx => MonsterArchetypeCatalog.GetBaseDefinition(MonsterType.IroncladPhalanx);
        public static MonsterDefinition BoneMortar => MonsterArchetypeCatalog.GetBaseDefinition(MonsterType.BoneMortar);
        public static MonsterDefinition BossDreadJuggernaut => MonsterArchetypeCatalog.GetBaseDefinition(MonsterType.BossDreadJuggernaut);
        public static MonsterDefinition BossBerserkBalthazar => MonsterArchetypeCatalog.GetBaseDefinition(MonsterType.BossBerserkBalthazar);
        public static MonsterDefinition PursuitGargoyle => MonsterArchetypeCatalog.GetBaseDefinition(MonsterType.PursuitGargoyle);
        public static MonsterDefinition MagmaSlime => MonsterArchetypeCatalog.GetBaseDefinition(MonsterType.MagmaSlime);
        public static MonsterDefinition ObsidianGolem => MonsterArchetypeCatalog.GetBaseDefinition(MonsterType.ObsidianGolem);
        public static MonsterDefinition CinderWyvern => MonsterArchetypeCatalog.GetBaseDefinition(MonsterType.CinderWyvern);
        public static MonsterDefinition BossIgnisLord => MonsterArchetypeCatalog.GetBaseDefinition(MonsterType.BossIgnisLord);
        public static MonsterDefinition VoidStalker => MonsterArchetypeCatalog.GetBaseDefinition(MonsterType.VoidStalker);
        public static MonsterDefinition RiftWeaver => MonsterArchetypeCatalog.GetBaseDefinition(MonsterType.RiftWeaver);
        public static MonsterDefinition AbyssalKnight => MonsterArchetypeCatalog.GetBaseDefinition(MonsterType.AbyssalKnight);
        public static MonsterDefinition BossOblivionEmperor => MonsterArchetypeCatalog.GetBaseDefinition(MonsterType.BossOblivionEmperor);

        public static MonsterDefinition GetDefinition(MonsterType type) => MonsterArchetypeCatalog.GetNullConfigDefinition(type);

        public static MonsterDefinition FromConfig(MonsterType type, MonsterTuningConfigData cfg) => MonsterArchetypeCatalog.ResolveFromConfig(type, cfg);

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
    }
}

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

        private static readonly MonsterDefinition _slime = new MonsterDefinition(
            MonsterType.Slime, "Slime", baseMaxHealth: 30f, baseMoveSpeed: 2.5f, baseDamage: 8f, radius: 0.4f, expValue: 1, goldValue: 1);
        private static readonly MonsterDefinition _bat = new MonsterDefinition(
            MonsterType.Bat, "Bat", baseMaxHealth: 15f, baseMoveSpeed: 4.05f, baseDamage: 5f, radius: 0.3f, expValue: 1, goldValue: 1);
        private static readonly MonsterDefinition _skeleton = new MonsterDefinition(
            MonsterType.Skeleton, "Skeleton", baseMaxHealth: 45f, baseMoveSpeed: 1.8f, baseDamage: 12f, radius: 0.45f, expValue: 2, goldValue: 2, isRanged: true, preferredDistance: 4.5f, attackInterval: 2.0f);
        private static readonly MonsterDefinition _golem = new MonsterDefinition(
            MonsterType.Golem, "Golem", baseMaxHealth: 160f, baseMoveSpeed: 1.2f, baseDamage: 22f, radius: 0.7f, expValue: 4, goldValue: 5);
        private static readonly MonsterDefinition _fireImp = new MonsterDefinition(
            MonsterType.FireImp, "Fire Imp", baseMaxHealth: 150f, baseMoveSpeed: 3.8f, baseDamage: 18f, radius: 0.38f, expValue: 5, goldValue: 6);
        private static readonly MonsterDefinition _toxicSpider = new MonsterDefinition(
            MonsterType.ToxicSpider, "Toxic Spider", baseMaxHealth: 280f, baseMoveSpeed: 2.2f, baseDamage: 20f, radius: 0.52f, expValue: 8, goldValue: 9);
        private static readonly MonsterDefinition _darkKnight = new MonsterDefinition(
            MonsterType.DarkKnight, "Dark Knight", baseMaxHealth: 600f, baseMoveSpeed: 1.5f, baseDamage: 35f, radius: 0.75f, expValue: 14, goldValue: 18, isRanged: true, preferredDistance: 4.8f, attackInterval: 2.5f);
        private static readonly MonsterDefinition _wraith = new MonsterDefinition(
            MonsterType.Wraith, "Wraith", baseMaxHealth: 450f, baseMoveSpeed: 3.6f, baseDamage: 25f, radius: 0.42f, expValue: 18, goldValue: 20);
        private static readonly MonsterDefinition _necromancer = new MonsterDefinition(
            MonsterType.Necromancer, "Necromancer", baseMaxHealth: 700f, baseMoveSpeed: 1.8f, baseDamage: 30f, radius: 0.50f, expValue: 25, goldValue: 30, isRanged: true, preferredDistance: 5.0f, attackInterval: 2.2f);
        private static readonly MonsterDefinition _abomination = new MonsterDefinition(
            MonsterType.Abomination, "Abomination", baseMaxHealth: 1500f, baseMoveSpeed: 1.3f, baseDamage: 55f, radius: 0.85f, expValue: 40, goldValue: 50);
        private static readonly MonsterDefinition _reaper = new MonsterDefinition(
            MonsterType.Reaper, "Reaper", baseMaxHealth: 950f, baseMoveSpeed: 3.8f, baseDamage: 60f, radius: 0.55f, expValue: 45, goldValue: 55);
        private static readonly MonsterDefinition _batteringRamGolem = new MonsterDefinition(
            MonsterType.BatteringRamGolem, "Battering Ram Golem", baseMaxHealth: 3500f, baseMoveSpeed: 1.1f, baseDamage: 50f, radius: 0.85f, expValue: 60, goldValue: 80, defaultTargetType: MonsterTargetType.Core);
        private static readonly MonsterDefinition _bomberGoblin = new MonsterDefinition(
            MonsterType.BomberGoblin, "Bomber Goblin", baseMaxHealth: 450f, baseMoveSpeed: 4.0f, baseDamage: 0f, radius: 0.45f, expValue: 20, goldValue: 30, defaultTargetType: MonsterTargetType.Core);
        private static readonly MonsterDefinition _ironcladPhalanx = new MonsterDefinition(
            MonsterType.IroncladPhalanx, "Ironclad Phalanx", baseMaxHealth: 1800f, baseMoveSpeed: 1.6f, baseDamage: 25f, radius: 0.65f, expValue: 40, goldValue: 50, defaultTargetType: MonsterTargetType.HybridClosest);
        private static readonly MonsterDefinition _boneMortar = new MonsterDefinition(
            MonsterType.BoneMortar, "Bone Mortar", baseMaxHealth: 800f, baseMoveSpeed: 0.9f, baseDamage: 35f, radius: 0.50f, expValue: 35, goldValue: 45, isRanged: true, preferredDistance: 10.0f, attackInterval: 3.5f, defaultTargetType: MonsterTargetType.Core);
        private static readonly MonsterDefinition _bossDreadJuggernaut = new MonsterDefinition(
            MonsterType.BossDreadJuggernaut, "Dread Juggernaut", baseMaxHealth: 65000f, baseMoveSpeed: 1.4f, baseDamage: 55f, radius: 1.6f, expValue: 1500, goldValue: 5000, isRanged: true, preferredDistance: 6.0f, attackInterval: 2.5f, defaultTargetType: MonsterTargetType.Core);
        private static readonly MonsterDefinition _bossBerserkBalthazar = new MonsterDefinition(
            MonsterType.BossBerserkBalthazar, "Iron Warlord Balthazar", baseMaxHealth: 40000f, baseMoveSpeed: 3.8f, baseDamage: 70f, radius: 1.1f, expValue: 2500, goldValue: 10000, isRanged: false, preferredDistance: 0f, attackInterval: 0.8f, defaultTargetType: MonsterTargetType.HybridClosest);
        private static readonly MonsterDefinition _pursuitGargoyle = new MonsterDefinition(
            MonsterType.PursuitGargoyle, "Pursuit Gargoyle", baseMaxHealth: 450f, baseMoveSpeed: 5.0f, baseDamage: 25f, radius: 0.45f, expValue: 25, goldValue: 35, defaultTargetType: MonsterTargetType.HybridClosest);
        private static readonly MonsterDefinition _magmaSlime = new MonsterDefinition(
            MonsterType.MagmaSlime, "Magma Slime", baseMaxHealth: 550f, baseMoveSpeed: 2.7f, baseDamage: 26f, radius: 0.45f, expValue: 20, goldValue: 24);
        private static readonly MonsterDefinition _obsidianGolem = new MonsterDefinition(
            MonsterType.ObsidianGolem, "Obsidian Golem", baseMaxHealth: 2200f, baseMoveSpeed: 1.2f, baseDamage: 44f, radius: 0.78f, expValue: 45, goldValue: 60);
        private static readonly MonsterDefinition _cinderWyvern = new MonsterDefinition(
            MonsterType.CinderWyvern, "Cinder Wyvern", baseMaxHealth: 900f, baseMoveSpeed: 3.3f, baseDamage: 34f, radius: 0.52f, expValue: 35, goldValue: 45, isRanged: true, preferredDistance: 6.2f, attackInterval: 2.3f);
        private static readonly MonsterDefinition _bossIgnisLord = new MonsterDefinition(
            MonsterType.BossIgnisLord, "Volcanic Lord Ignis", baseMaxHealth: 85000f, baseMoveSpeed: 2.3f, baseDamage: 72f, radius: 1.45f, expValue: 2200, goldValue: 6000, isRanged: true, preferredDistance: 5.5f, attackInterval: 2.0f);
        private static readonly MonsterDefinition _voidStalker = new MonsterDefinition(
            MonsterType.VoidStalker, "Void Stalker", baseMaxHealth: 1100f, baseMoveSpeed: 4.3f, baseDamage: 38f, radius: 0.44f, expValue: 40, goldValue: 55);
        private static readonly MonsterDefinition _riftWeaver = new MonsterDefinition(
            MonsterType.RiftWeaver, "Rift Weaver", baseMaxHealth: 1350f, baseMoveSpeed: 2.0f, baseDamage: 42f, radius: 0.50f, expValue: 50, goldValue: 65, isRanged: true, preferredDistance: 6.5f, attackInterval: 2.1f);
        private static readonly MonsterDefinition _abyssalKnight = new MonsterDefinition(
            MonsterType.AbyssalKnight, "Abyssal Knight", baseMaxHealth: 3200f, baseMoveSpeed: 1.7f, baseDamage: 58f, radius: 0.80f, expValue: 70, goldValue: 90);
        private static readonly MonsterDefinition _bossOblivionEmperor = new MonsterDefinition(
            MonsterType.BossOblivionEmperor, "Void Emperor Oblivion", baseMaxHealth: 130000f, baseMoveSpeed: 2.5f, baseDamage: 85f, radius: 1.55f, expValue: 4000, goldValue: 12000, isRanged: true, preferredDistance: 6.0f, attackInterval: 1.8f);

        // Cached null-config defaults preserving exact historical FromConfig(type, null) values
        private static readonly MonsterDefinition _nullCfgBoss = CreateBoss("Goblin King", 1200f, 2.0f, 25f, 40, 100);
        private static readonly MonsterDefinition _nullCfgBoss2 = CreateBoss2("Dragon Fiend", 7500f, 2.6f, 50f, 200, 800);
        private static readonly MonsterDefinition _nullCfgBoss3 = CreateBoss3("Arch-Lich Malakar", 45000f, 2.8f, 80f, 800, 3000);
        private static readonly MonsterDefinition _nullCfgBat = new MonsterDefinition(MonsterType.Bat, "Bat", 15f, 3.2f, 8f, 0.3f, 1, 1);
        private static readonly MonsterDefinition _nullCfgSkeleton = new MonsterDefinition(MonsterType.Skeleton, "Skeleton", 35f, 1.4f, 12f, 0.45f, 2, 2, isRanged: true, preferredDistance: 4.5f, attackInterval: 2.0f);
        private static readonly MonsterDefinition _nullCfgGolem = new MonsterDefinition(MonsterType.Golem, "Golem", 120f, 0.9f, 20f, 0.7f, 5, 5);
        private static readonly MonsterDefinition _nullCfgFireImp = new MonsterDefinition(MonsterType.FireImp, "Fire Imp", 50f, 2.4f, 15f, 0.38f, 3, 3);
        private static readonly MonsterDefinition _nullCfgToxicSpider = new MonsterDefinition(MonsterType.ToxicSpider, "Toxic Spider", 90f, 1.8f, 18f, 0.52f, 4, 4);
        private static readonly MonsterDefinition _nullCfgDarkKnight = new MonsterDefinition(MonsterType.DarkKnight, "Dark Knight", 220f, 1.2f, 30f, 0.75f, 8, 8, isRanged: true, preferredDistance: 4.8f, attackInterval: 2.5f);
        private static readonly MonsterDefinition[] _tuningCache = new MonsterDefinition[32];

        public static MonsterDefinition Slime => _slime;
        public static MonsterDefinition Bat => _bat;
        public static MonsterDefinition Skeleton => _skeleton;
        public static MonsterDefinition Golem => _golem;
        public static MonsterDefinition FireImp => _fireImp;
        public static MonsterDefinition ToxicSpider => _toxicSpider;
        public static MonsterDefinition DarkKnight => _darkKnight;
        public static MonsterDefinition Wraith => _wraith;
        public static MonsterDefinition Necromancer => _necromancer;
        public static MonsterDefinition Abomination => _abomination;
        public static MonsterDefinition Reaper => _reaper;
        public static MonsterDefinition BatteringRamGolem => _batteringRamGolem;
        public static MonsterDefinition BomberGoblin => _bomberGoblin;
        public static MonsterDefinition IroncladPhalanx => _ironcladPhalanx;
        public static MonsterDefinition BoneMortar => _boneMortar;
        public static MonsterDefinition BossDreadJuggernaut => _bossDreadJuggernaut;
        public static MonsterDefinition BossBerserkBalthazar => _bossBerserkBalthazar;
        public static MonsterDefinition PursuitGargoyle => _pursuitGargoyle;
        public static MonsterDefinition MagmaSlime => _magmaSlime;
        public static MonsterDefinition ObsidianGolem => _obsidianGolem;
        public static MonsterDefinition CinderWyvern => _cinderWyvern;
        public static MonsterDefinition BossIgnisLord => _bossIgnisLord;
        public static MonsterDefinition VoidStalker => _voidStalker;
        public static MonsterDefinition RiftWeaver => _riftWeaver;
        public static MonsterDefinition AbyssalKnight => _abyssalKnight;
        public static MonsterDefinition BossOblivionEmperor => _bossOblivionEmperor;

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

        private static MonsterDefinition GetOrUpdateCached(
            MonsterType type, string name, float hp, float speed, float damage,
            float radius, int exp, int gold,
            bool isRanged = false, float preferredDistance = 0f, float attackInterval = 1.5f)
        {
            int idx = (int)type;
            if ((uint)idx < (uint)_tuningCache.Length)
            {
                var cached = _tuningCache[idx];
                if (cached != null &&
                    cached.BaseMaxHealth == hp &&
                    cached.BaseMoveSpeed == speed &&
                    cached.BaseDamage == damage &&
                    cached.ExpValue == exp &&
                    cached.GoldValue == gold)
                {
                    return cached;
                }
                var created = new MonsterDefinition(type, name, hp, speed, damage, radius, exp, gold, isRanged, preferredDistance, attackInterval);
                _tuningCache[idx] = created;
                return created;
            }
            return new MonsterDefinition(type, name, hp, speed, damage, radius, exp, gold, isRanged, preferredDistance, attackInterval);
        }

        public static MonsterDefinition FromConfig(MonsterType type, MonsterTuningConfigData cfg)
        {
            if (cfg == null)
            {
                switch (type)
                {
                    case MonsterType.Boss: return _nullCfgBoss;
                    case MonsterType.Boss2: return _nullCfgBoss2;
                    case MonsterType.Boss3: return _nullCfgBoss3;
                    case MonsterType.BossDreadJuggernaut: return _bossDreadJuggernaut;
                    case MonsterType.BossBerserkBalthazar: return _bossBerserkBalthazar;
                    case MonsterType.Bat: return _nullCfgBat;
                    case MonsterType.Skeleton: return _nullCfgSkeleton;
                    case MonsterType.Golem: return _nullCfgGolem;
                    case MonsterType.FireImp: return _nullCfgFireImp;
                    case MonsterType.ToxicSpider: return _nullCfgToxicSpider;
                    case MonsterType.DarkKnight: return _nullCfgDarkKnight;
                    case MonsterType.Wraith: return _wraith;
                    case MonsterType.Necromancer: return _necromancer;
                    case MonsterType.Abomination: return _abomination;
                    case MonsterType.Reaper: return _reaper;
                    case MonsterType.BatteringRamGolem: return _batteringRamGolem;
                    case MonsterType.BomberGoblin: return _bomberGoblin;
                    case MonsterType.IroncladPhalanx: return _ironcladPhalanx;
                    case MonsterType.BoneMortar: return _boneMortar;
                    case MonsterType.PursuitGargoyle: return _pursuitGargoyle;
                    case MonsterType.MagmaSlime: return _magmaSlime;
                    case MonsterType.ObsidianGolem: return _obsidianGolem;
                    case MonsterType.CinderWyvern: return _cinderWyvern;
                    case MonsterType.BossIgnisLord: return _bossIgnisLord;
                    case MonsterType.VoidStalker: return _voidStalker;
                    case MonsterType.RiftWeaver: return _riftWeaver;
                    case MonsterType.AbyssalKnight: return _abyssalKnight;
                    case MonsterType.BossOblivionEmperor: return _bossOblivionEmperor;
                    default: return _slime;
                }
            }

            switch (type)
            {
                case MonsterType.Bat:
                    return GetOrUpdateCached(MonsterType.Bat, "Bat", cfg.Bat.MaxHealth, cfg.Bat.MoveSpeed, cfg.Bat.ContactDamage, 0.3f, cfg.Bat.ExpValue, cfg.Bat.GoldValue);
                case MonsterType.Skeleton:
                    return GetOrUpdateCached(MonsterType.Skeleton, "Skeleton", cfg.Skeleton.MaxHealth, cfg.Skeleton.MoveSpeed, cfg.Skeleton.ContactDamage, 0.45f, cfg.Skeleton.ExpValue, cfg.Skeleton.GoldValue, isRanged: true, preferredDistance: 4.5f, attackInterval: 2.0f);
                case MonsterType.Golem:
                    return GetOrUpdateCached(MonsterType.Golem, "Golem", cfg.Golem.MaxHealth, cfg.Golem.MoveSpeed, cfg.Golem.ContactDamage, 0.7f, cfg.Golem.ExpValue, cfg.Golem.GoldValue);
                case MonsterType.FireImp:
                    return GetOrUpdateCached(MonsterType.FireImp, "Fire Imp", cfg.FireImp.MaxHealth, cfg.FireImp.MoveSpeed, cfg.FireImp.ContactDamage, 0.38f, cfg.FireImp.ExpValue, cfg.FireImp.GoldValue);
                case MonsterType.ToxicSpider:
                    return GetOrUpdateCached(MonsterType.ToxicSpider, "Toxic Spider", cfg.ToxicSpider.MaxHealth, cfg.ToxicSpider.MoveSpeed, cfg.ToxicSpider.ContactDamage, 0.52f, cfg.ToxicSpider.ExpValue, cfg.ToxicSpider.GoldValue);
                case MonsterType.DarkKnight:
                    return GetOrUpdateCached(MonsterType.DarkKnight, "Dark Knight", cfg.DarkKnight.MaxHealth, cfg.DarkKnight.MoveSpeed, cfg.DarkKnight.ContactDamage, 0.75f, cfg.DarkKnight.ExpValue, cfg.DarkKnight.GoldValue, isRanged: true, preferredDistance: 4.8f, attackInterval: 2.5f);
                case MonsterType.Boss:
                    return GetOrUpdateCached(MonsterType.Boss, "Goblin King", cfg.Boss.MaxHealth, cfg.Boss.MoveSpeed, cfg.Boss.ContactDamage, 1.0f, cfg.Boss.ExpValue, cfg.Boss.GoldValue, isRanged: false, preferredDistance: 0f, attackInterval: 1.2f);
                case MonsterType.Boss2:
                    return GetOrUpdateCached(MonsterType.Boss2, "Dragon Fiend", cfg.Boss2 != null ? cfg.Boss2.MaxHealth : 7500f, cfg.Boss2 != null ? cfg.Boss2.MoveSpeed : 2.6f, cfg.Boss2 != null ? cfg.Boss2.ContactDamage : 50f, 1.1f, cfg.Boss2 != null ? cfg.Boss2.ExpValue : 200, cfg.Boss2 != null ? cfg.Boss2.GoldValue : 800, isRanged: false, preferredDistance: 0f, attackInterval: 1.0f);
                case MonsterType.Boss3:
                    return GetOrUpdateCached(MonsterType.Boss3, "Arch-Lich Malakar", cfg.Boss3 != null ? cfg.Boss3.MaxHealth : 45000f, cfg.Boss3 != null ? cfg.Boss3.MoveSpeed : 2.8f, cfg.Boss3 != null ? cfg.Boss3.ContactDamage : 80f, 1.25f, cfg.Boss3 != null ? cfg.Boss3.ExpValue : 800, cfg.Boss3 != null ? cfg.Boss3.GoldValue : 3000, isRanged: true, preferredDistance: 5.5f, attackInterval: 1.8f);
                case MonsterType.BossDreadJuggernaut: return _bossDreadJuggernaut;
                case MonsterType.BossBerserkBalthazar: return _bossBerserkBalthazar;
                case MonsterType.BatteringRamGolem: return _batteringRamGolem;
                case MonsterType.BomberGoblin: return _bomberGoblin;
                case MonsterType.IroncladPhalanx: return _ironcladPhalanx;
                case MonsterType.BoneMortar: return _boneMortar;
                case MonsterType.Wraith: return _wraith;
                case MonsterType.Necromancer: return _necromancer;
                case MonsterType.Abomination: return _abomination;
                case MonsterType.Reaper: return _reaper;
                case MonsterType.PursuitGargoyle: return _pursuitGargoyle;
                case MonsterType.MagmaSlime: return _magmaSlime;
                case MonsterType.ObsidianGolem: return _obsidianGolem;
                case MonsterType.CinderWyvern: return _cinderWyvern;
                case MonsterType.BossIgnisLord: return _bossIgnisLord;
                case MonsterType.VoidStalker: return _voidStalker;
                case MonsterType.RiftWeaver: return _riftWeaver;
                case MonsterType.AbyssalKnight: return _abyssalKnight;
                case MonsterType.BossOblivionEmperor: return _bossOblivionEmperor;
                case MonsterType.Slime:
                default:
                    return GetOrUpdateCached(MonsterType.Slime, "Slime", cfg.Slime.MaxHealth, cfg.Slime.MoveSpeed, cfg.Slime.ContactDamage, 0.4f, cfg.Slime.ExpValue, cfg.Slime.GoldValue);
            }
        }
    }
}

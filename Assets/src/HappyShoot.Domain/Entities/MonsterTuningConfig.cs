using System;
using System.Collections.Generic;

namespace HappyShoot.Domain.Entities
{
    /// <summary>
    /// JSON-serializable tuning override entry supporting ANY of the 29 MonsterType species (Act 1~4).
    /// Sentinel negative values preserve catalog defaults so partial JSON overrides stay concise and safe.
    /// </summary>
    [Serializable]
    public class MonsterTuningOverrideEntry
    {
        public MonsterType Type;
        public float MaxHealth = -1f;
        public float MoveSpeed = -1f;
        public float ContactDamage = -1f;
        public int ExpValue = -1;
        public int GoldValue = -1;
        public float VisualScale = 1.0f;
        public float ProjectileSpeed = -1f;
        public float ProjectileDamage = -1f;

        public MonsterTuningOverrideEntry() { }

        public MonsterTuningOverrideEntry(
            MonsterType type,
            float maxHealth = -1f,
            float moveSpeed = -1f,
            float contactDamage = -1f,
            int expValue = -1,
            int goldValue = -1,
            float visualScale = 1.0f,
            float projectileSpeed = -1f,
            float projectileDamage = -1f)
        {
            Type = type;
            MaxHealth = maxHealth;
            MoveSpeed = moveSpeed;
            ContactDamage = contactDamage;
            ExpValue = expValue;
            GoldValue = goldValue;
            VisualScale = visualScale;
            ProjectileSpeed = projectileSpeed;
            ProjectileDamage = projectileDamage;
        }
    }

    [Serializable]
    public class MonsterTuningConfigData
    {
        // Legacy Act 1 typed fields (100% preserved for existing skill_configs.json compatibility)
        public MonsterStatConfig Slime = new MonsterStatConfig(hp: 30f, speed: 2.5f, damage: 8f, exp: 1, gold: 1);
        public MonsterStatConfig Bat = new MonsterStatConfig(hp: 15f, speed: 4.05f, damage: 5f, exp: 1, gold: 1);
        public SkeletonStatConfig Skeleton = new SkeletonStatConfig(hp: 45f, speed: 1.8f, damage: 12f, projSpeed: 2.75f, projDamage: 10f, exp: 2, gold: 2);
        public MonsterStatConfig Golem = new MonsterStatConfig(hp: 160f, speed: 1.2f, damage: 22f, exp: 4, gold: 5);
        public MonsterStatConfig FireImp = new MonsterStatConfig(hp: 150f, speed: 3.8f, damage: 18f, exp: 5, gold: 6);
        public MonsterStatConfig ToxicSpider = new MonsterStatConfig(hp: 280f, speed: 2.2f, damage: 20f, exp: 8, gold: 9);
        public DarkKnightStatConfig DarkKnight = new DarkKnightStatConfig(hp: 600f, speed: 1.5f, damage: 35f, projSpeed: 4.4f, projDamage: 20f, exp: 14, gold: 18);
        public BossStatConfig Boss = new BossStatConfig(hp: 800f, speed: 2.2f, damage: 25f, laserInterval: 8.0f, laserDamage: 25f, hazardInterval: 6.5f, hazardDamage: 18f, hazardRadius: 2.8f, exp: 30, gold: 100);
        public BossStatConfig Boss2 = new BossStatConfig(hp: 7500f, speed: 2.6f, damage: 50f, laserInterval: 6.5f, laserDamage: 40f, hazardInterval: 5.0f, hazardDamage: 30f, hazardRadius: 3.5f, exp: 200, gold: 800);
        public BossStatConfig Boss3 = new BossStatConfig(hp: 45000f, speed: 2.8f, damage: 80f, laserInterval: 5.0f, laserDamage: 60f, hazardInterval: 4.0f, hazardDamage: 45f, hazardRadius: 4.0f, exp: 800, gold: 3000);
        public MonsterStatConfig VoidCore = new MonsterStatConfig(hp: 3000f, speed: 0f, damage: 15f, exp: 50, gold: 200);

        // Phase 13 Stage 4: Data-driven overrides covering all 29 MonsterType species (Act 1~4)
        public List<MonsterTuningOverrideEntry> Overrides = new List<MonsterTuningOverrideEntry>();

        public bool TryGetLegacyAct1Stat(MonsterType type, out MonsterStatConfig stat)
        {
            switch (type)
            {
                case MonsterType.Slime: stat = Slime; return stat != null;
                case MonsterType.Bat: stat = Bat; return stat != null;
                case MonsterType.Skeleton: stat = Skeleton; return stat != null;
                case MonsterType.Golem: stat = Golem; return stat != null;
                case MonsterType.FireImp: stat = FireImp; return stat != null;
                case MonsterType.ToxicSpider: stat = ToxicSpider; return stat != null;
                case MonsterType.DarkKnight: stat = DarkKnight; return stat != null;
                case MonsterType.Boss: stat = Boss; return stat != null;
                case MonsterType.Boss2: stat = Boss2; return stat != null;
                case MonsterType.Boss3: stat = Boss3; return stat != null;
                default: stat = null; return false;
            }
        }

        public bool TryGetOverride(MonsterType type, out MonsterTuningOverrideEntry entry)
        {
            if (Overrides != null && Overrides.Count > 0)
            {
                for (int i = 0; i < Overrides.Count; i++)
                {
                    var item = Overrides[i];
                    if (item != null && item.Type == type)
                    {
                        entry = item;
                        return true;
                    }
                }
            }
            entry = null;
            return false;
        }

        public MonsterTuningOverrideEntry GetOrCreateOverride(MonsterType type)
        {
            if (Overrides == null) Overrides = new List<MonsterTuningOverrideEntry>();
            if (TryGetOverride(type, out var existing)) return existing;

            ref readonly var spec = ref MonsterArchetypeCatalog.Get(type);
            var def = spec.BaseDefinition;
            float projSpd = spec.RangedProfile.ProjectileSpeed > 0f ? spec.RangedProfile.ProjectileSpeed : -1f;
            float projDmg = spec.RangedProfile.FixedProjectileDamage > 0f
                ? spec.RangedProfile.FixedProjectileDamage
                : (spec.RangedProfile.ContactDamageMultiplier > 0f ? def.BaseDamage * spec.RangedProfile.ContactDamageMultiplier : -1f);

            var created = new MonsterTuningOverrideEntry(
                type,
                maxHealth: def.BaseMaxHealth,
                moveSpeed: def.BaseMoveSpeed,
                contactDamage: def.BaseDamage,
                expValue: def.ExpValue,
                goldValue: def.GoldValue,
                visualScale: 1.0f,
                projectileSpeed: projSpd,
                projectileDamage: projDmg);
            Overrides.Add(created);
            return created;
        }

        public float GetVisualScale(MonsterType type)
        {
            if (TryGetOverride(type, out var ov) && ov.VisualScale > 0.01f)
            {
                return ov.VisualScale;
            }
            if (TryGetLegacyAct1Stat(type, out var legacy) && legacy != null && legacy.VisualScale > 0.01f)
            {
                return legacy.VisualScale;
            }
            return 1.0f;
        }

        public bool TryGetProjectileOverride(MonsterType type, out float speed, out float damage)
        {
            speed = -1f;
            damage = -1f;
            bool found = false;

            if (TryGetOverride(type, out var ov))
            {
                if (ov.ProjectileSpeed > 0f) { speed = ov.ProjectileSpeed; found = true; }
                if (ov.ProjectileDamage > 0f) { damage = ov.ProjectileDamage; found = true; }
                if (found) return true;
            }

            if (type == MonsterType.Skeleton && Skeleton != null)
            {
                speed = Skeleton.ProjectileSpeed;
                damage = Skeleton.ProjectileDamage;
                return true;
            }
            if (type == MonsterType.DarkKnight && DarkKnight != null)
            {
                speed = DarkKnight.ProjectileSpeed;
                damage = DarkKnight.ProjectileDamage;
                return true;
            }

            return false;
        }
    }

    [Serializable]
    public class MonsterStatConfig
    {
        public float MaxHealth;
        public float MoveSpeed;
        public float ContactDamage;
        public int ExpValue;
        public int GoldValue;
        public float VisualScale = 1.0f;

        public MonsterStatConfig() { }

        public MonsterStatConfig(float hp, float speed, float damage, int exp, int gold)
        {
            MaxHealth = hp;
            MoveSpeed = speed;
            ContactDamage = damage;
            ExpValue = exp;
            GoldValue = gold;
        }
    }

    [Serializable]
    public class SkeletonStatConfig : MonsterStatConfig
    {
        public float ProjectileSpeed;
        public float ProjectileDamage;

        public SkeletonStatConfig() { }

        public SkeletonStatConfig(float hp, float speed, float damage, float projSpeed, float projDamage, int exp, int gold)
            : base(hp, speed, damage, exp, gold)
        {
            ProjectileSpeed = projSpeed;
            ProjectileDamage = projDamage;
        }
    }

    [Serializable]
    public class DarkKnightStatConfig : MonsterStatConfig
    {
        public float ProjectileSpeed;
        public float ProjectileDamage;

        public DarkKnightStatConfig() { }

        public DarkKnightStatConfig(float hp, float speed, float damage, float projSpeed, float projDamage, int exp, int gold)
            : base(hp, speed, damage, exp, gold)
        {
            ProjectileSpeed = projSpeed;
            ProjectileDamage = projDamage;
        }
    }

    [Serializable]
    public class BossStatConfig : MonsterStatConfig
    {
        public float LaserInterval;
        public float LaserDamage;
        public float HazardInterval;
        public float HazardDamage;
        public float HazardRadius;

        public BossStatConfig() { }

        public BossStatConfig(float hp, float speed, float damage, float laserInterval, float laserDamage, float hazardInterval, float hazardDamage, float hazardRadius, int exp, int gold)
            : base(hp, speed, damage, exp, gold)
        {
            LaserInterval = laserInterval;
            LaserDamage = laserDamage;
            HazardInterval = hazardInterval;
            HazardDamage = hazardDamage;
            HazardRadius = hazardRadius;
        }
    }
}

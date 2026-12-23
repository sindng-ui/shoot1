using System;
using System.Collections.Generic;

namespace HappyShoot.Domain.Skills
{
    [Serializable]
    public class SkillLevelCustomData
    {
        public string SkillId;
        public int Level;
        public float Damage;
        public float Radius;
        public float Cooldown;
        public float Speed;
        public int Count;
        public float Duration;
        public float ExtraParam1;
        public float ExtraParam2;
        public bool HasCustomValues;
    }

    [Serializable]
    public class SkillConfigData
    {
        // 1. Warrior
        public SlashConfig Slash = new SlashConfig();
        public GroundStompConfig GroundStomp = new GroundStompConfig();
        public WhirlwindConfig Whirlwind = new WhirlwindConfig();

        // 2. Ranger
        public BowConfig Bow = new BowConfig();
        public GlaiveConfig Glaive = new GlaiveConfig();
        public ArrowRainConfig ArrowRain = new ArrowRainConfig();

        // 3. Wizard
        public FireballConfig Fireball = new FireballConfig();
        public FrostNovaConfig FrostNova = new FrostNovaConfig();
        public ChainLightningConfig ChainLightning = new ChainLightningConfig();
        public BlizzardConfig Blizzard = new BlizzardConfig();

        // 4. Shared
        public OrbitalConfig Orbital = new OrbitalConfig();

        // 5. Ultimate Evolutions (9 Total)
        public BloodEaterConfig BloodEater = new BloodEaterConfig();
        public TempestWhirlwindConfig TempestWhirlwind = new TempestWhirlwindConfig();
        public EarthshakerConfig Earthshaker = new EarthshakerConfig();
        public StormBowConfig StormBow = new StormBowConfig();
        public PhantomGlaiveConfig PhantomGlaive = new PhantomGlaiveConfig();
        public StellarRainConfig StellarRain = new StellarRainConfig();
        public MeteorStrikeConfig MeteorStrike = new MeteorStrikeConfig();
        public GigastormLightningConfig GigastormLightning = new GigastormLightningConfig();
        public BlizzardNovaConfig BlizzardNova = new BlizzardNovaConfig();
        public GlacialCataclysmConfig GlacialCataclysm = new GlacialCataclysmConfig();
        public WizardStaffOffsetsConfig WizardStaffOffsets = new WizardStaffOffsetsConfig();

        // 6. Passive Skills Tuning (9 Total)
        public PassiveConfigData Passives = new PassiveConfigData();

        // 7. Experience & Leveling Tuning
        public ExpConfig Exp = new ExpConfig();

        // 8. Monster Stats Tuning
        public HappyShoot.Domain.Entities.MonsterTuningConfigData Monsters = new HappyShoot.Domain.Entities.MonsterTuningConfigData();

        // 9. Player Critical & Core Stats Tuning
        public CritStatConfig CritStat = new CritStatConfig();

        // 10. Explicit Level-by-Level Tunings (L1~L5)
        public List<SkillLevelCustomData> LevelTunings = new List<SkillLevelCustomData>();

        // 11. Companion AI & Balance Tuning
        public CompanionTuningConfig Companion = new CompanionTuningConfig();

        // 12. Player Dash Tuning
        public HappyShoot.Domain.Entities.DashConfigData Dash = new HappyShoot.Domain.Entities.DashConfigData();

        // 13. Character Scale Tuning (Warrior, Ranger, Wizard)
        public CharacterScaleConfig CharacterScale = new CharacterScaleConfig();

        // 14. UI & Font Scale Tuning
        public UiScaleConfig UiScale = new UiScaleConfig();

        // 15. Game Juice (Hit Feel) Master Tuning
        public Combat.GameJuiceConfigData GameJuice = new Combat.GameJuiceConfigData();

        // 16. Phase 7 Character Motion & Animation Tuning
        public Combat.CharacterMotionConfigData CharacterMotion = new Combat.CharacterMotionConfigData();
    }

    [Serializable]
    public class SlashConfig
    {
        public float Damage = 35f;
        public float Radius = 2.5f;
        public float ArcAngle = 150f;
        public float Cooldown = 1.2f;
        public float CameraShakeScale = 22f;
        public bool EnableCameraShake { get => CameraShakeScale > 0.001f; set => CameraShakeScale = value ? 100f : 0f; }
    }

    [Serializable]
    public class GroundStompConfig
    {
        public float Damage = 35f;
        public float Length = 5.5f;
        public float Radius = 0.70f;
        public int LineCount = 1;
        public float Cooldown = 1.4f;
        public float CameraShakeScale = 45f;
        public bool EnableCameraShake { get => CameraShakeScale > 0.001f; set => CameraShakeScale = value ? 100f : 0f; }
    }

    [Serializable]
    public class WhirlwindConfig
    {
        public float Damage = 30f;
        public float Radius = 2.2f;
        public float Cooldown = 1.8f;
        public float CameraShakeScale = 18f;
        public bool EnableCameraShake { get => CameraShakeScale > 0.001f; set => CameraShakeScale = value ? 100f : 0f; }
    }

    [Serializable]
    public class BowConfig
    {
        public float Damage = 25f;
        public float Speed = 16f;
        public int ArrowCount = 1;
        public float SpreadAngle = 28f;
        public float Cooldown = 0.8f;
        public float CameraShakeScale = 0f;
        public bool EnableCameraShake { get => CameraShakeScale > 0.001f; set => CameraShakeScale = value ? 100f : 0f; }
    }

    [Serializable]
    public class GlaiveConfig
    {
        public float Damage = 28f;
        public float Speed = 15f;
        public float Distance = 8.5f;
        public int GlaiveCount = 1;
        public float Cooldown = 2.0f;
        public float CameraShakeScale = 12f;
        public bool EnableCameraShake { get => CameraShakeScale > 0.001f; set => CameraShakeScale = value ? 100f : 0f; }
    }

    [Serializable]
    public class ArrowRainConfig
    {
        public float Damage = 24f;
        public float Radius = 2.0f;
        public float Duration = 1.5f;
        public int ArrowCount = 20;
        public float Cooldown = 2.2f;
        public float CameraShakeScale = 0f;
        public bool EnableCameraShake { get => CameraShakeScale > 0.001f; set => CameraShakeScale = value ? 100f : 0f; }
    }

    [Serializable]
    public class FireballConfig
    {
        public float Damage = 35f;
        public float Radius = 1.6f;
        public float Speed = 14f;
        public int FireballCount = 1;
        public float Cooldown = 1.2f;
        public float ProjectileScale = 0.50f;
        public float HitEffectOpacity = 1.0f;
        public float HitEffectDuration = 0.26f;
        public float CameraShakeScale = 35f;
        public bool EnableCameraShake { get => CameraShakeScale > 0.001f; set => CameraShakeScale = value ? 100f : 0f; }
    }

    [Serializable]
    public class FrostNovaConfig
    {
        public float Damage = 28f;
        public float Radius = 2.8f;
        public float ChillDuration = 3.5f;
        public float Cooldown = 1.8f;
        public float HitEffectOpacity = 0.95f;
        public float HitEffectDuration = 0.40f;
        public float CameraShakeScale = 30f;
        public bool EnableCameraShake { get => CameraShakeScale > 0.001f; set => CameraShakeScale = value ? 100f : 0f; }
    }

    [Serializable]
    public class BlizzardConfig
    {
        public float Damage = 18f;
        public float Radius = 3.2f;
        public float Duration = 3.0f;
        public float TickInterval = 0.30f;
        public float SlowFactor = 0.40f;
        public float ChillDuration = 2.5f;
        public float Cooldown = 3.0f;
        public float CameraShakeScale = 0f;
        public bool EnableVortex = true;
        public float DecalOpacity = 0.35f;
        public bool EnableCameraShake { get => CameraShakeScale > 0.001f; set => CameraShakeScale = value ? 100f : 0f; }
    }

    [Serializable]
    public class ChainLightningConfig
    {
        public float Damage = 30f;
        public int ChainCount = 4;
        public float JumpRadius = 4.0f;
        public float Cooldown = 2.0f;
        public float HitEffectOpacity = 0.70f;
        public float HitEffectDuration = 0.20f;
        public float CameraShakeScale = 18f;
        public bool EnableCameraShake { get => CameraShakeScale > 0.001f; set => CameraShakeScale = value ? 100f : 0f; }
    }

    [Serializable]
    public class OrbitalConfig
    {
        public float Damage = 25f;
        public float Radius = 2.0f;
        public float RotationSpeed = 4.18879f;
        public int BladeCount = 2;
        public float Cooldown = 0.20f;
        public float CameraShakeScale = 0f;
        public bool EnableCameraShake { get => CameraShakeScale > 0.001f; set => CameraShakeScale = value ? 100f : 0f; }
    }

    [Serializable]
    public class BloodEaterConfig
    {
        public float Damage = 85f;
        public float Radius = 4.8f;
        public float ArcAngle = 150f;
        public float HealAmount = 2.0f;
        public float Cooldown = 0.85f;
        public float CameraShakeScale = 38f;
        public bool EnableCameraShake { get => CameraShakeScale > 0.001f; set => CameraShakeScale = value ? 100f : 0f; }
    }

    [Serializable]
    public class StormBowConfig
    {
        public float ArrowDamage = 65f;
        public float ExplosionDamage = 45f;
        public float ExplosionRadius = 1.6f;
        public float Speed = 20f;
        public int ArrowCount = 5;
        public float SpreadAngle = 36f;
        public float Cooldown = 1.6f;
        public float CameraShakeScale = 28f;
        public bool EnableCameraShake { get => CameraShakeScale > 0.001f; set => CameraShakeScale = value ? 100f : 0f; }
    }

    [Serializable]
    public class MeteorStrikeConfig
    {
        public float Damage = 85f;
        public float Radius = 2.8f;
        public float Speed = 15f;
        public int FireballCount = 3;
        public int PierceCount = 1;
        public float Cooldown = 1.4f;
        public float CameraShakeScale = 55f;
        public bool EnableCameraShake { get => CameraShakeScale > 0.001f; set => CameraShakeScale = value ? 100f : 0f; }
    }

    [Serializable]
    public class TempestWhirlwindConfig
    {
        public float Damage = 75f;
        public float Radius = 4.2f;
        public int SlashWaveCount = 4;
        public float Cooldown = 1.1f;
        public float CameraShakeScale = 32f;
        public bool EnableCameraShake { get => CameraShakeScale > 0.001f; set => CameraShakeScale = value ? 100f : 0f; }
    }

    [Serializable]
    public class EarthshakerConfig
    {
        public float Damage = 80f;
        public float Radius = 4.8f;
        public int FissureCount = 4;
        public float Cooldown = 1.6f;
        public float CameraShakeScale = 62f;
        public bool EnableCameraShake { get => CameraShakeScale > 0.001f; set => CameraShakeScale = value ? 100f : 0f; }
    }

    [Serializable]
    public class PhantomGlaiveConfig
    {
        public float Damage = 60f;
        public float Distance = 11.0f;
        public float Speed = 17.0f;
        public float BladeScale = 1.0f;
        public int PhantomCount = 2;
        public float Cooldown = 1.3f;
        public float CameraShakeScale = 20f;
        public bool EnableCameraShake { get => CameraShakeScale > 0.001f; set => CameraShakeScale = value ? 100f : 0f; }
    }

    [Serializable]
    public class StellarRainConfig
    {
        public float Damage = 75f;
        public float Radius = 5.0f;
        public float Duration = 2.0f;
        public int ArrowCount = 60;
        public float Cooldown = 2.2f;
        public float CameraShakeScale = 22f;
        public bool EnableCameraShake { get => CameraShakeScale > 0.001f; set => CameraShakeScale = value ? 100f : 0f; }
    }

    [Serializable]
    public class GigastormLightningConfig
    {
        public float Damage = 85f;
        public int ChainCount = 10;
        public float JumpRadius = 7.5f;
        public float SparkRadius = 2.2f;
        public float Cooldown = 1.2f;
        public int StreamCount = 1;
        public float CameraShakeScale = 35f;
        public bool EnableCameraShake { get => CameraShakeScale > 0.001f; set => CameraShakeScale = value ? 100f : 0f; }
    }

    [Serializable]
    public class BlizzardNovaConfig
    {
        public float Damage = 70f;
        public float Radius = 5.2f;
        public int ShardCount = 8;
        public float Cooldown = 1.8f;
        public float CameraShakeScale = 34f;
    }

    [Serializable]
    public class GlacialCataclysmConfig
    {
        public float Damage = 35f;
        public float Radius = 6.0f;
        public float Duration = 5.0f;
        public float TickInterval = 0.20f;
        public float Cooldown = 3.5f;
        public float SlowFactor = 0.35f;
        public float ChillDuration = 3.0f;
        public float PullForce = 3.5f;
        public float GiantSpikeDamage = 120f;
        public float GiantSpikeInterval = 1.2f;
        public float ShatterDamage = 180f;
        public float DecalOpacity = 0.35f;
        public bool EnableVortex = false;
        public bool EnableShatter = false;
        public float CameraShakeScale = 48f;
        public bool EnableCameraShake { get => CameraShakeScale > 0.001f; set => CameraShakeScale = value ? 100f : 0f; }
    }
}

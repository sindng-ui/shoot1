using UnityEngine;
using HappyShoot.Domain.Skills;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Projectiles
{
    public readonly struct SkillShakeSpec
    {
        public readonly string Key;
        public readonly float Duration;
        public readonly float Intensity;
        public readonly bool IsHeavy;

        public SkillShakeSpec(string key, float duration, float intensity, bool isHeavy = false)
        {
            Key = key;
            Duration = duration;
            Intensity = intensity;
            IsHeavy = isHeavy;
        }
    }

    public readonly struct CometVisualSpec
    {
        public readonly Color CometTint;
        public readonly Color ExplosionEndColor;
        public readonly Color FlightEmberColor;
        public readonly float DefaultProjectileScale;
        public readonly float ConfigScaleMultiplier;
        public readonly float ExplosionScaleMultiplier;
        public readonly float ExplosionMinScale;
        public readonly float DefaultExplosionDuration;
        public readonly float DefaultExplosionOpacity;
        public readonly int BurstEmberCount;
        public readonly float FlipInterval;
        public readonly float FlightEmberInterval;
        public readonly float KickStrength;
        public readonly bool TriggerHeavyHitStop;
        public readonly SkillShakeSpec Shake;

        public CometVisualSpec(
            Color cometTint,
            Color explosionEndColor,
            Color flightEmberColor,
            float defaultProjectileScale,
            float configScaleMultiplier,
            float explosionScaleMultiplier,
            float explosionMinScale,
            float defaultExplosionDuration,
            float defaultExplosionOpacity,
            int burstEmberCount,
            float flipInterval,
            float flightEmberInterval,
            float kickStrength,
            bool triggerHeavyHitStop,
            SkillShakeSpec shake)
        {
            CometTint = cometTint;
            ExplosionEndColor = explosionEndColor;
            FlightEmberColor = flightEmberColor;
            DefaultProjectileScale = defaultProjectileScale;
            ConfigScaleMultiplier = configScaleMultiplier;
            ExplosionScaleMultiplier = explosionScaleMultiplier;
            ExplosionMinScale = explosionMinScale;
            DefaultExplosionDuration = defaultExplosionDuration;
            DefaultExplosionOpacity = defaultExplosionOpacity;
            BurstEmberCount = burstEmberCount;
            FlipInterval = flipInterval;
            FlightEmberInterval = flightEmberInterval;
            KickStrength = kickStrength;
            TriggerHeavyHitStop = triggerHeavyHitStop;
            Shake = shake;
        }
    }

    public readonly struct StormZoneVisualSpec
    {
        public readonly Color RuneColor;
        public readonly Color VortexColor;
        public readonly Color SpikeColor;
        public readonly float RuneRotateSpeed;
        public readonly float VortexRotateSpeed;
        public readonly float VortexScaleMul;
        public readonly float VortexMaxAlpha;
        public readonly float PulseFreq;
        public readonly float PulseAmp;
        public readonly float FadeOutWindow;
        public readonly SkillShakeSpec LaunchShake;

        public StormZoneVisualSpec(
            Color runeColor,
            Color vortexColor,
            Color spikeColor,
            float runeRotateSpeed,
            float vortexRotateSpeed,
            float vortexScaleMul,
            float vortexMaxAlpha,
            float pulseFreq,
            float pulseAmp,
            float fadeOutWindow,
            SkillShakeSpec launchShake)
        {
            RuneColor = runeColor;
            VortexColor = vortexColor;
            SpikeColor = spikeColor;
            RuneRotateSpeed = runeRotateSpeed;
            VortexRotateSpeed = vortexRotateSpeed;
            VortexScaleMul = vortexScaleMul;
            VortexMaxAlpha = vortexMaxAlpha;
            PulseFreq = pulseFreq;
            PulseAmp = pulseAmp;
            FadeOutWindow = fadeOutWindow;
            LaunchShake = launchShake;
        }
    }

    /// <summary>
    /// Centralized data table of visual/camera-shake/opacity specs for the 4 unified skill VFX renderers.
    /// Adding a new skill visual requires registering a spec entry instead of creating a new MonoBehaviour manager.
    /// </summary>
    public static class SkillVfxSpecCatalog
    {
        public static readonly CometVisualSpec FireballSpec = new CometVisualSpec(
            cometTint: Color.white,
            explosionEndColor: new Color(1f, 0.45f, 0.1f, 1f),
            flightEmberColor: new Color(1.0f, 0.55f, 0.1f, 0.85f),
            defaultProjectileScale: 0.50f,
            configScaleMultiplier: 1.0f,
            explosionScaleMultiplier: 1.05f,
            explosionMinScale: 0.8f,
            defaultExplosionDuration: 0.26f,
            defaultExplosionOpacity: 1.0f,
            burstEmberCount: 8,
            flipInterval: 0.072f,
            flightEmberInterval: 0.035f,
            kickStrength: 0.11f,
            triggerHeavyHitStop: false,
            shake: new SkillShakeSpec(SkillIds.Fireball, 0.14f, 0.22f, isHeavy: false));

        public static readonly CometVisualSpec MeteorSpec = new CometVisualSpec(
            cometTint: new Color(1.0f, 0.45f, 0.15f, 1.0f),
            explosionEndColor: new Color(1f, 0.25f, 0.05f, 1f),
            flightEmberColor: new Color(1.0f, 0.40f, 0.05f, 0.90f),
            defaultProjectileScale: 0.85f,
            configScaleMultiplier: 1.5f,
            explosionScaleMultiplier: 1.15f,
            explosionMinScale: 1.0f,
            defaultExplosionDuration: 0.28f,
            defaultExplosionOpacity: 0.95f,
            burstEmberCount: 10,
            flipInterval: 0.068f,
            flightEmberInterval: 0.025f,
            kickStrength: 0.16f,
            triggerHeavyHitStop: true,
            shake: new SkillShakeSpec(SkillIds.MeteorStrike, 0.16f, 0.26f, isHeavy: true));

        public static readonly StormZoneVisualSpec BlizzardSpec = new StormZoneVisualSpec(
            runeColor: new Color(0.55f, 0.82f, 0.95f, 0.35f),
            vortexColor: new Color(0.70f, 0.95f, 1.0f, 0.75f),
            spikeColor: new Color(0.90f, 0.98f, 1.0f, 0.95f),
            runeRotateSpeed: 25f,
            vortexRotateSpeed: -100f,
            vortexScaleMul: 2.30f,
            vortexMaxAlpha: 0.70f,
            pulseFreq: 5f,
            pulseAmp: 0.035f,
            fadeOutWindow: 0.50f,
            launchShake: new SkillShakeSpec(SkillIds.Blizzard, 0.14f, 0.18f, isHeavy: false));

        public static readonly StormZoneVisualSpec CataclysmSpec = new StormZoneVisualSpec(
            runeColor: new Color(0.35f, 0.88f, 1.0f, 0.35f),
            vortexColor: new Color(0.65f, 0.92f, 1.0f, 0.70f),
            spikeColor: new Color(0.85f, 0.98f, 1.0f, 0.95f),
            runeRotateSpeed: 35f,
            vortexRotateSpeed: -140f,
            vortexScaleMul: 2.40f,
            vortexMaxAlpha: 0.75f,
            pulseFreq: 6f,
            pulseAmp: 0.045f,
            fadeOutWindow: 0.60f,
            launchShake: new SkillShakeSpec("cataclysm_launch", 0.20f, 0.25f, isHeavy: true));

        public static readonly SkillShakeSpec StormBowShake = new SkillShakeSpec(SkillIds.StormBow, 0.08f, 0.12f, isHeavy: false);
        public static readonly SkillShakeSpec ArrowRainShake = new SkillShakeSpec(SkillIds.ArrowRain, 0.12f, 0.14f, isHeavy: false);
        public static readonly SkillShakeSpec StellarRainShake = new SkillShakeSpec(SkillIds.StellarRain, 0.16f, 0.20f, isHeavy: true);
        public static readonly SkillShakeSpec GroundStompShake = new SkillShakeSpec(SkillIds.GroundStomp, 0.12f, 0.18f, isHeavy: true);
        public static readonly SkillShakeSpec EarthshakerShake = new SkillShakeSpec(SkillIds.Earthshaker, 0.12f, 0.26f, isHeavy: true);
        public static readonly SkillShakeSpec WhirlwindShake = new SkillShakeSpec(SkillIds.Whirlwind, 0.12f, 0.15f, isHeavy: false);
        public static readonly SkillShakeSpec TempestWhirlwindShake = new SkillShakeSpec(SkillIds.TempestWhirlwind, 0.16f, 0.22f, isHeavy: true);
        public static readonly SkillShakeSpec BloodEaterShake = new SkillShakeSpec(SkillIds.BloodEater, 0.18f, 0.24f, isHeavy: true);
        public static readonly SkillShakeSpec FrostNovaShake = new SkillShakeSpec(SkillIds.FrostNova, 0.14f, 0.18f, isHeavy: false);
        public static readonly SkillShakeSpec BlizzardNovaShake = new SkillShakeSpec(SkillIds.BlizzardNova, 0.18f, 0.25f, isHeavy: true);
        public static readonly SkillShakeSpec WindGlaiveShake = new SkillShakeSpec(SkillIds.Glaive, 0.10f, 0.14f, isHeavy: false);
        public static readonly SkillShakeSpec PhantomGlaiveShake = new SkillShakeSpec(SkillIds.PhantomGlaive, 0.12f, 0.18f, isHeavy: false);
        public static readonly SkillShakeSpec ChainLightningShake = new SkillShakeSpec(SkillIds.ChainLightning, 0.10f, 0.14f, isHeavy: false);
        public static readonly SkillShakeSpec GigastormShake = new SkillShakeSpec(SkillIds.GigastormLightning, 0.15f, 0.22f, isHeavy: true);
        public static readonly SkillShakeSpec GiantSpikeShake = new SkillShakeSpec("giant_spike", 0.16f, 0.30f, isHeavy: true);
        public static readonly SkillShakeSpec CataclysmShatterShake = new SkillShakeSpec("cataclysm_shatter", 0.32f, 0.50f, isHeavy: true);
    }
}

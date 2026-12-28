using UnityEngine;
using HappyShoot.View.Assets;

namespace HappyShoot.View.Utils
{
    /// <summary>
    /// Loads and caches custom high-resolution skill effect sprites (Fireball, Frost Nova, Chain Lightning)
    /// via UnifiedSpriteLoader with transparent procedural fallback.
    /// </summary>
    public static class CustomSkillSpriteLoader
    {
        private static readonly string[] FireballCometPaths = { "Skills/FireBall/fireball_comet_ready", "Skills/FireBall/fireball_comet" };
        private static readonly string[] FireballExplosionPaths = { "Skills/FireBall/fireball_explosion_ready", "Skills/FireBall/fireball_explosion" };
        private static readonly string[] FireballIconPaths = { "Skills/FireBall/icon_fireball_ready", "Skills/FireBall/icon_fireball" };

        private static readonly string[] FrostRingPaths = { "Skills/FrostNova/frost_ring_ready", "Skills/FrostNova/frost_ring" };
        private static readonly string[] IceShardPaths = { "Skills/FrostNova/ice_shard_ready", "Skills/FrostNova/ice_shard" };
        private static readonly string[] FrostNovaIconPaths = { "Skills/FrostNova/icon_frost_nova_ready", "Skills/FrostNova/ice_frost_nova" };

        private static readonly string[] ChainLightningPaths = { "Skills/ChainLightning/chainlightning_ready", "Skills/ChainLightning/chainlightning" };
        private static readonly string[] LightningSparkPaths = { "Skills/ChainLightning/lightning_spark_ready", "Skills/ChainLightning/lightning_spark" };
        private static readonly string[] ChainLightningIconPaths = { "Skills/ChainLightning/icon_chain_lightning_ready", "Skills/ChainLightning/icon_chain_lightning" };

        private static Sprite _cachedFireballCometSprite;
        private static bool _attemptedFireballComet;
        private static Sprite _cachedFireballExplosionSprite;
        private static bool _attemptedFireballExplosion;
        private static Sprite _cachedFireballIconSprite;
        private static bool _attemptedFireballIcon;

        private static Sprite _cachedFrostRingSprite;
        private static bool _attemptedFrostRing;
        private static Sprite _cachedIceShardSprite;
        private static bool _attemptedIceShard;
        private static Sprite _cachedFrostNovaIconSprite;
        private static bool _attemptedFrostNovaIcon;

        private static Sprite _cachedChainLightningSprite;
        private static bool _attemptedChainLightning;
        private static Sprite _cachedLightningSparkSprite;
        private static bool _attemptedLightningSpark;
        private static Sprite _cachedChainLightningIconSprite;
        private static bool _attemptedChainLightningIcon;

        public static Sprite GetOrCreateFireballCometSprite()
        {
            if (_cachedFireballCometSprite != null) return _cachedFireballCometSprite;
            if (_attemptedFireballComet) return WizardSkillSpriteHelper.GetOrCreateFireballCometSprite();
            _attemptedFireballComet = true;

            _cachedFireballCometSprite = UnifiedSpriteLoader.ResolveSpriteFromCandidates(
                "fireball_comet_ready", FireballCometPaths, new Vector2(0.7556f, 0.50f), 350f);
            return _cachedFireballCometSprite ?? WizardSkillSpriteHelper.GetOrCreateFireballCometSprite();
        }

        public static Sprite GetOrCreateFireballExplosionSprite()
        {
            if (_cachedFireballExplosionSprite != null) return _cachedFireballExplosionSprite;
            if (_attemptedFireballExplosion) return WizardSkillSpriteHelper.GetOrCreateFireballExplosionSprite();
            _attemptedFireballExplosion = true;

            _cachedFireballExplosionSprite = UnifiedSpriteLoader.ResolveSpriteFromCandidates(
                "fireball_explosion_ready", FireballExplosionPaths, new Vector2(0.5f, 0.5f), 350f);
            return _cachedFireballExplosionSprite ?? WizardSkillSpriteHelper.GetOrCreateFireballExplosionSprite();
        }

        public static Sprite GetOrCreateFireballIconSprite()
        {
            if (_cachedFireballIconSprite != null) return _cachedFireballIconSprite;
            if (_attemptedFireballIcon) return null;
            _attemptedFireballIcon = true;

            _cachedFireballIconSprite = UnifiedSpriteLoader.ResolveSpriteFromCandidates(
                "icon_fireball_ready", FireballIconPaths, new Vector2(0.5f, 0.5f), 100f);
            return _cachedFireballIconSprite;
        }

        public static Sprite GetOrCreateFrostNovaRingSprite()
        {
            if (_cachedFrostRingSprite != null) return _cachedFrostRingSprite;
            if (_attemptedFrostRing) return WizardSpriteHelper.GetOrCreateFrostNovaRingSprite();
            _attemptedFrostRing = true;

            _cachedFrostRingSprite = UnifiedSpriteLoader.ResolveSpriteFromCandidates(
                "frost_ring_ready", FrostRingPaths, new Vector2(0.5f, 0.5f), 1024f);
            return _cachedFrostRingSprite ?? WizardSpriteHelper.GetOrCreateFrostNovaRingSprite();
        }

        public static Sprite GetOrCreateIceShardSprite()
        {
            if (_cachedIceShardSprite != null) return _cachedIceShardSprite;
            if (_attemptedIceShard) return WizardSpriteHelper.GetOrCreateIceShardSprite();
            _attemptedIceShard = true;

            _cachedIceShardSprite = UnifiedSpriteLoader.ResolveSpriteFromCandidates(
                "ice_shard_ready", IceShardPaths, new Vector2(0.5f, 0.5f), 1024f);
            return _cachedIceShardSprite ?? WizardSpriteHelper.GetOrCreateIceShardSprite();
        }

        public static Sprite GetOrCreateFrostNovaIconSprite()
        {
            if (_cachedFrostNovaIconSprite != null) return _cachedFrostNovaIconSprite;
            if (_attemptedFrostNovaIcon) return null;
            _attemptedFrostNovaIcon = true;

            _cachedFrostNovaIconSprite = UnifiedSpriteLoader.ResolveSpriteFromCandidates(
                "icon_frost_nova_ready", FrostNovaIconPaths, new Vector2(0.5f, 0.5f), 100f);
            return _cachedFrostNovaIconSprite;
        }

        public static Sprite GetOrCreateChainLightningSprite()
        {
            if (_cachedChainLightningSprite != null) return _cachedChainLightningSprite;
            if (_attemptedChainLightning) return WizardSkillSpriteHelper.GetOrCreateLightningBeamSprite();
            _attemptedChainLightning = true;

            _cachedChainLightningSprite = UnifiedSpriteLoader.ResolveSpriteFromCandidates(
                "chainlightning_ready", ChainLightningPaths, new Vector2(0.5f, 0.5f), 1584f);
            return _cachedChainLightningSprite ?? WizardSkillSpriteHelper.GetOrCreateLightningBeamSprite();
        }

        public static Sprite GetOrCreateLightningSparkSprite()
        {
            if (_cachedLightningSparkSprite != null) return _cachedLightningSparkSprite;
            if (_attemptedLightningSpark) return WizardSkillSpriteHelper.GetOrCreateElectricSparkSprite();
            _attemptedLightningSpark = true;

            _cachedLightningSparkSprite = UnifiedSpriteLoader.ResolveSpriteFromCandidates(
                "lightning_spark_ready", LightningSparkPaths, new Vector2(0.5f, 0.5f), 1000f);
            return _cachedLightningSparkSprite ?? WizardSkillSpriteHelper.GetOrCreateElectricSparkSprite();
        }

        public static Sprite GetOrCreateChainLightningIconSprite()
        {
            if (_cachedChainLightningIconSprite != null) return _cachedChainLightningIconSprite;
            if (_attemptedChainLightningIcon) return null;
            _attemptedChainLightningIcon = true;

            _cachedChainLightningIconSprite = UnifiedSpriteLoader.ResolveSpriteFromCandidates(
                "icon_chain_lightning_ready", ChainLightningIconPaths, new Vector2(0.5f, 0.5f), 100f);
            return _cachedChainLightningIconSprite;
        }

        public static void ClearCache()
        {
            _cachedFireballCometSprite = null; _attemptedFireballComet = false;
            _cachedFireballExplosionSprite = null; _attemptedFireballExplosion = false;
            _cachedFireballIconSprite = null; _attemptedFireballIcon = false;

            _cachedFrostRingSprite = null; _attemptedFrostRing = false;
            _cachedIceShardSprite = null; _attemptedIceShard = false;
            _cachedFrostNovaIconSprite = null; _attemptedFrostNovaIcon = false;

            _cachedChainLightningSprite = null; _attemptedChainLightning = false;
            _cachedLightningSparkSprite = null; _attemptedLightningSpark = false;
            _cachedChainLightningIconSprite = null; _attemptedChainLightningIcon = false;
        }
    }
}

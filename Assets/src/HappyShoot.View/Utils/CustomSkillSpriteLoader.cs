using System.IO;
using UnityEngine;

namespace HappyShoot.View.Utils
{
    /// <summary>
    /// Loads and caches custom high-resolution skill effect sprites (Fireball, Frost Nova, Chain Lightning).
    /// Transparently falls back to procedural pixel-art sprites if custom assets are missing.
    /// Modular and strictly under 500 lines.
    /// </summary>
    public static class CustomSkillSpriteLoader
    {
        #region Fireball Cached Sprites
        private static Sprite _cachedFireballCometSprite;
        private static bool _attemptedFireballComet;
        private static Sprite _cachedFireballExplosionSprite;
        private static bool _attemptedFireballExplosion;
        private static Sprite _cachedFireballIconSprite;
        private static bool _attemptedFireballIcon;
        #endregion

        #region Frost Nova Cached Sprites
        private static Sprite _cachedFrostRingSprite;
        private static bool _attemptedFrostRing;
        private static Sprite _cachedIceShardSprite;
        private static bool _attemptedIceShard;
        private static Sprite _cachedFrostNovaIconSprite;
        private static bool _attemptedFrostNovaIcon;
        #endregion

        #region Chain Lightning Cached Sprites
        private static Sprite _cachedChainLightningSprite;
        private static bool _attemptedChainLightning;
        private static Sprite _cachedLightningSparkSprite;
        private static bool _attemptedLightningSpark;
        private static Sprite _cachedChainLightningIconSprite;
        private static bool _attemptedChainLightningIcon;
        #endregion

        #region Fireball Getters

        public static Sprite GetOrCreateFireballCometSprite()
        {
            if (_cachedFireballCometSprite != null) return _cachedFireballCometSprite;
            if (_attemptedFireballComet) return WizardSkillSpriteHelper.GetOrCreateFireballCometSprite();
            _attemptedFireballComet = true;

            var atlas = SpriteAtlasProvider.TryGetSprite("fireball_comet_ready");
            if (atlas != null) return _cachedFireballCometSprite = atlas;

            string[] res = { "skills/FireBall/fireball_comet_ready", "skills/Fireball/fireball_comet_ready", "skills/FireBall/fireball_comet" };
            string[] disk = {
                Path.Combine(Application.dataPath, "Resources", "skills", "FireBall", "fireball_comet_ready.png"),
                Path.Combine(Application.dataPath, "Resources", "skills", "Fireball", "fireball_comet_ready.png"),
                Path.Combine(Application.dataPath, "Resources", "skills", "FireBall", "fireball_comet.png")
            };

            var tex = LoadTextureInternal(res, disk);
            if (tex != null)
                _cachedFireballCometSprite = CreateSpriteFromTexture(tex, new Vector2(0.7556f, 0.50f), ppu: 350f);

            return _cachedFireballCometSprite ?? WizardSkillSpriteHelper.GetOrCreateFireballCometSprite();
        }

        public static Sprite GetOrCreateFireballExplosionSprite()
        {
            if (_cachedFireballExplosionSprite != null) return _cachedFireballExplosionSprite;
            if (_attemptedFireballExplosion) return WizardSkillSpriteHelper.GetOrCreateFireballExplosionSprite();
            _attemptedFireballExplosion = true;

            var atlas = SpriteAtlasProvider.TryGetSprite("fireball_explosion_ready");
            if (atlas != null) return _cachedFireballExplosionSprite = atlas;

            string[] res = { "skills/FireBall/fireball_explosion_ready", "skills/Fireball/fireball_explosion_ready", "skills/FireBall/fireball_explosion" };
            string[] disk = {
                Path.Combine(Application.dataPath, "Resources", "skills", "FireBall", "fireball_explosion_ready.png"),
                Path.Combine(Application.dataPath, "Resources", "skills", "Fireball", "fireball_explosion_ready.png"),
                Path.Combine(Application.dataPath, "Resources", "skills", "FireBall", "fireball_explosion.png")
            };

            var tex = LoadTextureInternal(res, disk);
            if (tex != null)
                _cachedFireballExplosionSprite = CreateSpriteFromTexture(tex, new Vector2(0.5f, 0.5f), ppu: 350f);

            return _cachedFireballExplosionSprite ?? WizardSkillSpriteHelper.GetOrCreateFireballExplosionSprite();
        }

        public static Sprite GetOrCreateFireballIconSprite()
        {
            if (_cachedFireballIconSprite != null) return _cachedFireballIconSprite;
            if (_attemptedFireballIcon) return null;
            _attemptedFireballIcon = true;

            var atlas = SpriteAtlasProvider.TryGetSprite("icon_fireball_ready");
            if (atlas != null) return _cachedFireballIconSprite = atlas;

            string[] res = { "skills/FireBall/icon_fireball_ready", "skills/Fireball/icon_fireball_ready", "skills/FireBall/icon_fireball" };
            string[] disk = {
                Path.Combine(Application.dataPath, "Resources", "skills", "FireBall", "icon_fireball_ready.png"),
                Path.Combine(Application.dataPath, "Resources", "skills", "Fireball", "icon_fireball_ready.png"),
                Path.Combine(Application.dataPath, "Resources", "skills", "FireBall", "icon_fireball.png")
            };

            var tex = LoadTextureInternal(res, disk);
            if (tex != null)
                _cachedFireballIconSprite = CreateSpriteFromTexture(tex, new Vector2(0.5f, 0.5f), ppu: 100f);

            return _cachedFireballIconSprite;
        }

        #endregion

        #region Frost Nova Getters

        public static Sprite GetOrCreateFrostNovaRingSprite()
        {
            if (_cachedFrostRingSprite != null) return _cachedFrostRingSprite;
            if (_attemptedFrostRing) return WizardSpriteHelper.GetOrCreateFrostNovaRingSprite();
            _attemptedFrostRing = true;

            var atlas = SpriteAtlasProvider.TryGetSprite("frost_ring_ready");
            if (atlas != null) return _cachedFrostRingSprite = atlas;

            string[] res = { "skills/FrostNova/frost_ring_ready", "Skills/FrostNova/frost_ring_ready", "skills/FrostNova/frost_ring" };
            string[] disk = {
                Path.Combine(Application.dataPath, "Resources", "skills", "FrostNova", "frost_ring_ready.png"),
                Path.Combine(Application.dataPath, "Resources", "Skills", "FrostNova", "frost_ring_ready.png"),
                Path.Combine(Application.dataPath, "Resources", "skills", "FrostNova", "frost_ring.png")
            };

            var tex = LoadTextureInternal(res, disk);
            if (tex != null)
                _cachedFrostRingSprite = CreateSpriteFromTexture(tex, new Vector2(0.5f, 0.5f), ppu: 1024f);

            return _cachedFrostRingSprite ?? WizardSpriteHelper.GetOrCreateFrostNovaRingSprite();
        }

        public static Sprite GetOrCreateIceShardSprite()
        {
            if (_cachedIceShardSprite != null) return _cachedIceShardSprite;
            if (_attemptedIceShard) return WizardSpriteHelper.GetOrCreateIceShardSprite();
            _attemptedIceShard = true;

            var atlas = SpriteAtlasProvider.TryGetSprite("ice_shard_ready");
            if (atlas != null) return _cachedIceShardSprite = atlas;

            string[] res = { "skills/FrostNova/ice_shard_ready", "Skills/FrostNova/ice_shard_ready", "skills/FrostNova/ice_shard" };
            string[] disk = {
                Path.Combine(Application.dataPath, "Resources", "skills", "FrostNova", "ice_shard_ready.png"),
                Path.Combine(Application.dataPath, "Resources", "Skills", "FrostNova", "ice_shard_ready.png"),
                Path.Combine(Application.dataPath, "Resources", "skills", "FrostNova", "ice_shard.png")
            };

            var tex = LoadTextureInternal(res, disk);
            if (tex != null)
                _cachedIceShardSprite = CreateSpriteFromTexture(tex, new Vector2(0.5f, 0.5f), ppu: 1024f);

            return _cachedIceShardSprite ?? WizardSpriteHelper.GetOrCreateIceShardSprite();
        }

        public static Sprite GetOrCreateFrostNovaIconSprite()
        {
            if (_cachedFrostNovaIconSprite != null) return _cachedFrostNovaIconSprite;
            if (_attemptedFrostNovaIcon) return null;
            _attemptedFrostNovaIcon = true;

            var atlas = SpriteAtlasProvider.TryGetSprite("icon_frost_nova_ready");
            if (atlas != null) return _cachedFrostNovaIconSprite = atlas;

            string[] res = { "skills/FrostNova/icon_frost_nova_ready", "skills/FrostNova/ice_frost_nova" };
            string[] disk = {
                Path.Combine(Application.dataPath, "Resources", "skills", "FrostNova", "icon_frost_nova_ready.png"),
                Path.Combine(Application.dataPath, "Resources", "skills", "FrostNova", "ice_frost_nova.png")
            };

            var tex = LoadTextureInternal(res, disk);
            if (tex != null)
                _cachedFrostNovaIconSprite = CreateSpriteFromTexture(tex, new Vector2(0.5f, 0.5f), ppu: 100f);

            return _cachedFrostNovaIconSprite;
        }

        #endregion

        #region Chain Lightning Getters

        public static Sprite GetOrCreateChainLightningSprite()
        {
            if (_cachedChainLightningSprite != null) return _cachedChainLightningSprite;
            if (_attemptedChainLightning) return WizardSkillSpriteHelper.GetOrCreateLightningBeamSprite();
            _attemptedChainLightning = true;

            var atlas = SpriteAtlasProvider.TryGetSprite("chainlightning_ready");
            if (atlas != null) return _cachedChainLightningSprite = atlas;

            string[] res = { "skills/ChainLightning/chainlightning_ready", "Skills/ChainLightning/chainlightning_ready", "skills/ChainLightning/chainlightning" };
            string[] disk = {
                Path.Combine(Application.dataPath, "Resources", "skills", "ChainLightning", "chainlightning_ready.png"),
                Path.Combine(Application.dataPath, "Resources", "Skills", "ChainLightning", "chainlightning_ready.png"),
                Path.Combine(Application.dataPath, "Resources", "skills", "ChainLightning", "chainlightning.png")
            };

            var tex = LoadTextureInternal(res, disk);
            if (tex != null)
                _cachedChainLightningSprite = CreateSpriteFromTexture(tex, new Vector2(0.5f, 0.5f), ppu: 1584f);

            return _cachedChainLightningSprite ?? WizardSkillSpriteHelper.GetOrCreateLightningBeamSprite();
        }

        public static Sprite GetOrCreateLightningSparkSprite()
        {
            if (_cachedLightningSparkSprite != null) return _cachedLightningSparkSprite;
            if (_attemptedLightningSpark) return WizardSkillSpriteHelper.GetOrCreateElectricSparkSprite();
            _attemptedLightningSpark = true;

            var atlas = SpriteAtlasProvider.TryGetSprite("lightning_spark_ready");
            if (atlas != null) return _cachedLightningSparkSprite = atlas;

            string[] res = { "skills/ChainLightning/lightning_spark_ready", "skills/ChainLightning/lightning_spark" };
            string[] disk = {
                Path.Combine(Application.dataPath, "Resources", "skills", "ChainLightning", "lightning_spark_ready.png"),
                Path.Combine(Application.dataPath, "Resources", "skills", "ChainLightning", "lightning_spark.png")
            };

            var tex = LoadTextureInternal(res, disk);
            if (tex != null)
                _cachedLightningSparkSprite = CreateSpriteFromTexture(tex, new Vector2(0.5f, 0.5f), ppu: 1000f);

            return _cachedLightningSparkSprite ?? WizardSkillSpriteHelper.GetOrCreateElectricSparkSprite();
        }

        public static Sprite GetOrCreateChainLightningIconSprite()
        {
            if (_cachedChainLightningIconSprite != null) return _cachedChainLightningIconSprite;
            if (_attemptedChainLightningIcon) return null;
            _attemptedChainLightningIcon = true;

            var atlas = SpriteAtlasProvider.TryGetSprite("icon_chain_lightning_ready");
            if (atlas != null) return _cachedChainLightningIconSprite = atlas;

            string[] res = { "skills/ChainLightning/icon_chain_lightning_ready", "skills/ChainLightning/icon_chain_lightning" };
            string[] disk = {
                Path.Combine(Application.dataPath, "Resources", "skills", "ChainLightning", "icon_chain_lightning_ready.png"),
                Path.Combine(Application.dataPath, "Resources", "skills", "ChainLightning", "icon_chain_lightning.png")
            };

            var tex = LoadTextureInternal(res, disk);
            if (tex != null)
                _cachedChainLightningIconSprite = CreateSpriteFromTexture(tex, new Vector2(0.5f, 0.5f), ppu: 100f);

            return _cachedChainLightningIconSprite;
        }

        #endregion

        #region Common Texture Helpers

        private static Texture2D LoadTextureInternal(string[] resourcePaths, string[] diskPaths)
        {
            if (resourcePaths != null)
            {
                foreach (var path in resourcePaths)
                {
                    var tex = Resources.Load<Texture2D>(path);
                    if (tex == null)
                    {
                        var sp = Resources.Load<Sprite>(path);
                        if (sp != null) tex = sp.texture;
                    }
                    if (tex != null) return tex;
                }
            }

#if UNITY_EDITOR
            if (diskPaths != null)
            {
                foreach (var diskPath in diskPaths)
                {
                    if (File.Exists(diskPath))
                    {
                        Texture2D diskTex = null;
                        try
                        {
                            byte[] fileData = File.ReadAllBytes(diskPath);
                            diskTex = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: false);
                            if (diskTex.LoadImage(fileData, markNonReadable: true))
                            {
                                var result = diskTex;
                                diskTex = null;
                                return result;
                            }
                        }
                        catch { }
                        finally
                        {
                            if (diskTex != null)
                            {
                                if (Application.isPlaying) Object.Destroy(diskTex);
                                else Object.DestroyImmediate(diskTex);
                            }
                        }
                    }
                }
            }
#endif

            return null;
        }

        private static Sprite CreateSpriteFromTexture(Texture2D tex, Vector2 pivot, float ppu = 100f)
        {
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot, ppu);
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

        #endregion
    }
}

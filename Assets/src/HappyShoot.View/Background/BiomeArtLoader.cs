using UnityEngine;
using HappyShoot.Domain.Events;

namespace HappyShoot.View.Background
{
    /// <summary>
    /// Static 0-GC loader for high-resolution Concept C biome PNG assets under Resources/Biomes/.
    /// Loads 8 seamless ground tiles (Acts 1-4), 16 environment props, and 4 SideScroll landmarks.
    /// Gracefully returns null for missing assets so procedural fallbacks remain safe.
    /// </summary>
    public static class BiomeArtLoader
    {
        private const int ActCount = 4;
        private const int PropsPerAct = 4;
        private const int SideScrollLandmarkCount = 4;

        private static bool _loaded;
        private static readonly Sprite[] _baseTiles = new Sprite[ActCount];
        private static readonly Sprite[] _accentTiles = new Sprite[ActCount];
        private static readonly Sprite[,] _props = new Sprite[ActCount, PropsPerAct];
        private static readonly Sprite[] _sideScrollLandmarks = new Sprite[SideScrollLandmarkCount];

        public static void ClearCache()
        {
            _loaded = false;
            for (int a = 0; a < ActCount; a++)
            {
                _baseTiles[a] = null;
                _accentTiles[a] = null;
                for (int p = 0; p < PropsPerAct; p++)
                {
                    _props[a, p] = null;
                }
            }
            for (int i = 0; i < SideScrollLandmarkCount; i++)
            {
                _sideScrollLandmarks[i] = null;
            }
        }

        public static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;

            // Ground tiles (512x512 -> mapped to exact 24m x 24m world tile)
            _baseTiles[0] = LoadTileSprite("Biomes/Tiles/biome_act1_forest_base");
            _accentTiles[0] = LoadTileSprite("Biomes/Tiles/biome_act1_forest_accent");
            _baseTiles[1] = LoadTileSprite("Biomes/Tiles/biome_act2_bastion_base");
            _accentTiles[1] = LoadTileSprite("Biomes/Tiles/biome_act2_bastion_accent");
            _baseTiles[2] = LoadTileSprite("Biomes/Tiles/biome_act3_volcano_base");
            _accentTiles[2] = LoadTileSprite("Biomes/Tiles/biome_act3_volcano_accent");
            _baseTiles[3] = LoadTileSprite("Biomes/Tiles/biome_act4_void_base");
            _accentTiles[3] = LoadTileSprite("Biomes/Tiles/biome_act4_void_accent");

            // Act 1 props
            _props[0, 0] = LoadPropSprite("Biomes/Props/prop_act1_ruin_pillar", isGroundDecal: false);
            _props[0, 1] = LoadPropSprite("Biomes/Props/prop_act1_ancient_tree", isGroundDecal: false);
            _props[0, 2] = LoadPropSprite("Biomes/Props/prop_act1_moss_boulder", isGroundDecal: false);
            _props[0, 3] = LoadPropSprite("Biomes/Props/prop_act1_leaf_patch", isGroundDecal: true);

            // Act 2 props
            _props[1, 0] = LoadPropSprite("Biomes/Props/prop_act2_arcane_brazier", isGroundDecal: false);
            _props[1, 1] = LoadPropSprite("Biomes/Props/prop_act2_bastion_banner", isGroundDecal: false);
            _props[1, 2] = LoadPropSprite("Biomes/Props/prop_act2_stone_parapet", isGroundDecal: false);
            _props[1, 3] = LoadPropSprite("Biomes/Props/prop_act2_rune_sigil", isGroundDecal: true);

            // Act 3 props
            _props[2, 0] = LoadPropSprite("Biomes/Props/prop_act3_obsidian_spire", isGroundDecal: false);
            _props[2, 1] = LoadPropSprite("Biomes/Props/prop_act3_lava_vent", isGroundDecal: false);
            _props[2, 2] = LoadPropSprite("Biomes/Props/prop_act3_charred_rib", isGroundDecal: false);
            _props[2, 3] = LoadPropSprite("Biomes/Props/prop_act3_magma_crack", isGroundDecal: true);

            // Act 4 props
            _props[3, 0] = LoadPropSprite("Biomes/Props/prop_act4_void_crystal", isGroundDecal: false);
            _props[3, 1] = LoadPropSprite("Biomes/Props/prop_act4_broken_obelisk", isGroundDecal: false);
            _props[3, 2] = LoadPropSprite("Biomes/Props/prop_act4_floating_arch", isGroundDecal: false);
            _props[3, 3] = LoadPropSprite("Biomes/Props/prop_act4_rift_scar", isGroundDecal: true);

            // SideScroll landmarks
            _sideScrollLandmarks[0] = LoadLandmarkSprite("Biomes/SideScroll/sidescroll_arch", 72f);
            _sideScrollLandmarks[1] = LoadLandmarkSprite("Biomes/SideScroll/sidescroll_monolith", 72f);
            _sideScrollLandmarks[2] = LoadLandmarkSprite("Biomes/SideScroll/sidescroll_crystal_isle", 72f);
            _sideScrollLandmarks[3] = LoadLandmarkSprite("Biomes/SideScroll/sidescroll_citadel_silhouette", 64f);
        }

        public static bool HasCustomGroundTile(GameAct act)
        {
            EnsureLoaded();
            int idx = ActToIndex(act);
            return _baseTiles[idx] != null || _accentTiles[idx] != null;
        }

        public static Sprite TryGetGroundTile(GameAct act, bool isAccent)
        {
            EnsureLoaded();
            int idx = ActToIndex(act);
            if (isAccent)
            {
                return _accentTiles[idx] != null ? _accentTiles[idx] : _baseTiles[idx];
            }
            return _baseTiles[idx] != null ? _baseTiles[idx] : _accentTiles[idx];
        }

        public static Sprite TryGetBiomeProp(GameAct act, int variantIndex)
        {
            EnsureLoaded();
            int idx = ActToIndex(act);
            int p = ((variantIndex % PropsPerAct) + PropsPerAct) % PropsPerAct;
            return _props[idx, p];
        }

        public static Sprite TryGetSideScrollLandmark(int index)
        {
            EnsureLoaded();
            int i = ((index % SideScrollLandmarkCount) + SideScrollLandmarkCount) % SideScrollLandmarkCount;
            return _sideScrollLandmarks[i];
        }

        private static int ActToIndex(GameAct act)
        {
            switch (act)
            {
                case GameAct.Act2: return 1;
                case GameAct.Act3: return 2;
                case GameAct.Act4: return 3;
                default: return 0;
            }
        }

        private static Sprite LoadTileSprite(string resourcePath)
        {
            var tex = Resources.Load<Texture2D>(resourcePath);
            if (tex != null)
            {
                float ppu = tex.width / BackgroundTileView.TileSize;
                return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), ppu);
            }
            return Resources.Load<Sprite>(resourcePath);
        }

        private static Sprite LoadPropSprite(string resourcePath, bool isGroundDecal)
        {
            var tex = Resources.Load<Texture2D>(resourcePath);
            if (tex != null)
            {
                Vector2 pivot = isGroundDecal ? new Vector2(0.5f, 0.5f) : new Vector2(0.5f, 0.20f);
                return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot, 108f);
            }
            return Resources.Load<Sprite>(resourcePath);
        }

        private static Sprite LoadLandmarkSprite(string resourcePath, float ppu)
        {
            var tex = Resources.Load<Texture2D>(resourcePath);
            if (tex != null)
            {
                return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), ppu);
            }
            return Resources.Load<Sprite>(resourcePath);
        }
    }
}

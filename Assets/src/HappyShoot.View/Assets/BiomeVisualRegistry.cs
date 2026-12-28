using System.Collections.Generic;
using UnityEngine;
using HappyShoot.Domain.Events;
using HappyShoot.View.Background;

namespace HappyShoot.View.Assets
{
    /// <summary>
    /// Data-driven specification for a biome's ground tiles and environment props.
    /// Supports dynamic registration for Act 5+ without hardcoded fixed array limits.
    /// </summary>
    public sealed class BiomeVisualSpec
    {
        public GameAct Act { get; }
        public string BaseTilePath { get; }
        public string AccentTilePath { get; }
        public string[] PropPaths { get; }
        public bool[] PropIsGroundDecal { get; }
        public float PropPpu { get; }

        public BiomeVisualSpec(
            GameAct act,
            string baseTilePath,
            string accentTilePath,
            string[] propPaths,
            bool[] propIsGroundDecal,
            float propPpu = 108f)
        {
            Act = act;
            BaseTilePath = baseTilePath;
            AccentTilePath = accentTilePath;
            PropPaths = propPaths ?? System.Array.Empty<string>();
            PropIsGroundDecal = propIsGroundDecal ?? System.Array.Empty<bool>();
            PropPpu = propPpu;
        }
    }

    /// <summary>
    /// Dynamic Dictionary-backed 0-GC biome visual registry (replaces ActCount = 4 hardcoded arrays).
    /// Uses a custom IEqualityComparer&lt;GameAct&gt; to eliminate enum boxing on Mono/IL2CPP hot paths.
    /// </summary>
    public static class BiomeVisualRegistry
    {
        private sealed class GameActComparer : IEqualityComparer<GameAct>
        {
            public bool Equals(GameAct x, GameAct y) => x == y;
            public int GetHashCode(GameAct obj) => (int)obj;
        }

        private sealed class ResolvedBiomeSprites
        {
            public Sprite BaseTile;
            public Sprite AccentTile;
            public Sprite[] Props;
        }

        private readonly struct LandmarkSpec
        {
            public readonly string ResourcePath;
            public readonly float Ppu;

            public LandmarkSpec(string resourcePath, float ppu)
            {
                ResourcePath = resourcePath;
                Ppu = ppu;
            }
        }

        private static readonly GameActComparer ActComparer = new GameActComparer();
        private static readonly Dictionary<GameAct, BiomeVisualSpec> _specs =
            new Dictionary<GameAct, BiomeVisualSpec>(8, ActComparer);
        private static readonly Dictionary<GameAct, ResolvedBiomeSprites> _resolved =
            new Dictionary<GameAct, ResolvedBiomeSprites>(8, ActComparer);

        private static readonly LandmarkSpec[] _landmarkSpecs =
        {
            new LandmarkSpec("Biomes/SideScroll/sidescroll_arch", 72f),
            new LandmarkSpec("Biomes/SideScroll/sidescroll_monolith", 72f),
            new LandmarkSpec("Biomes/SideScroll/sidescroll_crystal_isle", 72f),
            new LandmarkSpec("Biomes/SideScroll/sidescroll_citadel_silhouette", 64f)
        };

        private static readonly Sprite[] _sideScrollLandmarks = new Sprite[4];
        private static bool _landmarksLoaded;

        static BiomeVisualRegistry()
        {
            Register(new BiomeVisualSpec(
                GameAct.Act1,
                "Biomes/Tiles/biome_act1_forest_base",
                "Biomes/Tiles/biome_act1_forest_accent",
                new[]
                {
                    "Biomes/Props/prop_act1_ruin_pillar",
                    "Biomes/Props/prop_act1_ancient_tree",
                    "Biomes/Props/prop_act1_moss_boulder",
                    "Biomes/Props/prop_act1_leaf_patch"
                },
                new[] { false, false, false, true }));

            Register(new BiomeVisualSpec(
                GameAct.Act2,
                "Biomes/Tiles/biome_act2_bastion_base",
                "Biomes/Tiles/biome_act2_bastion_accent",
                new[]
                {
                    "Biomes/Props/prop_act2_arcane_brazier",
                    "Biomes/Props/prop_act2_bastion_banner",
                    "Biomes/Props/prop_act2_stone_parapet",
                    "Biomes/Props/prop_act2_rune_sigil"
                },
                new[] { false, false, false, true }));

            Register(new BiomeVisualSpec(
                GameAct.Act3,
                "Biomes/Tiles/biome_act3_volcano_base",
                "Biomes/Tiles/biome_act3_volcano_accent",
                new[]
                {
                    "Biomes/Props/prop_act3_obsidian_spire",
                    "Biomes/Props/prop_act3_lava_vent",
                    "Biomes/Props/prop_act3_charred_rib",
                    "Biomes/Props/prop_act3_magma_crack"
                },
                new[] { false, false, false, true }));

            Register(new BiomeVisualSpec(
                GameAct.Act4,
                "Biomes/Tiles/biome_act4_void_base",
                "Biomes/Tiles/biome_act4_void_accent",
                new[]
                {
                    "Biomes/Props/prop_act4_void_crystal",
                    "Biomes/Props/prop_act4_broken_obelisk",
                    "Biomes/Props/prop_act4_floating_arch",
                    "Biomes/Props/prop_act4_rift_scar"
                },
                new[] { false, false, false, true }));
        }

        public static int RegisteredActCount => _specs.Count;

        public static void Register(BiomeVisualSpec spec)
        {
            if (spec == null) return;
            _specs[spec.Act] = spec;
            _resolved.Remove(spec.Act);
        }

        public static void ClearCache()
        {
            _resolved.Clear();
            _landmarksLoaded = false;
            for (int i = 0; i < _sideScrollLandmarks.Length; i++)
            {
                _sideScrollLandmarks[i] = null;
            }
        }

        public static void EnsureLoaded()
        {
            foreach (var kv in _specs)
            {
                if (!_resolved.ContainsKey(kv.Key))
                {
                    _resolved[kv.Key] = LoadBiome(kv.Value);
                }
            }
            EnsureLandmarksLoaded();
        }

        public static bool HasCustomGroundTile(GameAct act)
        {
            var resolved = GetOrLoadBiome(act);
            return resolved != null && (resolved.BaseTile != null || resolved.AccentTile != null);
        }

        public static Sprite TryGetGroundTile(GameAct act, bool isAccent)
        {
            var resolved = GetOrLoadBiome(act);
            if (resolved == null) return null;
            if (isAccent)
            {
                return resolved.AccentTile != null ? resolved.AccentTile : resolved.BaseTile;
            }
            return resolved.BaseTile != null ? resolved.BaseTile : resolved.AccentTile;
        }

        public static Sprite TryGetBiomeProp(GameAct act, int variantIndex)
        {
            var resolved = GetOrLoadBiome(act);
            if (resolved == null || resolved.Props == null || resolved.Props.Length == 0) return null;
            int count = resolved.Props.Length;
            int p = ((variantIndex % count) + count) % count;
            return resolved.Props[p];
        }

        public static Sprite TryGetSideScrollLandmark(int index)
        {
            EnsureLandmarksLoaded();
            int count = _sideScrollLandmarks.Length;
            int i = ((index % count) + count) % count;
            return _sideScrollLandmarks[i];
        }

        private static ResolvedBiomeSprites GetOrLoadBiome(GameAct act)
        {
            if (_resolved.TryGetValue(act, out var cached)) return cached;

            if (!_specs.TryGetValue(act, out var spec))
            {
                if (!_specs.TryGetValue(GameAct.Act1, out spec)) return null;
                if (_resolved.TryGetValue(GameAct.Act1, out var act1Cached)) return act1Cached;
                var loadedFallback = LoadBiome(spec);
                _resolved[GameAct.Act1] = loadedFallback;
                return loadedFallback;
            }

            var loaded = LoadBiome(spec);
            _resolved[act] = loaded;
            return loaded;
        }

        private static ResolvedBiomeSprites LoadBiome(BiomeVisualSpec spec)
        {
            Vector2 center = new Vector2(0.5f, 0.5f);
            Vector2 propPivot = new Vector2(0.5f, 0.20f);

            var res = new ResolvedBiomeSprites
            {
                BaseTile = UnifiedSpriteLoader.ResolveWorldSizedSprite(spec.BaseTilePath, center, BackgroundTileView.TileSize),
                AccentTile = UnifiedSpriteLoader.ResolveWorldSizedSprite(spec.AccentTilePath, center, BackgroundTileView.TileSize),
                Props = new Sprite[spec.PropPaths.Length]
            };

            for (int i = 0; i < spec.PropPaths.Length; i++)
            {
                bool isDecal = i < spec.PropIsGroundDecal.Length && spec.PropIsGroundDecal[i];
                res.Props[i] = UnifiedSpriteLoader.ResolveFixedPpuSprite(
                    spec.PropPaths[i], isDecal ? center : propPivot, spec.PropPpu);
            }

            return res;
        }

        private static void EnsureLandmarksLoaded()
        {
            if (_landmarksLoaded) return;
            _landmarksLoaded = true;
            Vector2 center = new Vector2(0.5f, 0.5f);
            for (int i = 0; i < _landmarkSpecs.Length; i++)
            {
                _sideScrollLandmarks[i] = UnifiedSpriteLoader.ResolveFixedPpuSprite(
                    _landmarkSpecs[i].ResourcePath, center, _landmarkSpecs[i].Ppu);
            }
        }
    }
}

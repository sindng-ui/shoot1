using UnityEngine;

namespace HappyShoot.View.Utils
{
    /// <summary>
    /// Centralized 6-tier Sorting Layer registry and 0-GC Y-Sorting calculator.
    /// Caches SortingLayer.NameToID integers once to avoid per-frame string lookups.
    /// </summary>
    public static class SortingLayerHelper
    {
        public const string LayerBackground = "Background";
        public const string LayerGroundDecal = "GroundDecal";
        public const string LayerDrops = "Drops";
        public const string LayerActors = "Actors";
        public const string LayerVfxProjectiles = "VfxProjectiles";
        public const string LayerWorldUi = "WorldUi";

        private static bool _initialized;
        private static int _backgroundId;
        private static int _groundDecalId;
        private static int _dropsId;
        private static int _actorsId;
        private static int _vfxProjectilesId;
        private static int _worldUiId;

        public static int BackgroundId { get { EnsureInitialized(); return _backgroundId; } }
        public static int GroundDecalId { get { EnsureInitialized(); return _groundDecalId; } }
        public static int DropsId { get { EnsureInitialized(); return _dropsId; } }
        public static int ActorsId { get { EnsureInitialized(); return _actorsId; } }
        public static int VfxProjectilesId { get { EnsureInitialized(); return _vfxProjectilesId; } }
        public static int WorldUiId { get { EnsureInitialized(); return _worldUiId; } }

        private static void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;
            _backgroundId = SafeLayerId(LayerBackground);
            _groundDecalId = SafeLayerId(LayerGroundDecal);
            _dropsId = SafeLayerId(LayerDrops);
            _actorsId = SafeLayerId(LayerActors);
            _vfxProjectilesId = SafeLayerId(LayerVfxProjectiles);
            _worldUiId = SafeLayerId(LayerWorldUi);
        }

        private static int SafeLayerId(string name)
        {
            int id = SortingLayer.NameToID(name);
            return id;
        }

        public static void ApplyLayer(Renderer renderer, int layerId, int sortingOrder)
        {
            if (renderer == null) return;
            renderer.sortingLayerID = layerId;
            renderer.sortingOrder = sortingOrder;
        }

        /// <summary>
        /// Pure deterministic Y-Sorting formula: lower Y (closer to bottom of screen) yields higher sortingOrder.
        /// 5cm world resolution (20 steps per meter), clamped safely to [-30000, 30000].
        /// </summary>
        public static int ComputeYSortOrder(float worldY, int subOffset = 0)
        {
            int raw = Mathf.RoundToInt(-worldY * 20f) + subOffset;
            if (raw < -30000) return -30000;
            if (raw > 30000) return 30000;
            return raw;
        }

        public static void ApplyActorYSort(SpriteRenderer sr, float worldY, int subOffset = 0)
        {
            if (sr == null) return;
            int actorsId = ActorsId;
            if (sr.sortingLayerID != actorsId) sr.sortingLayerID = actorsId;
            int order = ComputeYSortOrder(worldY, subOffset);
            if (sr.sortingOrder != order) sr.sortingOrder = order;
        }
    }
}

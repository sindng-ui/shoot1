using UnityEngine;
using HappyShoot.Domain.Events;
using HappyShoot.View.Assets;

namespace HappyShoot.View.Background
{
    /// <summary>
    /// Backward-compatible thin facade over BiomeVisualRegistry.
    /// Preserves all Phase 11A public API signatures and exact Sprite reference identity.
    /// </summary>
    public static class BiomeArtLoader
    {
        public static void ClearCache() => BiomeVisualRegistry.ClearCache();

        public static void EnsureLoaded() => BiomeVisualRegistry.EnsureLoaded();

        public static bool HasCustomGroundTile(GameAct act) => BiomeVisualRegistry.HasCustomGroundTile(act);

        public static Sprite TryGetGroundTile(GameAct act, bool isAccent) => BiomeVisualRegistry.TryGetGroundTile(act, isAccent);

        public static Sprite TryGetBiomeProp(GameAct act, int variantIndex) => BiomeVisualRegistry.TryGetBiomeProp(act, variantIndex);

        public static Sprite TryGetSideScrollLandmark(int index) => BiomeVisualRegistry.TryGetSideScrollLandmark(index);
    }
}

using UnityEngine;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.LevelDesign;
using HappyShoot.View.Assets;

namespace HappyShoot.View.Utils
{
    /// <summary>
    /// Backward-compatible thin facade over BattleVfxArtCatalog.
    /// Preserves all Phase 11B public API signatures and exact Sprite reference identity.
    /// </summary>
    public static class Phase11BArtLoader
    {
        public static Sprite MirrorShieldRing => BattleVfxArtCatalog.MirrorShieldRing;
        public static Sprite SingularityVortex => BattleVfxArtCatalog.SingularityVortex;
        public static Sprite VoidRiftPortal => BattleVfxArtCatalog.VoidRiftPortal;
        public static Sprite MagmaPoolSurface => BattleVfxArtCatalog.MagmaPoolSurface;

        public static void ClearCache()
        {
            BattleVfxArtCatalog.ClearCache();
            MonsterVisualRegistry.ClearCache();
        }

        public static void EnsureLoaded() => BattleVfxArtCatalog.EnsureLoaded();

        public static Sprite TryGetAct34Monster(MonsterType type) => BattleVfxArtCatalog.TryGetAct34Monster(type);

        public static Sprite TryGetFieldObject(FieldObjectType type) => BattleVfxArtCatalog.TryGetFieldObject(type);

        public static Sprite TryGetRuleBreakerOrb(BattleRuleBreakerType type) => BattleVfxArtCatalog.TryGetRuleBreakerOrb(type);
    }
}

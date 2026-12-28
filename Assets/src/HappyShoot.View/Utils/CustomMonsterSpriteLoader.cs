using UnityEngine;
using HappyShoot.Domain.Entities;
using HappyShoot.View.Assets;

namespace HappyShoot.View.Utils
{
    /// <summary>
    /// Backward-compatible thin facade over MonsterVisualRegistry.
    /// Delegates custom monster sprite lookup and cache clearing to the unified asset registry.
    /// </summary>
    public static class CustomMonsterSpriteLoader
    {
        public static Sprite TryGetCustomMonsterSprite(MonsterType type)
        {
            return MonsterVisualRegistry.TryGetCustomSprite(type);
        }

        public static void ClearCache()
        {
            MonsterVisualRegistry.ClearCache();
            EditorDiskTextureLoader.ClearCache();
        }
    }
}

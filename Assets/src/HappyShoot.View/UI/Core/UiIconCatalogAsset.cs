using System;
using UnityEngine;
using UnityEngine.U2D;

namespace HappyShoot.View.UI.Core
{
    /// <summary>
    /// Swappable UI Icon Pack Catalog referencing the packed UI Icons SpriteAtlas
    /// and keyed Sprite entries for zero-GC icon lookups across HUD and menus.
    /// </summary>
    [CreateAssetMenu(fileName = "UiIconCatalog", menuName = "HappyShoot/UI Icon Catalog")]
    public class UiIconCatalogAsset : ScriptableObject
    {
        [Serializable]
        public struct IconEntry
        {
            public string Key;
            public Sprite Sprite;
        }

        public SpriteAtlas UiIconsAtlas;
        public IconEntry[] Entries = Array.Empty<IconEntry>();
    }
}

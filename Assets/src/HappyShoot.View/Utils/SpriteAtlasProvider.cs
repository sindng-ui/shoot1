using System;
using System.Collections.Generic;
using UnityEngine;

namespace HappyShoot.View.Utils
{
    /// <summary>
    /// Zero-GC runtime facade over ArtPackCatalogAsset and SpriteAtlases.
    /// Safe in headless/unit-test environments (returns null cleanly when catalog asset is absent).
    /// </summary>
    public static class SpriteAtlasProvider
    {
        private static ArtPackCatalogAsset _catalog;
        private static bool _loadAttempted;
        private static readonly Dictionary<string, Sprite> _runtimeCache = new Dictionary<string, Sprite>(96, StringComparer.OrdinalIgnoreCase);

        public static ArtPackCatalogAsset Catalog
        {
            get
            {
                EnsureLoaded();
                return _catalog;
            }
        }

        private static void EnsureLoaded()
        {
            if (_loadAttempted) return;
            _loadAttempted = true;
            _catalog = Resources.Load<ArtPackCatalogAsset>("Art/ArtPackCatalog");
            if (_catalog != null)
            {
                _catalog.RebuildLookup();
            }
        }

        public static Sprite TryGetSprite(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;

            if (_runtimeCache.TryGetValue(key, out var cached) && cached != null)
            {
                return cached;
            }

            EnsureLoaded();
            if (_catalog == null) return null;

            Sprite sp = _catalog.TryGetSprite(key);
            if (sp != null)
            {
                _runtimeCache[key] = sp;
            }
            return sp;
        }

        public static void ClearCache()
        {
            _runtimeCache.Clear();
            _loadAttempted = false;
            _catalog = null;
        }
    }
}

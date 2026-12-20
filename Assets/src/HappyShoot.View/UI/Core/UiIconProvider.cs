using System;
using System.Collections.Generic;
using UnityEngine;
using HappyShoot.View.Utils;

namespace HappyShoot.View.UI.Core
{
    /// <summary>
    /// Zero-GC runtime provider for Fantasy UI Icon sprites loaded from UiIconCatalog / Atlas_UiIcons.
    /// Falls back safely to procedural white sprite if catalog is absent in minimal test harnesses.
    /// </summary>
    public static class UiIconProvider
    {
        private const string CatalogResourcePath = "Art/UiIconCatalog";

        private static bool _initialized;
        private static UiIconCatalogAsset _catalog;
        private static readonly Dictionary<string, Sprite> _cache = new Dictionary<string, Sprite>(64, StringComparer.OrdinalIgnoreCase);

        private static void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;

            _catalog = Resources.Load<UiIconCatalogAsset>(CatalogResourcePath);
            if (_catalog != null && _catalog.Entries != null)
            {
                for (int i = 0; i < _catalog.Entries.Length; i++)
                {
                    var entry = _catalog.Entries[i];
                    if (!string.IsNullOrEmpty(entry.Key) && entry.Sprite != null)
                    {
                        _cache[entry.Key] = entry.Sprite;
                    }
                }
            }
        }

        public static Sprite GetIcon(string key)
        {
            if (string.IsNullOrEmpty(key)) return SpriteHelper.GetOrCreateWhiteSprite();

            EnsureInitialized();
            if (_cache.TryGetValue(key, out var cached) && cached != null)
            {
                return cached;
            }

            if (_catalog != null && _catalog.UiIconsAtlas != null)
            {
                var fromAtlas = _catalog.UiIconsAtlas.GetSprite("ui_" + key) ?? _catalog.UiIconsAtlas.GetSprite(key);
                if (fromAtlas != null)
                {
                    _cache[key] = fromAtlas;
                    return fromAtlas;
                }
            }

            return SpriteHelper.GetOrCreateWhiteSprite();
        }

        public static bool HasIcon(string key)
        {
            if (string.IsNullOrEmpty(key)) return false;
            EnsureInitialized();
            return _cache.ContainsKey(key);
        }

        public static void ClearCache()
        {
            _cache.Clear();
            _catalog = null;
            _initialized = false;
        }
    }
}

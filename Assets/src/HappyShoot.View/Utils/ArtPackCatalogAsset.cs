using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.U2D;

namespace HappyShoot.View.Utils
{
    /// <summary>
    /// ScriptableObject art pack catalog linking 4 domain SpriteAtlases and named sprite entries.
    /// Allows swapping entire 2D art packs (free/commercial) with zero code edits.
    /// </summary>
    [CreateAssetMenu(fileName = "ArtPackCatalog", menuName = "HappyShoot/Art Pack Catalog")]
    public class ArtPackCatalogAsset : ScriptableObject
    {
        [Serializable]
        public class SpriteEntry
        {
            public string Key;
            public Sprite Sprite;
        }

        [Header("Domain SpriteAtlases (v2)")]
        public SpriteAtlas CharactersAtlas;
        public SpriteAtlas MonstersAtlas;
        public SpriteAtlas SkillsVfxAtlas;
        public SpriteAtlas WorldDropsAtlas;

        [Header("Direct Sprite Overrides / Catalog")]
        public SpriteEntry[] HeroSprites = Array.Empty<SpriteEntry>();
        public SpriteEntry[] MonsterSprites = Array.Empty<SpriteEntry>();
        public SpriteEntry[] ResourceSprites = Array.Empty<SpriteEntry>();
        public SpriteEntry[] SkillSprites = Array.Empty<SpriteEntry>();
        public SpriteEntry[] WorldSprites = Array.Empty<SpriteEntry>();
        public SpriteEntry[] VfxSprites = Array.Empty<SpriteEntry>();

        private Dictionary<string, Sprite> _lookup;

        public void RebuildLookup()
        {
            _lookup = new Dictionary<string, Sprite>(96, StringComparer.OrdinalIgnoreCase);
            AddEntries(HeroSprites);
            AddEntries(MonsterSprites);
            AddEntries(ResourceSprites);
            AddEntries(SkillSprites);
            AddEntries(WorldSprites);
            AddEntries(VfxSprites);
        }

        private void AddEntries(SpriteEntry[] entries)
        {
            if (entries == null) return;
            for (int i = 0; i < entries.Length; i++)
            {
                var e = entries[i];
                if (e != null && !string.IsNullOrEmpty(e.Key) && e.Sprite != null)
                {
                    _lookup[e.Key] = e.Sprite;
                }
            }
        }

        public Sprite TryGetSprite(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (_lookup == null) RebuildLookup();

            if (_lookup.TryGetValue(key, out var direct) && direct != null)
            {
                return direct;
            }

            Sprite fromAtlas = TryGetFromAtlas(CharactersAtlas, key)
                            ?? TryGetFromAtlas(MonstersAtlas, key)
                            ?? TryGetFromAtlas(SkillsVfxAtlas, key)
                            ?? TryGetFromAtlas(WorldDropsAtlas, key);

            if (fromAtlas != null)
            {
                _lookup[key] = fromAtlas;
            }
            return fromAtlas;
        }

        private static Sprite TryGetFromAtlas(SpriteAtlas atlas, string key)
        {
            if (atlas == null) return null;
            return atlas.GetSprite(key);
        }
    }
}

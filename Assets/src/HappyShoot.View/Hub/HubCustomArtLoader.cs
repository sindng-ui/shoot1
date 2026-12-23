using UnityEngine;

namespace HappyShoot.View.Hub
{
    /// <summary>
    /// Loads high-resolution Concept C pixel-art PNG sprites from Resources/Hub/ with 0-GC static caching.
    /// Gracefully returns null for any missing asset so procedural factories remain a safe fallback.
    /// </summary>
    public static class HubCustomArtLoader
    {
        private static bool _loaded;
        private static Sprite _sanctuaryTerrain;
        private static Sprite _magicForge;
        private static Sprite _expeditionWagon;
        private static Sprite _constellationAltar;
        private static Sprite _spiritTree;
        private static Sprite _trophyBoard;
        private static Sprite _campfire;
        private static Sprite _trainingDummy;
        private static Sprite _expansionPedestal;

        public static Sprite SanctuaryTerrain { get { EnsureLoaded(); return _sanctuaryTerrain; } }
        public static Sprite MagicForge { get { EnsureLoaded(); return _magicForge; } }
        public static Sprite ExpeditionWagon { get { EnsureLoaded(); return _expeditionWagon; } }
        public static Sprite ConstellationAltar { get { EnsureLoaded(); return _constellationAltar; } }
        public static Sprite SpiritTree { get { EnsureLoaded(); return _spiritTree; } }
        public static Sprite TrophyBoard { get { EnsureLoaded(); return _trophyBoard; } }
        public static Sprite Campfire { get { EnsureLoaded(); return _campfire; } }
        public static Sprite TrainingDummy { get { EnsureLoaded(); return _trainingDummy; } }
        public static Sprite ExpansionPedestal { get { EnsureLoaded(); return _expansionPedestal; } }

        public static void ClearCache()
        {
            _loaded = false;
            _sanctuaryTerrain = null;
            _magicForge = null;
            _expeditionWagon = null;
            _constellationAltar = null;
            _spiritTree = null;
            _trophyBoard = null;
            _campfire = null;
            _trainingDummy = null;
            _expansionPedestal = null;
        }

        public static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;

            _sanctuaryTerrain = LoadHubSprite("Hub/hub_sanctuary_terrain", new Vector2(0.5f, 0.5f), 44f);
            _magicForge = LoadHubSprite("Hub/hub_magic_forge", new Vector2(0.5f, 0.16f), 86f);
            _expeditionWagon = LoadHubSprite("Hub/hub_expedition_wagon", new Vector2(0.5f, 0.16f), 92f);
            _constellationAltar = LoadHubSprite("Hub/hub_constellation_altar", new Vector2(0.5f, 0.20f), 96f);
            _spiritTree = LoadHubSprite("Hub/hub_spirit_tree", new Vector2(0.5f, 0.10f), 88f);
            _trophyBoard = LoadHubSprite("Hub/hub_trophy_board", new Vector2(0.5f, 0.14f), 98f);
            _campfire = LoadHubSprite("Hub/hub_campfire", new Vector2(0.5f, 0.28f), 155f);
            _trainingDummy = LoadHubSprite("Hub/hub_training_dummy", new Vector2(0.5f, 0.10f), 132f);
            _expansionPedestal = LoadHubSprite("Hub/hub_expansion_pedestal", new Vector2(0.5f, 0.42f), 115f);
        }

        private static Sprite LoadHubSprite(string resourcePath, Vector2 pivot, float ppu)
        {
            var tex = Resources.Load<Texture2D>(resourcePath);
            if (tex != null)
            {
                return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot, ppu);
            }
            return Resources.Load<Sprite>(resourcePath);
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.View.Utils;

namespace HappyShoot.View.CharacterMotion
{
    /// <summary>
    /// Zero-GC O(1) lookup facade for Phase 7 Stage B articulated hero part sprites
    /// and high-resolution tiered pixel-art weapon sprites packed inside Atlas_Characters.
    /// Falls back cleanly to legacy HeroSpriteHelper sprites if an asset is absent.
    /// </summary>
    public static class HeroPartSpriteCatalog
    {
        private const int ClassCount = 3;
        private const int DirCount = 5;

        private static readonly Dictionary<string, Sprite> _cache = new Dictionary<string, Sprite>(96);
        private static readonly Sprite[,] _headCache = new Sprite[ClassCount, DirCount];
        private static readonly bool[,] _headLoaded = new bool[ClassCount, DirCount];
        private static readonly Sprite[,] _torsoCache = new Sprite[ClassCount, DirCount];
        private static readonly bool[,] _torsoLoaded = new bool[ClassCount, DirCount];
        private static readonly Sprite[] _footCache = new Sprite[ClassCount];
        private static readonly bool[] _footLoaded = new bool[ClassCount];
        private static readonly Sprite[] _handFrontCache = new Sprite[ClassCount];
        private static readonly bool[] _handFrontLoaded = new bool[ClassCount];
        private static readonly Sprite[] _handBackCache = new Sprite[ClassCount];
        private static readonly bool[] _handBackLoaded = new bool[ClassCount];
        private static readonly Sprite[] _capeCache = new Sprite[ClassCount];
        private static readonly bool[] _capeLoaded = new bool[ClassCount];
        private static readonly Sprite[] _swordSmearCache = new Sprite[2];
        private static readonly bool[] _swordSmearLoaded = new bool[2];

        public static void ClearCache()
        {
            _cache.Clear();
            System.Array.Clear(_headCache, 0, _headCache.Length);
            System.Array.Clear(_headLoaded, 0, _headLoaded.Length);
            System.Array.Clear(_torsoCache, 0, _torsoCache.Length);
            System.Array.Clear(_torsoLoaded, 0, _torsoLoaded.Length);
            System.Array.Clear(_footCache, 0, _footCache.Length);
            System.Array.Clear(_footLoaded, 0, _footLoaded.Length);
            System.Array.Clear(_handFrontCache, 0, _handFrontCache.Length);
            System.Array.Clear(_handFrontLoaded, 0, _handFrontLoaded.Length);
            System.Array.Clear(_handBackCache, 0, _handBackCache.Length);
            System.Array.Clear(_handBackLoaded, 0, _handBackLoaded.Length);
            System.Array.Clear(_capeCache, 0, _capeCache.Length);
            System.Array.Clear(_capeLoaded, 0, _capeLoaded.Length);
            System.Array.Clear(_swordSmearCache, 0, _swordSmearCache.Length);
            System.Array.Clear(_swordSmearLoaded, 0, _swordSmearLoaded.Length);
        }

        private static int ToClassIndex(CharacterClassType classType) => classType switch
        {
            CharacterClassType.Warrior => 0,
            CharacterClassType.Ranger => 1,
            _ => 2
        };

        private static int ToDirIndex(HeroSpriteHelper.ViewDirection dir)
        {
            int idx = (int)dir;
            return (idx >= 0 && idx < DirCount) ? idx : 0;
        }

        public static bool HasArticulatedBody(CharacterClassType classType, HeroSpriteHelper.ViewDirection dir)
        {
            return TryGetHeadSprite(classType, dir) != null && TryGetTorsoSprite(classType, dir) != null;
        }

        public static Sprite TryGetHeadSprite(CharacterClassType classType, HeroSpriteHelper.ViewDirection dir)
        {
            int c = ToClassIndex(classType);
            int d = ToDirIndex(dir);
            if (_headLoaded[c, d]) return _headCache[c, d];

            Sprite sp = TryGetByKey($"{GetHeroPrefix(classType)}_{GetDirSuffix(dir)}_head");
            _headCache[c, d] = sp;
            _headLoaded[c, d] = true;
            return sp;
        }

        public static Sprite TryGetTorsoSprite(CharacterClassType classType, HeroSpriteHelper.ViewDirection dir)
        {
            int c = ToClassIndex(classType);
            int d = ToDirIndex(dir);
            if (_torsoLoaded[c, d]) return _torsoCache[c, d];

            Sprite sp = TryGetByKey($"{GetHeroPrefix(classType)}_{GetDirSuffix(dir)}_torso");
            _torsoCache[c, d] = sp;
            _torsoLoaded[c, d] = true;
            return sp;
        }

        public static Sprite TryGetFootSprite(CharacterClassType classType)
        {
            int c = ToClassIndex(classType);
            if (_footLoaded[c]) return _footCache[c];

            Sprite sp = TryGetByKey($"{GetHeroPrefix(classType)}_foot");
            _footCache[c] = sp;
            _footLoaded[c] = true;
            return sp;
        }

        public static Sprite TryGetHandSprite(CharacterClassType classType, bool isFront)
        {
            int c = ToClassIndex(classType);
            if (isFront)
            {
                if (_handFrontLoaded[c]) return _handFrontCache[c];
                Sprite sp = TryGetByKey($"{GetHeroPrefix(classType)}_hand_front");
                _handFrontCache[c] = sp;
                _handFrontLoaded[c] = true;
                return sp;
            }
            else
            {
                if (_handBackLoaded[c]) return _handBackCache[c];
                Sprite sp = TryGetByKey($"{GetHeroPrefix(classType)}_hand_back");
                _handBackCache[c] = sp;
                _handBackLoaded[c] = true;
                return sp;
            }
        }

        public static Sprite TryGetCapeSprite(CharacterClassType classType)
        {
            int c = ToClassIndex(classType);
            if (_capeLoaded[c]) return _capeCache[c];

            Sprite sp = TryGetByKey($"{GetHeroPrefix(classType)}_cape_tail");
            _capeCache[c] = sp;
            _capeLoaded[c] = true;
            return sp;
        }

        public static Sprite TryGetSwordSmearSprite(bool isBloodEater)
        {
            int idx = isBloodEater ? 1 : 0;
            if (_swordSmearLoaded[idx]) return _swordSmearCache[idx];

            Sprite sp = TryGetByKey(isBloodEater ? "sword_smear_blood" : "sword_smear_gold");
            _swordSmearCache[idx] = sp;
            _swordSmearLoaded[idx] = true;
            return sp;
        }

        public static Sprite GetWeaponSprite(
            CharacterClassType classType,
            HeroWeaponVisualState state,
            int bowDrawState = 0)
        {
            string key = ResolveWeaponKey(classType, state, bowDrawState);
            Sprite sp = TryGetByKey(key);
            if (sp != null) return sp;

            // Graceful fallback to Tier 1 high-res, then legacy procedural weapon sprite
            if (state.Tier != HeroWeaponTier.Tier1Base)
            {
                string t1Key = ResolveWeaponKey(classType, HeroWeaponVisualState.Default, bowDrawState);
                sp = TryGetByKey(t1Key);
                if (sp != null) return sp;
            }

            return HeroSpriteHelper.GetWeaponSprite(classType, 32);
        }

        public static string ResolveWeaponKey(
            CharacterClassType classType,
            HeroWeaponVisualState state,
            int bowDrawState = 0)
        {
            if (classType == CharacterClassType.Warrior)
            {
                if (state.Tier == HeroWeaponTier.Tier3Evolved || state.IsBloodEater) return "sword_t3_bloodeater";
                if (state.Tier == HeroWeaponTier.Tier2Master) return "sword_t2_runic_gold";
                return "sword_t1_steel";
            }

            if (classType == CharacterClassType.Wizard)
            {
                if (state.Tier == HeroWeaponTier.Tier3Evolved)
                {
                    return state.StaffElement switch
                    {
                        WizardStaffElement.Inferno => "staff_t3_inferno",
                        WizardStaffElement.Glacial => "staff_t3_glacial",
                        WizardStaffElement.Gigastorm => "staff_t3_gigastorm",
                        _ => "staff_t2_arcane_gold"
                    };
                }
                return state.Tier == HeroWeaponTier.Tier2Master ? "staff_t2_arcane_gold" : "staff_t1_wood";
            }

            string drawSuffix = bowDrawState >= 2 ? "full" : (bowDrawState == 1 ? "half" : "rest");
            if (state.Tier == HeroWeaponTier.Tier3Evolved || state.IsStormBow) return $"bow_t3_stormbow_{drawSuffix}";
            if (state.Tier == HeroWeaponTier.Tier2Master) return $"bow_t2_elven_{drawSuffix}";
            return $"bow_t1_hunter_{drawSuffix}";
        }

        private static Sprite TryGetByKey(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (_cache.TryGetValue(key, out var cached)) return cached;

            Sprite sp = SpriteAtlasProvider.TryGetSprite(key);
            if (sp != null) _cache[key] = sp;
            return sp;
        }

        private static string GetHeroPrefix(CharacterClassType classType) => classType switch
        {
            CharacterClassType.Warrior => "warrior",
            CharacterClassType.Ranger => "ranger",
            _ => "wizard"
        };

        private static string GetDirSuffix(HeroSpriteHelper.ViewDirection dir) => dir switch
        {
            HeroSpriteHelper.ViewDirection.Front => "front",
            HeroSpriteHelper.ViewDirection.FrontDiagonal => "front_diagonal",
            HeroSpriteHelper.ViewDirection.Side => "side",
            HeroSpriteHelper.ViewDirection.BackDiagonal => "back_diagonal",
            HeroSpriteHelper.ViewDirection.Back => "back",
            _ => "front"
        };
    }
}

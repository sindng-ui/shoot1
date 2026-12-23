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
        private static readonly Dictionary<string, Sprite> _cache = new Dictionary<string, Sprite>(96);

        public static void ClearCache() => _cache.Clear();

        public static bool HasArticulatedBody(CharacterClassType classType, HeroSpriteHelper.ViewDirection dir)
        {
            return TryGetHeadSprite(classType, dir) != null && TryGetTorsoSprite(classType, dir) != null;
        }

        public static Sprite TryGetHeadSprite(CharacterClassType classType, HeroSpriteHelper.ViewDirection dir)
        {
            return TryGetByKey($"{GetHeroPrefix(classType)}_{GetDirSuffix(dir)}_head");
        }

        public static Sprite TryGetTorsoSprite(CharacterClassType classType, HeroSpriteHelper.ViewDirection dir)
        {
            return TryGetByKey($"{GetHeroPrefix(classType)}_{GetDirSuffix(dir)}_torso");
        }

        public static Sprite TryGetFootSprite(CharacterClassType classType)
        {
            return TryGetByKey($"{GetHeroPrefix(classType)}_foot");
        }

        public static Sprite TryGetHandSprite(CharacterClassType classType, bool isFront)
        {
            return TryGetByKey($"{GetHeroPrefix(classType)}_{(isFront ? "hand_front" : "hand_back")}");
        }

        public static Sprite TryGetCapeSprite(CharacterClassType classType)
        {
            return TryGetByKey($"{GetHeroPrefix(classType)}_cape_tail");
        }

        public static Sprite TryGetSwordSmearSprite(bool isBloodEater)
        {
            return TryGetByKey(isBloodEater ? "sword_smear_blood" : "sword_smear_gold");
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

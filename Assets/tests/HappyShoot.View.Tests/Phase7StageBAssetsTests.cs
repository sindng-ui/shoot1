using NUnit.Framework;
using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.View.CharacterMotion;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Tests
{
    [TestFixture]
    public class Phase7StageBAssetsTests
    {
        [OneTimeSetUp]
        public void OneTimeSetUp()
        {
            SpriteAtlasProvider.ClearCache();
            HeroPartSpriteCatalog.ClearCache();
        }

        [Test]
        public void ArtPackCatalog_ContainsAllStageBWeapons_WithPointFilter()
        {
            string[] weaponKeys =
            {
                "sword_t1_steel", "sword_t2_runic_gold", "sword_t3_bloodeater",
                "sword_smear_gold", "sword_smear_blood",
                "staff_t1_wood", "staff_t2_arcane_gold", "staff_t3_inferno", "staff_t3_glacial", "staff_t3_gigastorm",
                "bow_t1_hunter_rest", "bow_t1_hunter_half", "bow_t1_hunter_full",
                "bow_t2_elven_rest", "bow_t2_elven_half", "bow_t2_elven_full",
                "bow_t3_stormbow_rest", "bow_t3_stormbow_half", "bow_t3_stormbow_full"
            };

            for (int i = 0; i < weaponKeys.Length; i++)
            {
                Sprite sp = SpriteAtlasProvider.TryGetSprite(weaponKeys[i]);
                Assert.IsNotNull(sp, $"Missing Stage B weapon sprite in ArtPackCatalog: {weaponKeys[i]}");
                Assert.AreEqual(FilterMode.Point, sp.texture.filterMode, $"Weapon sprite must use FilterMode.Point: {weaponKeys[i]}");
            }
        }

        [Test]
        public void ArtPackCatalog_ContainsAllStageBHeroParts_ForAllThreeClasses()
        {
            CharacterClassType[] classes = { CharacterClassType.Warrior, CharacterClassType.Wizard, CharacterClassType.Ranger };
            HeroSpriteHelper.ViewDirection[] dirs =
            {
                HeroSpriteHelper.ViewDirection.Front,
                HeroSpriteHelper.ViewDirection.FrontDiagonal,
                HeroSpriteHelper.ViewDirection.Side,
                HeroSpriteHelper.ViewDirection.BackDiagonal,
                HeroSpriteHelper.ViewDirection.Back
            };

            for (int c = 0; c < classes.Length; c++)
            {
                var cls = classes[c];
                Assert.IsNotNull(HeroPartSpriteCatalog.TryGetFootSprite(cls), $"Missing foot sprite for {cls}");
                Assert.IsNotNull(HeroPartSpriteCatalog.TryGetHandSprite(cls, true), $"Missing front hand for {cls}");
                Assert.IsNotNull(HeroPartSpriteCatalog.TryGetHandSprite(cls, false), $"Missing back hand for {cls}");
                Assert.IsNotNull(HeroPartSpriteCatalog.TryGetCapeSprite(cls), $"Missing cape sprite for {cls}");

                for (int d = 0; d < dirs.Length; d++)
                {
                    Assert.IsTrue(HeroPartSpriteCatalog.HasArticulatedBody(cls, dirs[d]), $"Missing head/torso parts for {cls}/{dirs[d]}");
                }
            }
        }

        [Test]
        public void HeroPartSpriteCatalog_ResolvesCorrectWeaponKey_PerTierAndBowDrawState()
        {
            Assert.AreEqual("sword_t3_bloodeater", HeroPartSpriteCatalog.ResolveWeaponKey(
                CharacterClassType.Warrior, new HeroWeaponVisualState(HeroWeaponTier.Tier3Evolved, isBloodEater: true)));
            Assert.AreEqual("staff_t3_glacial", HeroPartSpriteCatalog.ResolveWeaponKey(
                CharacterClassType.Wizard, new HeroWeaponVisualState(HeroWeaponTier.Tier3Evolved, WizardStaffElement.Glacial)));
            Assert.AreEqual("bow_t3_stormbow_full", HeroPartSpriteCatalog.ResolveWeaponKey(
                CharacterClassType.Ranger, new HeroWeaponVisualState(HeroWeaponTier.Tier3Evolved, isStormBow: true), bowDrawState: 2));
        }

        [Test]
        public void HeroCharacterRigView_InitializesArticulatedLayers_AndCompositeGhostSprite()
        {
            var go = new GameObject("TestHeroRig");
            try
            {
                var rig = go.AddComponent<HeroCharacterRigView>();
                rig.Initialize(CharacterClassType.Warrior, isPlayer: true);
                rig.UpdateTopDown(0.016f, new Vector3(0.05f, 0f, 0f), HeroSpriteHelper.ViewDirection.Front, false, 0f);

                Assert.IsNotNull(rig.BodyRenderer);
                Assert.IsNotNull(rig.WeaponRenderer);
                Assert.IsNotNull(rig.DualHandRig.HeadRenderer);
                Assert.IsNotNull(rig.DualHandRig.FootLeftRenderer);
                Assert.IsNotNull(rig.DualHandRig.FootRightRenderer);
                Assert.IsNotNull(rig.DualHandRig.HandFrontRenderer);
                Assert.IsNotNull(rig.DualHandRig.HandBackRenderer);
                Assert.IsNotNull(rig.DualHandRig.CapeRenderer);
                Assert.IsTrue(rig.DualHandRig.IsUsingArticulatedParts);

                Sprite ghost = rig.GetCompositeGhostSprite();
                Assert.IsNotNull(ghost, "Composite ghost sprite must never be null (prevents headless dash afterimages).");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}

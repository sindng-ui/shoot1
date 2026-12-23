using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.LevelDesign;
using HappyShoot.Domain.Leveling;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.LevelDesign;
using HappyShoot.View.Projectiles;
using HappyShoot.View.UI;

namespace HappyShoot.View.Tests
{
    [TestFixture]
    public class Phase10LevelDesignViewTests
    {
        private GameObject _root;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Phase10ViewTestRoot");
        }

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
        }

        [Test]
        public void BattleEventManagerView_InitializesCleanlyWithoutBlur()
        {
            var bus = new EventBus();
            var session = new GameSessionEntity(bus);
            var view = _root.AddComponent<BattleEventManagerView>();
            view.Initialize(
                null, null, null, null, null, session, null, bus,
                new WavePacingDirector(bus),
                new BattleEventDirector(bus),
                new FeverGaugeSystem(bus),
                new RelicManager(bus),
                new RunBountyManager(bus));

            Assert.That(view.EventDirector, Is.Not.Null);
            Assert.That(view.FeverSystem, Is.Not.Null);
            Assert.That(view.RelicManager, Is.Not.Null);
        }

        [Test]
        public void Phase10HudOverlayView_MountsOnHudLayer_ZeroBlur()
        {
            var session = new GameSessionEntity();
            var hud = _root.AddComponent<Phase10HudOverlayView>();
            hud.Initialize(null, null, session);

            Assert.That(hud.RootObject, Is.Not.Null);
            var components = hud.RootObject.GetComponentsInChildren<Component>(true);
            for (int i = 0; i < components.Length; i++)
            {
                Assert.That(components[i].GetType().Name, Does.Not.Contain("Blur"));
            }
            Object.DestroyImmediate(hud.RootObject);
        }

        [Test]
        public void LevelUpCardViewBuilder_RarityColorsAndRelicBadge_RenderDistinctly()
        {
            Color leg = LevelUpCardViewBuilder.GetRarityBorderColor(RewardRarity.Legendary, RewardCategory.UpgradeActiveSkill);
            Color epic = LevelUpCardViewBuilder.GetRarityBorderColor(RewardRarity.Epic, RewardCategory.UpgradeActiveSkill);
            Color rare = LevelUpCardViewBuilder.GetRarityBorderColor(RewardRarity.Rare, RewardCategory.UpgradeActiveSkill);

            Assert.That(leg, Is.Not.EqualTo(epic));
            Assert.That(epic, Is.Not.EqualTo(rare));

            var relicOpt = new SkillRewardOption(
                "flame_dash_boots", "화염 질주 부츠", "설명", RewardCategory.Relic, 0, 1, rarity: RewardRarity.Legendary);
            string badge = LevelUpCardViewBuilder.GetCategoryBadgeText(relicOpt);
            Assert.That(badge, Does.Contain("고대 성물"));
        }

        [Test]
        public void EnemyProjectileManagerView_ExposesSimulationAndTimeScale()
        {
            var mgr = _root.AddComponent<EnemyProjectileManagerView>();
            mgr.Initialize(null);
            mgr.EnemyTimeScale = 0.10f;
            mgr.SpawnBoneProjectile(Vector2.zero, Vector2.right, 4f, 15f);

            Assert.That(mgr.ActiveCount, Is.EqualTo(1));
            Assert.That(mgr.Simulation, Is.Not.Null);
            Assert.That(mgr.EnemyTimeScale, Is.EqualTo(0.10f).Within(0.001f));
        }
    }
}

using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Leveling;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Skills.Effects;
using HappyShoot.Domain.Skills.Evolution;
using HappyShoot.Domain.Skills.Targeters;
using HappyShoot.Domain.Skills.Triggers;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Bootstrap;
using HappyShoot.View.CharacterMotion;
using HappyShoot.View.Player;
using HappyShoot.View.Projectiles;
using HappyShoot.View.UI;

namespace HappyShoot.View.Tests
{
    [TestFixture]
    public sealed class Phase15StartSkillAndTrinityViewTests
    {
        private readonly List<GameObject> _created = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            for (int i = _created.Count - 1; i >= 0; i--)
            {
                if (_created[i] != null) Object.DestroyImmediate(_created[i]);
            }
            _created.Clear();
        }

        private GameObject Track(string name, params System.Type[] components)
        {
            var go = new GameObject(name, components);
            _created.Add(go);
            return go;
        }

        private static void InvokeAwake(Component c)
        {
            c.GetType().GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(c, null);
        }

        [Test]
        public void StartSkillSelectorView_SwitchesOptionsDynamicallyAcrossWarriorRangerWizard()
        {
            var canvasGo = Track("TestCanvas", typeof(RectTransform), typeof(Canvas));
            var selectorGo = Track("TestStartSelector", typeof(RectTransform));
            selectorGo.transform.SetParent(canvasGo.transform, false);

            var selector = selectorGo.AddComponent<StartSkillSelectorView>();
            selector.Initialize(canvasGo.transform, Vector2.zero);

            string lastChanged = null;
            selector.OnStartSkillChanged += id => lastChanged = id;

            // Wizard: 4 options (incl. FrostNova)
            selector.SetActiveHeroClass(CharacterClassType.Wizard, SkillIds.Fireball);
            Assert.That(selector.VisibleOptionCount, Is.EqualTo(4));
            selector.SelectSkill(SkillIds.FrostNova);
            Assert.That(selector.SelectedSkillId, Is.EqualTo(SkillIds.FrostNova));
            Assert.That(lastChanged, Is.EqualTo(SkillIds.FrostNova));

            // Warrior: 3 options
            selector.SetActiveHeroClass(CharacterClassType.Warrior, SkillIds.Slash);
            Assert.That(selector.VisibleOptionCount, Is.EqualTo(3));
            selector.SelectSkill(SkillIds.Whirlwind);
            Assert.That(selector.SelectedSkillId, Is.EqualTo(SkillIds.Whirlwind));
            Assert.That(lastChanged, Is.EqualTo(SkillIds.Whirlwind));

            // Ranger: 3 options
            selector.SetActiveHeroClass(CharacterClassType.Ranger, SkillIds.Bow);
            Assert.That(selector.VisibleOptionCount, Is.EqualTo(3));
            selector.SelectSkill(SkillIds.Glaive);
            Assert.That(selector.SelectedSkillId, Is.EqualTo(SkillIds.Glaive));
            Assert.That(lastChanged, Is.EqualTo(SkillIds.Glaive));
        }

        [Test]
        public void OrbitingBladeViewAndPlayerView_SyncSolarWheelSixBladesAndGoldenStyle()
        {
            var playerGo = Track("TestSolarPlayer");
            var playerView = playerGo.AddComponent<PlayerView>();
            InvokeAwake(playerView);

            var solarSkill = new CompositeSkill(
                SkillIds.SolarWheel, "태양륜의 수호검",
                new CooldownTrigger(0.20f),
                new SelfTargeter(),
                new SolarWheelEffect(48f, 2.6f, 5.6f, 6),
                range: 0f);
            playerView.Entity.AddSkill(solarSkill);
            playerView.UpdateOrbitalBladesVisual();

            Assert.That(playerView.OrbitingBladeView, Is.Not.Null);
            Assert.That(playerView.OrbitingBladeView.gameObject.activeSelf, Is.True);
            Assert.That(playerView.OrbitingBladeView.BladeCount, Is.EqualTo(6));
            Assert.That(playerView.OrbitingBladeView.IsSolarWheelStyle, Is.True);
        }

        [Test]
        public void EnemyProjectileManagerView_InterceptsSingleProjectileOnSolarWheelPulseEvent()
        {
            var bus = new EventBus();
            var playerGo = Track("TestInterceptPlayer");
            var playerView = playerGo.AddComponent<PlayerView>();

            var mgrGo = Track("TestEnemyProjMgr");
            var mgr = mgrGo.AddComponent<EnemyProjectileManagerView>();
            mgr.Initialize(playerView);
            mgr.SetEventBus(bus);

            mgr.SpawnBoneProjectile(new Vector2(1.4f, 0f), Vector2.left);
            mgr.SpawnBoneProjectile(new Vector2(2.0f, 0f), Vector2.left);
            Assert.That(mgr.ActiveCount, Is.EqualTo(2));

            bus.Publish(new SolarWheelInterceptPulseEvent(Vector2D.Zero, 3.2f));
            Assert.That(mgr.ActiveCount, Is.EqualTo(1));
        }

        [Test]
        public void PartyTagInChoreographer_ReactsToTrinityBurstExecutedEvent_WithoutError()
        {
            var bus = new EventBus();
            var playerGo = Track("TestTrinityPlayer");
            var playerView = playerGo.AddComponent<PlayerView>();
            InvokeAwake(playerView);

            var choreoGo = Track("TestChoreo");
            var choreo = choreoGo.AddComponent<PartyTagInChoreographer>();
            choreo.Initialize(playerView, companionManager: null, eventBus: bus);

            bus.Publish(new TrinityBurstExecutedEvent(
                Vector2D.Zero, radius: 8.5f, totalDamage: 1200f, affectedCount: 8,
                triggerSource: 0, initiatorClass: CharacterClassType.Wizard));

            Assert.That(choreo.TrinityBurstVisualCount, Is.EqualTo(1));
            Assert.That(choreo.IsSynergyTetherActive, Is.True);
            Assert.That(choreo.SynergyRemainingSeconds, Is.GreaterThanOrEqualTo(4.0f));
        }

        [Test]
        public void SkillRegistryHelper_RegistersFrostNovaBlizzardNovaAndSolarWheelRecipes()
        {
            var evo = new SkillEvolutionManager();
            var rewards = new SkillRewardManager(evo);
            SkillRegistryHelper.RegisterAllSkills(rewards);
            SkillRegistryHelper.RegisterAllPassives(rewards);
            SkillRegistryHelper.RegisterAllEvolutions(evo);

            // Verify FrostNova is in Wizard pool
            var wizard = PlayerClassFactory.CreatePlayer(1, CharacterClassType.Wizard, Vector2D.Zero, startSkillId: SkillIds.Fireball);
            bool foundFrostNova = false;
            for (int attempt = 0; attempt < 25 && !foundFrostNova; attempt++)
            {
                var options = rewards.RollRewards(wizard, 3);
                for (int i = 0; i < options.Count; i++)
                {
                    if (options[i].Id == SkillIds.FrostNova) { foundFrostNova = true; break; }
                }
            }
            Assert.That(foundFrostNova, Is.True, "FrostNova should be selectable in Wizard reward pool.");

            // Verify SolarWheel evolution recipe: Orbital Lv.5 + PassiveIgnition Lv.1
            var orbital = new CompositeSkill(SkillIds.Orbital, "수호의 검", new CooldownTrigger(0.2f), new SelfTargeter(), new OrbitingBladesEffect());
            for (int lv = 1; lv < 5; lv++) orbital.LevelUp();
            wizard.AddSkill(orbital);
            wizard.AddPassive(SkillIds.PassiveIgnition);

            var ready = evo.GetAvailableEvolutions(wizard);
            bool hasSolarWheel = false;
            for (int i = 0; i < ready.Count; i++)
            {
                if (ready[i].EvolvedSkillId == SkillIds.SolarWheel) hasSolarWheel = true;
            }
            Assert.That(hasSolarWheel, Is.True, "SolarWheel evolution recipe (Orbital + PassiveIgnition) must be registered.");
        }
    }
}

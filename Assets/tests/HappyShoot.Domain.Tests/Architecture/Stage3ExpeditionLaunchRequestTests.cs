using System.Collections.Generic;
using NUnit.Framework;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Gems;
using HappyShoot.Domain.Leveling;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Tests.Architecture
{
    [TestFixture]
    public class Stage3ExpeditionLaunchRequestTests
    {
        [Test]
        public void ExpeditionLaunchRequest_AllTargets_NormalizeModesUnlockFlagsAndSanitizeInputs()
        {
            var act1 = ExpeditionLaunchRequest.CreateForAct1(
                CharacterClassType.Wizard, "blizzard", ascensionTier: 3,
                act1StartPhase: Act1StartPhase.Phase2, isDevMode: true);
            Assert.That(act1.TargetAct, Is.EqualTo(GameAct.Act1));
            Assert.That(act1.TargetMode, Is.EqualTo(GamePlayMode.TopDownSurvival));
            Assert.That(act1.Act1StartPhase, Is.EqualTo(Act1StartPhase.Phase2));
            Assert.That(act1.StartingLeader, Is.EqualTo(CharacterClassType.Wizard));
            Assert.That(act1.WizardStartSkillId, Is.EqualTo("blizzard"));
            Assert.That(act1.AscensionTier, Is.EqualTo(3));
            Assert.That(act1.IsDevMode, Is.True);
            Assert.That(act1.IsSandboxMode, Is.False);
            Assert.That(act1.UnlockAllHeroes, Is.False);

            var act2 = ExpeditionLaunchRequest.CreateForAct2(CharacterClassType.Warrior, "", ascensionTier: -5);
            Assert.That(act2.TargetAct, Is.EqualTo(GameAct.Act2));
            Assert.That(act2.TargetMode, Is.EqualTo(GamePlayMode.BastionDefense));
            Assert.That(act2.Act1StartPhase, Is.EqualTo(Act1StartPhase.Phase1));
            Assert.That(act2.WizardStartSkillId, Is.EqualTo(ExpeditionLaunchRequest.DefaultWizardStartSkillId));
            Assert.That(act2.AscensionTier, Is.EqualTo(0));
            Assert.That(act2.UnlockAllHeroes, Is.True);

            var act3 = ExpeditionLaunchRequest.CreateForAct3(CharacterClassType.Ranger);
            Assert.That(act3.TargetAct, Is.EqualTo(GameAct.Act3));
            Assert.That(act3.TargetMode, Is.EqualTo(GamePlayMode.Act3Volcano));
            Assert.That(act3.UnlockAllHeroes, Is.True);

            var act4 = ExpeditionLaunchRequest.CreateForAct4(CharacterClassType.Wizard);
            Assert.That(act4.TargetAct, Is.EqualTo(GameAct.Act4));
            Assert.That(act4.TargetMode, Is.EqualTo(GamePlayMode.Act4VoidCitadel));
            Assert.That(act4.UnlockAllHeroes, Is.True);

            var endless = ExpeditionLaunchRequest.CreateForEndless(CharacterClassType.Wizard);
            Assert.That(endless.TargetAct, Is.EqualTo(GameAct.Act1));
            Assert.That(endless.TargetMode, Is.EqualTo(GamePlayMode.EndlessSurvival));
            Assert.That(endless.UnlockAllHeroes, Is.True);

            // Sandbox flag always normalizes target into Act1 Sandbox Phase1
            var sandboxOverride = ExpeditionLaunchRequest.CreateForAct4(
                CharacterClassType.Warrior, "chain_lightning", ascensionTier: 2, isDevMode: true, isSandboxMode: true);
            Assert.That(sandboxOverride.TargetAct, Is.EqualTo(GameAct.Act1));
            Assert.That(sandboxOverride.TargetMode, Is.EqualTo(GamePlayMode.Sandbox));
            Assert.That(sandboxOverride.Act1StartPhase, Is.EqualTo(Act1StartPhase.Phase1));
            Assert.That(sandboxOverride.IsSandboxMode, Is.True);
            Assert.That(sandboxOverride.UnlockAllHeroes, Is.False);
        }

        [Test]
        public void BiomeThemeChangedEvent_PublishesActCleanlyViaEventBus()
        {
            var bus = new EventBus();
            var received = new List<GameAct>();
            bus.Subscribe<BiomeThemeChangedEvent>(e => received.Add(e.Act));

            bus.Publish(new BiomeThemeChangedEvent(GameAct.Act1));
            bus.Publish(new BiomeThemeChangedEvent(GameAct.Act3));
            bus.Publish(new BiomeThemeChangedEvent(GameAct.Act4));

            Assert.That(received, Is.EqualTo(new[] { GameAct.Act1, GameAct.Act3, GameAct.Act4 }));
        }

        [Test]
        public void ZeroReloadHubReturn_DomainResets_ClearSessionLevelAndGemStateCleanly()
        {
            var bus = new EventBus();
            var session = new GameSessionEntity(bus);
            session.StartGame(GameAct.Act3, GamePlayMode.Act3Volcano);
            session.Update(75f);
            session.AddKill(42);
            session.AddGold(350);
            Assert.That(session.ConsumeUnsettledGold(), Is.EqualTo(350));
            Assert.That(session.TryConsumeRunClearCountIncrement(), Is.True);

            session.ResetForHubReturn();
            Assert.That(session.CurrentAct, Is.EqualTo(GameAct.Act1));
            Assert.That(session.CurrentMode, Is.EqualTo(GamePlayMode.HubSanctuary));
            Assert.That(session.CurrentState, Is.EqualTo(GameState.None));
            Assert.That(session.ElapsedTime, Is.EqualTo(0f));
            Assert.That(session.KillCount, Is.EqualTo(0));
            Assert.That(session.GoldEarned, Is.EqualTo(0));
            Assert.That(session.PlayerLevel, Is.EqualTo(1));
            Assert.That(session.GetFormattedTime(), Is.EqualTo("00:00"));
            Assert.That(session.TryConsumeRunClearCountIncrement(), Is.True, "Clear count watermark must reset for next run.");

            var levelSys = new LevelSystem(bus, startingLevel: 1);
            levelSys.AddExp(500);
            Assert.That(levelSys.Level, Is.GreaterThan(1));
            levelSys.Reset();
            Assert.That(levelSys.Level, Is.EqualTo(1));
            Assert.That(levelSys.CurrentExp, Is.EqualTo(0));

            var gemMgr = new GemManager(bus, initialCapacity: 16);
            gemMgr.IsSideScrollMode = true;
            gemMgr.BonusExpMultiplier = 2.0f;
            gemMgr.BonusGemDropChance = 0.25f;
            gemMgr.SpawnGem(new Vector2D(1f, 2f), 10);
            Assert.That(gemMgr.ActiveCount, Is.EqualTo(1));

            gemMgr.ClearAll();
            Assert.That(gemMgr.ActiveCount, Is.EqualTo(0));
            Assert.That(gemMgr.IsSideScrollMode, Is.False);
            Assert.That(gemMgr.BonusExpMultiplier, Is.EqualTo(1.0f));
            Assert.That(gemMgr.BonusGemDropChance, Is.EqualTo(0.0f));
        }
    }
}

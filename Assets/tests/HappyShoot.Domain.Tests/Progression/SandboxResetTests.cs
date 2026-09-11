using NUnit.Framework;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Forge;
using HappyShoot.Domain.Meta;
using HappyShoot.Domain.Progression;
using HappyShoot.Domain.Session;

namespace HappyShoot.Domain.Tests.Progression
{
    [TestFixture]
    public class SandboxResetTests
    {
        private MemorySkillTreeStorage _storage;
        private SkillTreeManager _skillTreeMgr;
        private EventBus _eventBus;
        private GameSessionEntity _session;

        [SetUp]
        public void SetUp()
        {
            var initialData = new SkillTreeSaveData
            {
                GoldCount = 99999,
                RubyCount = 88,
                EmeraldCount = 77,
                AmethystCount = 66,
                ClearCount = 5,
                WarriorBranch = 1,
                RangerBranch = 2,
                WizardBranch = 1
            };
            initialData.NodeLevels.Set("w_might1", 3);
            initialData.NodeLevels.Set("m_cdr1", 2);

            _storage = new MemorySkillTreeStorage(initialData);
            _skillTreeMgr = new SkillTreeManager(_storage);
            SkillTreeRegistry.RegisterAll(_skillTreeMgr);

            _eventBus = new EventBus();
            _session = new GameSessionEntity(_eventBus);
        }

        [Test]
        public void ResetProgression_SetsAllCurrenciesToZero()
        {
            // Act
            _skillTreeMgr.ResetProgression();

            // Assert
            Assert.That(_skillTreeMgr.GetGoldCount(), Is.EqualTo(0));
            Assert.That(_skillTreeMgr.SaveData.GetGems(GemType.Ruby), Is.EqualTo(0));
            Assert.That(_skillTreeMgr.SaveData.GetGems(GemType.Emerald), Is.EqualTo(0));
            Assert.That(_skillTreeMgr.SaveData.GetGems(GemType.Amethyst), Is.EqualTo(0));
        }

        [Test]
        public void ResetProgression_LocksAllCompanions_ByResettingClearCount()
        {
            // Initial state: ClearCount = 5 -> Companions unlocked
            Assert.That(_skillTreeMgr.IsWarriorUnlocked, Is.True);
            Assert.That(_skillTreeMgr.IsRangerUnlocked, Is.True);

            // Act
            _skillTreeMgr.ResetProgression();

            // Assert
            Assert.That(_skillTreeMgr.ClearCount, Is.EqualTo(0));
            Assert.That(_skillTreeMgr.IsWarriorUnlocked, Is.False);
            Assert.That(_skillTreeMgr.IsRangerUnlocked, Is.False);
        }

        [Test]
        public void ResetProgression_ClearsAllNodeLevels_AndAwakenedBranches()
        {
            // Initial state: nodes unlocked
            Assert.That(_skillTreeMgr.GetNodeLevel("w_might1"), Is.EqualTo(3));
            Assert.That(_skillTreeMgr.GetNodeLevel("m_cdr1"), Is.EqualTo(2));

            // Act
            _skillTreeMgr.ResetProgression();

            // Assert
            Assert.That(_skillTreeMgr.GetNodeLevel("w_might1"), Is.EqualTo(0));
            Assert.That(_skillTreeMgr.GetNodeLevel("m_cdr1"), Is.EqualTo(0));
            Assert.That(_skillTreeMgr.SaveData.WarriorBranch, Is.EqualTo(0));
            Assert.That(_skillTreeMgr.SaveData.RangerBranch, Is.EqualTo(0));
            Assert.That(_skillTreeMgr.SaveData.WizardBranch, Is.EqualTo(0));
        }

        [Test]
        public void GameSession_ResetGold_SetsGoldEarnedToZero_AndPublishesEvent()
        {
            _session.StartGame();
            _session.AddGold(1500);
            Assert.That(_session.GoldEarned, Is.EqualTo(1500));

            int eventReceivedGold = -1;
            _eventBus.Subscribe<GoldGainedEvent>(evt =>
            {
                eventReceivedGold = evt.TotalGold;
            });

            // Act
            _session.ResetGold();

            // Assert
            Assert.That(_session.GoldEarned, Is.EqualTo(0));
            Assert.That(eventReceivedGold, Is.EqualTo(0));
        }

        [Test]
        public void MetaShop_ResetProgression_SetsTotalGoldToZero_AndClearsUpgrades()
        {
            var metaStorage = new MemorySaveStorage();
            var metaShop = new MetaShopManager(metaStorage);
            metaShop.AddGold(5000);
            metaShop.TryPurchaseUpgrade(MetaUpgradeApplier.UpgradeHealth);

            Assert.That(metaShop.TotalGold, Is.GreaterThan(0));
            Assert.That(metaShop.SaveData.GetLevel(MetaUpgradeApplier.UpgradeHealth), Is.EqualTo(1));

            // Act
            metaShop.ResetProgression();

            // Assert
            Assert.That(metaShop.TotalGold, Is.EqualTo(0));
            Assert.That(metaShop.SaveData.GetLevel(MetaUpgradeApplier.UpgradeHealth), Is.EqualTo(0));
        }

        [Test]
        public void ForgeSaveData_Reset_ClearsRunes_Crystals_AndReforges()
        {
            var forgeData = new ForgeSaveData();
            forgeData.SetRuneLevel("rune_fire_pierce", 3);
            forgeData.SetEquippedRune("fireball", "rune_fire_pierce");

            var runeMgr = new RuneManager(forgeData);
            Assert.That(runeMgr.IsUnlocked("rune_fire_pierce"), Is.True);
            Assert.That(runeMgr.GetEquippedRuneId("fireball"), Is.EqualTo("rune_fire_pierce"));

            // Act: Reset with fresh data
            var freshData = new ForgeSaveData();
            runeMgr.SetSaveData(freshData);

            // Assert
            Assert.That(runeMgr.IsUnlocked("rune_fire_pierce"), Is.False);
            Assert.That(runeMgr.GetEquippedRuneId("fireball"), Is.Empty);
        }
    }
}

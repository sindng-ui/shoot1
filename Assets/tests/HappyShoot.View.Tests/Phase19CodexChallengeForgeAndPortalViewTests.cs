using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Achievements;
using HappyShoot.Domain.Codex;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Forge;
using HappyShoot.Domain.LevelDesign;
using HappyShoot.Domain.Progression;
using HappyShoot.Domain.Save;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Skills.Effects;
using HappyShoot.Domain.Skills.Targeters;
using HappyShoot.Domain.Skills.Triggers;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Forge;
using HappyShoot.View.Hub;
using HappyShoot.View.UI;

namespace HappyShoot.View.Tests
{
    [TestFixture]
    public class Phase19CodexChallengeForgeAndPortalViewTests
    {
        private readonly List<GameObject> _created = new List<GameObject>();

        private sealed class MemoryUnifiedStorage : IUnifiedSaveStorage
        {
            private UnifiedSaveData _saved;
            public bool HasSave() => _saved != null;
            public UnifiedSaveData Load() => _saved;
            public void Save(UnifiedSaveData data) => _saved = data;
            public void Delete() => _saved = null;
        }

        private GameObject Track(GameObject go)
        {
            if (go != null) _created.Add(go);
            return go;
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = _created.Count - 1; i >= 0; i--)
            {
                if (_created[i] != null) UnityEngine.Object.DestroyImmediate(_created[i]);
            }
            _created.Clear();
            HubExpeditionPreferences.ResetDevOverridesForTests();
        }

        [Test]
        public void CodexUiView_RendersAllThreeTabs_ConquerorBadge_AndBonusALiveHighlight_ZeroBlur()
        {
            var saveMgr = new UnifiedSaveManager(new MemoryUnifiedStorage());
            saveMgr.Data.HighestAscensionCleared = AscensionContract.MaxTier;
            var tracker = new CodexProgressTracker();
            tracker.RecordKill(MonsterType.Slime, 120);
            var relics = new RelicManager();
            var hero = new PlayerEntity(1, CharacterStats.Default, Vector2D.Zero);
            hero.AddSkill(new CompositeSkill(SkillIds.Orbital, "수호의 검", new CooldownTrigger(0.5f), new SelfTargeter(), new SolarWheelEffect()));
            hero.AddPassive(SkillIds.PassiveIgnition);

            var go = Track(new GameObject("P19CodexView"));
            var view = go.AddComponent<CodexUiView>();
            view.Initialize(tracker, relics, saveMgr, () => hero);

            view.Show(CodexTabKind.Evolutions);
            Assert.That(view.IsOpen, Is.True);
            Assert.That(view.ListContentRoot.childCount, Is.EqualTo(11));
            Assert.That(view.ListContentRoot.GetChild(0).name, Is.EqualTo($"EvoRow_{SkillIds.SolarWheel}"));
            Assert.That(view.ConquerorBadgeText, Does.Contain("종말의 정복자"));

            view.SelectTab(CodexTabKind.Bestiary);
            Assert.That(view.ListContentRoot.childCount, Is.EqualTo(29));

            view.SelectTab(CodexTabKind.Relics);
            Assert.That(view.ListContentRoot.childCount, Is.EqualTo(18));
            view.Hide();
            Assert.That(view.IsOpen, Is.False);
        }

        [Test]
        public void SeededChallengeUiView_SwitchesDailyWeeklyCustomAndLaunches_ZeroBlur()
        {
            var saveMgr = new UnifiedSaveManager(new MemoryUnifiedStorage());
            SeededChallengeDescriptor launched = default;
            bool wasLaunched = false;

            var go = Track(new GameObject("P19SeededChallengeView"));
            var view = go.AddComponent<SeededChallengeUiView>();
            view.Initialize(saveMgr, desc => { launched = desc; wasLaunched = true; });

            view.Show(ChallengeCadence.Daily);
            Assert.That(view.IsOpen, Is.True);
            Assert.That(view.CurrentDescriptor.Cadence, Is.EqualTo(ChallengeCadence.Daily));

            view.SelectCadence(ChallengeCadence.Weekly);
            Assert.That(view.CurrentDescriptor.Cadence, Is.EqualTo(ChallengeCadence.Weekly));

            view.SelectCadence(ChallengeCadence.Custom);
            view.SetCustomSeed(424242);
            Assert.That(view.CurrentDescriptor.DeterministicSeed, Is.EqualTo(424242));

            view.TriggerLaunchNow();
            Assert.That(wasLaunched, Is.True);
            Assert.That(launched.DeterministicSeed, Is.EqualTo(424242));
            Assert.That(view.IsOpen, Is.False);
        }

        [Test]
        public void HubPortalGateUiView_SupportsEndlessGemBlessingAndSeededChallengeEntry()
        {
            var saveMgr = new UnifiedSaveManager(new MemoryUnifiedStorage());
            saveMgr.RecordActClear(GameAct.Act1);
            var achMgr = new AchievementManager(saveMgr);

            bool challengeOpened = false;
            var go = Track(new GameObject("P19HubPortalGate"));
            var gate = go.AddComponent<HubPortalGateUiView>();
            gate.Initialize(saveMgr, achMgr, () => { });
            gate.SetOpenChallengeCallback(() => challengeOpened = true);

            gate.Show();
            gate.SelectTarget(MainMenuLaunchTarget.Endless);
            Assert.That(gate.EndlessBlessingRow, Is.Not.Null);
            Assert.That(gate.EndlessBlessingRow.activeSelf, Is.True);

            gate.SelectEndlessGemBlessing((int)GemType.Amethyst);
            Assert.That(saveMgr.Data.SelectedEndlessGemBlessing, Is.EqualTo((int)GemType.Amethyst));

            var challengeBtn = GameObject.Find("BtnSeededChallenge")?.GetComponent<Button>();
            Assert.That(challengeBtn, Is.Not.Null);
            challengeBtn.onClick.Invoke();
            Assert.That(challengeOpened, Is.True);
        }

        [Test]
        public void RuneInscriptionTabView_TransitionsToTranscendenceModeAtLv10()
        {
            var saveMgr = new UnifiedSaveManager(new MemoryUnifiedStorage());
            saveMgr.Data.SkillTree.GoldCount = 20000;
            saveMgr.Data.SkillTree.RubyCount = 150;
            saveMgr.Data.SkillTree.EmeraldCount = 150;
            saveMgr.Data.SkillTree.AmethystCount = 150;

            var walletMgr = new SkillTreeManager(saveMgr.CreateSkillTreeStorageAdapter());
            var runeMgr = new RuneManager(saveMgr.Data.Forge, saveMgr.CreateForgeSaveCallback());
            RuneRegistry.RegisterAll(runeMgr);

            Assert.That(runeMgr.TryUnlockRune("rune_rapid", walletMgr.SaveData), Is.True);
            while (!runeMgr.IsMaxLevel("rune_rapid"))
            {
                Assert.That(runeMgr.TryUpgradeRune("rune_rapid", walletMgr.SaveData), Is.True);
            }

            var root = Track(new GameObject("P19RuneTabRoot", typeof(RectTransform)));
            var tab = root.AddComponent<RuneInscriptionTabView>();
            tab.Initialize(runeMgr, walletMgr, () => { });

            var actionBtn = root.transform.Find("DetailPanel/ActionBtn")?.GetComponent<Button>();
            Assert.That(actionBtn, Is.Not.Null);
            Assert.That(actionBtn.interactable, Is.True, "At Lv.10 with sufficient gold+gems, ActionBtn must activate Transcendence");

            actionBtn.onClick.Invoke();
            Assert.That(runeMgr.GetTranscendenceLevel("rune_rapid"), Is.EqualTo(1));
        }

        [Test]
        public void PauseMenuUiView_OpensCodexViewFromPauseButton()
        {
            var bus = new EventBus();
            var session = new GameSessionEntity(bus);
            session.StartGame();

            var saveMgr = new UnifiedSaveManager(new MemoryUnifiedStorage());
            var codexGo = Track(new GameObject("P19PauseCodex"));
            var codex = codexGo.AddComponent<CodexUiView>();
            codex.Initialize(new CodexProgressTracker(), new RelicManager(), saveMgr);

            var pauseGo = Track(new GameObject("P19PauseMenu"));
            var pause = pauseGo.AddComponent<PauseMenuUiView>();
            pause.SetCodexView(codex);
            pause.Initialize(session, bus);

            pause.ShowPauseMenu();
            var codexBtn = GameObject.Find("CodexBtn")?.GetComponent<Button>();
            Assert.That(codexBtn, Is.Not.Null);
            codexBtn.onClick.Invoke();
            Assert.That(codex.IsOpen, Is.True);

            pause.ResetAndHide();
            Assert.That(codex.IsOpen, Is.False);
        }
    }
}

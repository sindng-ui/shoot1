using UnityEngine;
using HappyShoot.Domain.Achievements;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Progression;
using HappyShoot.Domain.Save;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Stats;
using HappyShoot.View.Background;
using HappyShoot.View.Bastion;
using HappyShoot.View.Effects;
using HappyShoot.View.Modes;
using HappyShoot.View.Player;
using HappyShoot.View.UI;
using HappyShoot.View.World;

namespace HappyShoot.View.Bootstrap
{
    public sealed class BootstrappedPhase5Context
    {
        public DamageMeterTracker DamageMeter;
        public AchievementManager AchievementManager;
        public AchievementDialogUiView AchievementDialog;
        public FieldObjectManagerView FieldObjectView;
        public EndlessModeController EndlessCtrl;
        public Act3Act4CampaignController CampaignCtrl;
    }

    /// <summary>
    /// Constructs and wires all Phase 5 systems (Elemental Reactions VFX, Field Objects,
    /// Damage Meter, Achievements, Endless Mode, Act 3~4 Campaign, Battle Banners, and
    /// seamless Act 1->2->3->4 continuous campaign transitions).
    /// Extracted to keep GameBootstrap and GameBootstrapUiFactory cleanly modular and <= 500 lines.
    /// </summary>
    public static class GameBootstrapPhase5Factory
    {
        public static BootstrappedPhase5Context CreateAndWirePhase5(
            BootstrappedSystems sys,
            GameSessionEntity gameSession,
            UnifiedSaveManager saveManager,
            SkillTreeManager skillTreeManager,
            PartySwitchController partySwitchCtrl,
            BastionDefenseController bastionCtrl,
            StageVictoryUiView victoryView,
            GameOverResultUiView gameOverView,
            CharacterSelectUiView charSelectView)
        {
            var eventBus = sys.PlayerView.EventBus;

            var damageMeter = new DamageMeterTracker();
            DamageMeterTracker.ActiveTracker = damageMeter;

            var achievementManager = new AchievementManager(saveManager, eventBus);

            // VFX & World Systems
            new GameObject("ElementalReactionVfxManager")
                .AddComponent<ElementalReactionVfxManagerView>()
                .Initialize(eventBus);

            var fieldObjView = new GameObject("FieldObjectManager")
                .AddComponent<FieldObjectManagerView>();
            fieldObjView.Initialize(
                sys.PlayerView, partySwitchCtrl, sys.SpawnerView,
                sys.GemManagerView.DomainManager, gameSession, eventBus);

            // Overlay Banners & Achievement UIs
            new GameObject("BattleBannerNotificationUI")
                .AddComponent<BattleBannerNotificationView>()
                .Initialize(eventBus);

            new GameObject("AchievementToastUI")
                .AddComponent<AchievementToastView>()
                .Initialize(eventBus);

            var achDialog = new GameObject("AchievementDialogUI")
                .AddComponent<AchievementDialogUiView>();
            achDialog.Initialize(achievementManager, skillTreeManager, damageMeter);

            var endlessHud = new GameObject("EndlessHudUI")
                .AddComponent<EndlessHudView>();
            endlessHud.Initialize();

            // Mode Controllers (Endless + Act 3 Volcano / Act 4 Void Citadel)
            var endlessCtrl = new GameObject("EndlessModeController")
                .AddComponent<EndlessModeController>();
            endlessCtrl.Initialize(
                sys.PlayerView, sys.SpawnerView, sys.GemManagerView.DomainManager,
                gameSession, saveManager, achievementManager, endlessHud, eventBus);

            var campaignCtrl = new GameObject("Act3Act4CampaignController")
                .AddComponent<Act3Act4CampaignController>();
            campaignCtrl.Initialize(
                sys.PlayerView, partySwitchCtrl, sys.SpawnerView,
                sys.EnemyProjManagerView, victoryView, gameSession, eventBus);

            // Biome tint auto-sync on Act/Mode transition
            eventBus?.Subscribe<GameModeChangedEvent>(evt =>
            {
                BackgroundManager.Instance?.SetBiomeTheme(evt.NewAct);
            });

            // Wire Result UIs + Seamless Act 1 -> 2 -> 3 -> 4 Carry-Over Handoff
            victoryView.ConfigurePhase5(saveManager, achievementManager, damageMeter, nextAct =>
            {
                partySwitchCtrl?.Party?.UnlockAllAndFullHealForNextAct();
                partySwitchCtrl?.SyncAfterPartyStateChanged();
                fieldObjView.ClearAll();
                sys.SpawnerView.ClearAllMonstersAndBosses();

                switch (nextAct)
                {
                    case GameAct.Act2:
                        gameSession.ResumeForNextAct(GameAct.Act2, GamePlayMode.BastionDefense);
                        bastionCtrl.StartBastionDefense();
                        eventBus?.Publish(new BattleBannerEvent("연속 출격: Act 2 요새 수호!", "모든 빌드와 3영웅 원정대가 그대로 이어집니다!", "bastion", 3.0f, colorTheme: 4));
                        break;

                    case GameAct.Act3:
                        gameSession.ResumeForNextAct(GameAct.Act3, GamePlayMode.Act3Volcano);
                        campaignCtrl.StartAct3Volcano();
                        break;

                    case GameAct.Act4:
                        gameSession.ResumeForNextAct(GameAct.Act4, GamePlayMode.Act4VoidCitadel);
                        campaignCtrl.StartAct4VoidCitadel();
                        break;
                }
            });

            gameOverView.ConfigurePhase5(saveManager, achievementManager, damageMeter);
            charSelectView.ConfigurePhase5(saveManager, achievementManager, () => achDialog.Show());
            achDialog.OnClosed += () => charSelectView.RefreshPhase5Selector();

            return new BootstrappedPhase5Context
            {
                DamageMeter = damageMeter,
                AchievementManager = achievementManager,
                AchievementDialog = achDialog,
                FieldObjectView = fieldObjView,
                EndlessCtrl = endlessCtrl,
                CampaignCtrl = campaignCtrl
            };
        }
    }
}

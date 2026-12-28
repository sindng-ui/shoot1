using UnityEngine;
using HappyShoot.Domain.Achievements;
using HappyShoot.Domain.Progression;
using HappyShoot.Domain.Save;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Stats;
using HappyShoot.View.Effects;
using HappyShoot.View.Modes;
using HappyShoot.View.Player;
using HappyShoot.View.UI;
using HappyShoot.View.World;

namespace HappyShoot.View.Bootstrap
{
    public sealed class BootstrappedCampaignContext
    {
        public DamageMeterTracker DamageMeter;
        public AchievementManager AchievementManager;
        public AchievementDialogUiView AchievementDialog;
        public FieldObjectManagerView FieldObjectView;
        public EndlessHudView EndlessHudView;
        public EndlessModeController EndlessCtrl;
        public Act3VolcanoModeController Act3Ctrl;
        public Act4VoidCitadelModeController Act4Ctrl;
    }

    /// <summary>
    /// Constructs and wires campaign, endless, and battlefield systems (Elemental Reactions VFX,
    /// Field Objects, Damage Meter, Achievements, Endless Mode, and split Act 3 / Act 4 controllers).
    /// Continuous Act 1->2->3->4 handoff and biome sync are orchestrated centrally by GameFlowDirector.
    /// </summary>
    public static class GameBootstrapCampaignFactory
    {
        public static BootstrappedCampaignContext CreateAndWireCampaign(
            BootstrappedSystems sys,
            GameSessionEntity gameSession,
            UnifiedSaveManager saveManager,
            SkillTreeManager skillTreeManager,
            PartySwitchController partySwitchCtrl,
            StageVictoryUiView victoryView,
            GameOverResultUiView gameOverView)
        {
            var eventBus = sys.PlayerView.EventBus;

            var damageMeter = new DamageMeterTracker();
            DamageMeterTracker.ActiveTracker = damageMeter;

            var achievementManager = new AchievementManager(saveManager, eventBus);

            new GameObject("ElementalReactionVfxManager")
                .AddComponent<ElementalReactionVfxManagerView>()
                .Initialize(eventBus);

            var fieldObjView = new GameObject("FieldObjectManager")
                .AddComponent<FieldObjectManagerView>();
            fieldObjView.Initialize(
                sys.PlayerView, partySwitchCtrl, sys.SpawnerView,
                sys.GemManagerView.DomainManager, gameSession, eventBus);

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

            var endlessCtrl = new GameObject("EndlessModeController")
                .AddComponent<EndlessModeController>();
            endlessCtrl.Initialize(
                sys.PlayerView, sys.SpawnerView, sys.GemManagerView.DomainManager,
                gameSession, saveManager, achievementManager, endlessHud, eventBus, sys.BackgroundManager);

            var act3Ctrl = new GameObject("Act3VolcanoModeController")
                .AddComponent<Act3VolcanoModeController>();
            act3Ctrl.Initialize(
                sys.PlayerView, sys.SpawnerView, sys.EnemyProjManagerView,
                victoryView, gameSession, eventBus);

            var act4Ctrl = new GameObject("Act4VoidCitadelModeController")
                .AddComponent<Act4VoidCitadelModeController>();
            act4Ctrl.Initialize(
                sys.PlayerView, partySwitchCtrl, sys.SpawnerView,
                sys.EnemyProjManagerView, victoryView, gameSession, eventBus);

            gameOverView.ConfigurePhase5(saveManager, achievementManager, damageMeter, endlessCtrl);

            return new BootstrappedCampaignContext
            {
                DamageMeter = damageMeter,
                AchievementManager = achievementManager,
                AchievementDialog = achDialog,
                FieldObjectView = fieldObjView,
                EndlessHudView = endlessHud,
                EndlessCtrl = endlessCtrl,
                Act3Ctrl = act3Ctrl,
                Act4Ctrl = act4Ctrl
            };
        }
    }
}

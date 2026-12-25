using UnityEngine;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Forge;
using HappyShoot.Domain.Leveling;
using HappyShoot.Domain.Meta;
using HappyShoot.Domain.Progression;
using HappyShoot.Domain.Save;
using HappyShoot.Domain.Session;
using HappyShoot.View.Bastion;
using HappyShoot.View.Chests;
using HappyShoot.View.Companion;
using HappyShoot.View.Forge;
using HappyShoot.View.Player;
using HappyShoot.View.Shop;
using HappyShoot.View.SideScroll;
using HappyShoot.View.SkillTree;
using HappyShoot.View.UI;
using HappyShoot.View.UI.Core;

namespace HappyShoot.View.Bootstrap
{
    public sealed class BootstrappedUiContext
    {
        public InGameHudView HudView;
        public SettingsDialogUiView SettingsDialogView;
        public MetaShopUiView MetaShopUiView;
        public SkillTreeUiView SkillTreeUiView;
        public MagicForgeUiView MagicForgeView;
        public PartySwitchController PartySwitchCtrl;
        public BastionDefenseController BastionCtrl;
        public OnboardingTutorialUiView TutorialView;
        public CharacterSelectUiView CharSelectView;
        public Hub.HubSanctuaryController HubController;
        public BootstrappedPhase5Context Phase5;
        public BootstrappedPhase10Context Phase10;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public DevSkillSelectorUiView DevConsoleView;
        public SkillTuningUiView SkillTuningView;
#endif
    }

    /// <summary>
    /// Constructs HUD, Mobile Controls, Expedition Party, Mode Controllers, and Dev/Sandbox UIs.
    /// </summary>
    public static class GameBootstrapUiFactory
    {
        public static BootstrappedUiContext CreateUiAndModeControllers(
            BootstrappedSystems sys,
            GameSessionEntity gameSession,
            LevelSystem levelSystem,
            SkillRewardManager rewardManager,
            SkillTreeManager skillTreeManager,
            MetaShopManager metaShopManager,
            RuneManager runeManager,
            JsonForgeStorage forgeStorage,
            UnifiedSaveManager unifiedSaveManager,
            UiCanvasManager uiCanvasManager)
        {
            var playerView = sys.PlayerView;
            var spawnerView = sys.SpawnerView;
            var eventBus = playerView.EventBus;

            // Wire GameSessionEntity across mode-aware systems
            spawnerView.SetGameSession(gameSession);
            sys.BlizzardSkillView?.SetGameSession(gameSession);
            sys.GlacialCataclysmView?.SetGameSession(gameSession);

            var metaShopUiView = new GameObject("MetaShopUI").AddComponent<MetaShopUiView>();
            metaShopUiView.Initialize(metaShopManager);

            var skillTreeUiView = new GameObject("SkillTreeUI").AddComponent<SkillTreeUiView>();
            skillTreeUiView.Initialize(skillTreeManager);

            var settingsDialogView = new GameObject("SettingsDialogUI").AddComponent<SettingsDialogUiView>();
            settingsDialogView.Initialize();
            settingsDialogView.SetResetTutorialCallback(() => unifiedSaveManager.ResetTutorial());

            var hudGo = new GameObject("InGameHUD");
            var hudView = hudGo.AddComponent<InGameHudView>();
            hudView.SetSettingsDialog(settingsDialogView);
            hudView.Initialize(playerView, levelSystem, gameSession);

            var hudCanvas = uiCanvasManager.GetCanvas(UiLayer.Hud);
            var hudFullBleedRoot = uiCanvasManager.GetLayerFullBleedRoot(UiLayer.Hud);
            var hudSafeAreaRoot = uiCanvasManager.GetLayerSafeAreaRoot(UiLayer.Hud);
            if (hudCanvas != null)
            {
                var joystick = TouchJoystickView.Create(hudFullBleedRoot, hudCanvas);
                var inputHandler = playerView.GetComponent<PlayerInputHandler>();
                if (inputHandler != null) inputHandler.SetTouchJoystick(joystick);

                MobileDashTouchZoneView.Create(hudFullBleedRoot, hudCanvas, sys.DashController, joystick);
                MobilePauseButtonView.Create(hudSafeAreaRoot, gameSession, eventBus);

                var vignetteView = new GameObject("PlayerDamageVignetteUI", typeof(RectTransform)).AddComponent<PlayerDamageVignetteView>();
                vignetteView.Initialize(eventBus, hudFullBleedRoot, playerView);
            }

            var gemCounterView = new GameObject("GemCounterHUD").AddComponent<InGameGemCounterHudView>();
            gemCounterView.Initialize(eventBus, hudView.Components);

            ScreenTransitionView.EnsureCreated();
            new GameObject("BossHealthBarUI").AddComponent<BossHealthBarView>().Initialize(eventBus);
            new GameObject("BossIntroBannerUI").AddComponent<BossIntroBannerView>().Initialize(eventBus);
            var chestView = new GameObject("TreasureChestManager").AddComponent<TreasureChestManagerView>();
            chestView.Initialize(playerView, rewardManager);
            new GameObject("TreasureChestPopupUI").AddComponent<TreasureChestPopupView>().Initialize(eventBus);

            var pauseView = new GameObject("PauseMenuUI").AddComponent<PauseMenuUiView>();
            pauseView.SetSettingsDialog(settingsDialogView);
            pauseView.Initialize(gameSession, eventBus);

            var gameOverView = new GameObject("GameOverUI").AddComponent<GameOverResultUiView>();
            gameOverView.Initialize(gameSession, eventBus, metaShopManager, metaShopUiView, skillTreeManager, skillTreeUiView, gemCounterView);

            var unlockPopupView = new GameObject("CompanionUnlockUI").AddComponent<CompanionUnlockPopupView>();
            unlockPopupView.Initialize(eventBus, hudGo.transform);

            var victoryView = new GameObject("StageVictoryUI").AddComponent<StageVictoryUiView>();
            victoryView.Initialize(gameSession, metaShopManager, skillTreeManager, skillTreeUiView, gemCounterView, hudGo.transform, unlockPopupView);
            spawnerView.SetVictoryUiView(victoryView);
            spawnerView.SetSkillTreeManager(skillTreeManager);

            var companionManager = new GameObject("CompanionManager").AddComponent<CompanionManagerView>();
            companionManager.Initialize(playerView, spawnerView, sys.ProjManagerView, eventBus, skillTreeManager);

            new GameObject("HeroCombatBanterController").AddComponent<HeroCombatBanterController>()
                .Initialize(playerView, companionManager, gameSession, eventBus);

            var partySwitchCtrl = new GameObject("PartySwitchController").AddComponent<PartySwitchController>();
            partySwitchCtrl.SetGameSession(gameSession);
            partySwitchCtrl.Initialize(playerView, companionManager, spawnerView, sys.ProjManagerView, sys.SoundView, hudView, eventBus);
            companionManager.OnCompanionsChanged += partySwitchCtrl.SyncUnlockFromCompanions;

            var tagInChoreo = new GameObject("PartyTagInChoreographer").AddComponent<CharacterMotion.PartyTagInChoreographer>();
            tagInChoreo.Initialize(playerView, companionManager, eventBus, deferLeaderSwitchToController: true);
            partySwitchCtrl.SetTagInChoreographer(tagInChoreo);
            new GameObject("PartyTacticsAndCeremony").AddComponent<CharacterMotion.PartyTacticsAndCeremonyView>()
                .Initialize(playerView, companionManager, eventBus);

            if (hudCanvas != null)
            {
                new GameObject("CompanionTacticsButton").AddComponent<CompanionTacticsButtonView>()
                    .Initialize(hudCanvas, companionManager, eventBus, spawnerView);
                new GameObject("PartyHudView").AddComponent<PartyHudView>()
                    .Initialize(hudCanvas, partySwitchCtrl, eventBus);
            }

            var sideScrollCtrl = new GameObject("SideScrollModeController").AddComponent<SideScrollModeController>();
            sideScrollCtrl.SetPartySwitchController(partySwitchCtrl);
            sideScrollCtrl.Initialize(playerView, companionManager, spawnerView, victoryView, sys.CamFollow, gameSession, sys.GemManagerView.DomainManager, gameOverView);

            var bastionCtrl = new GameObject("BastionDefenseController").AddComponent<BastionDefenseController>();
            bastionCtrl.Initialize(playerView, spawnerView, sys.EnemyProjManagerView, victoryView, gameOverView, gameSession, eventBus);

            if (hudFullBleedRoot != null)
            {
                new GameObject("ArcaneCoreWarningVignetteUI", typeof(RectTransform))
                    .AddComponent<ArcaneCoreWarningVignetteView>()
                    .Initialize(eventBus, hudFullBleedRoot);
            }

            var carriageProgressBarView = new GameObject("CarriageEscapeProgressBarUI", typeof(RectTransform))
                .AddComponent<CarriageEscapeProgressBarView>();
            carriageProgressBarView.Initialize(eventBus, hudSafeAreaRoot);

            var tutorialView = new GameObject("OnboardingTutorialUI").AddComponent<OnboardingTutorialUiView>();
            tutorialView.Initialize(unifiedSaveManager, playerView, sys.DashController, eventBus);

            var railShooterCtrl = new GameObject("RailShooterEscapeController").AddComponent<RailShooterEscapeController>();
            railShooterCtrl.SetGameSession(gameSession);
            railShooterCtrl.Initialize(playerView, companionManager, spawnerView, sys.EnemyProjManagerView, victoryView, gameOverView, carriageProgressBarView, eventBus);

            var ctx = new BootstrappedUiContext
            {
                HudView = hudView,
                SettingsDialogView = settingsDialogView,
                MetaShopUiView = metaShopUiView,
                SkillTreeUiView = skillTreeUiView,
                PartySwitchCtrl = partySwitchCtrl,
                BastionCtrl = bastionCtrl,
                TutorialView = tutorialView
            };

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            var devConsoleView = new GameObject("DevSkillSelectorUI").AddComponent<DevSkillSelectorUiView>();
            devConsoleView.Initialize(playerView, rewardManager, levelSystem, gameSession, spawnerView, companionManager, skillTreeManager);
            devConsoleView.Hide();

            var skillTuningView = new GameObject("SkillTuningUI").AddComponent<SkillTuningUiView>();
            skillTuningView.Initialize(playerView, rewardManager, spawnerView, levelSystem, sys.GemManagerView.DomainManager);
            skillTuningView.SetupResetController(new SandboxResetContext
            {
                PlayerView = playerView,
                SkillTreeManager = skillTreeManager,
                CompanionManager = companionManager,
                RuneManager = runeManager,
                ForgeStorage = forgeStorage,
                GameSession = gameSession,
                MetaShopManager = metaShopManager,
                UnifiedSaveManager = unifiedSaveManager
            });
            skillTuningView.Hide();

            var perfHudView = new GameObject("PerformanceDiagnosticsHUD").AddComponent<PerformanceDiagnosticsHudView>();
            perfHudView.Initialize(gameSession, spawnerView, sys.GemManagerView, sys.ProjManagerView);

            ctx.DevConsoleView = devConsoleView;
            ctx.SkillTuningView = skillTuningView;
#endif

            var magicForgeView = new GameObject("MagicForgeUI").AddComponent<MagicForgeUiView>();
            magicForgeView.Initialize(runeManager, skillTreeManager, forgeStorage);
            ctx.MagicForgeView = magicForgeView;

            var charSelectView = new GameObject("CharacterSelectUI").AddComponent<CharacterSelectUiView>();
            charSelectView.SetSettingsDialog(settingsDialogView);
            charSelectView.SetSkillTreeUiView(skillTreeUiView);
            charSelectView.SetSkillTreeManager(skillTreeManager);
            charSelectView.SetMagicForgeCallback(() => magicForgeView.Show());
            charSelectView.SetMetaShopCallback(() =>
            {
                unifiedSaveManager.SyncSkillTreeGoldToMeta();
                metaShopUiView.ShowShop();
            });
            charSelectView.SetSelectedStartingLeader(unifiedSaveManager.GetSelectedStartingClass());
            ctx.CharSelectView = charSelectView;
            ctx.Phase5 = GameBootstrapPhase5Factory.CreateAndWirePhase5(
                sys, gameSession, unifiedSaveManager, skillTreeManager,
                partySwitchCtrl, bastionCtrl, victoryView, gameOverView, charSelectView);
            ctx.Phase10 = GameBootstrapPhase10Factory.CreateAndWirePhase10(
                sys, gameSession, rewardManager, metaShopManager, unifiedSaveManager, chestView);
            new GameObject("OffscreenIndicatorOverlayUI").AddComponent<OffscreenIndicatorOverlayView>()
                .Initialize(spawnerView, chestView, ctx.Phase10?.EventManagerView, ctx.Phase5?.FieldObjectView, gameSession);
            ctx.HubController = new GameObject("HubSanctuaryController").AddComponent<Hub.HubSanctuaryController>();

            return ctx;
        }
    }
}

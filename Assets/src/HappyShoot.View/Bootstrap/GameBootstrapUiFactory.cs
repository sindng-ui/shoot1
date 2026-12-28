using UnityEngine;
using HappyShoot.Domain.Forge;
using HappyShoot.Domain.Leveling;
using HappyShoot.Domain.Meta;
using HappyShoot.Domain.Progression;
using HappyShoot.Domain.Save;
using HappyShoot.Domain.Session;
using HappyShoot.View.Bastion;
using HappyShoot.View.Chests;
using HappyShoot.View.Companion;
using HappyShoot.View.Flow;
using HappyShoot.View.Forge;
using HappyShoot.View.Modes;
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
        public CodexUiView CodexView;
        public SeededChallengeUiView SeededChallengeView;
        public PartySwitchController PartySwitchCtrl;
        public BastionDefenseController BastionCtrl;
        public OnboardingTutorialUiView TutorialView;
        public Hub.HubSanctuaryController HubController;
        public GameFlowDirector FlowDirector;
        public GameRuntimeContext Runtime;
        public BootstrappedCampaignContext Campaign;
        public BootstrappedLevelDesignContext LevelDesign;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public DevSkillSelectorUiView DevConsoleView;
        public SkillTuningUiView SkillTuningView;
#endif
    }

    /// <summary>
    /// Constructs HUD, Mobile Controls, Expedition Party, all 9 IGameModeController instances,
    /// GameRuntimeContext, and GameFlowDirector during boot.
    /// </summary>
    public static class GameBootstrapUiFactory
    {
        public static BootstrappedUiContext CreateUiAndModeControllers(
            BootstrappedSystems sys,
            GameSessionEntity gameSession,
            LevelSystem levelSystem,
            SkillRewardManager rewardManager,
            LevelUpUiView levelUpUiView,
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

            spawnerView.SetGameSession(gameSession);
            sys.PersistentZoneVfx?.SetGameSession(gameSession);

            var metaShopUiView = new GameObject("MetaShopUI").AddComponent<MetaShopUiView>();
            metaShopUiView.Initialize(metaShopManager);

            var skillTreeUiView = new GameObject("SkillTreeUI").AddComponent<SkillTreeUiView>();
            skillTreeUiView.Initialize(skillTreeManager);

            var settingsDialogView = new GameObject("SettingsDialogUI").AddComponent<SettingsDialogUiView>();
            settingsDialogView.Initialize(eventBus);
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
            pauseView.SetPlayerView(playerView);
            pauseView.Initialize(gameSession, eventBus);

            var gameOverView = new GameObject("GameOverUI").AddComponent<GameOverResultUiView>();
            gameOverView.Initialize(gameSession, eventBus, metaShopManager, metaShopUiView, skillTreeManager, skillTreeUiView, gemCounterView);

            var unlockPopupView = new GameObject("CompanionUnlockUI").AddComponent<CompanionUnlockPopupView>();
            unlockPopupView.Initialize(eventBus, hudGo.transform);

            var victoryView = new GameObject("StageVictoryUI").AddComponent<StageVictoryUiView>();
            victoryView.Initialize(gameSession, metaShopManager, skillTreeManager, skillTreeUiView, gemCounterView, hudGo.transform, unlockPopupView);

            var companionManager = new GameObject("CompanionManager").AddComponent<CompanionManagerView>();
            companionManager.Initialize(playerView, spawnerView, sys.ProjManagerView, eventBus, skillTreeManager);
            sys.ChainBoomerangVfx?.SetCompanionManager(companionManager);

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
            sideScrollCtrl.Initialize(
                playerView, companionManager, spawnerView, victoryView, sys.CamFollow,
                gameSession, sys.GemManagerView.DomainManager, gameOverView, sys.BackgroundManager);

            var bastionCtrl = new GameObject("BastionDefenseController").AddComponent<BastionDefenseController>();
            bastionCtrl.Initialize(
                playerView, spawnerView, sys.EnemyProjManagerView, victoryView, gameOverView,
                gameSession, eventBus, sys.BackgroundManager);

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
            railShooterCtrl.Initialize(
                playerView, companionManager, spawnerView, sys.EnemyProjManagerView,
                victoryView, gameOverView, carriageProgressBarView, eventBus, gameSession, sys.BackgroundManager);

            var hubCtrl = new GameObject("HubSanctuaryController").AddComponent<Hub.HubSanctuaryController>();
            var act1Ctrl = new GameObject("Act1SurvivalModeController").AddComponent<Act1SurvivalModeController>();
            var sandboxCtrl = new GameObject("SandboxModeController").AddComponent<SandboxModeController>();
            var flowDirector = new GameObject("GameFlowDirector").AddComponent<GameFlowDirector>();

            var ctx = new BootstrappedUiContext
            {
                HudView = hudView,
                SettingsDialogView = settingsDialogView,
                MetaShopUiView = metaShopUiView,
                SkillTreeUiView = skillTreeUiView,
                PartySwitchCtrl = partySwitchCtrl,
                BastionCtrl = bastionCtrl,
                TutorialView = tutorialView,
                HubController = hubCtrl,
                FlowDirector = flowDirector
            };

            PerformanceDiagnosticsHudView perfHudView = null;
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
                UnifiedSaveManager = unifiedSaveManager,
                OnHubRefreshRequested = hubCtrl.RefreshProgressVisuals
            });
            skillTuningView.Hide();

            perfHudView = new GameObject("PerformanceDiagnosticsHUD").AddComponent<PerformanceDiagnosticsHudView>();
            perfHudView.Initialize(gameSession, spawnerView, sys.GemManagerView, sys.ProjManagerView);
            perfHudView.SetFlowDirector(flowDirector);
            perfHudView.SetSkillFieldSimulation(sys.SkillFieldSimulation);

            ctx.DevConsoleView = devConsoleView;
            ctx.SkillTuningView = skillTuningView;
#endif

            var magicForgeView = new GameObject("MagicForgeUI").AddComponent<MagicForgeUiView>();
            magicForgeView.Initialize(runeManager, skillTreeManager, forgeStorage);
            ctx.MagicForgeView = magicForgeView;

            ctx.Campaign = GameBootstrapCampaignFactory.CreateAndWireCampaign(
                sys, gameSession, unifiedSaveManager, skillTreeManager,
                partySwitchCtrl, victoryView, gameOverView);
            ctx.LevelDesign = GameBootstrapLevelDesignFactory.CreateAndWireLevelDesign(
                sys, gameSession, rewardManager, metaShopManager, unifiedSaveManager, chestView);
            partySwitchCtrl.SetFeverSystem(ctx.LevelDesign?.FeverSystem);

            // Phase 18 non-singleton Strategic Events, Endless Mutators & Campfire Intermission
            var strategicDirector = new Domain.LevelDesign.StrategicEventDirector(eventBus: eventBus);
            var strategicWorld = new GameObject("StrategicEventWorldView").AddComponent<LevelDesign.StrategicEventWorldView>();
            strategicWorld.Initialize(strategicDirector, playerView, spawnerView, sys.GemManagerView.DomainManager, gameSession, levelUpUiView);

            var strategicUi = new GameObject("StrategicEventUI").AddComponent<LevelDesign.StrategicEventUiView>();
            strategicUi.Initialize(strategicDirector, gameSession, () => partySwitchCtrl?.Party,
                ctx.LevelDesign?.RelicManager, ctx.LevelDesign?.FeverSystem, eventBus,
                onSkillBoost: _ => levelUpUiView?.ShowLevelUpPopup(gameSession.PlayerLevel));

            var mutatorDraftView = new GameObject("EndlessMutatorDraftUI").AddComponent<EndlessMutatorDraftUiView>();
            mutatorDraftView.Initialize();
            ctx.Campaign?.EndlessCtrl?.SetMutatorDraftView(mutatorDraftView);

            var campfireView = new GameObject("CampfireIntermissionUI").AddComponent<CampfireIntermissionUiView>();
            campfireView.Initialize(gameSession, () => partySwitchCtrl?.Party,
                ctx.LevelDesign?.RelicManager, sys.GemManagerView.DomainManager, ctx.LevelDesign?.FeverSystem,
                onSkillBoost: _ => levelUpUiView?.ShowLevelUpPopup(gameSession.PlayerLevel));

            // Phase 19 non-singleton Codex & Bestiary, Seeded Challenge & Ascension FieldObject bridge
            ctx.LevelDesign?.EventManagerView?.SetFieldObjectManager(ctx.Campaign?.FieldObjectView?.DomainManager);
            var codexTracker = new Domain.Codex.CodexProgressTracker();
            codexTracker.LoadFromSave(unifiedSaveManager?.Data);
            codexTracker.BindEventBus(eventBus);

            var codexView = new GameObject("ExpeditionCodexUI").AddComponent<CodexUiView>();
            codexView.Initialize(codexTracker, ctx.LevelDesign?.RelicManager, unifiedSaveManager, () => playerView?.Entity);
            pauseView.SetCodexView(codexView);
            ctx.CodexView = codexView;

            var challengeView = new GameObject("SeededChallengeUI").AddComponent<SeededChallengeUiView>();
            challengeView.Initialize(unifiedSaveManager, desc => hubCtrl.LaunchSeededChallenge(desc));
            ctx.SeededChallengeView = challengeView;

            var offscreenIndicator = new GameObject("OffscreenIndicatorOverlayUI").AddComponent<OffscreenIndicatorOverlayView>();
            offscreenIndicator.Initialize(spawnerView, chestView, ctx.LevelDesign?.EventManagerView, ctx.Campaign?.FieldObjectView, gameSession);
            offscreenIndicator.SetDimensionPortalProvider(act1Ctrl.TryGetActiveDimensionPortalPosition);

            var bossPatternDispatcher = new Monsters.BossPatternDispatcher();
            var balthazarPatternCtrl = new GameObject("BalthazarBossPatternController")
                .AddComponent<Monsters.BalthazarBossPatternController>();
            bossPatternDispatcher.Register(balthazarPatternCtrl);
            bossPatternDispatcher.Register(new Monsters.MidBossPatternController(Domain.Combat.BossVariantId.MagmaColossus));
            bossPatternDispatcher.Register(new Monsters.MidBossPatternController(Domain.Combat.BossVariantId.VoidExecutor));

            act1Ctrl.Initialize(
                playerView, spawnerView, sys.EnemyProjManagerView, levelSystem,
                skillTreeManager, victoryView, flowDirector, eventBus, bossPatternDispatcher);
            act1Ctrl.SetPartySwitchController(partySwitchCtrl);
            act1Ctrl.SetGemManager(sys.GemManagerView?.DomainManager);
            ctx.Campaign?.Act3Ctrl?.SetBossPatternDispatcher(bossPatternDispatcher);
            ctx.Campaign?.Act4Ctrl?.SetBossPatternDispatcher(bossPatternDispatcher);
            ctx.Campaign?.EndlessCtrl?.SetBossPatternDispatcher(bossPatternDispatcher, sys.EnemyProjManagerView);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            sandboxCtrl.Initialize(playerView, spawnerView, ctx.SkillTuningView);
#else
            sandboxCtrl.Initialize(playerView, spawnerView);
#endif
            bastionCtrl.SetFlowDirector(flowDirector);

            var runtime = new GameRuntimeContext
            {
                MainCamera = sys.MainCamera,
                CamFollow = sys.CamFollow,
                BackgroundManager = sys.BackgroundManager,
                PlayerView = playerView,
                DashController = sys.DashController,
                SpawnerView = spawnerView,
                ProjManagerView = sys.ProjManagerView,
                EnemyProjManagerView = sys.EnemyProjManagerView,
                SkillFieldSimulation = sys.SkillFieldSimulation,
                CometExplosionVfx = sys.CometExplosionVfx,
                PersistentZoneVfx = sys.PersistentZoneVfx,
                RadialSlashWaveVfx = sys.RadialSlashWaveVfx,
                ChainBoomerangVfx = sys.ChainBoomerangVfx,
                GemManagerView = sys.GemManagerView,
                SoundView = sys.SoundView,
                EventBus = eventBus,
                GameSession = gameSession,
                LevelSystem = levelSystem,
                RewardManager = rewardManager,
                SkillTreeManager = skillTreeManager,
                MetaShopManager = metaShopManager,
                RuneManager = runeManager,
                UnifiedSaveManager = unifiedSaveManager,
                AchievementManager = ctx.Campaign?.AchievementManager,
                DamageMeter = ctx.Campaign?.DamageMeter,
                CodexTracker = codexTracker,
                HudView = hudView,
                SettingsDialogView = settingsDialogView,
                MetaShopUiView = metaShopUiView,
                SkillTreeUiView = skillTreeUiView,
                MagicForgeView = magicForgeView,
                GemCounterView = gemCounterView,
                LevelUpView = levelUpUiView,
                ChestView = chestView,
                PauseView = pauseView,
                VictoryView = victoryView,
                GameOverView = gameOverView,
                CompanionManager = companionManager,
                PartySwitchCtrl = partySwitchCtrl,
                TutorialView = tutorialView,
                FieldObjectView = ctx.Campaign?.FieldObjectView,
                EventManagerView = ctx.LevelDesign?.EventManagerView,
                StrategicEventWorldView = strategicWorld,
                StrategicEventUiView = strategicUi,
                EndlessHudView = ctx.Campaign?.EndlessHudView,
                EndlessMutatorDraftView = mutatorDraftView,
                CampfireView = campfireView,
                CodexView = codexView,
                SeededChallengeView = challengeView,
                CarriageProgressBarView = carriageProgressBarView,
                PerfHudView = perfHudView,
                FlowDirector = flowDirector,
                BossPatternDispatcher = bossPatternDispatcher,
                HubController = hubCtrl,
                Act1ModeCtrl = act1Ctrl,
                SideScrollCtrl = sideScrollCtrl,
                BastionCtrl = bastionCtrl,
                RailShooterCtrl = railShooterCtrl,
                Act3Ctrl = ctx.Campaign?.Act3Ctrl,
                Act4Ctrl = ctx.Campaign?.Act4Ctrl,
                EndlessCtrl = ctx.Campaign?.EndlessCtrl,
                SandboxCtrl = sandboxCtrl
            };
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            runtime.DevConsoleView = ctx.DevConsoleView;
            runtime.SkillTuningView = ctx.SkillTuningView;
            ctx.DevConsoleView?.SetRuntimeContext(runtime);
#endif
            ctx.Runtime = runtime;
            var phase19Coord = new Phase19RunCoordinator(runtime);
            runtime.Phase19Coordinator = phase19Coord;
            victoryView.OnRunSettled += phase19Coord.OnRunSettled;
            gameOverView.OnRunSettled += phase19Coord.OnRunSettled;

            flowDirector.Initialize(runtime);
            flowDirector.RegisterMode(hubCtrl);
            flowDirector.RegisterMode(act1Ctrl);
            flowDirector.RegisterMode(sideScrollCtrl);
            flowDirector.RegisterMode(bastionCtrl);
            flowDirector.RegisterMode(railShooterCtrl);
            flowDirector.RegisterMode(ctx.Campaign?.Act3Ctrl);
            flowDirector.RegisterMode(ctx.Campaign?.Act4Ctrl);
            flowDirector.RegisterMode(ctx.Campaign?.EndlessCtrl);
            flowDirector.RegisterMode(sandboxCtrl);

            victoryView.ConfigurePhase5(
                unifiedSaveManager, ctx.Campaign?.AchievementManager, ctx.Campaign?.DamageMeter,
                flowDirector.ContinueToNextAct);

            pauseView.SetReturnToHubCallback(flowDirector.ReturnToHub);
            victoryView.SetReturnToHubCallback(flowDirector.ReturnToHub);
            gameOverView.SetReturnToHubCallback(flowDirector.ReturnToHub);

            hubCtrl.Initialize(
                sys, ctx, gameSession, skillTreeManager, metaShopManager, runeManager,
                unifiedSaveManager, ctx.Campaign?.AchievementManager, flowDirector.LaunchExpedition);

            return ctx;
        }
    }
}

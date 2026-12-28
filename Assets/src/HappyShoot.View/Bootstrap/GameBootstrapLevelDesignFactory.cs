using UnityEngine;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.LevelDesign;
using HappyShoot.Domain.Leveling;
using HappyShoot.Domain.Meta;
using HappyShoot.Domain.Save;
using HappyShoot.Domain.Session;
using HappyShoot.View.Chests;
using HappyShoot.View.LevelDesign;

namespace HappyShoot.View.Bootstrap
{
    public sealed class BootstrappedLevelDesignContext
    {
        public WavePacingDirector PacingDirector;
        public BattleEventDirector EventDirector;
        public FeverGaugeSystem FeverSystem;
        public RelicManager RelicManager;
        public RunBountyManager BountyManager;
        public BattleEventManagerView EventManagerView;
        public Phase10HudOverlayView HudOverlayView;
        public BattleMoodVignetteView MoodVignetteView;
    }

    /// <summary>
    /// Constructs and wires Level Design, Pacing, Rule-Breaker Events, Fever Gauge,
    /// Ancient Relics, Run Bounties, Ascension Contract, and MetaShop Tier Caps.
    /// Extracted to keep GameBootstrap &amp; GameBootstrapUiFactory strictly under 500 lines.
    /// </summary>
    public static class GameBootstrapLevelDesignFactory
    {
        public static BootstrappedLevelDesignContext CreateAndWireLevelDesign(
            BootstrappedSystems sys,
            GameSessionEntity gameSession,
            SkillRewardManager rewardManager,
            MetaShopManager metaShopManager,
            UnifiedSaveManager saveManager,
            TreasureChestManagerView chestView)
        {
            var eventBus = sys.PlayerView.EventBus;

            var pacingDirector = new WavePacingDirector(eventBus);
            var eventDirector = new BattleEventDirector(eventBus);
            var feverSystem = new FeverGaugeSystem(eventBus)
            {
                ActiveMonsterGrid = sys.SpawnerView?.MonsterGrid
            };
            var relicManager = new RelicManager(eventBus);
            relicManager.SyncUnlocksFromSave(saveManager?.Data);

            var bountyManager = new RunBountyManager(eventBus);
            bountyManager.BindRuntime(gameSession, saveManager);

            // Configure Phase 10 Evolution Gate, Rarity Power Spikes & Relic Offers
            if (rewardManager != null)
            {
                rewardManager.MinEvolutionPlayerLevel = 12;
                rewardManager.EnableRaritySpikes = true;
                rewardManager.ActiveRelicManager = relicManager;
                rewardManager.ActiveFeverSystem = feverSystem;
            }

            // Configure progressive MetaShop cap based on campaign + Ascension progress
            if (metaShopManager != null && saveManager != null)
            {
                metaShopManager.EffectiveMaxLevelResolver = (id, baseMax) =>
                    AscensionContract.GetMetaUpgradeCap(
                        id, baseMax, saveManager.Data.HighestClearedAct, saveManager.Data.HighestAscensionCleared);
            }

            // Wire EnemyProjectileManagerView for MirrorReflector homing deflection & ChronoStasis slow
            if (sys.EnemyProjManagerView != null)
            {
                sys.EnemyProjManagerView.SetMonsterGrid(sys.SpawnerView.MonsterGrid);
                sys.EnemyProjManagerView.SetEventBus(eventBus);
            }

            var eventView = new GameObject("BattleEventManagerView").AddComponent<BattleEventManagerView>();
            eventView.Initialize(
                sys.PlayerView, sys.SpawnerView, sys.EnemyProjManagerView,
                sys.GemManagerView.DomainManager, chestView, gameSession, saveManager, eventBus,
                pacingDirector, eventDirector, feverSystem, relicManager, bountyManager);

            var hudOverlay = new GameObject("Phase10HudOverlay").AddComponent<Phase10HudOverlayView>();
            hudOverlay.Initialize(sys.PlayerView, eventView, gameSession);

            var moodVignette = new GameObject("BattleMoodVignette", typeof(RectTransform)).AddComponent<BattleMoodVignetteView>();
            moodVignette.Initialize(sys.PlayerView, eventView, gameSession);

            // Hook PlayerDashController -> Flame Dash Boots relic
            if (sys.DashController != null)
            {
                sys.DashController.OnDashed += eventView.NotifyPlayerDashed;
            }

            // Persist Ascension clear + Relic unlock milestones on Victory / GameOver
            if (eventBus != null && saveManager != null)
            {
                eventBus.Subscribe<GameStateChangedEvent>(evt =>
                {
                    if (evt.NewState == GameState.Victory)
                    {
                        saveManager.RecordAscensionClear(saveManager.Data.SelectedAscensionTier);
                        relicManager.EvaluateAndPersistUnlocks(saveManager.Data);
                        saveManager.Save();
                    }
                    else if (evt.NewState == GameState.GameOver)
                    {
                        relicManager.EvaluateAndPersistUnlocks(saveManager.Data);
                        saveManager.Save();
                    }
                });
            }

            return new BootstrappedLevelDesignContext
            {
                PacingDirector = pacingDirector,
                EventDirector = eventDirector,
                FeverSystem = feverSystem,
                RelicManager = relicManager,
                BountyManager = bountyManager,
                EventManagerView = eventView,
                HudOverlayView = hudOverlay,
                MoodVignetteView = moodVignette
            };
        }
    }
}

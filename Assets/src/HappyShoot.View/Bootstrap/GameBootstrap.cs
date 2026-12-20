using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Leveling;
using HappyShoot.Domain.Progression;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Skills.Effects;
using HappyShoot.Domain.Skills.Evolution;
using HappyShoot.Domain.Skills.Targeters;
using HappyShoot.Domain.Skills.Triggers;
using HappyShoot.View.Background;
using HappyShoot.View.Cameras;
using HappyShoot.View.Companion;
using HappyShoot.View.Config;
using HappyShoot.View.Effects;
using HappyShoot.View.Gems;
using HappyShoot.View.Monsters;
using HappyShoot.View.Player;
using HappyShoot.View.Projectiles;
using HappyShoot.View.SkillTree;
using HappyShoot.View.Timeline;
using HappyShoot.View.UI;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Bootstrap
{
    /// <summary>
    /// Master one-click bootstrapper that configures and launches the entire 2D Survivors-like game loop.
    /// Works automatically on play even in completely blank scenes!
    /// </summary>
    public class GameBootstrap : MonoBehaviour
    {
        [Header("Starting Class")]
        [SerializeField] private CharacterClassType _selectedClass = CharacterClassType.Wizard;

        private GameSessionEntity _gameSession;

        public GameSessionEntity GameSession => _gameSession;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootIfEmpty()
        {
            // Register sceneLoaded callback so restarting or reloading scenes always re-triggers bootstrapping!
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;

            EnsureBootstrapped();
        }

        private static void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            EnsureBootstrapped();
        }

        private static void EnsureBootstrapped()
        {
            // Upgrade legacy EventSystem if present in scene
            FixLegacyEventSystem();

            if (FindFirstObjectByType<GameBootstrap>() == null && FindFirstObjectByType<PlayerView>() == null)
            {
                var bootGo = new GameObject("___AUTO_GAME_BOOTSTRAP___");
                bootGo.AddComponent<GameBootstrap>();
            }
        }

        private static void FixLegacyEventSystem()
        {
            var eventSystem = FindFirstObjectByType<EventSystem>();
            if (eventSystem == null)
            {
                var esGo = new GameObject("EventSystem");
                esGo.AddComponent<EventSystem>();
                esGo.AddComponent<InputSystemUIInputModule>();
            }
            else
            {
                var legacyModule = eventSystem.GetComponent<StandaloneInputModule>();
                if (legacyModule != null)
                {
                    DestroyImmediate(legacyModule);
                }
                if (eventSystem.GetComponent<InputSystemUIInputModule>() == null)
                {
                    eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
                }
            }
        }

        private void Start()
        {
            // Mobile Optimization: Prevent sleep and cap target framerate to smooth 60fps
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Application.targetFrameRate = 60;

            Debug.Log("[GameBootstrap] Initializing HappyShoot 2D Game Loop...");

            // 0. Initialize Game Settings Storage & Unified 4-Tier UI Canvas Manager
            HappyShoot.Domain.Settings.GameSettings.InitializeStorage(new Settings.UnityPlayerPrefsSettingsStorage());
            var uiCanvasManager = UI.Core.UiCanvasManager.EnsureInitialized();

            // 1. Ensure 2D Orthographic Camera
            var mainCam = UnityEngine.Camera.main;
            if (mainCam == null)
            {
                var camGo = new GameObject("Main Camera");
                mainCam = camGo.AddComponent<UnityEngine.Camera>();
                mainCam.tag = "MainCamera";
                camGo.transform.position = new Vector3(0f, 0f, -10f);
            }
            mainCam.orthographic = true;
            mainCam.orthographicSize = 9.0f; // Wide, expansive 16:9 field of view
            mainCam.allowHDR = false;
            mainCam.allowMSAA = false;
            mainCam.backgroundColor = new Color(0.12f, 0.14f, 0.18f, 1.0f); // Sleek dark slate background

            // 1.1. Create Infinite Background Tiling Manager
            var bgGo = new GameObject("BackgroundManager");
            var bgManager = bgGo.AddComponent<BackgroundManager>();
            bgManager.Initialize(mainCam);

            // 2. Create Player GameObject
            var playerGo = new GameObject("Player");
            var playerSr = playerGo.AddComponent<SpriteRenderer>();
            playerSr.enabled = false; // Disabled: PlayerView renders cute chibi hero in child BodyVisual
            playerGo.transform.localScale = Vector3.one * 0.9f;

            var playerView = playerGo.AddComponent<PlayerView>();
            var dashController = playerGo.AddComponent<PlayerDashController>();
            dashController.Initialize(playerView, SkillConfigRepository.Instance.GetConfig()?.Dash);
            var playerInputHandler = playerGo.AddComponent<PlayerInputHandler>();
            playerInputHandler.SetDashController(dashController);

            // Overhead Dash Charge Indicator Dot(s)
            var dashIndicatorGo = new GameObject("PlayerDashChargeIndicator");
            var dashIndicator = dashIndicatorGo.AddComponent<Player.PlayerDashChargeIndicatorView>();
            dashIndicator.Initialize(playerGo.transform, dashController.MaxCharges, dashController.CurrentCharges);
            dashController.SetIndicatorView(dashIndicator);

            Debug.Log($"[GameBootstrap] Spawned Hero Class: {_selectedClass}");

            var camFollow = mainCam.GetComponent<CameraFollowView>() ?? mainCam.gameObject.AddComponent<CameraFollowView>();
            camFollow.SetTarget(playerGo.transform);

            // (Removed cluttered overhead HP bar - player HP is already clearly visible on bottom HUD)

            // Hit-Stop Juice Manager
            var hitStopGo = new GameObject("HitStopManager");
            hitStopGo.AddComponent<Utils.HitStopManager>();

            // 3. Create Managers
            var spawnerGo = new GameObject("MonsterSpawner");
            var spawnerView = spawnerGo.AddComponent<MonsterSpawnerView>();
            spawnerView.Initialize(playerView);

            var projGo = new GameObject("ProjectileManager");
            var projManagerView = projGo.AddComponent<ProjectileManagerView>();
            projManagerView.Initialize(playerView.EventBus);

            var enemyProjGo = new GameObject("EnemyProjectileManager");
            var enemyProjManagerView = enemyProjGo.AddComponent<Projectiles.EnemyProjectileManagerView>();
            enemyProjManagerView.Initialize(playerView);
            spawnerView.SetEnemyProjectileManager(enemyProjManagerView);

            var groundStompGo = new GameObject("GroundStompManager");
            var groundStompView = groundStompGo.AddComponent<Projectiles.GroundStompManagerView>();
            groundStompView.Initialize(playerView.EventBus);

            var whirlwindGo = new GameObject("WhirlwindManager");
            var whirlwindView = whirlwindGo.AddComponent<Projectiles.WhirlwindManagerView>();
            whirlwindView.Initialize(playerView.EventBus);

            var arrowRainGo = new GameObject("ArrowRainManager");
            var arrowRainView = arrowRainGo.AddComponent<Projectiles.ArrowRainManagerView>();
            arrowRainView.Initialize(playerView.EventBus, spawnerView, playerView);

            var magicSkillGo = new GameObject("MagicSkillManager");
            var magicSkillView = magicSkillGo.AddComponent<Projectiles.MagicSkillManagerView>();
            magicSkillView.Initialize(playerView.EventBus);

            var fireballSkillGo = new GameObject("FireballSkillManager");
            var fireballSkillView = fireballSkillGo.AddComponent<Projectiles.FireballSkillManagerView>();
            fireballSkillView.Initialize(playerView.EventBus, spawnerView, playerView);

            var blizzardSkillGo = new GameObject("BlizzardManager");
            var blizzardSkillView = blizzardSkillGo.AddComponent<Projectiles.BlizzardManagerView>();
            blizzardSkillView.Initialize(playerView.EventBus, spawnerView, playerView);

            var glacialCataclysmGo = new GameObject("GlacialCataclysmManager");
            var glacialCataclysmView = glacialCataclysmGo.AddComponent<Projectiles.GlacialCataclysmManagerView>();
            glacialCataclysmView.Initialize(playerView.EventBus, spawnerView, playerView);

            var meteorStrikeGo = new GameObject("MeteorStrikeManager");
            var meteorStrikeView = meteorStrikeGo.AddComponent<Projectiles.MeteorStrikeManagerView>();
            meteorStrikeView.Initialize(playerView.EventBus, spawnerView, playerView);

            var bloodEaterGo = new GameObject("BloodEaterManager");
            var bloodEaterView = bloodEaterGo.AddComponent<Projectiles.BloodEaterManagerView>();
            bloodEaterView.Initialize(playerView.EventBus, playerView.transform);

            var stormBowGo = new GameObject("StormBowManager");
            var stormBowView = stormBowGo.AddComponent<Projectiles.StormBowManagerView>();
            stormBowView.Initialize(playerView.EventBus, spawnerView);

            var windGlaiveGo = new GameObject("WindGlaiveManager");
            var windGlaiveView = windGlaiveGo.AddComponent<Projectiles.WindGlaiveManagerView>();
            windGlaiveView.Initialize(playerView, playerView.EventBus, spawnerView);

            var gemGo = new GameObject("GemManager");
            var gemManagerView = gemGo.AddComponent<GemManagerView>();
            gemManagerView.Initialize(playerView.EventBus, playerView);

            var gemStoneGo = new GameObject("GemStoneManager");
            var gemStoneManagerView = gemStoneGo.AddComponent<Gems.GemStoneManagerView>();
            gemStoneManagerView.Initialize(gemManagerView.DomainManager);

            var damageTextGo = new GameObject("DamageTextManager");
            var damageTextView = damageTextGo.AddComponent<DamageTextManagerView>();
            damageTextView.Initialize(playerView.EventBus);

            var slashVfxGo = new GameObject("SlashHitVfxManager");
            var slashVfxView = slashVfxGo.AddComponent<Effects.SlashHitVfxManagerView>();
            slashVfxView.Initialize(playerView.EventBus);

            var critVfxGo = new GameObject("CriticalHitVfxManager");
            var critVfxView = critVfxGo.AddComponent<Effects.CriticalHitVfxManagerView>();
            critVfxView.Initialize(playerView.EventBus);

            var telegraphGo = new GameObject("AttackTelegraphManager");
            var telegraphView = telegraphGo.AddComponent<Effects.AttackTelegraphManagerView>();
            telegraphView.Initialize(playerView.EventBus);

            var soundGo = new GameObject("SoundManager");
            var soundView = soundGo.AddComponent<Audio.SoundManagerView>();
            soundView.Initialize(playerView.EventBus);
            soundView.BindPlayer(playerView.Entity);

            var reticleGo = new GameObject("AimReticle");
            var reticleView = reticleGo.AddComponent<Cameras.AimReticleView>();
            reticleView.Initialize();

            var deathFxGo = new GameObject("MonsterDeathFxManager");
            var deathFxView = deathFxGo.AddComponent<Monsters.MonsterDeathFxManagerView>();
            deathFxView.Initialize(playerView.EventBus);

            playerView.SetExternalSystems(spawnerView, projManagerView);

            // 4. Setup Timeline
            var timelineGo = new GameObject("WaveTimeline");
            timelineGo.AddComponent<WaveTimelineView>();

            // 5. Setup Unified Save Manager (Schema v2 + Legacy Auto-Migration), Evolution, Reward & Magic Forge
            var unifiedStorage = new Save.FileUnifiedSaveStorage();
            var unifiedSaveManager = new HappyShoot.Domain.Save.UnifiedSaveManager(unifiedStorage);
            Save.FileUnifiedSaveStorage.MigrateLegacyPlayerPrefsIfNeeded(unifiedSaveManager);

            var forgeStorage = new HappyShoot.View.Forge.JsonForgeStorage();
            var forgeData = unifiedSaveManager.Data.Forge;
            var runeManager = new HappyShoot.Domain.Forge.RuneManager(forgeData, unifiedSaveManager.CreateForgeSaveCallback());
            HappyShoot.Domain.Forge.RuneRegistry.RegisterAll(runeManager);

            var evolutionManager = new SkillEvolutionManager(playerView.EventBus);
            RegisterAllEvolutions(evolutionManager);

            var rewardManager = new SkillRewardManager(evolutionManager);
            rewardManager.SkillLevelHook = (skill, lv) =>
            {
                SkillConfigRepository.Instance.ApplyConfigToSkillLevel(skill, lv);
                SkillRegistryHelper.ApplyRuneToSkill(skill, runeManager);
            };
            RegisterAllSkills(rewardManager);
            RegisterAllPassives(rewardManager);
            RewardIconHelper.PreloadIcons();

            var levelUiGo = new GameObject("LevelUpUI");
            var levelUiView = levelUiGo.AddComponent<LevelUpUiView>();

            var expCfg = SkillConfigRepository.Instance.GetConfig().Exp;
            var levelSystem = new LevelSystem(playerView.EventBus, 1, expCfg);
            gemManagerView.DomainManager.Config = expCfg;
            spawnerView.SetLevelSystem(levelSystem);

            // Connect gem magnet collection to level system & audio feedback
            gemManagerView.DomainManager.OnExpCollected += (exp) =>
            {
                levelSystem.AddExp(exp);
                playerView.EventBus?.Publish(new PlaySoundEvent(SoundEffectType.GemCollect));
            };

            var evoPopupGo = new GameObject("EvolutionPopupUI");
            var evoPopupView = evoPopupGo.AddComponent<EvolutionPopupView>();
            evoPopupView.Initialize(playerView.EventBus);

            // 6. Setup Game Session, Meta Skill Tree, Expedition Meta Shop & InGame HUD / Pause / GameOver UI
            var skillTreeManager = new SkillTreeManager(unifiedSaveManager.CreateSkillTreeStorageAdapter());
            SkillTreeRegistry.RegisterAll(skillTreeManager);

            var metaShopManager = new HappyShoot.Domain.Meta.MetaShopManager(unifiedSaveManager.CreateMetaShopStorageAdapter());
            var metaShopGo = new GameObject("MetaShopUI");
            var metaShopUiView = metaShopGo.AddComponent<Shop.MetaShopUiView>();
            metaShopUiView.Initialize(metaShopManager);

            // Apply permanent meta + skill tree upgrades to initial player preview stats
            playerView.Entity.Stats = HappyShoot.Domain.Meta.MetaUpgradeApplier.ApplyUpgrades(playerView.Entity.Stats, metaShopManager.SaveData);
            playerView.Entity.Stats = SkillTreeApplier.ApplyStats(playerView.Entity.Stats, skillTreeManager, _selectedClass);
            playerView.Entity.ProgressionFlags = SkillTreeApplier.BuildFlags(skillTreeManager, _selectedClass);

            // Apply saved custom sandbox stats if available
            var skillConfig = SkillConfigRepository.Instance.GetConfig();
            if (skillConfig?.CritStat != null && skillConfig.CritStat.IsCustom)
            {
                var s = playerView.Entity.Stats;
                var c = skillConfig.CritStat;
                playerView.Entity.Stats = new CharacterStats(s.MaxHealth, s.HealthRegen, c.MoveSpeed, c.AttackPowerMultiplier, c.Armor, c.CritChance, c.CritDamageMultiplier, c.CooldownReduction, s.AreaMultiplier, s.ProjectileSpeedMultiplier, s.ExtraProjectiles, s.PickupRadius);
            }

            var skillTreeGo = new GameObject("SkillTreeUI");
            var skillTreeUiView = skillTreeGo.AddComponent<SkillTreeUiView>();
            skillTreeUiView.Initialize(skillTreeManager);

            _gameSession = new GameSessionEntity(playerView.EventBus);
            levelUiView.Initialize(playerView, levelSystem, rewardManager, _gameSession);
            rewardManager.OnBonusGoldGranted = gold => _gameSession.AddGold(gold);
            // Session transitions to GameState.Playing inside CharacterSelectUiView start callback (not on Title menu)

            var settingsGo = new GameObject("SettingsDialogUI");
            var settingsDialogView = settingsGo.AddComponent<SettingsDialogUiView>();
            settingsDialogView.Initialize();
            settingsDialogView.SetResetTutorialCallback(() => unifiedSaveManager.ResetTutorial());

            var hudGo = new GameObject("InGameHUD");
            var hudView = hudGo.AddComponent<InGameHudView>();
            hudView.SetSettingsDialog(settingsDialogView);
            hudView.Initialize(playerView, levelSystem, _gameSession);

            // 6.0. Mobile Touch Controls (Full-Bleed Touch Zones & Vignettes + SafeArea Pause Button)
            var hudCanvas = uiCanvasManager.GetCanvas(UI.Core.UiLayer.Hud);
            var hudFullBleedRoot = uiCanvasManager.GetLayerFullBleedRoot(UI.Core.UiLayer.Hud);
            var hudSafeAreaRoot = uiCanvasManager.GetLayerSafeAreaRoot(UI.Core.UiLayer.Hud);
            if (hudCanvas != null)
            {
                var joystick = UI.TouchJoystickView.Create(hudFullBleedRoot, hudCanvas);
                var inputHandler = playerView.GetComponent<Player.PlayerInputHandler>();
                if (inputHandler != null)
                {
                    inputHandler.SetTouchJoystick(joystick);
                }
                UI.MobileDashTouchZoneView.Create(hudFullBleedRoot, hudCanvas, dashController, joystick);
                UI.MobilePauseButtonView.Create(hudSafeAreaRoot, _gameSession, playerView.EventBus);

                var vignetteGo = new GameObject("PlayerDamageVignetteUI", typeof(RectTransform));
                var vignetteView = vignetteGo.AddComponent<UI.PlayerDamageVignetteView>();
                vignetteView.Initialize(playerView.EventBus, hudFullBleedRoot);
            }

            var gemCounterGo = new GameObject("GemCounterHUD");
            var gemCounterView = gemCounterGo.AddComponent<InGameGemCounterHudView>();
            gemCounterView.Initialize(playerView.EventBus, hudView.Components);

            var bossBarGo = new GameObject("BossHealthBarUI");
            var bossBarView = bossBarGo.AddComponent<BossHealthBarView>();
            bossBarView.Initialize(playerView.EventBus);

            var chestManagerGo = new GameObject("TreasureChestManager");
            var chestManagerView = chestManagerGo.AddComponent<Chests.TreasureChestManagerView>();
            chestManagerView.Initialize(playerView, rewardManager);

            var chestPopupGo = new GameObject("TreasureChestPopupUI");
            var chestPopupView = chestPopupGo.AddComponent<Chests.TreasureChestPopupView>();
            chestPopupView.Initialize(playerView.EventBus);

            var pauseGo = new GameObject("PauseMenuUI");
            var pauseView = pauseGo.AddComponent<PauseMenuUiView>();
            pauseView.SetSettingsDialog(settingsDialogView);
            pauseView.Initialize(_gameSession, playerView.EventBus);

            var gameOverGo = new GameObject("GameOverUI");
            var gameOverView = gameOverGo.AddComponent<GameOverResultUiView>();
            gameOverView.Initialize(_gameSession, playerView.EventBus, metaShopManager, metaShopUiView, skillTreeManager, skillTreeUiView, gemCounterView);

            // 6.5. Exclusive Stage Victory UI & Celebratory Companion Unlock Popup
            var unlockPopupGo = new GameObject("CompanionUnlockUI");
            var unlockPopupView = unlockPopupGo.AddComponent<UI.CompanionUnlockPopupView>();
            unlockPopupView.Initialize(playerView.EventBus, hudGo.transform);

            var victoryGo = new GameObject("StageVictoryUI");
            var victoryView = victoryGo.AddComponent<UI.StageVictoryUiView>();
            victoryView.Initialize(_gameSession, metaShopManager, skillTreeManager, skillTreeUiView, gemCounterView, hudGo.transform, unlockPopupView);
            spawnerView.SetVictoryUiView(victoryView);
            spawnerView.SetSkillTreeManager(skillTreeManager);

            // 6.8. AI Companion Manager & 3-Hero Real-Time Party Switch Controller
            var companionGo = new GameObject("CompanionManager");
            var companionManager = companionGo.AddComponent<CompanionManagerView>();
            companionManager.Initialize(playerView, spawnerView, projManagerView, playerView.EventBus, skillTreeManager);

            var partySwitchGo = new GameObject("PartySwitchController");
            var partySwitchCtrl = partySwitchGo.AddComponent<Player.PartySwitchController>();
            partySwitchCtrl.Initialize(playerView, companionManager, spawnerView, projManagerView, soundView, hudView, playerView.EventBus);
            companionManager.OnCompanionsChanged += partySwitchCtrl.SyncUnlockFromCompanions;

            // 6.8.1 Companion Tactics Button & 3-Hero Party Portrait HUD
            if (hudCanvas != null)
            {
                var tacticsBtnGo = new GameObject("CompanionTacticsButton");
                var tacticsBtnView = tacticsBtnGo.AddComponent<UI.CompanionTacticsButtonView>();
                tacticsBtnView.Initialize(hudCanvas, companionManager, playerView.EventBus, spawnerView);

                var partyHudGo = new GameObject("PartyHudView");
                var partyHudView = partyHudGo.AddComponent<UI.PartyHudView>();
                partyHudView.Initialize(hudCanvas, partySwitchCtrl, playerView.EventBus);
            }

            // 6.9. Side-Scrolling Dimension Mode Controller
            var sideScrollGo = new GameObject("SideScrollModeController");
            var sideScrollCtrl = sideScrollGo.AddComponent<SideScroll.SideScrollModeController>();
            sideScrollCtrl.Initialize(playerView, companionManager, spawnerView, victoryView, camFollow, _gameSession, gemManagerView.DomainManager, gameOverView);

            // 6.10. Act 2: Bastion Defense Controller & Arcane Core Warning Vignette
            var bastionGo = new GameObject("BastionDefenseController");
            var bastionCtrl = bastionGo.AddComponent<Bastion.BastionDefenseController>();
            bastionCtrl.Initialize(playerView, spawnerView, enemyProjManagerView, victoryView, gameOverView, _gameSession, playerView.EventBus);

            if (hudFullBleedRoot != null)
            {
                var coreVignetteGo = new GameObject("ArcaneCoreWarningVignetteUI", typeof(RectTransform));
                var coreVignetteView = coreVignetteGo.AddComponent<Bastion.ArcaneCoreWarningVignetteView>();
                coreVignetteView.Initialize(playerView.EventBus, hudFullBleedRoot);
            }

            // 6.11. Act 2 Step 5: Rail Shooter Escape Controller & Carriage HUD
            var carriageProgressBarGo = new GameObject("CarriageEscapeProgressBarUI", typeof(RectTransform));
            var carriageProgressBarView = carriageProgressBarGo.AddComponent<Bastion.CarriageEscapeProgressBarView>();
            carriageProgressBarView.Initialize(playerView.EventBus, hudSafeAreaRoot);

            // 6.12. 30-Second Interactive Onboarding Tutorial (First-Run Auto, Replayable via Settings)
            var tutorialGo = new GameObject("OnboardingTutorialUI");
            var tutorialView = tutorialGo.AddComponent<UI.OnboardingTutorialUiView>();
            tutorialView.Initialize(unifiedSaveManager, playerView, dashController, playerView.EventBus);

            var railShooterGo = new GameObject("RailShooterEscapeController");
            var railShooterCtrl = railShooterGo.AddComponent<Bastion.RailShooterEscapeController>();
            railShooterCtrl.Initialize(playerView, companionManager, spawnerView, enemyProjManagerView, victoryView, gameOverView, carriageProgressBarView, playerView.EventBus);

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            // 7. Developer Skill Selector & Cheat Console UI (Editor/Development builds only)
            var devConsoleGo = new GameObject("DevSkillSelectorUI");
            var devConsoleView = devConsoleGo.AddComponent<DevSkillSelectorUiView>();
            devConsoleView.Initialize(playerView, rewardManager, levelSystem, _gameSession, spawnerView, companionManager, skillTreeManager);
            devConsoleView.Hide(); // Hidden until Dev Mode is enabled

            // 7-2. Skill Tuning Sandbox UI (Editor/Development builds only)
            var skillTuningGo = new GameObject("SkillTuningUI");
            var skillTuningView = skillTuningGo.AddComponent<SkillTuningUiView>();
            skillTuningView.Initialize(playerView, rewardManager, spawnerView, levelSystem, gemManagerView.DomainManager);
            skillTuningView.SetupResetController(new HappyShoot.View.UI.SandboxResetContext
            {
                PlayerView = playerView,
                SkillTreeManager = skillTreeManager,
                CompanionManager = companionManager,
                RuneManager = runeManager,
                ForgeStorage = forgeStorage,
                GameSession = _gameSession,
                MetaShopManager = metaShopManager,
                UnifiedSaveManager = unifiedSaveManager
            });
            skillTuningView.Hide();
#endif

            // 8. 3-Hero Expedition Main Menu (Game Start, Magic Forge, Shared Meta Shop & Skill Tree)
            var forgeGo = new GameObject("MagicForgeUI");
            var magicForgeView = forgeGo.AddComponent<HappyShoot.View.Forge.MagicForgeUiView>();
            magicForgeView.Initialize(runeManager, skillTreeManager, forgeStorage);

            var charSelectGo = new GameObject("CharacterSelectUI");
            var charSelectView = charSelectGo.AddComponent<CharacterSelectUiView>();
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

            charSelectView.Initialize((selectedClass, isDevMode, isSkillTestMode, startPhase, startSkillId) =>
            {
                _selectedClass = selectedClass;
                unifiedSaveManager.SetStartingPreferences(selectedClass, startSkillId);

                bool isAct2 = startPhase == 4;
                var startPos = playerView.Entity != null ? playerView.Entity.Position : HappyShoot.Domain.Spatial.Vector2D.Zero;
                var party = ExpeditionPartyBuilder.BuildParty(
                    startPos,
                    playerView.EventBus,
                    skillTreeManager,
                    metaShopManager,
                    runeManager,
                    startingLeader: selectedClass,
                    wizardStartSkillId: startSkillId,
                    unlockAllForAct2: isAct2);

                rewardManager.OnPassiveApplied = (pId, pDef) => party.SyncSharedPassiveToAll(pId, pDef);
                rewardManager.OnPartyHealRequested = ratio => party.HealAllMembers(ratio);

                playerView.BindPartyEntity(party.ActiveLeader, isGameStarted: true);
                partySwitchCtrl.BindParty(party);
                _gameSession.StartGame();
                if (!isSkillTestMode)
                {
                    tutorialView.BeginIfNeeded();
                }
                Debug.Log($"[GameBootstrap] 3-Hero Expedition Ready! Leader: {party.ActiveLeaderClass}, WizardSkill: '{startSkillId}', Act2AllUnlocked: {isAct2}");

#if UNITY_EDITOR || DEVELOPMENT_BUILD
                if (isDevMode)
                {
                    devConsoleView.Show();
                }
#endif

                if (startPhase == 4)
                {
                    Debug.Log("[GameBootstrap] Starting Act 2: Bastion Defense (120s Core Defense) directly!");
                    bastionCtrl.StartBastionDefense();
                }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                else if (startPhase > 1)
                {
                    Debug.Log($"[GameBootstrap] Starting directly in Phase {startPhase} via Dev Mode!");
                    spawnerView.JumpToPhase(startPhase);
                }

                if (isSkillTestMode)
                {
                    spawnerView.IsSpawningSuppressed = true;
                    spawnerView.SpawnTrainingDummies(playerView.Entity.Position, 5);
                    skillTuningView.Show();
                }
#endif
            });

            Debug.Log("[GameBootstrap] Initialization Complete! Press WASD or Arrow Keys to move and survive!");
        }

        private void Update()
        {
            if (_gameSession != null)
            {
                _gameSession.Update(Time.deltaTime);
            }
        }

        private void RegisterAllSkills(SkillRewardManager rewardManager) => SkillRegistryHelper.RegisterAllSkills(rewardManager);

        private void RegisterAllPassives(SkillRewardManager rewardManager) => SkillRegistryHelper.RegisterAllPassives(rewardManager);

        private void RegisterAllEvolutions(SkillEvolutionManager evolutionManager) => SkillRegistryHelper.RegisterAllEvolutions(evolutionManager);
    }
}

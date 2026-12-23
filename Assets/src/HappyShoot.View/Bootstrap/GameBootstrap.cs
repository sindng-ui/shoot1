using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Forge;
using HappyShoot.Domain.Leveling;
using HappyShoot.Domain.Meta;
using HappyShoot.Domain.Progression;
using HappyShoot.Domain.Save;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Skills.Evolution;
using HappyShoot.View.Config;
using HappyShoot.View.Forge;
using HappyShoot.View.Player;
using HappyShoot.View.Save;
using HappyShoot.View.Settings;
using HappyShoot.View.UI;
using HappyShoot.View.UI.Core;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Bootstrap
{
    /// <summary>
    /// Master one-click bootstrapper that configures and launches the entire 2D Survivors-like game loop.
    /// Delegates scene construction to GameBootstrapSystemsFactory and GameBootstrapUiFactory.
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
                if (legacyModule != null) DestroyImmediate(legacyModule);
                if (eventSystem.GetComponent<InputSystemUIInputModule>() == null)
                {
                    eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
                }
            }
        }

        private void Start()
        {
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            if (Application.isMobilePlatform)
            {
                Application.targetFrameRate = 60;
            }
            else
            {
                double refreshHz = Screen.currentResolution.refreshRateRatio.value;
                int targetFps = (refreshHz >= 55.0 && refreshHz <= 240.0)
                    ? Mathf.Clamp(Mathf.RoundToInt((float)refreshHz), 60, 120)
                    : 60;
                Application.targetFrameRate = targetFps;
            }

            Debug.Log("[GameBootstrap] Initializing HappyShoot 2D Game Loop...");

            Domain.Settings.GameSettings.InitializeStorage(new UnityPlayerPrefsSettingsStorage());
            var uiCanvasManager = UiCanvasManager.EnsureInitialized();

            // 1. Core World, Player, Combat & Audio Systems
            var sys = GameBootstrapSystemsFactory.CreateCoreSystems(_selectedClass);
            var playerView = sys.PlayerView;
            var spawnerView = sys.SpawnerView;

            // 2. Unified Save, Forge Runes, Evolution & Skill Rewards
            var unifiedSaveManager = new UnifiedSaveManager(new FileUnifiedSaveStorage());
            FileUnifiedSaveStorage.MigrateLegacyPlayerPrefsIfNeeded(unifiedSaveManager);

            var forgeStorage = new JsonForgeStorage();
            var runeManager = new RuneManager(unifiedSaveManager.Data.Forge, unifiedSaveManager.CreateForgeSaveCallback());
            RuneRegistry.RegisterAll(runeManager);

            var evolutionManager = new SkillEvolutionManager(playerView.EventBus);
            SkillRegistryHelper.RegisterAllEvolutions(evolutionManager);

            var rewardManager = new SkillRewardManager(evolutionManager);
            rewardManager.SkillLevelHook = (skill, lv) =>
            {
                SkillConfigRepository.Instance.ApplyConfigToSkillLevel(skill, lv);
                SkillRegistryHelper.ApplyRuneToSkill(skill, runeManager);
            };
            SkillRegistryHelper.RegisterAllSkills(rewardManager);
            SkillRegistryHelper.RegisterAllPassives(rewardManager);
            RewardIconHelper.PreloadIcons();

            var expCfg = SkillConfigRepository.Instance.GetConfig().Exp;
            var levelSystem = new LevelSystem(playerView.EventBus, 1, expCfg);
            sys.GemManagerView.DomainManager.Config = expCfg;
            spawnerView.SetLevelSystem(levelSystem);
            sys.GemManagerView.DomainManager.OnExpCollected += exp =>
            {
                levelSystem.AddExp(exp);
                playerView.EventBus?.Publish(new PlaySoundEvent(SoundEffectType.GemCollect));
            };

            var levelUiView = new GameObject("LevelUpUI").AddComponent<LevelUpUiView>();
            new GameObject("EvolutionPopupUI").AddComponent<EvolutionPopupView>().Initialize(playerView.EventBus);

            // 3. Meta Progression, Skill Tree & Session State Machine
            var skillTreeManager = new SkillTreeManager(unifiedSaveManager.CreateSkillTreeStorageAdapter());
            SkillTreeRegistry.RegisterAll(skillTreeManager);

            var metaShopManager = new MetaShopManager(unifiedSaveManager.CreateMetaShopStorageAdapter());

            playerView.Entity.Stats = MetaUpgradeApplier.ApplyUpgrades(playerView.Entity.Stats, metaShopManager.SaveData);
            playerView.Entity.Stats = SkillTreeApplier.ApplyStats(playerView.Entity.Stats, skillTreeManager, _selectedClass);
            playerView.Entity.ProgressionFlags = SkillTreeApplier.BuildFlags(skillTreeManager, _selectedClass);

            var skillConfig = SkillConfigRepository.Instance.GetConfig();
            if (skillConfig?.CritStat != null && skillConfig.CritStat.IsCustom)
            {
                var s = playerView.Entity.Stats;
                var c = skillConfig.CritStat;
                playerView.Entity.Stats = new CharacterStats(s.MaxHealth, s.HealthRegen, c.MoveSpeed, c.AttackPowerMultiplier, c.Armor, c.CritChance, c.CritDamageMultiplier, c.CooldownReduction, s.AreaMultiplier, s.ProjectileSpeedMultiplier, s.ExtraProjectiles, s.PickupRadius);
            }

            _gameSession = new GameSessionEntity(playerView.EventBus);
            levelUiView.Initialize(playerView, levelSystem, rewardManager, _gameSession);
            rewardManager.OnBonusGoldGranted = gold => _gameSession.AddGold(gold);

            // 4. HUD, Party, Mode Controllers & Dev/Diagnostics UI
            var ui = GameBootstrapUiFactory.CreateUiAndModeControllers(
                sys, _gameSession, levelSystem, rewardManager,
                skillTreeManager, metaShopManager, runeManager,
                forgeStorage, unifiedSaveManager, uiCanvasManager);

            // 5. Playable Hub Sanctuary (Concept C: World-Tree Sky Sanctuary) & Expedition Launch Callback
            void LaunchExpedition(CharacterClassType selectedClass, bool isDevMode, bool isSkillTestMode, int startPhase, string startSkillId)
            {
                _selectedClass = selectedClass;
                unifiedSaveManager.SetStartingPreferences(selectedClass, startSkillId);

                bool unlockAllHeroes = startPhase >= 4; // Act 2, Act 3, Act 4 & Endless bring the full 3-hero expedition!
                var startPos = Domain.Spatial.Vector2D.Zero;
                var party = ExpeditionPartyBuilder.BuildParty(
                    startPos, playerView.EventBus, skillTreeManager, metaShopManager, runeManager,
                    startingLeader: selectedClass, wizardStartSkillId: startSkillId, unlockAllForAct2: unlockAllHeroes);

                ui.Phase5?.DamageMeter?.Reset();
                ui.Phase5?.AchievementManager?.ResetRunCounters();
                rewardManager.ResetPityCounter();

                rewardManager.OnPassiveApplied = (pId, pDef) => party.SyncSharedPassiveToAll(pId, pDef);
                rewardManager.OnPartyHealRequested = ratio => party.HealAllMembers(ratio);

                playerView.BindPartyEntity(party.ActiveLeader, isGameStarted: true);
                ui.PartySwitchCtrl.BindParty(party);
                ui.Phase10?.EventManagerView?.BeginNewRun(unifiedSaveManager.Data.SelectedAscensionTier);
                _gameSession.StartGame();
                if (!isSkillTestMode) ui.TutorialView.BeginIfNeeded();

                Debug.Log($"[GameBootstrap] 3-Hero Expedition Ready! Leader: {party.ActiveLeaderClass}, WizardSkill: '{startSkillId}', StartPhase: {startPhase}");

#if UNITY_EDITOR || DEVELOPMENT_BUILD
                if (isDevMode) ui.DevConsoleView.Show();
#endif

#if UNITY_EDITOR || DEVELOPMENT_BUILD
                if (isSkillTestMode)
                {
                    _gameSession.EnterSandboxMode();
                    spawnerView.IsSpawningSuppressed = true;
                    spawnerView.SpawnTrainingDummies(playerView.Entity.Position, 5);
                    ui.SkillTuningView.Show();
                    return;
                }
#endif

                if (startPhase == 4)
                {
                    Debug.Log("[GameBootstrap] Starting Act 2: Bastion Defense (120s Core Defense)!");
                    ui.BastionCtrl.StartBastionDefense();
                }
                else if (startPhase == 5)
                {
                    Debug.Log("[GameBootstrap] Starting Act 3: Volcanic Caldera!");
                    ui.Phase5?.CampaignCtrl?.StartAct3Volcano();
                }
                else if (startPhase == 6)
                {
                    Debug.Log("[GameBootstrap] Starting Act 4: Void Citadel!");
                    ui.Phase5?.CampaignCtrl?.StartAct4VoidCitadel();
                }
                else if (startPhase == 7)
                {
                    Debug.Log("[GameBootstrap] Starting Endless Survival Mode!");
                    ui.Phase5?.EndlessCtrl?.StartEndlessMode();
                }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                else if (startPhase > 1)
                {
                    Debug.Log($"[GameBootstrap] Starting directly in Phase {startPhase} via Dev Mode!");
                    spawnerView.JumpToPhase(startPhase);
                }
#endif
            }

            ui.CharSelectView?.HideSelectScreen();
            ui.HubController.Initialize(
                sys, ui, _gameSession, skillTreeManager, metaShopManager, runeManager,
                unifiedSaveManager, ui.Phase5?.AchievementManager, LaunchExpedition);
            ui.HubController.EnterHub();

            Debug.Log("[GameBootstrap] Initialization Complete! Press WASD or Arrow Keys to move and survive!");
        }

        private void Update()
        {
            if (_gameSession != null)
            {
                _gameSession.Update(Time.deltaTime);
            }
        }
    }
}

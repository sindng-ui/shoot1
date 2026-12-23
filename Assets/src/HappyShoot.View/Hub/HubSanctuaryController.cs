using System;
using UnityEngine;
using UnityEngine.InputSystem;
using HappyShoot.Domain.Achievements;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Forge;
using HappyShoot.Domain.Hub;
using HappyShoot.Domain.Meta;
using HappyShoot.Domain.Progression;
using HappyShoot.Domain.Save;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Background;
using HappyShoot.View.Bootstrap;
using HappyShoot.View.Cameras;
using HappyShoot.View.Player;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Hub
{
    /// <summary>
    /// Master controller for Concept C: World-Tree Sky Sanctuary (Playable Hub Lobby).
    /// Orchestrates free hero movement/dashing, 0-GC island/bridge clamping, proximity facility interaction,
    /// live 3-hero leader swapping, Training Yard scarecrow DPS testing, and 0.65s portal suction launch.
    /// </summary>
    public sealed class HubSanctuaryController : MonoBehaviour
    {
        private const float PortalSuctionDuration = 0.65f;
        private const float PortalAutoTriggerDist = 1.25f;
        private const float PortalAutoRearmDist = 2.15f;

        public static HubSanctuaryController Instance { get; private set; }

        private BootstrappedSystems _sys;
        private BootstrappedUiContext _ui;
        private GameSessionEntity _gameSession;
        private SkillTreeManager _skillTreeManager;
        private MetaShopManager _metaShopManager;
        private RuneManager _runeManager;
        private UnifiedSaveManager _saveManager;
        private AchievementManager _achievementManager;
        private Action<CharacterClassType, bool, bool, int, string> _onLaunchExpedition;

        private readonly HubSanctuarySessionHelper _helper = new HubSanctuarySessionHelper();
        private HubSanctuaryState _state;
        private GameObject _worldRoot;
        private HubWorldVisualBuilder _worldBuilder;
        private HubCampNpcView _campNpcView;
        private HubSanctuaryHudView _hubHud;
        private HubPortalGateUiView _portalGate;
        private PlayerInputHandler _inputHandler;

        private CharacterClassType _activeLeader = CharacterClassType.Wizard;
        private string _selectedStartSkillId = "fireball";
        private Vector2D _lastValidPos = new Vector2D(0f, -1.6f);
        private HubFacilityDefinition _currentNearest;
        private bool _wasInTrainingZone;
        private bool _wasAnyModalOpen;
        private bool _portalAutoArmed = true;

        private bool _isLaunching;
        private float _launchTimer;
        private Vector3 _launchStartPos;
        private CharacterClassType _pendingClass;
        private bool _pendingDevMode;
        private bool _pendingSandbox;
        private int _pendingStartPhase;
        private string _pendingSkillId;

        public bool IsHubActive { get; private set; }
        public HubSanctuaryState DomainState => _state;

        private void Awake()
        {
            if (Instance == null) Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_sys?.PlayerView?.EventBus != null)
            {
                _sys.PlayerView.EventBus.Unsubscribe<MonsterDamagedEvent>(OnHubTrainingDamaged);
            }
        }

        public void Initialize(
            BootstrappedSystems sys,
            BootstrappedUiContext ui,
            GameSessionEntity gameSession,
            SkillTreeManager skillTreeManager,
            MetaShopManager metaShopManager,
            RuneManager runeManager,
            UnifiedSaveManager saveManager,
            AchievementManager achievementManager,
            Action<CharacterClassType, bool, bool, int, string> onLaunchExpedition)
        {
            _sys = sys;
            _ui = ui;
            _gameSession = gameSession;
            _skillTreeManager = skillTreeManager;
            _metaShopManager = metaShopManager;
            _runeManager = runeManager;
            _saveManager = saveManager;
            _achievementManager = achievementManager;
            _onLaunchExpedition = onLaunchExpedition;

            _state = new HubSanctuaryState();
            _activeLeader = saveManager != null ? saveManager.GetSelectedStartingClass() : CharacterClassType.Wizard;
            _selectedStartSkillId = PlayerPrefs.GetString("WizardSelectedStartSkill", "fireball");

            if (_sys?.PlayerView != null)
            {
                _inputHandler = _sys.PlayerView.GetComponent<PlayerInputHandler>();
                _sys.PlayerView.EventBus?.Subscribe<MonsterDamagedEvent>(OnHubTrainingDamaged);
            }

            if (_ui != null)
            {
                if (_ui.MagicForgeView != null) _ui.MagicForgeView.OnClosed += OnFacilityModalClosed;
                if (_ui.MetaShopUiView != null) _ui.MetaShopUiView.OnShopClosed += OnFacilityModalClosed;
                if (_ui.SkillTreeUiView != null) _ui.SkillTreeUiView.OnSkillTreeClosed += OnFacilityModalClosed;
                if (_ui.Phase5?.AchievementDialog != null) _ui.Phase5.AchievementDialog.OnClosed += OnFacilityModalClosed;
            }
        }

        public void EnterHub()
        {
            if (_sys == null || _sys.PlayerView == null) return;

            IsHubActive = true;
            _isLaunching = false;
            _portalAutoArmed = true;
            _wasInTrainingZone = false;
            _state.ResetTrainingDps();

            _gameSession?.EnterHubSanctuary();
            TimeScaleManager.PopPause("title_menu");
            BackgroundManager.Instance?.SetTilesVisible(false);
            AimReticleView.SuppressInHub = true;

            _helper.SetCombatHudVisible(_sys, visible: false);
            EnsureHubVisualsAndUi();
            _worldRoot.SetActive(true);
            _hubHud.SetVisible(true);

            _lastValidPos = new Vector2D(0f, -1.6f);
            _helper.ApplyHubHeroSetup(_sys, _metaShopManager, _skillTreeManager, _runeManager, _activeLeader, _selectedStartSkillId, _lastValidPos, false);
            _sys.PlayerView.Entity.SetPosition(_lastValidPos);
            _sys.PlayerView.transform.position = new Vector3(_lastValidPos.X, _lastValidPos.Y, 0f);
            _sys.PlayerView.transform.localScale = Vector3.one * 0.9f;
            _sys.PlayerView.transform.rotation = Quaternion.identity;
            _sys.PlayerView.IsGameStarted = true;
            if (_inputHandler != null) _inputHandler.IsInputLocked = false;
            if (_sys.CamFollow != null)
            {
                _sys.CamFollow.TargetOrthoSize = 9.6f;
                _sys.CamFollow.SnapToTarget();
            }

            SpawnTrainingZoneDummies();
            RefreshProgressVisuals();
        }

        public void RefreshProgressVisuals()
        {
            if (!IsHubActive) return;

            _saveManager?.SyncSkillTreeGoldToMeta();
            bool constellationUnlocked = _skillTreeManager != null && _skillTreeManager.ClearCount >= 1;
            bool warriorUnlocked = _skillTreeManager != null && _skillTreeManager.IsWarriorUnlocked;
            bool rangerUnlocked = _skillTreeManager != null && _skillTreeManager.IsRangerUnlocked;

            var badges = _helper.ComputeBadges(_metaShopManager, _runeManager, _skillTreeManager, _achievementManager, constellationUnlocked);
            _worldBuilder?.RefreshConstellationAltarVisual(constellationUnlocked);
            _worldBuilder?.RefreshPortalActOrbs(
                _saveManager != null && _saveManager.IsActUnlocked(GameAct.Act2),
                _saveManager != null && _saveManager.IsActUnlocked(GameAct.Act3),
                _saveManager != null && _saveManager.IsActUnlocked(GameAct.Act4));

            if (_worldBuilder != null)
            {
                foreach (var kvp in _worldBuilder.Interactables)
                {
                    var view = kvp.Value;
                    view.SetLockedState(!_state.IsFacilityUnlocked(view.Definition, constellationUnlocked));
                    view.SetAlertVisible(_state.HasFacilityAlert(view.Definition, badges));
                }
            }

            _campNpcView?.SyncForLeader(_activeLeader, warriorUnlocked, rangerUnlocked);

            int gold = _skillTreeManager != null ? _skillTreeManager.GetGoldCount() : 0;
            int ruby = _skillTreeManager != null ? _skillTreeManager.GetGemCount(GemType.Ruby) : 0;
            int emerald = _skillTreeManager != null ? _skillTreeManager.GetGemCount(GemType.Emerald) : 0;
            int amethyst = _skillTreeManager != null ? _skillTreeManager.GetGemCount(GemType.Amethyst) : 0;
            _hubHud?.RefreshWallet(gold, ruby, emerald, amethyst);
            _hubHud?.RefreshLeaderBanner(_activeLeader, _selectedStartSkillId);
            _hubHud?.RefreshAlerts(badges);
        }

        private void EnsureHubVisualsAndUi()
        {
            if (_worldRoot == null)
            {
                _worldRoot = new GameObject("HubSanctuaryWorldRoot");
                _worldBuilder = _worldRoot.AddComponent<HubWorldVisualBuilder>();
                _worldBuilder.BuildWorld(_sys.MainCamera, _state.Registry);

                var campGo = new GameObject("HubCampNpcManager");
                _campNpcView = campGo.AddComponent<HubCampNpcView>();
                _campNpcView.Initialize(_worldRoot.transform, _sys.PlayerView.transform);
            }

            if (_hubHud == null)
            {
                var hudGo = new GameObject("HubSanctuaryHud");
                _hubHud = hudGo.AddComponent<HubSanctuaryHudView>();
                _hubHud.Initialize(
                    InteractWithNearestFacility, OpenForge, OpenShop, OpenConstellation,
                    OpenAchievements, OpenPortalGate, () => _ui?.SettingsDialogView?.Show(), HubSanctuarySessionHelper.QuitApplication, CycleNextLeader);
            }

            if (_portalGate == null)
            {
                var gateGo = new GameObject("HubPortalGateUI");
                _portalGate = gateGo.AddComponent<HubPortalGateUiView>();
                _portalGate.Initialize(_saveManager, _achievementManager, _activeLeader, BeginPortalSuctionLaunch, SetActiveLeader, OnStartSkillChanged);
                _portalGate.OnClosed += RefreshProgressVisuals;
            }
        }

        private void OnFacilityModalClosed()
        {
            if (!IsHubActive) return;
            PlayerInputHandler.SuppressActionInputs(0.15f);
            _helper.ApplyHubHeroSetup(_sys, _metaShopManager, _skillTreeManager, _runeManager, _activeLeader, _selectedStartSkillId, _lastValidPos, _wasInTrainingZone);
            RefreshProgressVisuals();
        }

        private void Update()
        {
            if (!IsHubActive) return;

            if (_isLaunching)
            {
                UpdatePortalSuction(Time.deltaTime);
                return;
            }

            bool modalOpen = _helper.IsAnyHubModalOpen(_ui, _portalGate);
            if (modalOpen != _wasAnyModalOpen)
            {
                _wasAnyModalOpen = modalOpen;
                if (_inputHandler != null) _inputHandler.IsInputLocked = modalOpen;
                if (!modalOpen)
                {
                    PlayerInputHandler.SuppressActionInputs(0.15f);
                    RefreshProgressVisuals();
                }
            }

            HandleKeyboardShortcuts(modalOpen);
            if (!modalOpen) UpdateProximityAndZones();
        }

        private void LateUpdate()
        {
            if (!IsHubActive || _isLaunching || _sys?.PlayerView?.Entity == null) return;

            Vector2D curPos = _sys.PlayerView.Entity.Position;
            Vector2D clamped = _state.WalkableRegion.ClampPosition(_lastValidPos, curPos);
            if (Mathf.Abs(clamped.X - curPos.X) > 0.0001f || Mathf.Abs(clamped.Y - curPos.Y) > 0.0001f)
            {
                _sys.PlayerView.Entity.SetPosition(clamped);
                _sys.PlayerView.transform.position = new Vector3(clamped.X, clamped.Y, _sys.PlayerView.transform.position.z);
            }
            _lastValidPos = clamped;
        }

        private void HandleKeyboardShortcuts(bool modalOpen)
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.escapeKey.wasPressedThisFrame)
            {
                if (_helper.CloseTopModalIfAny(_ui, _portalGate)) return;
                _ui?.SettingsDialogView?.Show();
                return;
            }
            if (modalOpen) return;

            if (kb.eKey.wasPressedThisFrame || kb.fKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)
            {
                InteractWithNearestFacility();
                return;
            }

            if (kb.digit1Key.wasPressedThisFrame) SetActiveLeader(CharacterClassType.Wizard);
            else if (kb.digit2Key.wasPressedThisFrame) SetActiveLeader(CharacterClassType.Warrior);
            else if (kb.digit3Key.wasPressedThisFrame) SetActiveLeader(CharacterClassType.Ranger);
            else if (kb.tabKey.wasPressedThisFrame) CycleNextLeader();
        }

        private void UpdateProximityAndZones()
        {
            Vector2D pos = _sys.PlayerView.Entity.Position;
            bool inTraining = _state.WalkableRegion.IsInsideTrainingZone(pos);
            if (inTraining != _wasInTrainingZone)
            {
                _wasInTrainingZone = inTraining;
                _sys.PlayerView.Entity.SuppressSkills = !inTraining;
                _hubHud?.SetTrainingDpsVisible(inTraining);
                if (!inTraining) _sys.ProjManagerView?.ClearAll();
                else _state.ResetTrainingDps();
            }
            if (inTraining)
            {
                _hubHud?.UpdateTrainingDps(_state.GetRollingDps(Time.unscaledTime), _state.TotalTrainingDamage);
            }

            var nearest = _state.FindNearestInteractable(pos);
            if (!ReferenceEquals(nearest, _currentNearest))
            {
                if (_currentNearest != null && _worldBuilder.Interactables.TryGetValue(_currentNearest.Id, out var oldView))
                    oldView.SetHighlighted(false);
                _currentNearest = nearest;
                bool locked = nearest != null && !_state.IsFacilityUnlocked(nearest, _skillTreeManager != null && _skillTreeManager.ClearCount >= 1);
                if (nearest != null && _worldBuilder.Interactables.TryGetValue(nearest.Id, out var newView))
                    newView.SetHighlighted(true);
                _hubHud?.SetPrompt(nearest, locked);
            }

            var portalDef = _state.Registry.FindById("battle_portal");
            if (portalDef != null)
            {
                float dx = pos.X - portalDef.Position.X;
                float dy = pos.Y - portalDef.Position.Y;
                float distSq = dx * dx + dy * dy;
                if (_portalAutoArmed && distSq <= PortalAutoTriggerDist * PortalAutoTriggerDist)
                {
                    _portalAutoArmed = false;
                    OpenPortalGate();
                }
                else if (!_portalAutoArmed && distSq >= PortalAutoRearmDist * PortalAutoRearmDist)
                {
                    _portalAutoArmed = true;
                }
            }
        }

        private void InteractWithNearestFacility()
        {
            if (_currentNearest == null || _helper.IsAnyHubModalOpen(_ui, _portalGate)) return;
            switch (_currentNearest.Type)
            {
                case HubFacilityType.BattlePortal: OpenPortalGate(); break;
                case HubFacilityType.MagicForge: OpenForge(); break;
                case HubFacilityType.ExpeditionShop: OpenShop(); break;
                case HubFacilityType.ConstellationAltar: OpenConstellation(); break;
                case HubFacilityType.TrophyBoard: OpenAchievements(); break;
                case HubFacilityType.Campfire: CycleNextLeader(); break;
                case HubFacilityType.TrainingYard: CycleTrainingStartSkill(); break;
                case HubFacilityType.ExpansionSlot:
                    _hubHud?.ShowToast("확장 성역 슬롯 — 향후 새로운 마을 컨텐츠가 이곳에 건설됩니다!");
                    break;
            }
        }

        private void OpenForge() => _ui?.MagicForgeView?.Show();
        private void OpenShop() { _saveManager?.SyncSkillTreeGoldToMeta(); _ui?.MetaShopUiView?.ShowShop(); }
        private void OpenAchievements() => _ui?.Phase5?.AchievementDialog?.Show();
        private void OpenPortalGate() { _portalGate?.SyncLeader(_activeLeader); _portalGate?.Show(); }

        private void OpenConstellation()
        {
            if (_skillTreeManager == null || _skillTreeManager.ClearCount < 1)
            {
                _hubHud?.ShowToast("성좌 관측 제단은 Act 1의 3보스를 클리어하면 개방됩니다!");
                return;
            }
            _ui?.SkillTreeUiView?.Show(_activeLeader);
        }

        private void CycleNextLeader() => SetActiveLeader(_activeLeader switch
        {
            CharacterClassType.Wizard => CharacterClassType.Warrior,
            CharacterClassType.Warrior => CharacterClassType.Ranger,
            _ => CharacterClassType.Wizard
        });

        private void CycleTrainingStartSkill()
        {
            string next = _selectedStartSkillId switch { "fireball" => "blizzard", "blizzard" => "chain_lightning", _ => "fireball" };
            PlayerPrefs.SetString("WizardSelectedStartSkill", next);
            PlayerPrefs.Save();
            OnStartSkillChanged(next);
            _hubHud?.ShowToast($"마법사 시작 스킬 전환: {(next == "blizzard" ? "블리자드" : next == "chain_lightning" ? "연쇄 번개" : "화염구")}");
        }

        private void SetActiveLeader(CharacterClassType cls)
        {
            if (_activeLeader == cls && _sys?.PlayerView?.ClassType == cls) return;
            _activeLeader = cls;
            PlayerPrefs.SetInt("SelectedHeroClass", (int)cls);
            PlayerPrefs.Save();

            _helper.ApplyHubHeroSetup(_sys, _metaShopManager, _skillTreeManager, _runeManager, cls, _selectedStartSkillId, _lastValidPos, _wasInTrainingZone);
            _sys.PlayerView?.RigView?.TriggerHappyExpression(1.3f);
            _campNpcView?.TriggerLeaderSwapCheer();
            _portalGate?.SyncLeader(cls);
            RefreshProgressVisuals();
        }

        private void OnStartSkillChanged(string skillId)
        {
            if (string.IsNullOrEmpty(skillId)) return;
            _selectedStartSkillId = skillId;
            _helper.ApplyHubHeroSetup(_sys, _metaShopManager, _skillTreeManager, _runeManager, _activeLeader, _selectedStartSkillId, _lastValidPos, _wasInTrainingZone);
            RefreshProgressVisuals();
        }

        private void SpawnTrainingZoneDummies()
        {
            if (_sys?.SpawnerView == null) return;
            _sys.SpawnerView.IsSpawningSuppressed = true;
            _sys.SpawnerView.ClearAllMonstersAndBosses();
            var scarecrowSprite = HubFacilitySpriteFactory.GetTrainingTargetSprite();
            _sys.SpawnerView.SpawnStaticHubDummy(new Vector2D(13.8f, -3.55f), scarecrowSprite);
            _sys.SpawnerView.SpawnStaticHubDummy(new Vector2D(15.2f, -3.75f), scarecrowSprite);
        }

        private void OnHubTrainingDamaged(MonsterDamagedEvent evt)
        {
            if (IsHubActive && _wasInTrainingZone) _state.RecordTrainingDamage(evt.Damage, Time.unscaledTime);
        }

        private void BeginPortalSuctionLaunch(CharacterClassType selectedClass, bool isDevMode, bool isSkillTestMode, int startPhase, string startSkillId)
        {
            _pendingClass = selectedClass;
            _pendingDevMode = isDevMode;
            _pendingSandbox = isSkillTestMode;
            _pendingStartPhase = startPhase;
            _pendingSkillId = startSkillId;

            _isLaunching = true;
            _launchTimer = PortalSuctionDuration;
            _launchStartPos = _sys.PlayerView.transform.position;
            if (_inputHandler != null) _inputHandler.IsInputLocked = true;
            _sys.DashController?.CancelDash();
            _hubHud?.SetVisible(false);

            _sys.PlayerView?.EventBus?.Publish(new PlaySoundEvent(SoundEffectType.WeaponEvolve));
            _sys.CamFollow?.TriggerShake("meteor_strike", 0.45f, 0.22f);
        }

        private void UpdatePortalSuction(float dt)
        {
            _launchTimer -= dt;
            float progress = Mathf.Clamp01(1f - (_launchTimer / PortalSuctionDuration));
            Vector3 target = _worldBuilder != null ? _worldBuilder.PortalVortexWorldPos : new Vector3(0f, 6.2f, 0f);
            _helper.ApplyPortalSuctionFrame(_sys, _launchStartPos, target, progress, dt);
            if (_launchTimer <= 0f) ExitHubAndLaunchBattle();
        }

        private void ExitHubAndLaunchBattle()
        {
            _isLaunching = false;
            IsHubActive = false;

            if (_worldRoot != null) _worldRoot.SetActive(false);
            _hubHud?.SetVisible(false);
            _portalGate?.Hide();

            _helper.RestoreBattleStateFromHub(_sys, _inputHandler);
            _onLaunchExpedition?.Invoke(_pendingClass, _pendingDevMode, _pendingSandbox, _pendingStartPhase, _pendingSkillId);
        }
    }
}

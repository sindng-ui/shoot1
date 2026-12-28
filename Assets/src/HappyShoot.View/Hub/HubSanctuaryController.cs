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
using HappyShoot.View.Bootstrap;
using HappyShoot.View.Cameras;
using HappyShoot.View.Flow;
using HappyShoot.View.Player;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Hub
{
    /// <summary>
    /// IGameModeController for Concept C: World-Tree Sky Sanctuary (Playable Hub Lobby).
    /// Orchestrates free hero movement/dashing, 0-GC island/bridge clamping, proximity facility interaction,
    /// live 3-hero leader swapping, Training Yard scarecrow DPS testing, and 0.65s portal suction launch
    /// using type-safe ExpeditionLaunchRequest and zero global singletons.
    /// </summary>
    public sealed class HubSanctuaryController : MonoBehaviour, IGameModeController
    {
        private const float PortalSuctionDuration = 0.65f;
        private const float PortalAutoTriggerDist = 1.25f;
        private const float PortalAutoRearmDist = 2.15f;

        private BootstrappedSystems _sys;
        private BootstrappedUiContext _ui;
        private GameSessionEntity _gameSession;
        private SkillTreeManager _skillTreeManager;
        private MetaShopManager _metaShopManager;
        private RuneManager _runeManager;
        private UnifiedSaveManager _saveManager;
        private AchievementManager _achievementManager;
        private Action<ExpeditionLaunchRequest> _onLaunchExpedition;

        private readonly HubSanctuarySessionHelper _helper = new HubSanctuarySessionHelper();
        private HubSanctuaryState _state;
        private GameObject _worldRoot;
        private HubWorldVisualBuilder _worldBuilder;
        private HubCampNpcView _campNpcView;
        private HubSanctuaryHudView _hubHud;
        private HubPortalGateUiView _portalGate;
        private HubSquadLoadoutUiView _squadLoadout;
        private PlayerInputHandler _inputHandler;

        private CharacterClassType _activeLeader = CharacterClassType.Wizard;
        private string _selectedStartSkillId = ExpeditionLaunchRequest.DefaultWizardStartSkillId;
        private Vector2D _lastValidPos = new Vector2D(0f, -1.6f);
        private HubFacilityDefinition _currentNearest;
        private bool _wasInTrainingZone;
        private bool _wasAnyModalOpen;
        private bool _portalAutoArmed = true;

        private bool _isLaunching;
        private float _launchTimer;
        private Vector3 _launchStartPos;
        private ExpeditionLaunchRequest _pendingLaunchRequest;

        public GamePlayMode ModeId => GamePlayMode.HubSanctuary;
        public GameAct DefaultAct => GameAct.Act1;
        public bool IsModeActive => IsHubActive;
        public bool IsHubActive { get; private set; }
        public HubSanctuaryState DomainState => _state;

        private void OnDestroy()
        {
            HubExpeditionPreferences.OnPreferencesChanged -= RefreshProgressVisuals;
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
            Action<ExpeditionLaunchRequest> onLaunchExpedition)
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
            _selectedStartSkillId = HubSanctuarySessionHelper.GetSavedStartSkillForClass(saveManager, _activeLeader);
            HubExpeditionPreferences.OnPreferencesChanged += RefreshProgressVisuals;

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
                if (_ui.Campaign?.AchievementDialog != null) _ui.Campaign.AchievementDialog.OnClosed += OnFacilityModalClosed;
            }
        }

        public void Enter(in ModeTransitionContext ctx) => EnterHub();

        public void Exit()
        {
            if (!IsHubActive && !_isLaunching) return;
            _isLaunching = false;
            IsHubActive = false;
            _wasAnyModalOpen = false;

            if (_worldRoot != null) _worldRoot.SetActive(false);
            _hubHud?.SetVisible(false);
            _portalGate?.Hide();
            _squadLoadout?.Hide();

            _helper.RestoreBattleStateFromHub(_sys, _inputHandler);
        }

        public void ResetForNewRun()
        {
            _isLaunching = false;
            _wasInTrainingZone = false;
            _wasAnyModalOpen = false;
            _portalAutoArmed = true;
            _state?.ResetTrainingDps();
        }

        public void EnterHub()
        {
            if (_sys == null || _sys.PlayerView == null) return;

            IsHubActive = true;
            _isLaunching = false;
            _portalAutoArmed = true;
            _wasInTrainingZone = false;
            _wasAnyModalOpen = false;
            _state.ResetTrainingDps();

            _gameSession?.EnterHubSanctuary();
            TimeScaleManager.PopPause("title_menu");
            _sys.BackgroundManager?.SetTilesVisible(false);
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

            _helper.SpawnTrainingZoneDummies(_sys);
            RefreshProgressVisuals();
        }

        public void RefreshProgressVisuals()
        {
            if (!IsHubActive) return;
            _helper.SyncHubProgressVisuals(
                _state, _worldBuilder, _campNpcView, _hubHud,
                _metaShopManager, _runeManager, _skillTreeManager, _achievementManager, _saveManager,
                _activeLeader, _selectedStartSkillId, _currentNearest);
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
                    OpenAchievements, LaunchCurrentExpedition, () => _ui?.SettingsDialogView?.Show(),
                    HubSanctuarySessionHelper.QuitApplication, CycleNextLeader, OpenDestinationPicker, OpenSquadLoadout);
            }

            if (_portalGate == null)
            {
                var gateGo = new GameObject("HubPortalGateUI");
                _portalGate = gateGo.AddComponent<HubPortalGateUiView>();
                _portalGate.Initialize(_saveManager, _achievementManager, LaunchCurrentExpedition, _ => RefreshProgressVisuals());
                _portalGate.SetOpenChallengeCallback(() => _ui?.SeededChallengeView?.Show());
                _portalGate.OnClosed += RefreshProgressVisuals;
            }

            if (_squadLoadout == null)
            {
                var squadGo = new GameObject("HubSquadLoadoutUI");
                _squadLoadout = squadGo.AddComponent<HubSquadLoadoutUiView>();
                _squadLoadout.Initialize(_activeLeader, SetActiveLeader, OnStartSkillChanged, cls => HubSanctuarySessionHelper.GetSavedStartSkillForClass(_saveManager, cls));
                _squadLoadout.OnClosed += RefreshProgressVisuals;
            }
        }

        private void OnFacilityModalClosed()
        {
            if (!IsHubActive) return;
            PlayerInputHandler.SuppressActionInputs(0.15f);
            _helper.ApplyHubHeroSetup(_sys, _metaShopManager, _skillTreeManager, _runeManager, _activeLeader, _selectedStartSkillId, _lastValidPos, _wasInTrainingZone);
            RefreshProgressVisuals();
        }

        public void Tick(float dt)
        {
            if (!IsHubActive) return;

            if (_isLaunching)
            {
                UpdatePortalSuction(dt);
                return;
            }

            bool modalOpen = _helper.IsAnyHubModalOpen(_ui, _portalGate, _squadLoadout);
            if (modalOpen != _wasAnyModalOpen)
            {
                _wasAnyModalOpen = modalOpen;
                _hubHud?.SetPromptSuppressed(modalOpen);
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
                if (_helper.CloseTopModalIfAny(_ui, _portalGate, _squadLoadout)) return;
                _ui?.SettingsDialogView?.Show();
                return;
            }
            if (modalOpen) return;

            if (kb.eKey.wasPressedThisFrame || kb.fKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)
            {
                InteractWithNearestFacility();
                return;
            }

            if (kb.rKey.wasPressedThisFrame) { OpenDestinationPicker(); return; }
            if (kb.bKey.wasPressedThisFrame) { _ui?.CodexView?.Show(); return; }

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
                _hubHud?.SetPrompt(
                    nearest,
                    locked,
                    HubExpeditionPreferences.SelectedTarget,
                    HubExpeditionPreferences.HasAlternativeDestinationOrAscension(_saveManager));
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
                    LaunchCurrentExpedition();
                }
                else if (!_portalAutoArmed && distSq >= PortalAutoRearmDist * PortalAutoRearmDist)
                {
                    _portalAutoArmed = true;
                }
            }
        }

        private void InteractWithNearestFacility()
        {
            if (_currentNearest == null || _helper.IsAnyHubModalOpen(_ui, _portalGate, _squadLoadout)) return;
            switch (_currentNearest.Type)
            {
                case HubFacilityType.BattlePortal: LaunchCurrentExpedition(); break;
                case HubFacilityType.MagicForge: OpenForge(); break;
                case HubFacilityType.ExpeditionShop: OpenShop(); break;
                case HubFacilityType.ConstellationAltar: OpenConstellation(); break;
                case HubFacilityType.TrophyBoard: OpenAchievements(); break;
                case HubFacilityType.Campfire: OpenSquadLoadout(); break;
                case HubFacilityType.TrainingYard: CycleTrainingStartSkill(); break;
                case HubFacilityType.ExpansionSlot: _ui?.CodexView?.Show(); break;
            }
        }

        public void LaunchSeededChallenge(Domain.LevelDesign.SeededChallengeDescriptor desc)
        {
            if (_isLaunching) return;
            string wizardSkill = HubSanctuarySessionHelper.GetSavedStartSkillForClass(_saveManager, CharacterClassType.Wizard);
            var req = ExpeditionLaunchRequest.CreateForSeededChallenge(in desc, _activeLeader, wizardSkill, _selectedStartSkillId);
            _portalGate?.Hide();
            _squadLoadout?.Hide();
            BeginPortalSuctionLaunch(req);
        }

        private void OpenForge() => _ui?.MagicForgeView?.Show();
        private void OpenShop() { _saveManager?.SyncSkillTreeGoldToMeta(); _ui?.MetaShopUiView?.ShowShop(); }
        private void OpenAchievements() => _ui?.Campaign?.AchievementDialog?.Show();
        private void OpenDestinationPicker() => _portalGate?.Show();
        private void OpenSquadLoadout() => _squadLoadout?.Show(_activeLeader, _selectedStartSkillId);

        public void LaunchCurrentExpedition()
        {
            if (_isLaunching) return;
            var target = HubExpeditionPreferences.ValidateUnlockedTarget(_saveManager);
            int ascTier = _saveManager != null ? _saveManager.Data.SelectedAscensionTier : 0;
            string wizardSkill = HubSanctuarySessionHelper.GetSavedStartSkillForClass(_saveManager, CharacterClassType.Wizard);
            var request = HubExpeditionPreferences.BuildLaunchRequest(target, _activeLeader, wizardSkill, ascTier, _selectedStartSkillId);
            PlayerPrefs.SetInt("SelectedHeroClass", (int)_activeLeader);
            PlayerPrefs.Save();
            _portalGate?.Hide();
            _squadLoadout?.Hide();
            BeginPortalSuctionLaunch(request);
        }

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
            string next = HubSanctuarySessionHelper.CycleStartSkillForClass(_saveManager, _activeLeader, _selectedStartSkillId, out string label);
            OnStartSkillChanged(next);
            _hubHud?.ShowToast($"시작 스킬 전환: {label}");
        }

        private void SetActiveLeader(CharacterClassType cls)
        {
            if (_activeLeader == cls && _sys?.PlayerView?.ClassType == cls) return;
            _activeLeader = cls;
            _selectedStartSkillId = HubSanctuarySessionHelper.GetSavedStartSkillForClass(_saveManager, cls);
            PlayerPrefs.SetInt("SelectedHeroClass", (int)cls);
            PlayerPrefs.Save();

            _helper.ApplyHubHeroSetup(_sys, _metaShopManager, _skillTreeManager, _runeManager, cls, _selectedStartSkillId, _lastValidPos, _wasInTrainingZone);
            _sys.PlayerView?.RigView?.TriggerHappyExpression(1.3f);
            _campNpcView?.TriggerLeaderSwapCheer();
            RefreshProgressVisuals();
        }

        private void OnStartSkillChanged(string skillId)
        {
            if (string.IsNullOrEmpty(skillId)) return;
            _selectedStartSkillId = skillId;
            HubSanctuarySessionHelper.SaveStartSkillForClass(_saveManager, _activeLeader, skillId);
            _helper.ApplyHubHeroSetup(_sys, _metaShopManager, _skillTreeManager, _runeManager, _activeLeader, _selectedStartSkillId, _lastValidPos, _wasInTrainingZone);
            RefreshProgressVisuals();
        }

        private void OnHubTrainingDamaged(MonsterDamagedEvent evt)
        {
            if (IsHubActive && _wasInTrainingZone) _state.RecordTrainingDamage(evt.Damage, Time.unscaledTime);
        }

        private void BeginPortalSuctionLaunch(ExpeditionLaunchRequest request)
        {
            _pendingLaunchRequest = request;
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
            if (_onLaunchExpedition != null)
            {
                _onLaunchExpedition.Invoke(_pendingLaunchRequest);
            }
            else
            {
                Exit();
            }
        }
    }
}

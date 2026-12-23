using UnityEngine;
using UnityEngine.InputSystem;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Session;
using HappyShoot.View.Audio;
using HappyShoot.View.Bastion;
using HappyShoot.View.Cameras;
using HappyShoot.View.Companion;
using HappyShoot.View.Monsters;
using HappyShoot.View.Projectiles;
using HappyShoot.View.SideScroll;
using HappyShoot.View.UI;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Player
{
    /// <summary>
    /// Coordinates real-time 3-hero leader switching (PC: 1/2/3/Tab, Gamepad: LB/RB, Mobile: PartyHudView click).
    /// Synchronizes PlayerView, CompanionManagerView, SoundManagerView, and InGameHudView atomically,
    /// while strictly guarding against paused menus, level-up 1/2/3 selection, side-scroll, and carriage escape.
    /// </summary>
    public class PartySwitchController : MonoBehaviour
    {
        private ExpeditionParty _party;
        private PlayerView _playerView;
        private PlayerDashController _dashController;
        private CompanionManagerView _companionManager;
        private MonsterSpawnerView _spawnerView;
        private ProjectileManagerView _projManager;
        private SoundManagerView _soundView;
        private InGameHudView _hudView;
        private EventBus _eventBus;
        private GameSessionEntity _gameSession;
        private CharacterMotion.PartyTagInChoreographer _tagInChoreographer;

        public ExpeditionParty Party => _party;

        public void SetGameSession(GameSessionEntity session) => _gameSession = session;
        public void SetTagInChoreographer(CharacterMotion.PartyTagInChoreographer choreographer) => _tagInChoreographer = choreographer;

        public void Initialize(
            PlayerView playerView,
            CompanionManagerView companionManager,
            MonsterSpawnerView spawnerView,
            ProjectileManagerView projManager,
            SoundManagerView soundView,
            InGameHudView hudView,
            EventBus eventBus)
        {
            _playerView = playerView;
            _dashController = playerView != null ? playerView.GetComponent<PlayerDashController>() : null;
            _companionManager = companionManager;
            _spawnerView = spawnerView;
            _projManager = projManager;
            _soundView = soundView;
            _hudView = hudView;
            _eventBus = eventBus;

            _eventBus?.Subscribe<LeaderSwitchedEvent>(OnLeaderSwitched);
            _eventBus?.Subscribe<PartyMemberRevivedEvent>(OnPartyMemberRevived);
        }

        public void BindParty(ExpeditionParty party)
        {
            _party = party;
            if (_party == null) return;

            SyncViewsToActiveLeader(triggerEffects: false);
        }

        public void SyncUnlockFromCompanions()
        {
            if (_party == null || _companionManager == null) return;
            if (_companionManager.IsWarriorActive) _party.SetUnlocked(CharacterClassType.Warrior, true);
            if (_companionManager.IsRangerActive) _party.SetUnlocked(CharacterClassType.Ranger, true);
        }

        private void OnDestroy()
        {
            _eventBus?.Unsubscribe<LeaderSwitchedEvent>(OnLeaderSwitched);
            _eventBus?.Unsubscribe<PartyMemberRevivedEvent>(OnPartyMemberRevived);
        }

        private void Update()
        {
            if (_party == null || _playerView == null || !_playerView.IsGameStarted) return;

            // Never tick party switching or read 1/2/3 while paused (prevents LevelUpUiView 1/2/3 conflict!)
            if (TimeScaleManager.IsPaused || Time.timeScale <= 0.0001f) return;

            // Tick ExpeditionParty domain (cooldowns, off-field HP recovery, revive, KO auto-swap)
            _party.Update(Time.deltaTime, _spawnerView?.MonsterGrid, _projManager?.DomainManager);

            // Disable manual switching during Side-Scroll or Rail-Shooter Carriage Escape
            if (IsSwitchingBlockedByMode()) return;

            HandleSwitchInput();
        }

        private bool IsSwitchingBlockedByMode()
        {
            if (_gameSession != null)
            {
                return !_gameSession.AllowPartySwitching;
            }
            if (SideScrollModeController.Instance != null && SideScrollModeController.Instance.IsActive) return true;
            if (RailShooterEscapeController.Instance != null && RailShooterEscapeController.Instance.IsEscapeActive) return true;
            return false;
        }

        private void HandleSwitchInput()
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.digit1Key.wasPressedThisFrame) RequestSwitch(CharacterClassType.Wizard);
                else if (kb.digit2Key.wasPressedThisFrame) RequestSwitch(CharacterClassType.Warrior);
                else if (kb.digit3Key.wasPressedThisFrame) RequestSwitch(CharacterClassType.Ranger);
                else if (kb.tabKey.wasPressedThisFrame) RequestCycleNext();
            }

            var gp = Gamepad.current;
            if (gp != null)
            {
                if (gp.rightShoulder.wasPressedThisFrame || gp.leftShoulder.wasPressedThisFrame)
                {
                    RequestCycleNext();
                }
            }
        }

        /// <summary>
        /// Public entry point callable by PartyHudView clicks/taps (Mobile & Mouse) or hotkeys.
        /// </summary>
        public bool RequestSwitch(CharacterClassType targetClass)
        {
            if (_party == null || _playerView == null || !_playerView.IsGameStarted) return false;
            if (TimeScaleManager.IsPaused || Time.timeScale <= 0.0001f || IsSwitchingBlockedByMode()) return false;

            return _party.TrySwitchLeader(targetClass, _spawnerView?.MonsterGrid, _projManager?.DomainManager);
        }

        public bool RequestCycleNext()
        {
            if (_party == null || _playerView == null || !_playerView.IsGameStarted) return false;
            if (TimeScaleManager.IsPaused || Time.timeScale <= 0.0001f || IsSwitchingBlockedByMode()) return false;

            return _party.CycleNextLeader(_spawnerView?.MonsterGrid, _projManager?.DomainManager);
        }

        public bool ForceSwitchForSandbox(CharacterClassType targetClass)
        {
            if (_party == null || _playerView == null) return false;
            _party.SetUnlocked(targetClass, true);
            if (_party.ActiveLeaderClass == targetClass) return true;
            return _party.TrySwitchLeader(targetClass, _spawnerView?.MonsterGrid, _projManager?.DomainManager, isEmergencyAutoSwap: true);
        }

        public void SyncAfterPartyStateChanged()
        {
            if (_party == null) return;
            SyncViewsToActiveLeader(triggerEffects: false);
        }

        private void OnLeaderSwitched(LeaderSwitchedEvent evt)
        {
            SyncViewsToActiveLeader(triggerEffects: true, evt.TagInTriggered);
            _tagInChoreographer?.HandleLeaderSwitched(evt);
        }

        private void OnPartyMemberRevived(PartyMemberRevivedEvent evt)
        {
            if (_party == null || _companionManager == null) return;
            _companionManager.SyncWithActiveLeader(
                _party.ActiveLeaderClass,
                _party.IsUnlocked(CharacterClassType.Warrior),
                _party.IsUnlocked(CharacterClassType.Ranger),
                _party);
        }

        private void SyncViewsToActiveLeader(bool triggerEffects, bool tagInTriggered = false)
        {
            if (_party == null || _party.ActiveLeader == null) return;
            var newLeader = _party.ActiveLeader;

            if (_dashController == null && _playerView != null) _dashController = _playerView.GetComponent<PlayerDashController>();
            _dashController?.CancelDash();

            _playerView?.BindPartyEntity(newLeader, isGameStarted: _playerView.IsGameStarted);
            _soundView?.BindPlayer(newLeader);
            _companionManager?.RebindOwner(newLeader);
            _companionManager?.SyncWithActiveLeader(
                _party.ActiveLeaderClass,
                _party.IsUnlocked(CharacterClassType.Warrior),
                _party.IsUnlocked(CharacterClassType.Ranger),
                _party);
            _hudView?.UpdateAllUi(immediate: true);

            if (triggerEffects)
            {
                _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.DashWhoosh, 0.85f));
                CameraFollowView.Instance?.TriggerDirectionalKick(new Vector2(0f, -0.35f), 0.14f);
                if (tagInTriggered)
                {
                    HitStopManager.Instance?.TriggerTieredHitStop(HitStopTier.Light, 0.03f, 0.20f);
                }
            }
        }
    }
}

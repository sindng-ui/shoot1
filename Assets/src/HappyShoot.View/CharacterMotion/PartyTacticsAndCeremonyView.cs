using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.View.Companion;
using HappyShoot.View.Effects;
using HappyShoot.View.Player;

namespace HappyShoot.View.CharacterMotion
{
    /// <summary>
    /// Phase 7 Stage D Party Tactics Stance & 3-Hero Cute Victory Ceremony coordinator (0-GC, Zero-Blur).
    /// - [T] Tactics switch: companions pump weapons (Assault) or brace guard stance (DefendCore) with stance ring pulses.
    /// - Boss Defeat & Stage Victory: triggers synchronized 3-hero joyful chibi ceremony + (^ ^) eyes + golden sparkles,
    ///   including unscaled cheering animation even when Victory UI pauses Time.timeScale.
    /// </summary>
    public sealed class PartyTacticsAndCeremonyView : MonoBehaviour
    {
        private PlayerView _playerView;
        private HeroCharacterRigView _leaderRigOverride;
        private Transform _leaderTfOverride;
        private CompanionManagerView _companionManager;
        private EventBus _eventBus;

        private CompanionTacticsMode _lastTacticsMode = CompanionTacticsMode.Assault;
        private float _ceremonyTimer;
        private bool _isVictoryPausedCheer;
        private bool _initialized;

        public bool IsCeremonyActive => _ceremonyTimer > 0f;
        public CompanionTacticsMode LastTacticsMode => _lastTacticsMode;

        public void Initialize(PlayerView playerView, CompanionManagerView companionManager, EventBus eventBus)
        {
            InitializeInternal(playerView, null, null, companionManager, eventBus);
        }

        public void Initialize(HeroCharacterRigView leaderRig, Transform leaderTf, CompanionManagerView companionManager, EventBus eventBus)
        {
            InitializeInternal(null, leaderRig, leaderTf, companionManager, eventBus);
        }

        private void InitializeInternal(
            PlayerView playerView,
            HeroCharacterRigView leaderRigOverride,
            Transform leaderTfOverride,
            CompanionManagerView companionManager,
            EventBus eventBus)
        {
            if (_initialized) return;
            _initialized = true;

            _playerView = playerView;
            _leaderRigOverride = leaderRigOverride;
            _leaderTfOverride = leaderTfOverride;
            _companionManager = companionManager;
            _eventBus = eventBus;

            _eventBus?.Subscribe<CompanionTacticsChangedEvent>(OnTacticsChanged);
            _eventBus?.Subscribe<BossDiedEvent>(OnBossDied);
            _eventBus?.Subscribe<GameStateChangedEvent>(OnGameStateChanged);
        }

        private HeroCharacterRigView ResolveLeaderRig() => _playerView != null ? _playerView.RigView : _leaderRigOverride;
        private Transform ResolveLeaderTransform() => _playerView != null ? _playerView.transform : _leaderTfOverride;

        private void OnDestroy()
        {
            _eventBus?.Unsubscribe<CompanionTacticsChangedEvent>(OnTacticsChanged);
            _eventBus?.Unsubscribe<BossDiedEvent>(OnBossDied);
            _eventBus?.Unsubscribe<GameStateChangedEvent>(OnGameStateChanged);
        }

        private void OnTacticsChanged(CompanionTacticsChangedEvent evt)
        {
            _lastTacticsMode = evt.NewMode;
            if (!CharacterMotionRuntime.ActiveConfig.EnableTacticsAndVictoryCeremony) return;

            HeroCeremonyPoseType pose = evt.NewMode == CompanionTacticsMode.DefendCore
                ? HeroCeremonyPoseType.TacticsDefend
                : HeroCeremonyPoseType.TacticsAssault;
            Color ringColor = evt.NewMode == CompanionTacticsMode.DefendCore
                ? new Color(0.36f, 0.90f, 1.00f, 0.92f)
                : new Color(1.00f, 0.62f, 0.24f, 0.92f);

            TriggerCompanionStance(_companionManager?.WarriorView, _companionManager != null && _companionManager.IsWarriorActive, pose, ringColor);
            TriggerCompanionStance(_companionManager?.RangerView, _companionManager != null && _companionManager.IsRangerActive, pose, ringColor);
            TriggerCompanionStance(_companionManager?.WizardView, _companionManager != null && _companionManager.IsWizardActive, pose, ringColor);
        }

        private void OnBossDied(BossDiedEvent evt)
        {
            if (!CharacterMotionRuntime.ActiveConfig.EnableTacticsAndVictoryCeremony) return;
            BeginPartyCeremony(duration: 1.85f, unscaledVictoryCheer: false);
        }

        private void OnGameStateChanged(GameStateChangedEvent evt)
        {
            if (!CharacterMotionRuntime.ActiveConfig.EnableTacticsAndVictoryCeremony) return;
            if (evt.NewState == GameState.Victory)
            {
                BeginPartyCeremony(duration: 3.40f, unscaledVictoryCheer: true);
            }
            else if (evt.NewState == GameState.Playing)
            {
                _isVictoryPausedCheer = false;
            }
        }

        public void BeginPartyCeremony(float duration, bool unscaledVictoryCheer)
        {
            _ceremonyTimer = Mathf.Max(_ceremonyTimer, duration);
            _isVictoryPausedCheer = unscaledVictoryCheer;

            Color goldSpark = new Color(1.00f, 0.88f, 0.34f, 0.95f);
            Transform leaderTf = ResolveLeaderTransform();
            TriggerRigCeremony(ResolveLeaderRig(), leaderTf != null ? leaderTf.position : Vector3.zero, duration, goldSpark);

            if (_companionManager != null)
            {
                if (_companionManager.IsWarriorActive && _companionManager.WarriorView != null)
                    TriggerRigCeremony(_companionManager.WarriorView.RigView, _companionManager.WarriorView.transform.position, duration, goldSpark);
                if (_companionManager.IsRangerActive && _companionManager.RangerView != null)
                    TriggerRigCeremony(_companionManager.RangerView.RigView, _companionManager.RangerView.transform.position, duration, goldSpark);
                if (_companionManager.IsWizardActive && _companionManager.WizardView != null)
                    TriggerRigCeremony(_companionManager.WizardView.RigView, _companionManager.WizardView.transform.position, duration, goldSpark);
            }
        }

        private void Update()
        {
            if (_ceremonyTimer <= 0f) return;

            bool isPaused = Time.timeScale <= 0.0001f;
            float dt = isPaused && _isVictoryPausedCheer ? Mathf.Min(Time.unscaledDeltaTime, 0.05f) : Time.deltaTime;
            if (dt <= 0f) return;

            _ceremonyTimer = Mathf.Max(0f, _ceremonyTimer - dt);

            // When Victory screen pauses Time.timeScale, drive gentle unscaled cheer ticks so 3 heroes keep celebrating!
            if (isPaused && _isVictoryPausedCheer)
            {
                Transform leaderTf = ResolveLeaderTransform();
                TickCeremonyRig(ResolveLeaderRig(), leaderTf != null ? leaderTf.position.y : 0f, dt);
                if (_companionManager != null)
                {
                    if (_companionManager.IsWarriorActive && _companionManager.WarriorView != null)
                        TickCeremonyRig(_companionManager.WarriorView.RigView, _companionManager.WarriorView.transform.position.y, dt);
                    if (_companionManager.IsRangerActive && _companionManager.RangerView != null)
                        TickCeremonyRig(_companionManager.RangerView.RigView, _companionManager.RangerView.transform.position.y, dt);
                    if (_companionManager.IsWizardActive && _companionManager.WizardView != null)
                        TickCeremonyRig(_companionManager.WizardView.RigView, _companionManager.WizardView.transform.position.y, dt);
                }
            }

            if (_ceremonyTimer <= 0f)
            {
                _isVictoryPausedCheer = false;
            }
        }

        private static void TriggerCompanionStance(CompanionView view, bool isActive, HeroCeremonyPoseType pose, Color ringColor)
        {
            if (!isActive || view == null || view.RigView == null) return;
            view.RigView.TriggerStageDPose(pose);
            FootstepDustPoolView.Instance?.SpawnRingPulse(view.transform.position, ringColor, 0.40f, 1.45f, 0.28f);
        }

        private static void TriggerRigCeremony(HeroCharacterRigView rig, Vector3 worldPos, float duration, Color sparkColor)
        {
            if (rig == null) return;
            rig.TriggerStageDPose(HeroCeremonyPoseType.BossVictoryCeremony, duration);
            rig.TriggerHappyExpression(duration + 0.25f);
            FootstepDustPoolView.Instance?.SpawnRingPulse(worldPos, sparkColor, 0.45f, 1.85f, 0.34f);
            FootstepDustPoolView.Instance?.SpawnBurstDust(worldPos, Vector2.up, sparkColor, count: 5, speed: 2.0f, scale: 1.0f, useSpark: true);
        }

        private static void TickCeremonyRig(HeroCharacterRigView rig, float worldY, float dt)
        {
            if (rig == null) return;
            rig.UpdateTopDown(dt, Vector3.zero, Utils.HeroSpriteHelper.ViewDirection.Front, false, worldY);
        }
    }
}

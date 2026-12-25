using UnityEngine;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Party;
using HappyShoot.Domain.Session;
using HappyShoot.View.Player;

namespace HappyShoot.View.Companion
{
    /// <summary>
    /// Thin View presenter for the 3-Hero Contextual Combat Banter system.
    /// Delegates line selection and anti-spam cooldowns to Pure C# HeroBanterDirector,
    /// and displays overhead speech bubbles via CompanionSpeechBubbleView on the active leader or companion.
    /// Automatically suppressed in Hub Sanctuary, SideScroll, and non-playing states.
    /// </summary>
    public sealed class HeroCombatBanterController : MonoBehaviour
    {
        private readonly HeroBanterDirector _director = new HeroBanterDirector(globalCooldownSeconds: 7.5f);

        private PlayerView _playerView;
        private CompanionManagerView _companionManager;
        private GameSessionEntity _session;
        private EventBus _eventBus;
        private CompanionSpeechBubbleView _leaderBubble;

        private HeroBanterLine _lastSpokenLine;
        private int _spokenCount;

        public HeroBanterDirector Director => _director;
        public HeroBanterLine LastSpokenLine => _lastSpokenLine;
        public int SpokenCount => _spokenCount;

        public void Initialize(
            PlayerView playerView,
            CompanionManagerView companionManager,
            GameSessionEntity session,
            EventBus eventBus)
        {
            _playerView = playerView;
            _companionManager = companionManager;
            _session = session;
            _eventBus = eventBus;

            EnsureLeaderBubble();
            SubscribeEvents();
        }

        private void OnDestroy()
        {
            UnsubscribeEvents();
        }

        private void EnsureLeaderBubble()
        {
            if (_leaderBubble != null || _playerView == null) return;
            var go = new GameObject("LeaderBanterBubble");
            _leaderBubble = go.AddComponent<CompanionSpeechBubbleView>();
            _leaderBubble.Initialize(_playerView.transform);
        }

        private void SubscribeEvents()
        {
            if (_eventBus == null) return;
            _eventBus.Subscribe<LeaderSwitchedEvent>(OnLeaderSwitched);
            _eventBus.Subscribe<BossSpawnedEvent>(OnBossSpawned);
            _eventBus.Subscribe<BossDiedEvent>(OnBossDied);
            _eventBus.Subscribe<FeverStateChangedEvent>(OnFeverChanged);
            _eventBus.Subscribe<ElementalReactionTriggeredEvent>(OnElementalReaction);
            _eventBus.Subscribe<PlayerDamagedEvent>(OnPlayerDamaged);
            _eventBus.Subscribe<TreasureChestOpenedEvent>(OnChestOpened);
            _eventBus.Subscribe<BountyCompletedEvent>(OnBountyCompleted);
        }

        private void UnsubscribeEvents()
        {
            if (_eventBus == null) return;
            _eventBus.Unsubscribe<LeaderSwitchedEvent>(OnLeaderSwitched);
            _eventBus.Unsubscribe<BossSpawnedEvent>(OnBossSpawned);
            _eventBus.Unsubscribe<BossDiedEvent>(OnBossDied);
            _eventBus.Unsubscribe<FeverStateChangedEvent>(OnFeverChanged);
            _eventBus.Unsubscribe<ElementalReactionTriggeredEvent>(OnElementalReaction);
            _eventBus.Unsubscribe<PlayerDamagedEvent>(OnPlayerDamaged);
            _eventBus.Unsubscribe<TreasureChestOpenedEvent>(OnChestOpened);
            _eventBus.Unsubscribe<BountyCompletedEvent>(OnBountyCompleted);
        }

        private void OnLeaderSwitched(LeaderSwitchedEvent evt) => TrySpeak(HeroBanterTrigger.TagIn, evt.NewLeader);
        private void OnBossSpawned(BossSpawnedEvent evt) => TrySpeak(HeroBanterTrigger.BossSpawn);
        private void OnBossDied(BossDiedEvent evt) => TrySpeak(HeroBanterTrigger.BossDefeat);

        private void OnFeverChanged(FeverStateChangedEvent evt)
        {
            if (evt.IsActive) TrySpeak(HeroBanterTrigger.FeverStart);
        }

        private void OnElementalReaction(ElementalReactionTriggeredEvent evt)
        {
            TrySpeak(HeroBanterTrigger.ElementalReaction);
        }

        private void OnPlayerDamaged(PlayerDamagedEvent evt)
        {
            if (_playerView?.Entity != null && evt.PlayerId != _playerView.Entity.Id) return;
            if (evt.MaxHealth > 0f && evt.RemainingHealth > 0f && (evt.RemainingHealth / evt.MaxHealth) <= 0.30f)
            {
                TrySpeak(HeroBanterTrigger.LowHpWarning);
            }
        }

        private void OnChestOpened(TreasureChestOpenedEvent evt)
        {
            if (evt.JackpotTier >= 3) TrySpeak(HeroBanterTrigger.JackpotLoot);
        }

        private void OnBountyCompleted(BountyCompletedEvent evt)
        {
            TrySpeak(HeroBanterTrigger.BountyClear);
        }

        private void TrySpeak(HeroBanterTrigger trigger, CharacterClassType? overrideLeader = null)
        {
            if (_session == null || !_session.IsPlaying || _session.IsSideScrollMode) return;

            CharacterClassType activeLeader = overrideLeader ?? (_playerView?.Entity != null ? _playerView.Entity.ClassType : CharacterClassType.Wizard);
            bool hasWarrior = _companionManager != null && _companionManager.IsWarriorActive;
            bool hasRanger = _companionManager != null && _companionManager.IsRangerActive;
            bool hasWizard = _companionManager != null && _companionManager.IsWizardActive;

            if (!_director.TryPickLine(trigger, activeLeader, Time.unscaledTime, hasWarrior, hasRanger, hasWizard, out var line))
            {
                return;
            }

            _lastSpokenLine = line;
            _spokenCount++;

            Color themeColor = GetClassThemeColor(line.Speaker);

            if (line.Speaker == activeLeader)
            {
                EnsureLeaderBubble();
                _leaderBubble?.ShowMessage(line.Text, themeColor);
                return;
            }

            if (line.Speaker == CharacterClassType.Warrior && _companionManager?.WarriorView != null && _companionManager.IsWarriorActive)
            {
                _companionManager.WarriorView.ShowBanter(line.Text, themeColor);
            }
            else if (line.Speaker == CharacterClassType.Ranger && _companionManager?.RangerView != null && _companionManager.IsRangerActive)
            {
                _companionManager.RangerView.ShowBanter(line.Text, themeColor);
            }
            else if (line.Speaker == CharacterClassType.Wizard && _companionManager?.WizardView != null && _companionManager.IsWizardActive)
            {
                _companionManager.WizardView.ShowBanter(line.Text, themeColor);
            }
            else
            {
                EnsureLeaderBubble();
                _leaderBubble?.ShowMessage(line.Text, themeColor);
            }
        }

        private static Color GetClassThemeColor(CharacterClassType cls)
        {
            switch (cls)
            {
                case CharacterClassType.Warrior: return new Color(1.0f, 0.78f, 0.35f, 1f);
                case CharacterClassType.Ranger: return new Color(0.48f, 1.0f, 0.62f, 1f);
                default: return new Color(0.48f, 0.90f, 1.0f, 1f);
            }
        }
    }
}

using System;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Session;

namespace HappyShoot.View.Audio
{
    /// <summary>
    /// Modular battle &amp; sanctuary event audio coordinator extracted from SoundManagerView.
    /// Handles Hub/Act ambience switching, Hub Sanctuary BGM trigger, Rule-Breaker/Fever/Relic/Reaction/Jackpot SFX,
    /// and momentary impact audio ducking.
    /// </summary>
    public sealed class BattleAudioEventCoordinator : IDisposable
    {
        private readonly EventBus _eventBus;
        private readonly SoundManagerView _soundMgr;
        private readonly BiomeAmbiencePlayer _ambience;
        private bool _disposed;

        public BattleAudioEventCoordinator(EventBus eventBus, SoundManagerView soundMgr, BiomeAmbiencePlayer ambience)
        {
            _eventBus = eventBus;
            _soundMgr = soundMgr;
            _ambience = ambience;

            if (_eventBus == null) return;
            _eventBus.Subscribe<GameModeChangedEvent>(OnGameModeChanged);
            _eventBus.Subscribe<BiomeThemeChangedEvent>(OnBiomeThemeChanged);
            _eventBus.Subscribe<FeverStateChangedEvent>(OnFeverStateChanged);
            _eventBus.Subscribe<RelicAcquiredEvent>(OnRelicAcquired);
            _eventBus.Subscribe<RuleBreakerActivatedEvent>(OnRuleBreakerActivated);
            _eventBus.Subscribe<ProjectileReflectedEvent>(OnProjectileReflected);
            _eventBus.Subscribe<ElementalReactionTriggeredEvent>(OnElementalReaction);
            _eventBus.Subscribe<TreasureChestOpenedEvent>(OnChestOpened);
            _eventBus.Subscribe<BountyCompletedEvent>(OnBountyCompleted);
            _eventBus.Subscribe<BossSpawnedEvent>(OnBossSpawned);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            if (_eventBus == null) return;

            _eventBus.Unsubscribe<GameModeChangedEvent>(OnGameModeChanged);
            _eventBus.Unsubscribe<BiomeThemeChangedEvent>(OnBiomeThemeChanged);
            _eventBus.Unsubscribe<FeverStateChangedEvent>(OnFeverStateChanged);
            _eventBus.Unsubscribe<RelicAcquiredEvent>(OnRelicAcquired);
            _eventBus.Unsubscribe<RuleBreakerActivatedEvent>(OnRuleBreakerActivated);
            _eventBus.Unsubscribe<ProjectileReflectedEvent>(OnProjectileReflected);
            _eventBus.Unsubscribe<ElementalReactionTriggeredEvent>(OnElementalReaction);
            _eventBus.Unsubscribe<TreasureChestOpenedEvent>(OnChestOpened);
            _eventBus.Unsubscribe<BountyCompletedEvent>(OnBountyCompleted);
            _eventBus.Unsubscribe<BossSpawnedEvent>(OnBossSpawned);
        }

        private void OnGameModeChanged(GameModeChangedEvent evt)
        {
            if (evt.NewMode == GamePlayMode.HubSanctuary)
            {
                _ambience?.SetBiome(AmbienceBiomeKind.HubSanctuary, 1.2f);
                _soundMgr?.PlayBgm(BgmTrackType.HubSanctuary, 0.85f, 1.0f);
                return;
            }

            _ambience?.SetBiome(evt.NewAct, 1.4f);
        }

        private void OnBiomeThemeChanged(BiomeThemeChangedEvent evt)
        {
            _ambience?.SetBiome(evt.Act, 1.4f);
        }

        private void OnFeverStateChanged(FeverStateChangedEvent evt)
        {
            if (!evt.IsActive) return;
            _soundMgr?.PlaySfx(SoundEffectType.FeverActivate, 0.95f, 0.30f);
            _soundMgr?.TriggerDucking(0.75f, 0.48f);
        }

        private void OnRelicAcquired(RelicAcquiredEvent evt)
        {
            _soundMgr?.PlaySfx(SoundEffectType.RelicPickup, 0.92f, 0.20f);
        }

        private void OnRuleBreakerActivated(RuleBreakerActivatedEvent evt)
        {
            _soundMgr?.PlaySfx(SoundEffectType.RuleBreakerTrigger, 0.90f, 0.20f);
        }

        private void OnProjectileReflected(ProjectileReflectedEvent evt)
        {
            _soundMgr?.PlaySfx(SoundEffectType.RuleBreakerTrigger, 0.48f, 0.08f);
        }

        private void OnElementalReaction(ElementalReactionTriggeredEvent evt)
        {
            _soundMgr?.PlaySfx(SoundEffectType.ReactionBlast, 0.72f, 0.08f);
        }

        private void OnChestOpened(TreasureChestOpenedEvent evt)
        {
            if (evt.JackpotTier >= 3)
            {
                _soundMgr?.PlaySfx(SoundEffectType.JackpotFanfare, 0.95f, 0.30f);
                _soundMgr?.TriggerDucking(0.85f, 0.45f);
            }
        }

        private void OnBountyCompleted(BountyCompletedEvent evt)
        {
            _soundMgr?.PlaySfx(SoundEffectType.RelicPickup, 0.80f, 0.20f);
        }

        private void OnBossSpawned(BossSpawnedEvent evt)
        {
            _soundMgr?.TriggerDucking(0.85f, 0.45f);
        }
    }
}

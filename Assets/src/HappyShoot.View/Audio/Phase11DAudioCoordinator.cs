using System;
using HappyShoot.Domain.Events;

namespace HappyShoot.View.Audio
{
    /// <summary>
    /// Backward-compatible thin wrapper over BattleAudioEventCoordinator.
    /// </summary>
    public sealed class Phase11DAudioCoordinator : IDisposable
    {
        private readonly BattleAudioEventCoordinator _inner;

        public Phase11DAudioCoordinator(EventBus eventBus, SoundManagerView soundMgr, BiomeAmbiencePlayer ambience)
        {
            _inner = new BattleAudioEventCoordinator(eventBus, soundMgr, ambience);
        }

        public void Dispose() => _inner.Dispose();
    }
}

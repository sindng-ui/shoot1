using HappyShoot.Domain.Entities;

namespace HappyShoot.Domain.Events
{
    /// <summary>
    /// Event fired whenever the commander toggles or alters the companion tactical stance.
    /// </summary>
    public readonly struct CompanionTacticsChangedEvent : IDomainEvent
    {
        public readonly CompanionTacticsMode NewMode;

        public CompanionTacticsChangedEvent(CompanionTacticsMode newMode)
        {
            NewMode = newMode;
        }
    }
}

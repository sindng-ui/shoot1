namespace HappyShoot.Domain.Entities
{
    /// <summary>
    /// Tactical stance modes for expedition companions (Warrior and Ranger) during Act 2 and beyond.
    /// </summary>
    public enum CompanionTacticsMode
    {
        /// <summary>
        /// Escorts the player wizard, free-roaming and aggressively engaging enemies around the wizard.
        /// </summary>
        Assault = 0,

        /// <summary>
        /// Defends the central Arcane Core, intercepting siege monsters and shielding the core from breach.
        /// Automatically falls back to Assault if the core is absent or destroyed.
        /// </summary>
        DefendCore = 1
    }
}

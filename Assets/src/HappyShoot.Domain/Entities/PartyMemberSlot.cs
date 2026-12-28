using System;

namespace HappyShoot.Domain.Entities
{
    /// <summary>
    /// Dynamic expedition party member slot supporting N heroes (3-hero core party and 4+ hero expansion).
    /// </summary>
    public sealed class PartyMemberSlot
    {
        public int SlotIndex { get; internal set; }
        public CharacterClassType ClassType { get; }
        public PlayerEntity Hero { get; }
        public bool IsUnlocked { get; set; }
        public float TagInCooldown { get; set; }
        public float ReviveTimer { get; set; }
        public string CustomMemberKey { get; }

        public PartyMemberSlot(
            CharacterClassType classType,
            PlayerEntity hero,
            bool isUnlocked,
            string customMemberKey = null,
            int slotIndex = 0)
        {
            ClassType = classType;
            Hero = hero ?? throw new ArgumentNullException(nameof(hero));
            IsUnlocked = isUnlocked;
            CustomMemberKey = customMemberKey;
            SlotIndex = slotIndex;
        }
    }
}

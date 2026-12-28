using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Events
{
    public enum FieldObjectType
    {
        ExplosiveBarrel = 0,       // Hit/Dash fuse -> 4.8m fire explosion + 5s burn + barrel chain
        HealingShrine = 1,         // Stand 1.5s -> 35% party heal + 8s downed revive speed-up
        PowerPylon = 2,            // Stand 1.0s -> 10s 7m aura (+30% AP, +20% CDR, +15% Speed)
        GoldMagnetObelisk = 3,     // Touch 0.8s -> +80G bonus + screen gem/exp vacuum pulse
        AncientLightningRod = 4,   // Act 1: 0.8s -> 7.5m massive chain-lightning shock discharge
        CoreRepairKit = 5,         // Act 2: 1.0s -> +18% Arcane Core MaxHP repair (or +25% party heal)
        CoolingCrystal = 6,        // Act 3: 0.8s -> 8s 6.5m frost aura (chill mobs + player magma immunity)
        DimensionalStabilizer = 7  // Act 4: 0.8s -> weakens active Void Rifts (-50% HP) + Tag-In CD reset
    }

    public readonly struct FieldObjectSpawnedEvent : IDomainEvent
    {
        public readonly int ObjectId;
        public readonly FieldObjectType Type;
        public readonly Vector2D Position;

        public FieldObjectSpawnedEvent(int objectId, FieldObjectType type, Vector2D position)
        {
            ObjectId = objectId;
            Type = type;
            Position = position;
        }
    }

    public readonly struct FieldObjectActivatedEvent : IDomainEvent
    {
        public readonly int ObjectId;
        public readonly FieldObjectType Type;
        public readonly Vector2D Position;
        public readonly int AffectedCount;

        public FieldObjectActivatedEvent(int objectId, FieldObjectType type, Vector2D position, int affectedCount = 0)
        {
            ObjectId = objectId;
            Type = type;
            Position = position;
            AffectedCount = affectedCount;
        }
    }

    public readonly struct FieldObjectExplodedEvent : IDomainEvent
    {
        public readonly int ObjectId;
        public readonly Vector2D Position;
        public readonly float Radius;
        public readonly float Damage;
        public readonly int HitCount;

        public FieldObjectExplodedEvent(int objectId, Vector2D position, float radius, float damage, int hitCount)
        {
            ObjectId = objectId;
            Position = position;
            Radius = radius;
            Damage = damage;
            HitCount = hitCount;
        }
    }
}

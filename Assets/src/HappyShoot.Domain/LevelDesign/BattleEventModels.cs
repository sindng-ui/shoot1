using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.LevelDesign
{
    /// <summary>
    /// 6 Rule-Breaker combat events designed to dramatically flip gameplay rules
    /// right when mid-run farming could otherwise feel monotonous.
    /// </summary>
    public enum BattleRuleBreakerType
    {
        MirrorReflector = 0,     // 10s prism shield reflecting all enemy projectiles at 2.5x homing dmg!
        OverdriveFrenzy = 1,     // 8s future-power preview: huge CDR + speed + extra projectile
        ChronoStasis = 2,        // 6s 90% enemy/projectile slow + 50% stored-damage burst on release
        SingularityCore = 3,     // 5s 12m gravity black hole + supernova detonation
        TreasureGoblinRush = 4,  // 20s fleeing gilded goblin chase for relic/legendary payout
        CursedShrine = 5         // Risk-reward shrine: accept 3 elites for +2 weapon levels / relic
    }

    public enum BattleWeatherType
    {
        Clear = 0,
        BloodMoon = 1,           // 25s: 1.5x spawns, 2.0x gold & exp
        MeteorShower = 2,        // 25s: periodic burning meteors threatening both monsters & player
        AshStorm = 3,            // Act 3 25s: volcanic cinders scorching enemies for Melt/Overload + 1.35x rewards
        VoidEclipse = 4          // Act 4 25s: -25% enemy proj speed + 1.30x Fever charge + 1.40x rewards
    }

    /// <summary>
    /// Pooled zero-GC world orb / shrine entity for Rule-Breaker events.
    /// </summary>
    public sealed class BattleOrbEntity
    {
        public int Id { get; private set; }
        public BattleRuleBreakerType EventType { get; private set; }
        public Vector2D Position { get; private set; }
        public bool IsActive { get; private set; }
        public float PickupRadius { get; private set; }
        public float ChannelProgress { get; private set; }
        public float RequiredChannelSeconds { get; private set; }
        public float LifetimeRemaining { get; private set; }

        public void Spawn(int id, BattleRuleBreakerType type, Vector2D position)
        {
            Id = id;
            EventType = type;
            Position = position;
            IsActive = true;
            ChannelProgress = 0f;
            LifetimeRemaining = type == BattleRuleBreakerType.CursedShrine ? 45.0f : 38.0f;
            PickupRadius = type == BattleRuleBreakerType.CursedShrine ? 2.2f : 1.35f;
            RequiredChannelSeconds = type == BattleRuleBreakerType.CursedShrine ? 1.2f : 0f;
        }

        public bool AdvanceInteraction(float deltaTime, bool playerInside)
        {
            if (!IsActive) return false;
            if (RequiredChannelSeconds <= 0f)
            {
                return playerInside;
            }

            if (playerInside)
            {
                ChannelProgress += deltaTime / RequiredChannelSeconds;
                if (ChannelProgress >= 1.0f)
                {
                    ChannelProgress = 1.0f;
                    return true;
                }
            }
            else if (ChannelProgress > 0f)
            {
                ChannelProgress -= deltaTime * 0.5f;
                if (ChannelProgress < 0f) ChannelProgress = 0f;
            }
            return false;
        }

        public bool TickLifetime(float deltaTime)
        {
            if (!IsActive) return false;
            LifetimeRemaining -= deltaTime;
            if (LifetimeRemaining <= 0f)
            {
                Consume();
                return true;
            }
            return false;
        }

        public void Consume()
        {
            IsActive = false;
            ChannelProgress = 0f;
        }
    }

    public struct ActiveSingularityZone
    {
        public bool IsActive;
        public Vector2D Position;
        public float RemainingDuration;
        public float PullRadius;
    }

    public readonly struct ActiveWeatherMeteor
    {
        public readonly Vector2D Position;
        public readonly float Radius;
        public readonly float RemainingTelegraph;

        public ActiveWeatherMeteor(Vector2D position, float radius, float remainingTelegraph)
        {
            Position = position;
            Radius = radius;
            RemainingTelegraph = remainingTelegraph;
        }
    }
}

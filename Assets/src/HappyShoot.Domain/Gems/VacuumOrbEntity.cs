using HappyShoot.Domain.Pool;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Gems
{
    /// <summary>
    /// Pure C# entity representing a dropped magnetic vacuum orb in the game world.
    /// When collected, triggers a massive vortex suction for all experience gems and gem stones currently on screen.
    /// Strictly modular, zero-allocation pooling, and under 500 lines.
    /// </summary>
    public class VacuumOrbEntity : ISpatialEntity, IPoolable
    {
        public int Id { get; private set; }
        public Vector2D Position { get; private set; }
        public float Radius { get; set; } = 0.6f;
        public bool IsActive { get; private set; }

        private const float CollectRadius = 0.85f;

        public VacuumOrbEntity()
        {
            IsActive = false;
        }

        public void Initialize(int id, Vector2D spawnPosition)
        {
            Id = id;
            Position = spawnPosition;
            IsActive = true;
        }

        public void OnSpawn()
        {
            IsActive = true;
        }

        public void OnDespawn()
        {
            IsActive = false;
        }

        /// <summary>
        /// Checks if player picked up the vacuum orb.
        /// </summary>
        public bool CheckPickup(Vector2D playerPosition)
        {
            if (!IsActive) return false;

            float sqrDist = Vector2D.SqrDistance(Position, playerPosition);
            if (sqrDist <= CollectRadius * CollectRadius)
            {
                IsActive = false;
                return true;
            }

            return false;
        }
    }
}

using System;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Pool;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.UI
{
    /// <summary>
    /// Pure C# floating damage number entity with parabolic pop-up physics for hit feedback.
    /// </summary>
    public class DamageTextEntity : IPoolable
    {
        public int Id { get; private set; }
        public Vector2D Position { get; private set; }
        public float DamageValue { get; private set; }
        public bool IsCritical { get; private set; }
        public DamageType DamageType { get; private set; }
        public bool WasBlockedByShield { get; private set; }
        public HitWeightTier WeightTier { get; private set; }
        public bool IsActive { get; private set; }
        public float RemainingLifetime { get; private set; }
        public float Alpha { get; private set; }

        private const float DefaultLifetime = 0.7f;
        private const float FloatSpeed = 1.5f;
        private const float Gravity = 8.5f;

        private float _velX;
        private float _velY;

        public DamageTextEntity()
        {
            IsActive = false;
        }

        public void Initialize(
            int id,
            Vector2D startPosition,
            float damage,
            bool isCritical = false,
            DamageType damageType = DamageType.Default,
            bool wasBlockedByShield = false,
            HitWeightTier weightTier = HitWeightTier.Light)
        {
            Id = id;
            Position = startPosition;
            DamageValue = (float)Math.Round(damage, 0);
            IsCritical = isCritical;
            DamageType = damageType;
            WasBlockedByShield = wasBlockedByShield;
            WeightTier = weightTier;
            RemainingLifetime = DefaultLifetime;
            Alpha = 1.0f;

            _velX = ((id % 7) - 3) * (isCritical ? 0.42f : 0.26f);
            _velY = isCritical ? 4.2f : (weightTier >= HitWeightTier.Heavy ? 3.8f : 3.2f);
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

        public void Update(float deltaTime)
        {
            if (!IsActive) return;

            RemainingLifetime -= deltaTime;
            if (RemainingLifetime <= 0f)
            {
                IsActive = false;
                return;
            }

            if (GameJuiceRuntime.ActiveConfig.EnableDamageBounce)
            {
                _velY = Math.Max(0.35f, _velY - Gravity * deltaTime);
                _velX *= (float)Math.Exp(-3.5f * deltaTime);
                Position += new Vector2D(_velX * deltaTime, _velY * deltaTime);
            }
            else
            {
                Position += new Vector2D(0f, FloatSpeed * deltaTime);
            }

            Alpha = Math.Max(0f, Math.Min(1f, RemainingLifetime / (DefaultLifetime * 0.5f)));
        }
    }
}

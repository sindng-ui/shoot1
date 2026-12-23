using System;
using System.Collections.Generic;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Pool;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.UI
{
    /// <summary>
    /// Manages zero-allocation pooling, spawning, and lifecycle of floating damage numbers.
    /// </summary>
    public class DamageTextManager
    {
        public const int MaxActiveTexts = 64;
        private const int MaxNormalSpawnsPerFrame = 10;
        private const int MaxPrioritySpawnsPerFrame = 16;
        private const int MaxDotSpawnsPerFrame = 3;

        private readonly ObjectPool<DamageTextEntity> _pool;
        private readonly List<DamageTextEntity> _activeTexts = new List<DamageTextEntity>(MaxActiveTexts);
        private readonly EventBus _eventBus;
        private int _idCounter = 20000;
        private int _spawnsThisFrame;
        private int _dotSpawnsThisFrame;

        public IReadOnlyList<DamageTextEntity> ActiveTexts => _activeTexts;
        public int ActiveCount => _activeTexts.Count;
        public event Action<DamageTextEntity> OnTextSpawned;

        public DamageTextManager(EventBus eventBus = null, int initialCapacity = 32)
        {
            _eventBus = eventBus;
            _pool = new ObjectPool<DamageTextEntity>(() => new DamageTextEntity(), initialCapacity: initialCapacity);

            _eventBus?.Subscribe<MonsterDamagedEvent>(OnMonsterDamaged);
        }

        private void OnMonsterDamaged(MonsterDamagedEvent evt)
        {
            if (!Settings.GameSettings.ShowDamageText) return;

            bool isDot = evt.DamageType == DamageType.BurnDot || evt.DamageType == DamageType.ShockDot;
            bool isPriority = evt.IsCritical
                || evt.IsPoiseBreak
                || evt.DamageType == DamageType.ReactionMelt
                || evt.DamageType == DamageType.ReactionOverload
                || evt.DamageType == DamageType.ReactionSuperconduct;

            if (isDot)
            {
                if (_dotSpawnsThisFrame >= MaxDotSpawnsPerFrame || _activeTexts.Count >= (MaxActiveTexts / 2))
                    return;
                _dotSpawnsThisFrame++;
            }

            int frameCap = isPriority ? MaxPrioritySpawnsPerFrame : MaxNormalSpawnsPerFrame;
            if (_spawnsThisFrame >= frameCap) return;

            if (_activeTexts.Count >= MaxActiveTexts)
            {
                if (!isPriority) return;
                RecycleOldestForPriority();
            }

            _spawnsThisFrame++;

            // Slight deterministic offset to prevent texts stacking exactly on top of each other
            float offsetX = ((evt.MonsterId % 5) - 2) * 0.15f;
            float offsetY = ((evt.MonsterId % 3)) * 0.15f;
            Vector2D spawnPos = evt.Position + new Vector2D(offsetX, offsetY);

            SpawnText(spawnPos, evt.Damage, isCritical: evt.IsCritical, damageType: evt.DamageType,
                wasBlockedByShield: evt.WasBlockedByShield, weightTier: evt.WeightTier);
        }

        private void RecycleOldestForPriority()
        {
            int victimIdx = 0;
            for (int i = 0; i < _activeTexts.Count; i++)
            {
                if (!_activeTexts[i].IsCritical)
                {
                    victimIdx = i;
                    break;
                }
            }
            var victim = _activeTexts[victimIdx];
            RemoveAtSwapBack(victimIdx);
            _pool.Despawn(victim);
        }

        public DamageTextEntity SpawnText(
            Vector2D position,
            float damage,
            bool isCritical = false,
            DamageType damageType = DamageType.Default,
            bool wasBlockedByShield = false,
            Combat.HitWeightTier weightTier = Combat.HitWeightTier.Light)
        {
            var textEntity = _pool.Spawn();
            textEntity.Initialize(++_idCounter, position, damage, isCritical, damageType, wasBlockedByShield, weightTier);
            _activeTexts.Add(textEntity);
            OnTextSpawned?.Invoke(textEntity);
            return textEntity;
        }

        public void Update(float deltaTime)
        {
            _spawnsThisFrame = 0;
            _dotSpawnsThisFrame = 0;

            for (int i = _activeTexts.Count - 1; i >= 0; i--)
            {
                var text = _activeTexts[i];
                text.Update(deltaTime);

                if (!text.IsActive)
                {
                    RemoveAtSwapBack(i);
                    _pool.Despawn(text);
                }
            }
        }

        public void Clear()
        {
            _spawnsThisFrame = 0;
            _dotSpawnsThisFrame = 0;

            for (int i = _activeTexts.Count - 1; i >= 0; i--)
            {
                _pool.Despawn(_activeTexts[i]);
            }
            _activeTexts.Clear();
        }

        private void RemoveAtSwapBack(int index)
        {
            int last = _activeTexts.Count - 1;
            if (index < last) _activeTexts[index] = _activeTexts[last];
            _activeTexts.RemoveAt(last);
        }
    }
}

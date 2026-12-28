using System;
using System.Collections.Generic;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Pool;
using HappyShoot.Domain.Progression;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Gems
{
    /// <summary>
    /// Manages spawning, magnet collection, and high-capacity pooling for both
    /// Experience Gems and Skill Tree Progression Gem Stones (Ruby, Emerald, Amethyst).
    /// Scaled to support high counts with zero GC allocation.
    /// Strictly modular and under 500 lines.
    /// </summary>
    public class GemManager
    {
        public const int AutoMergeThreshold = 250;
        private const float AutoMergeInterval = 0.65f;
        private const float MergeCellSize = 4.0f;

        private readonly ObjectPool<ExpGemEntity> _pool;
        private readonly List<ExpGemEntity> _activeGems;
        private readonly Dictionary<long, ExpGemEntity> _mergeBuckets = new Dictionary<long, ExpGemEntity>(128);
        private float _mergeTimer;

        private readonly ObjectPool<GemStoneEntity> _gemStonePool;
        private readonly List<GemStoneEntity> _activeGemStones;

        private readonly ObjectPool<VacuumOrbEntity> _vacuumOrbPool;
        private readonly List<VacuumOrbEntity> _activeVacuumOrbs;

        private readonly EventBus _eventBus;
        private readonly Random _random;
        private int _idCounter = 10000;
        private int _stoneIdCounter = 50000;
        private int _vacuumIdCounter = 90000;

        private ExpConfig _config;
        public ExpConfig Config
        {
            get => _config;
            set
            {
                _config = value;
                if (value != null)
                {
                    if (value.VacuumDropChanceDenominator > 0)
                        VacuumDropChanceDenominator = value.VacuumDropChanceDenominator;
                    if (value.VacuumFreezeDuration >= 0f)
                        VacuumFreezeDuration = value.VacuumFreezeDuration;
                    if (!string.IsNullOrEmpty(value.VacuumBannerText))
                        VacuumBannerText = value.VacuumBannerText;
                }
            }
        }
        public int VacuumDropChanceDenominator { get; set; } = 900;
        public float VacuumDropCooldownSeconds { get; set; } = 75.0f;
        public int MaxConcurrentVacuumOrbs { get; set; } = 1;
        public float VacuumDropCooldownRemaining => _vacuumDropCooldownTimer;
        public float VacuumFreezeDuration { get; set; } = 0.10f;
        public string VacuumBannerText { get; set; } = "VACUUM!";
        public float BonusExpMultiplier { get; set; } = 1.0f;
        public float BonusGemDropChance { get; set; } = 0.0f;
        public IGemDropPolicy DropPolicy { get; set; } = ActTargetedGemDropPolicy.Instance;
        public GameAct ActiveAct { get; set; } = GameAct.Act1;
        public GamePlayMode ActiveMode { get; set; } = GamePlayMode.TopDownSurvival;
        public GemType? EndlessGemBlessing { get; set; }
        private float _vacuumDropCooldownTimer;

        public IReadOnlyList<ExpGemEntity> ActiveGems => _activeGems;
        public int ActiveCount => _activeGems.Count;

        public IReadOnlyList<GemStoneEntity> ActiveGemStones => _activeGemStones;
        public int ActiveGemStoneCount => _activeGemStones.Count;

        public IReadOnlyList<VacuumOrbEntity> ActiveVacuumOrbs => _activeVacuumOrbs;
        public int ActiveVacuumOrbCount => _activeVacuumOrbs.Count;

        public event Action<int> OnExpCollected;
        public event Action<ExpGemEntity> OnGemSpawned;

        public event Action<GemType> OnGemStoneCollected;
        public event Action<GemStoneEntity> OnGemStoneSpawned;

        public event Action<VacuumOrbEntity> OnVacuumOrbSpawned;
        public event Action<VacuumOrbEntity> OnVacuumOrbCollected;

        public GemManager(EventBus eventBus = null, int initialCapacity = 1500, ExpConfig config = null, int? seed = null)
        {
            _eventBus = eventBus;
            Config = config;
            _random = seed.HasValue ? new Random(seed.Value) : new Random();

            _activeGems = new List<ExpGemEntity>(initialCapacity);
            _pool = new ObjectPool<ExpGemEntity>(() => new ExpGemEntity(), initialCapacity: initialCapacity);

            _activeGemStones = new List<GemStoneEntity>(64);
            _gemStonePool = new ObjectPool<GemStoneEntity>(() => new GemStoneEntity(), initialCapacity: 64);

            _activeVacuumOrbs = new List<VacuumOrbEntity>(16);
            _vacuumOrbPool = new ObjectPool<VacuumOrbEntity>(() => new VacuumOrbEntity(), initialCapacity: 16);

            _eventBus?.Subscribe<MonsterDiedEvent>(OnMonsterDied);
        }

        public bool IsSideScrollMode { get; set; }

        private void OnMonsterDied(MonsterDiedEvent evt)
        {
            if (IsSideScrollMode)
            {
                // In side-scrolling dimension mode: all exp gems are suppressed so player is never interrupted by level-up popups!
                return;
            }

            if (evt.ExpValue > 0)
            {
                SpawnGem(evt.Position, evt.ExpValue);
            }

            // Progression Gem Drop Logic:
            // 1) Bosses guarantee 5 gems rolled via Act-targeted / Endless-blessed distribution policy
            if (evt.IsBoss)
            {
                for (int i = 0; i < 5; i++)
                {
                    GemType gemType = RollDropGemType();
                    double angle = _random.NextDouble() * Math.PI * 2;
                    double dist = 0.3 + _random.NextDouble() * 0.7;
                    Vector2D offset = new Vector2D((float)(Math.Cos(angle) * dist), (float)(Math.Sin(angle) * dist));
                    SpawnGemStone(evt.Position + offset, gemType);
                }
            }
            // 2) Normal monsters have 1% (+Ascension/Relic bonus) chance to drop 1 targeted gem
            else if (_random.NextDouble() < (0.01 + BonusGemDropChance))
            {
                GemType gemType = RollDropGemType();
                SpawnGemStone(evt.Position, gemType);
            }

            // 3) Vacuum Magnet Orb Drop: 1/N chance (Default: 1/900) with 75s global cooldown & concurrent cap
            if (VacuumDropChanceDenominator > 0
                && _vacuumDropCooldownTimer <= 0f
                && _activeVacuumOrbs.Count < MaxConcurrentVacuumOrbs
                && _random.Next(0, VacuumDropChanceDenominator) == 0)
            {
                _vacuumDropCooldownTimer = VacuumDropCooldownSeconds;
                SpawnVacuumOrb(evt.Position);
            }
        }

        /// <summary>
        /// Spawns an experience gem at the given position.
        /// </summary>
        public ExpGemEntity SpawnGem(Vector2D position, int expValue = 1)
        {
            var gem = _pool.Spawn();
            gem.Initialize(++_idCounter, position, expValue);
            _activeGems.Add(gem);
            OnGemSpawned?.Invoke(gem);
            return gem;
        }

        /// <summary>
        /// Spawns a permanent progression gem stone at the given position.
        /// </summary>
        public GemStoneEntity SpawnGemStone(Vector2D position, GemType gemType)
        {
            var stone = _gemStonePool.Spawn();
            stone.Initialize(++_stoneIdCounter, gemType, position);
            _activeGemStones.Add(stone);
            OnGemStoneSpawned?.Invoke(stone);
            _eventBus?.Publish(new GemStoneDroppedEvent(gemType, position, stone.Id));
            return stone;
        }

        /// <summary>
        /// Spawns a glowing magnetic vacuum orb at the given position.
        /// </summary>
        public VacuumOrbEntity SpawnVacuumOrb(Vector2D position)
        {
            var orb = _vacuumOrbPool.Spawn();
            orb.Initialize(++_vacuumIdCounter, position);
            _activeVacuumOrbs.Add(orb);
            OnVacuumOrbSpawned?.Invoke(orb);
            return orb;
        }

        /// <summary>
        /// Instantly magnetizes all active Exp Gems and Gem Stones that pass the screen predicate (e.g. in-camera viewport).
        /// </summary>
        public int TriggerScreenVacuum(Func<Vector2D, bool> isInsideScreenPredicate)
        {
            int affectedCount = 0;

            for (int i = 0; i < _activeGems.Count; i++)
            {
                var gem = _activeGems[i];
                if (gem.IsActive && (isInsideScreenPredicate == null || isInsideScreenPredicate(gem.Position)))
                {
                    gem.TriggerVacuumSuction();
                    affectedCount++;
                }
            }

            for (int i = 0; i < _activeGemStones.Count; i++)
            {
                var stone = _activeGemStones[i];
                if (stone.IsActive && (isInsideScreenPredicate == null || isInsideScreenPredicate(stone.Position)))
                {
                    stone.TriggerVacuumSuction();
                    affectedCount++;
                }
            }

            return affectedCount;
        }

        /// <summary>
        /// Zero-GC localized radius vacuum used by GoldMagnetObelisk so it doesn't duplicate full-screen Vacuum Orbs.
        /// </summary>
        public int TriggerRadiusVacuum(Vector2D origin, float radius)
        {
            if (radius <= 0f) return 0;
            float rSqr = radius * radius;
            int affectedCount = 0;

            for (int i = 0; i < _activeGems.Count; i++)
            {
                var gem = _activeGems[i];
                if (gem.IsActive && Vector2D.SqrDistance(gem.Position, origin) <= rSqr)
                {
                    gem.TriggerVacuumSuction();
                    affectedCount++;
                }
            }

            for (int i = 0; i < _activeGemStones.Count; i++)
            {
                var stone = _activeGemStones[i];
                if (stone.IsActive && Vector2D.SqrDistance(stone.Position, origin) <= rSqr)
                {
                    stone.TriggerVacuumSuction();
                    affectedCount++;
                }
            }

            return affectedCount;
        }

        /// <summary>
        /// Updates magnet attraction for all active gems, gem stones, and checks pickup for vacuum orbs.
        /// </summary>
        public void Update(Vector2D playerPosition, float pickupRadius, float deltaTime)
        {
            if (_vacuumDropCooldownTimer > 0f && deltaTime > 0f)
            {
                _vacuumDropCooldownTimer = Math.Max(0f, _vacuumDropCooldownTimer - deltaTime);
            }

            float mult = (Config != null ? Config.GemExpMultiplier : 1.0f) * Math.Max(0.1f, BonusExpMultiplier);

            // 1. Update Exp Gems (O(1) swap-back removal)
            for (int i = _activeGems.Count - 1; i >= 0; i--)
            {
                var gem = _activeGems[i];
                bool collected = gem.Update(playerPosition, pickupRadius, deltaTime);

                if (collected)
                {
                    int effectiveExp = Math.Max(1, (int)Math.Round(gem.ExpValue * mult));
                    OnExpCollected?.Invoke(effectiveExp);
                    RemoveAtSwapBack(_activeGems, i);
                    _pool.Despawn(gem);
                }
                else if (!gem.IsActive)
                {
                    RemoveAtSwapBack(_activeGems, i);
                    _pool.Despawn(gem);
                }
            }

            // 1b. Lossless auto-compaction when resting floor gems exceed threshold
            if (_activeGems.Count >= AutoMergeThreshold)
            {
                _mergeTimer += deltaTime;
                if (_mergeTimer >= AutoMergeInterval)
                {
                    _mergeTimer = 0f;
                    float safeMinDist = _activeGems.Count >= 500 ? 0f : (pickupRadius + 1.5f);
                    CompactExcessGems(playerPosition, safeMinDist);
                }
            }
            else
            {
                _mergeTimer = 0f;
            }

            // 2. Update Progression Gem Stones (O(1) swap-back removal)
            for (int i = _activeGemStones.Count - 1; i >= 0; i--)
            {
                var stone = _activeGemStones[i];
                bool collected = stone.Update(playerPosition, pickupRadius, deltaTime);

                if (collected)
                {
                    OnGemStoneCollected?.Invoke(stone.GemType);
                    _eventBus?.Publish(new GemStoneCollectedEvent(stone.GemType));
                    RemoveAtSwapBack(_activeGemStones, i);
                    _gemStonePool.Despawn(stone);
                }
                else if (!stone.IsActive)
                {
                    RemoveAtSwapBack(_activeGemStones, i);
                    _gemStonePool.Despawn(stone);
                }
            }

            // 3. Update Vacuum Magnet Orbs (O(1) swap-back removal)
            for (int i = _activeVacuumOrbs.Count - 1; i >= 0; i--)
            {
                var orb = _activeVacuumOrbs[i];
                if (orb.CheckPickup(playerPosition))
                {
                    OnVacuumOrbCollected?.Invoke(orb);
                    RemoveAtSwapBack(_activeVacuumOrbs, i);
                    _vacuumOrbPool.Despawn(orb);
                }
                else if (!orb.IsActive)
                {
                    RemoveAtSwapBack(_activeVacuumOrbs, i);
                    _vacuumOrbPool.Despawn(orb);
                }
            }
        }

        /// <summary>
        /// Losslessly merges nearby resting EXP gems into spatial cell anchor gems (0-GC).
        /// Never merges actively magnetized gems or gems within safeMinDistFromPlayer.
        /// Returns the number of gems merged and despawned.
        /// </summary>
        public int CompactExcessGems(Vector2D playerPosition, float safeMinDistFromPlayer = 0f)
        {
            _mergeBuckets.Clear();
            int mergedCount = 0;
            float safeMinDistSq = safeMinDistFromPlayer > 0f ? (safeMinDistFromPlayer * safeMinDistFromPlayer) : 0f;
            float invCell = 1.0f / MergeCellSize;

            for (int i = _activeGems.Count - 1; i >= 0; i--)
            {
                var gem = _activeGems[i];
                if (!gem.IsActive || gem.IsMagnetized) continue;
                if (safeMinDistSq > 0f && Vector2D.SqrDistance(gem.Position, playerPosition) < safeMinDistSq) continue;

                int cx = (int)Math.Floor(gem.Position.X * invCell);
                int cy = (int)Math.Floor(gem.Position.Y * invCell);
                long key = ((long)cx << 32) | (uint)cy;

                if (_mergeBuckets.TryGetValue(key, out var anchor))
                {
                    anchor.MergeExp(gem.ExpValue);
                    gem.ForceDespawn();
                    RemoveAtSwapBack(_activeGems, i);
                    _pool.Despawn(gem);
                    mergedCount++;
                }
                else
                {
                    _mergeBuckets[key] = gem;
                }
            }

            _mergeBuckets.Clear();
            return mergedCount;
        }

        private static void RemoveAtSwapBack<T>(List<T> list, int index)
        {
            int last = list.Count - 1;
            if (index < last) list[index] = list[last];
            list.RemoveAt(last);
        }

        /// <summary>
        /// Despawns all active gems, gem stones, and vacuum orbs.
        /// </summary>
        public void Clear()
        {
            _mergeTimer = 0f;
            _vacuumDropCooldownTimer = 0f;
            _mergeBuckets.Clear();
            for (int i = _activeGems.Count - 1; i >= 0; i--)
            {
                _pool.Despawn(_activeGems[i]);
            }
            _activeGems.Clear();

            for (int i = _activeGemStones.Count - 1; i >= 0; i--)
            {
                _gemStonePool.Despawn(_activeGemStones[i]);
            }
            _activeGemStones.Clear();

            for (int i = _activeVacuumOrbs.Count - 1; i >= 0; i--)
            {
                _vacuumOrbPool.Despawn(_activeVacuumOrbs[i]);
            }
            _activeVacuumOrbs.Clear();
        }

        /// <summary>
        /// Clears all active pickups and resets per-run mode/bonus modifiers for zero-reload Hub return.
        /// </summary>
        public GemType RollDropGemType()
        {
            var policy = DropPolicy;
            if (policy == null) return (GemType)_random.Next(0, 3);
            var weights = policy.GetWeights(ActiveAct, ActiveMode, EndlessGemBlessing);
            return weights.Roll((float)_random.NextDouble());
        }

        public void ClearAll()
        {
            Clear();
            IsSideScrollMode = false;
            BonusExpMultiplier = 1.0f;
            BonusGemDropChance = 0.0f;
            ActiveAct = GameAct.Act1;
            ActiveMode = GamePlayMode.TopDownSurvival;
            EndlessGemBlessing = null;
        }
    }
}

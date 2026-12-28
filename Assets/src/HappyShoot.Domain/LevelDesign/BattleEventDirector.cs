using System;
using System.Collections.Generic;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Forge;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.LevelDesign
{
    /// <summary>
    /// Pure C# zero-GC director orchestrating all 6 Rule-Breaker combat events
    /// (MirrorReflector, OverdriveFrenzy, ChronoStasis, SingularityCore, TreasureGoblinRush, CursedShrine)
    /// plus 3-minute cyclic Weather Events (BloodMoon, MeteorShower).
    /// </summary>
    public sealed partial class BattleEventDirector
    {
        public const int MaxOrbPoolCapacity = 8;
        public const float MirrorDuration = 10.0f;
        public const float OverdriveDuration = 8.0f;
        public const float ChronoDuration = 6.0f;
        public const float SingularityDuration = 5.0f;
        public const float SingularityRadius = 12.0f;
        public const float TreasureGoblinTimeout = 20.0f;
        public const float CursedFrenzyDuration = 25.0f;
        public const float WeatherCycleInterval = 150.0f;
        public const float WeatherDuration = 25.0f;

        private readonly BattleOrbEntity[] _orbPool = new BattleOrbEntity[MaxOrbPoolCapacity];
        private readonly List<BattleOrbEntity> _activeOrbs = new List<BattleOrbEntity>(MaxOrbPoolCapacity);
        private readonly List<MonsterEntity> _queryBuffer = new List<MonsterEntity>(96);
        private readonly List<ActiveWeatherMeteor> _pendingMeteors = new List<ActiveWeatherMeteor>(8);
        private readonly EventBus _eventBus;
        private readonly Random _random;

        private int _orbIdCounter = 80000;
        private int _wildEventRotation;
        private float _chronoRemaining;
        private float _cursedFrenzyRemaining;
        private int _cursedElitesRemaining;
        private Vector2D _cursedShrineOrigin;
        private MonsterEntity _activeTreasureGoblin;
        private float _goblinTimer;
        private float _weatherCooldownTimer = WeatherCycleInterval;
        private float _weatherRemaining;
        private float _meteorSpawnTimer;
        private int _weatherToggle;
        private float _weatherIntervalMultiplier = 1.0f;
        private float _bloodMoonEnemySpeedBonus = 1.0f;
        private float _cursedShrineGoldMultiplier = 1.0f;

        private ActiveSingularityZone _singularity;

        public IReadOnlyList<BattleOrbEntity> ActiveOrbs => _activeOrbs;
        public IReadOnlyList<ActiveWeatherMeteor> PendingMeteors => _pendingMeteors;
        public ActiveSingularityZone Singularity => _singularity;
        public BattleWeatherType ActiveWeather { get; private set; } = BattleWeatherType.Clear;
        public float WeatherRemaining => _weatherRemaining;
        public float EffectiveWeatherCycleInterval => WeatherCycleInterval * _weatherIntervalMultiplier;
        public bool IsChronoStasisActive => _chronoRemaining > 0f;
        public float ChronoStasisRemaining => _chronoRemaining;
        public bool IsCursedFrenzyActive => _cursedFrenzyRemaining > 0f;
        public int CursedElitesRemaining => _cursedElitesRemaining;
        public bool IsTreasureGoblinActive => _activeTreasureGoblin != null && _activeTreasureGoblin.IsActive && !_activeTreasureGoblin.IsDead;
        public float TreasureGoblinRemaining => _goblinTimer;

        public float EnemyTimeScale => IsChronoStasisActive ? 0.10f : 1.0f;
        public float EnemySpeedBonusMultiplier
        {
            get
            {
                float mult = IsCursedFrenzyActive ? 1.20f : 1.0f;
                if (ActiveWeather == BattleWeatherType.BloodMoon && _bloodMoonEnemySpeedBonus > 1.0f)
                {
                    mult *= _bloodMoonEnemySpeedBonus;
                }
                return mult;
            }
        }
        public float WeatherSpawnMultiplier => ActiveWeather == BattleWeatherType.BloodMoon ? 1.50f : 1.0f;
        public float WeatherEnemyProjectileSpeedMultiplier => ActiveWeather == BattleWeatherType.VoidEclipse ? 0.75f : 1.0f;
        public float WeatherFeverChargeMultiplier => ActiveWeather == BattleWeatherType.VoidEclipse ? 1.30f : 1.0f;
        public float WeatherRewardMultiplier => ActiveWeather switch
        {
            BattleWeatherType.BloodMoon => 2.0f,
            BattleWeatherType.AshStorm => 1.35f,
            BattleWeatherType.VoidEclipse => 1.40f,
            _ => 1.0f
        };

        // Callbacks wired by View/Bootstrap for spawning special enemies or granting pact rewards
        public Func<Vector2D, MonsterEntity> OnSpawnTreasureGoblinRequested;
        public Func<Vector2D, EliteAffixType, MonsterEntity> OnSpawnCursedEliteRequested;
        public Action<Vector2D, bool> OnMajorEventRewardRequested; // (position, isCursedShrine)

        public BattleEventDirector(EventBus eventBus = null, int? seed = null)
        {
            _eventBus = eventBus;
            _random = seed.HasValue ? new Random(seed.Value) : new Random();
            for (int i = 0; i < MaxOrbPoolCapacity; i++)
            {
                _orbPool[i] = new BattleOrbEntity();
            }
        }

        public void Reset()
        {
            for (int i = 0; i < _activeOrbs.Count; i++) _activeOrbs[i].Consume();
            _activeOrbs.Clear();
            _pendingMeteors.Clear();
            _wildEventRotation = 0;
            _chronoRemaining = 0f;
            _cursedFrenzyRemaining = 0f;
            _cursedElitesRemaining = 0;
            _activeTreasureGoblin = null;
            _goblinTimer = 0f;
            _singularity = default;
            ActiveWeather = BattleWeatherType.Clear;
            _weatherIntervalMultiplier = 1.0f;
            _bloodMoonEnemySpeedBonus = 1.0f;
            _cursedShrineGoldMultiplier = 1.0f;
            _weatherCooldownTimer = WeatherCycleInterval;
            _weatherRemaining = 0f;
            _meteorSpawnTimer = 0f;
            _weatherToggle = 0;
            MonsterEntity.GlobalChronoStasisActive = false;
        }

        public void ApplyAscensionMutators(in AscensionMutatorRules rules)
        {
            _weatherIntervalMultiplier = Math.Clamp(rules.WeatherIntervalMultiplier, 0.35f, 1.5f);
            _bloodMoonEnemySpeedBonus = Math.Clamp(rules.BloodMoonEnemySpeedBonus, 1.0f, 1.5f);
            _cursedShrineGoldMultiplier = Math.Clamp(rules.CursedShrineGoldMultiplier, 1.0f, 3.0f);
            _weatherCooldownTimer = Math.Min(_weatherCooldownTimer, EffectiveWeatherCycleInterval);
        }

        /// <summary>
        /// Triggers the next Rule-Breaker event near the player (rotating early so players see
        /// MirrorReflector and OverdriveFrenzy quickly!).
        /// </summary>
        public BattleRuleBreakerType TriggerRandomWildEvent(Vector2D playerPos, bool isBossActive = false)
        {
            BattleRuleBreakerType type;
            if (isBossActive)
            {
                // During active Boss fights, suppress CursedShrine/TreasureGoblin and roll clutch reversal orbs only!
                int bossPick = _random.Next(3);
                type = bossPick == 0
                    ? BattleRuleBreakerType.MirrorReflector
                    : (bossPick == 1 ? BattleRuleBreakerType.OverdriveFrenzy : BattleRuleBreakerType.ChronoStasis);
            }
            else
            {
                if (_wildEventRotation == 0) type = BattleRuleBreakerType.MirrorReflector;
                else if (_wildEventRotation == 1) type = BattleRuleBreakerType.OverdriveFrenzy;
                else if (_wildEventRotation == 2) type = BattleRuleBreakerType.TreasureGoblinRush;
                else type = (BattleRuleBreakerType)_random.Next(6);
                _wildEventRotation++;
            }

            if (type == BattleRuleBreakerType.TreasureGoblinRush)
            {
                StartTreasureGoblinRush(playerPos);
                return type;
            }

            double ang = _random.NextDouble() * Math.PI * 2.0;
            float dist = 5.0f + (float)_random.NextDouble() * 4.5f;
            var pos = new Vector2D(playerPos.X + (float)Math.Cos(ang) * dist, playerPos.Y + (float)Math.Sin(ang) * dist);
            SpawnOrb(type, pos);
            return type;
        }

        public BattleOrbEntity SpawnOrb(BattleRuleBreakerType type, Vector2D position)
        {
            BattleOrbEntity slot = null;
            for (int i = 0; i < MaxOrbPoolCapacity; i++)
            {
                if (!_orbPool[i].IsActive) { slot = _orbPool[i]; break; }
            }
            if (slot == null) return null;

            slot.Spawn(++_orbIdCounter, type, position);
            _activeOrbs.Add(slot);
            _eventBus?.Publish(new RuleBreakerOrbSpawnedEvent(slot.Id, type, position));

            if (type == BattleRuleBreakerType.CursedShrine)
            {
                _eventBus?.Publish(new BattleBannerEvent("저주받은 계약 제단 출현!", "제단에 머물러 엘리트 3체 도전 시 막대한 보상!", "portal", 2.4f, colorTheme: 2));
            }
            else if (type == BattleRuleBreakerType.MirrorReflector)
            {
                _eventBus?.Publish(new BattleBannerEvent("거울 반사 오브 출현!", "획득 시 10초간 모든 적 미사일을 역반사!", "shield", 2.2f, colorTheme: 1));
            }
            return slot;
        }

        public void StartTreasureGoblinRush(Vector2D playerPos)
        {
            if (IsTreasureGoblinActive) return;
            double ang = _random.NextDouble() * Math.PI * 2.0;
            var spawnPos = new Vector2D(playerPos.X + (float)Math.Cos(ang) * 7.5f, playerPos.Y + (float)Math.Sin(ang) * 7.5f);
            _activeTreasureGoblin = OnSpawnTreasureGoblinRequested?.Invoke(spawnPos);
            _goblinTimer = TreasureGoblinTimeout;
            _eventBus?.Publish(new TreasureGoblinEvent(false, false, spawnPos, 0));
            _eventBus?.Publish(new BattleBannerEvent("황금 보물 고블린 난입!", "20초 안에 처치 시 전설 보상 & 대량 보석!", "gold", 2.6f, colorTheme: 4));
        }

        public void NotifyCursedEliteKilled(Vector2D deathPos, GameSessionEntity session)
        {
            if (_cursedElitesRemaining <= 0) return;
            _cursedElitesRemaining--;
            if (_cursedElitesRemaining == 0)
            {
                _cursedFrenzyRemaining = 0f;
                int bonusGold = Math.Max(250, (int)Math.Round(250f * _cursedShrineGoldMultiplier));
                session?.AddGold(bonusGold);
                _eventBus?.Publish(new CursedShrineEvent(false, true, deathPos, 0));
                _eventBus?.Publish(new BattleBannerEvent("저주 계약 돌파 성공!", $"고대 성물 / 강화 보너스 + {bonusGold} 골드 획득!", "star", 2.8f, colorTheme: 4));
                _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.WeaponEvolve, 1.0f));
                OnMajorEventRewardRequested?.Invoke(deathPos, true);
            }
        }

        public void Update(
            float deltaTime,
            PlayerEntity leader,
            MonsterSpawner spawner,
            GameSessionEntity session,
            bool allowWeatherCycle = true)
        {
            if (deltaTime <= 0f || leader == null || leader.IsDead) return;

            UpdateOrbs(deltaTime, leader, spawner, session);
            UpdateChronoStasis(deltaTime, leader, spawner);
            UpdateSingularity(deltaTime, leader, spawner);
            UpdateTreasureGoblin(deltaTime, session);
            UpdateCursedFrenzy(deltaTime);
            UpdateWeather(deltaTime, leader, spawner, allowWeatherCycle, session != null ? session.CurrentAct : GameAct.Act1);
        }

        private void UpdateOrbs(float dt, PlayerEntity leader, MonsterSpawner spawner, GameSessionEntity session)
        {
            Vector2D playerPos = leader.Position;
            for (int i = _activeOrbs.Count - 1; i >= 0; i--)
            {
                var orb = _activeOrbs[i];
                if (!orb.IsActive)
                {
                    RemoveOrbSwapBack(i);
                    continue;
                }

                float rSqr = orb.PickupRadius * orb.PickupRadius;
                bool inside = Vector2D.SqrDistance(orb.Position, playerPos) <= rSqr;
                if (orb.AdvanceInteraction(dt, inside))
                {
                    BattleRuleBreakerType type = orb.EventType;
                    Vector2D pos = orb.Position;
                    orb.Consume();
                    RemoveOrbSwapBack(i);
                    ActivateRuleBreaker(type, pos, leader, spawner, session);
                    continue;
                }

                if (orb.TickLifetime(dt))
                {
                    RemoveOrbSwapBack(i);
                }
            }
        }

        public void ActivateRuleBreaker(
            BattleRuleBreakerType type,
            Vector2D pos,
            PlayerEntity leader,
            MonsterSpawner spawner,
            GameSessionEntity session)
        {
            switch (type)
            {
                case BattleRuleBreakerType.MirrorReflector:
                    leader.SetMirrorReflector(MirrorDuration, 2.35f, 2.5f);
                    _eventBus?.Publish(new RuleBreakerActivatedEvent(type, pos, leader.MirrorReflectorRemaining));
                    _eventBus?.Publish(new BattleBannerEvent("거울 반사 배리어 전개!", "모든 적 미사일을 2.5배 유도탄으로 역반사합니다!", "shield", 2.2f, colorTheme: 1));
                    _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.WeaponEvolve, 0.95f));
                    break;

                case BattleRuleBreakerType.OverdriveFrenzy:
                    leader.SetOverdriveFrenzy(OverdriveDuration, cdrBonus: 1.00f, moveSpeedBonus: 0.35f, extraProjectiles: 1);
                    _eventBus?.Publish(new RuleBreakerActivatedEvent(type, pos, OverdriveDuration));
                    _eventBus?.Publish(new BattleBannerEvent("과충전 폭주 발동!", "8초간 스킬 가속 +100 · 이동속도 +35% · 투사체 +1!", "lightning", 2.2f, colorTheme: 4));
                    _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.WeaponEvolve, 1.0f));
                    break;

                case BattleRuleBreakerType.ChronoStasis:
                    _chronoRemaining = ChronoDuration;
                    MonsterEntity.GlobalChronoStasisActive = true;
                    _eventBus?.Publish(new RuleBreakerActivatedEvent(type, pos, ChronoDuration));
                    _eventBus?.Publish(new BattleBannerEvent("크로노 시간 정지!", "6초간 적·탄막 초저속! 해제 시 누적 피해 일괄 폭파!", "portal", 2.4f, colorTheme: 2));
                    _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.SupernovaBlast, 0.85f));
                    break;

                case BattleRuleBreakerType.SingularityCore:
                    _singularity = new ActiveSingularityZone
                    {
                        IsActive = true,
                        Position = pos,
                        RemainingDuration = SingularityDuration,
                        PullRadius = SingularityRadius
                    };
                    _eventBus?.Publish(new RuleBreakerActivatedEvent(type, pos, SingularityDuration));
                    _eventBus?.Publish(new BattleBannerEvent("중력 특이점 전개!", "5초간 모든 적을 중심으로 흡인 후 초신성 대폭발!", "portal", 2.2f, colorTheme: 2));
                    _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.SupernovaBlast, 0.90f));
                    break;

                case BattleRuleBreakerType.CursedShrine:
                    _cursedShrineOrigin = pos;
                    _cursedFrenzyRemaining = CursedFrenzyDuration;
                    _cursedElitesRemaining = 3;
                    EliteAffixType[] affixes = { EliteAffixType.Molten, EliteAffixType.Barrage, EliteAffixType.Splitter };
                    for (int k = 0; k < 3; k++)
                    {
                        float a = (float)(k * (Math.PI * 2.0 / 3.0));
                        Vector2D ep = pos + new Vector2D((float)Math.Cos(a) * 5.0f, (float)Math.Sin(a) * 5.0f);
                        var elite = OnSpawnCursedEliteRequested?.Invoke(ep, affixes[k]);
                        if (elite != null) elite.IsCursedPactElite = true;
                    }
                    _eventBus?.Publish(new RuleBreakerActivatedEvent(type, pos, CursedFrenzyDuration));
                    _eventBus?.Publish(new CursedShrineEvent(true, false, pos, _cursedElitesRemaining));
                    _eventBus?.Publish(new BattleBannerEvent("저주 계약 수락!", "정예 3체를 모두 처치하면 특별 보상이 개방됩니다!", "boss", 2.4f, colorTheme: 3));
                    _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.BossSpawn, 0.90f));
                    break;

                case BattleRuleBreakerType.TreasureGoblinRush:
                    StartTreasureGoblinRush(pos);
                    break;
            }
        }

        private void RemoveOrbSwapBack(int index)
        {
            int last = _activeOrbs.Count - 1;
            if (index != last) _activeOrbs[index] = _activeOrbs[last];
            _activeOrbs.RemoveAt(last);
        }
    }
}

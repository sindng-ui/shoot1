using System;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Forge;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.LevelDesign
{
    /// <summary>
    /// Weather Cycle (BloodMoon / MeteorShower), Singularity Black Hole, ChronoStasis delayed burst,
    /// and Treasure Goblin resolution extracted into a partial file to keep BattleEventDirector <= 500 lines.
    /// </summary>
    public sealed partial class BattleEventDirector
    {
        public void ForceWeather(BattleWeatherType weather, float duration = WeatherDuration)
        {
            ActiveWeather = weather;
            _weatherRemaining = weather == BattleWeatherType.Clear ? 0f : Math.Max(1f, duration);
            _meteorSpawnTimer = 1.2f;
            _pendingMeteors.Clear();
            _eventBus?.Publish(new WeatherEventChangedEvent(weather, _weatherRemaining));

            if (weather == BattleWeatherType.BloodMoon)
            {
                _eventBus?.Publish(new BattleBannerEvent("전장 이상기후: 혈월의 밤!", "25초간 몬스터 1.5배 · 경험치 & 골드 2배!", "boss", 2.8f, colorTheme: 3));
            }
            else if (weather == BattleWeatherType.MeteorShower)
            {
                _eventBus?.Publish(new BattleBannerEvent("전장 이상기후: 유성우 폭격!", "낙하 지점을 피해 적들을 유인해 불태우세요!", "fire", 2.8f, colorTheme: 3));
            }
        }

        private void UpdateChronoStasis(float dt, PlayerEntity leader, MonsterSpawner spawner)
        {
            if (_chronoRemaining <= 0f) return;
            _chronoRemaining -= dt;
            if (_chronoRemaining > 0f) return;

            _chronoRemaining = 0f;
            MonsterEntity.GlobalChronoStasisActive = false;

            int affected = 0;
            float totalBurst = 0f;
            if (spawner != null)
            {
                var mobs = spawner.ActiveMonsters;
                for (int i = mobs.Count - 1; i >= 0; i--)
                {
                    var m = mobs[i];
                    if (m == null || !m.IsActive || m.IsDead) continue;
                    float stored = m.ConsumeChronoStoredDamage();
                    if (stored > 0.5f)
                    {
                        affected++;
                        totalBurst += stored;
                        CombatHitResolver.ResolveHit(
                            leader, m, stored, DamageType.Lightning, leader.Position,
                            spawner.MonsterGrid, _eventBus, RuneModifiers.None, "chrono_burst", isBonusProc: true);
                    }
                }
            }

            _eventBus?.Publish(new ChronoBurstDetonatedEvent(affected, totalBurst));
            if (affected > 0)
            {
                _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.SupernovaBlast, 1.0f));
            }
        }

        private void UpdateSingularity(float dt, PlayerEntity leader, MonsterSpawner spawner)
        {
            if (!_singularity.IsActive) return;

            _singularity.RemainingDuration -= dt;
            if (spawner != null)
            {
                int count = spawner.MonsterGrid.QueryRadiusNonAlloc(_singularity.Position, _singularity.PullRadius, _queryBuffer);
                if (_singularity.RemainingDuration > 0f)
                {
                    for (int i = 0; i < count; i++)
                    {
                        var m = _queryBuffer[i];
                        if (m != null && m.IsActive && !m.IsDead)
                        {
                            Vector2D toCenter = _singularity.Position - m.Position;
                            float d2 = toCenter.SqrMagnitude;
                            if (d2 > 0.25f)
                            {
                                m.ApplyDisplacement(toCenter.Normalized * (7.5f * dt));
                            }
                        }
                    }
                }
                else
                {
                    float blastDmg = 420f * leader.Stats.AttackPowerMultiplier;
                    for (int i = 0; i < count; i++)
                    {
                        var m = _queryBuffer[i];
                        if (m != null && m.IsActive && !m.IsDead)
                        {
                            CombatHitResolver.ResolveHit(
                                leader, m, blastDmg, DamageType.Lightning, _singularity.Position,
                                spawner.MonsterGrid, _eventBus, RuneModifiers.None, "singularity_blast", isBonusProc: true);
                        }
                    }
                    _eventBus?.Publish(new FireballExplodedEvent(_singularity.Position, 6.0f, blastDmg));
                    _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.SupernovaBlast, 1.0f));
                    _singularity.IsActive = false;
                }
            }
            else if (_singularity.RemainingDuration <= 0f)
            {
                _singularity.IsActive = false;
            }
        }

        private void UpdateTreasureGoblin(float dt, GameSessionEntity session)
        {
            if (_activeTreasureGoblin == null) return;

            if (_activeTreasureGoblin.IsDead || !_activeTreasureGoblin.IsActive)
            {
                Vector2D pos = _activeTreasureGoblin.Position;
                int bonus = _activeTreasureGoblin.GoldValue;
                _activeTreasureGoblin = null;
                _goblinTimer = 0f;
                session?.AddGold(bonus);
                _eventBus?.Publish(new TreasureGoblinEvent(true, false, pos, bonus));
                _eventBus?.Publish(new BattleBannerEvent("황금 고블린 격파!", $"보너스 +{bonus} 골드 & 특별 보상 획득!", "gold", 2.5f, colorTheme: 4));
                OnMajorEventRewardRequested?.Invoke(pos, false);
                return;
            }

            _goblinTimer -= dt;
            if (_goblinTimer <= 0f)
            {
                Vector2D pos = _activeTreasureGoblin.Position;
                _activeTreasureGoblin.OnDespawn();
                _activeTreasureGoblin = null;
                _eventBus?.Publish(new TreasureGoblinEvent(false, true, pos, 0));
            }
        }

        private void UpdateCursedFrenzy(float dt)
        {
            if (_cursedFrenzyRemaining > 0f)
            {
                _cursedFrenzyRemaining = Math.Max(0f, _cursedFrenzyRemaining - dt);
            }
        }

        private void UpdateWeather(float dt, PlayerEntity leader, MonsterSpawner spawner, bool allowWeatherCycle)
        {
            if (ActiveWeather != BattleWeatherType.Clear)
            {
                _weatherRemaining -= dt;
                if (ActiveWeather == BattleWeatherType.MeteorShower)
                {
                    TickMeteorShower(dt, leader, spawner);
                }

                if (_weatherRemaining <= 0f)
                {
                    ActiveWeather = BattleWeatherType.Clear;
                    _weatherRemaining = 0f;
                    _pendingMeteors.Clear();
                    _eventBus?.Publish(new WeatherEventChangedEvent(BattleWeatherType.Clear, 0f));
                }
                return;
            }

            if (!allowWeatherCycle) return;
            _weatherCooldownTimer -= dt;
            if (_weatherCooldownTimer <= 0f)
            {
                _weatherCooldownTimer = WeatherCycleInterval;
                BattleWeatherType next = (_weatherToggle++ % 2 == 0) ? BattleWeatherType.BloodMoon : BattleWeatherType.MeteorShower;
                ForceWeather(next, WeatherDuration);
            }
        }

        private void TickMeteorShower(float dt, PlayerEntity leader, MonsterSpawner spawner)
        {
            _meteorSpawnTimer -= dt;
            if (_meteorSpawnTimer <= 0f && _pendingMeteors.Count < 4)
            {
                _meteorSpawnTimer = 2.2f;
                double a = _random.NextDouble() * Math.PI * 2.0;
                float r = 2.0f + (float)_random.NextDouble() * 8.5f;
                var pos = new Vector2D(leader.Position.X + (float)Math.Cos(a) * r, leader.Position.Y + (float)Math.Sin(a) * r);
                _pendingMeteors.Add(new ActiveWeatherMeteor(pos, 2.6f, 1.15f));
            }

            for (int i = _pendingMeteors.Count - 1; i >= 0; i--)
            {
                var m = _pendingMeteors[i];
                float rem = m.RemainingTelegraph - dt;
                if (rem > 0f)
                {
                    _pendingMeteors[i] = new ActiveWeatherMeteor(m.Position, m.Radius, rem);
                    continue;
                }

                _pendingMeteors.RemoveAt(i);
                float rSqr = m.Radius * m.Radius;
                if (Vector2D.SqrDistance(leader.Position, m.Position) <= rSqr)
                {
                    leader.TakeDamage(22f);
                }

                if (spawner != null)
                {
                    int hit = spawner.MonsterGrid.QueryRadiusNonAlloc(m.Position, m.Radius, _queryBuffer);
                    float dmg = 220f * leader.Stats.AttackPowerMultiplier;
                    for (int j = 0; j < hit; j++)
                    {
                        var mob = _queryBuffer[j];
                        if (mob != null && mob.IsActive && !mob.IsDead)
                        {
                            CombatHitResolver.ResolveHit(
                                leader, mob, dmg, DamageType.Fireball, m.Position,
                                spawner.MonsterGrid, _eventBus, RuneModifiers.None, "weather_meteor", isBonusProc: true);
                            if (mob.IsActive && !mob.IsDead) mob.ApplyBurn(4.0f, 12f);
                        }
                    }
                }
                _eventBus?.Publish(new FireballExplodedEvent(m.Position, m.Radius, 220f));
            }
        }
    }
}

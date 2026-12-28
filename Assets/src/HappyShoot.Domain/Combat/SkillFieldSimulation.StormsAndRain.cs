using System;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Combat
{
    public sealed partial class SkillFieldSimulation
    {
        private void OnZoneLiveTuning(SkillZoneLiveTuningEvent evt)
        {
            if (evt.IsCataclysm)
            {
                if (evt.HasVortex) _liveCataclysmVortex = evt.EnableVortex;
                if (evt.HasShatter) _liveCataclysmShatter = evt.EnableShatter;
                if (evt.HasPullForce) _liveCataclysmPullForce = evt.PullForce;
            }
            else
            {
                if (evt.HasVortex) _liveBlizzardVortex = evt.EnableVortex;
            }

            for (int i = 0; i < _activeStormZoneCount; i++)
            {
                var z = _stormZones[i];
                if (z.IsCataclysm != evt.IsCataclysm) continue;
                if (evt.HasVortex) z.EnableVortex = evt.EnableVortex;
                if (evt.HasShatter) z.EnableShatter = evt.EnableShatter;
                if (evt.HasPullForce) z.PullForce = evt.PullForce;
            }
        }

        private void OnBlizzardExecuted(BlizzardExecutedEvent e)
        {
            var zone = AcquireStormZoneSlot();
            zone.Id = _nextId++;
            zone.IsCataclysm = false;
            zone.Center = e.CenterPosition;
            zone.Radius = e.Radius;
            zone.Duration = e.Duration;
            zone.Elapsed = 0f;
            zone.TickInterval = e.TickInterval;
            zone.NextTick = 0f;
            zone.DamagePerTick = e.DamagePerTick;
            zone.SlowFactor = e.SlowFactor;
            zone.ChillDuration = e.ChillDuration;
            zone.PullForce = 0f;
            zone.GiantSpikeDamage = 0f;
            zone.GiantSpikeInterval = 999f;
            zone.NextGiantSpike = 999f;
            zone.ShatterDamage = 0f;
            zone.EnableVortex = e.EnableVortex;
            zone.EnableShatter = false;
            zone.NeedsSideScrollRecenter = false;
        }

        private void OnGlacialCataclysmExecuted(GlacialCataclysmExecutedEvent e)
        {
            var zone = AcquireStormZoneSlot();
            zone.Id = _nextId++;
            zone.IsCataclysm = true;
            zone.Center = e.CenterPosition;
            zone.Radius = e.Radius;
            zone.Duration = e.Duration;
            zone.Elapsed = 0f;
            zone.TickInterval = e.TickInterval;
            zone.NextTick = 0f;
            zone.DamagePerTick = e.DamagePerTick;
            zone.SlowFactor = e.SlowFactor;
            zone.ChillDuration = e.ChillDuration;
            zone.PullForce = _liveCataclysmPullForce >= 0f ? _liveCataclysmPullForce : e.PullForce;
            zone.GiantSpikeDamage = e.GiantSpikeDamage;
            zone.GiantSpikeInterval = e.GiantSpikeInterval;
            zone.NextGiantSpike = 0.5f;
            zone.ShatterDamage = e.ShatterDamage;
            zone.EnableVortex = e.EnableVortex || _liveCataclysmVortex;
            zone.EnableShatter = e.EnableShatter || _liveCataclysmShatter;
            zone.NeedsSideScrollRecenter = true;
        }

        private void OnArrowRainExecuted(ArrowRainExecutedEvent evt)
        {
            SpawnArrowRainZone(evt.CenterPosition, evt.Radius, evt.Duration, evt.ArrowCount, evt.DamagePerArrow, isStellar: false);
        }

        private void OnStellarRainExecuted(StellarRainExecutedEvent evt)
        {
            SpawnArrowRainZone(evt.TargetCenter, evt.Radius, evt.Duration, evt.ArrowCount, evt.Damage, isStellar: true);
        }

        private void SpawnArrowRainZone(Vector2D center, float radius, float duration, int arrowCount, float damagePerArrow, bool isStellar)
        {
            if (_activeArrowRainCount >= MaxArrowRainZones) return;
            var zone = _arrowRainZones[_activeArrowRainCount++];
            zone.Id = _nextId++;
            zone.IsStellar = isStellar;
            zone.Center = center;
            zone.Radius = radius;
            zone.DamagePerArrow = damagePerArrow;
            zone.Duration = duration > 0f ? duration : 1.5f;
            zone.Elapsed = 0f;

            int activeLimit = Math.Clamp(arrowCount > 0 ? arrowCount : 32, 16, ActiveArrowRainZoneField.MaxArrowsPerZone);
            zone.ActiveArrowLimit = activeLimit;
            float staggerDuration = zone.Duration * 0.90f;

            for (int a = 0; a < ActiveArrowRainZoneField.MaxArrowsPerZone; a++)
            {
                if (a < activeLimit)
                {
                    float r = _random.NextRange(0f, radius * 0.90f);
                    float angle = _random.NextRange(0f, (float)(Math.PI * 2.0));
                    Vector2D landPos = center + new Vector2D((float)Math.Cos(angle) * r, (float)Math.Sin(angle) * r);
                    Vector2D startPos = landPos + new Vector2D(_random.NextRange(-0.4f, -0.2f), _random.NextRange(4.5f, 6.0f));

                    zone.Arrows[a] = new ActiveRainArrowSlot
                    {
                        StartPos = startPos,
                        TargetPos = landPos,
                        Position = startPos,
                        FallProgress = -((float)a / activeLimit * staggerDuration),
                        FallSpeed = _random.NextRange(8.0f, 10.5f),
                        LandTimer = 0.35f,
                        IsActive = true,
                        HasLanded = false
                    };
                }
                else
                {
                    zone.Arrows[a].IsActive = false;
                }
            }
        }

        private void TickStormZones(float dt, PlayerEntity activeLeader, SpatialGrid2D<MonsterEntity> grid, bool isSideScrollMode)
        {
            for (int z = _activeStormZoneCount - 1; z >= 0; z--)
            {
                var zone = _stormZones[z];
                if (zone.NeedsSideScrollRecenter)
                {
                    zone.NeedsSideScrollRecenter = false;
                    if (isSideScrollMode && grid != null)
                    {
                        Vector2D searchOrigin = activeLeader != null ? activeLeader.Position : zone.Center;
                        zone.Center = SkillCombatResolver.ComputeClusterCenter(searchOrigin, 12f, zone.Center, grid);
                    }
                }

                zone.Elapsed += dt;
                zone.NextTick -= dt;

                if (zone.IsCataclysm)
                {
                    zone.NextGiantSpike -= dt;
                    float remaining = zone.Duration - zone.Elapsed;

                    if (zone.PullForce > 0.05f && grid != null)
                    {
                        SkillCombatResolver.ApplyCataclysmGravityPull(zone.Center, zone.Radius, zone.PullForce, dt, grid);
                    }

                    if (zone.NextGiantSpike <= 0f && remaining > 0.8f)
                    {
                        zone.NextGiantSpike = zone.GiantSpikeInterval;
                        SpawnGiantSpike(zone, grid, isSideScrollMode);
                    }
                }

                if (zone.NextTick <= 0f)
                {
                    zone.NextTick = zone.TickInterval;
                    if (zone.IsCataclysm)
                    {
                        SkillCombatResolver.ResolveCataclysmTick(
                            activeLeader, zone.Center, zone.Radius, zone.DamagePerTick,
                            zone.SlowFactor, zone.ChillDuration, isSideScrollMode, grid, _eventBus);
                    }
                    else
                    {
                        SkillCombatResolver.ResolveBlizzardTick(
                            activeLeader, zone.Center, zone.Radius, zone.DamagePerTick,
                            zone.SlowFactor, zone.ChillDuration, isSideScrollMode, grid, _eventBus);
                    }
                }

                if (zone.Elapsed >= zone.Duration)
                {
                    if (zone.IsCataclysm && zone.EnableShatter)
                    {
                        int zoneId = zone.Id;
                        Vector2D center = zone.Center;
                        float radius = zone.Radius;
                        float shatterDmg = zone.ShatterDamage;
                        SkillCombatResolver.ResolveCataclysmShatter(activeLeader, center, radius, shatterDmg, grid, _eventBus);
                        _eventBus?.Publish(new CataclysmShatterEvent(zoneId, center, radius));
                    }
                    ReleaseStormZoneAt(z);
                }
            }
        }

        private void SpawnGiantSpike(ActiveStormZoneField zone, SpatialGrid2D<MonsterEntity> grid, bool isSideScrollMode)
        {
            if (_activeGiantSpikeCount >= MaxGiantSpikes) return;

            Vector2D targetPos;
            if (isSideScrollMode && grid != null &&
                SkillCombatResolver.TrySelectSmartSpikeTarget(zone.Center, zone.Radius, isGiant: true, _random, grid, out var smartPos))
            {
                targetPos = new Vector2D(
                    smartPos.X + _random.NextRange(-0.20f, 0.20f),
                    smartPos.Y + _random.NextRange(-0.10f, 0.10f));
            }
            else
            {
                float r = (float)Math.Sqrt(_random.NextFloat()) * 0.65f;
                float angle = _random.NextRange(0f, (float)(Math.PI * 2.0));
                targetPos = zone.Center + new Vector2D(
                    (float)Math.Cos(angle) * r * zone.Radius,
                    (float)Math.Sin(angle) * r * zone.Radius * 0.64f);
            }

            var spike = _giantSpikes[_activeGiantSpikeCount++];
            spike.Id = _nextId++;
            spike.ZoneId = zone.Id;
            spike.TargetPos = targetPos;
            spike.StartPos = targetPos + new Vector2D(0f, 7.5f);
            spike.Position = spike.StartPos;
            spike.Progress = 0f;
            spike.Speed = 4.0f;
            spike.Damage = zone.GiantSpikeDamage;
        }

        private void TickGiantSpikes(float dt, PlayerEntity activeLeader, SpatialGrid2D<MonsterEntity> grid)
        {
            for (int i = _activeGiantSpikeCount - 1; i >= 0; i--)
            {
                var spike = _giantSpikes[i];
                spike.Progress += spike.Speed * dt;
                if (spike.Progress >= 1.0f)
                {
                    int zoneId = spike.ZoneId;
                    Vector2D targetPos = spike.TargetPos;
                    float dmg = spike.Damage;
                    ReleaseGiantSpikeAt(i);

                    SkillCombatResolver.ResolveCataclysmGiantSpikeImpact(
                        activeLeader, targetPos, splashRadius: 2.6f, dmg, freezeDuration: 1.5f, grid, _eventBus);
                    _eventBus?.Publish(new CataclysmGiantSpikeImpactEvent(zoneId, targetPos, 2.6f));
                }
                else
                {
                    spike.Position = Lerp(spike.StartPos, spike.TargetPos, spike.Progress);
                }
            }
        }

        private void TickArrowRainZones(float dt, PlayerEntity activeLeader, SpatialGrid2D<MonsterEntity> grid)
        {
            for (int z = _activeArrowRainCount - 1; z >= 0; z--)
            {
                var zone = _arrowRainZones[z];
                zone.Elapsed += dt;
                bool anyAlive = false;

                for (int a = 0; a < zone.ActiveArrowLimit; a++)
                {
                    ref var arrow = ref zone.Arrows[a];
                    if (!arrow.IsActive) continue;

                    arrow.FallProgress += dt * arrow.FallSpeed;
                    if (arrow.FallProgress < 0f)
                    {
                        anyAlive = true;
                        continue;
                    }

                    if (arrow.FallProgress < 1.0f)
                    {
                        arrow.Position = Lerp(arrow.StartPos, arrow.TargetPos, arrow.FallProgress);
                        anyAlive = true;
                    }
                    else
                    {
                        arrow.Position = arrow.TargetPos;
                        if (!arrow.HasLanded)
                        {
                            arrow.HasLanded = true;
                            SkillCombatResolver.ResolveArrowRainImpact(
                                activeLeader, arrow.TargetPos, impactRadius: 0.85f, zone.DamagePerArrow, grid, _eventBus, zone.IsStellar);
                        }

                        arrow.LandTimer -= dt;
                        if (arrow.LandTimer > 0f) anyAlive = true;
                        else arrow.IsActive = false;
                    }
                }

                if (!anyAlive && zone.Elapsed >= zone.Duration)
                {
                    ReleaseArrowRainAt(z);
                }
            }
        }

        private ActiveStormZoneField AcquireStormZoneSlot()
        {
            if (_activeStormZoneCount < MaxStormZones)
            {
                return _stormZones[_activeStormZoneCount++];
            }

            // Recycle oldest slot (index 0) by shifting references left (MaxStormZones <= 10, 0-GC)
            var recycled = _stormZones[0];
            for (int i = 0; i < MaxStormZones - 1; i++)
            {
                _stormZones[i] = _stormZones[i + 1];
            }
            _stormZones[MaxStormZones - 1] = recycled;
            return recycled;
        }

        private void ReleaseStormZoneAt(int index)
        {
            int last = --_activeStormZoneCount;
            if (index != last)
            {
                var tmp = _stormZones[index];
                _stormZones[index] = _stormZones[last];
                _stormZones[last] = tmp;
            }
        }

        private void ReleaseGiantSpikeAt(int index)
        {
            int last = --_activeGiantSpikeCount;
            if (index != last)
            {
                var tmp = _giantSpikes[index];
                _giantSpikes[index] = _giantSpikes[last];
                _giantSpikes[last] = tmp;
            }
        }

        private void ReleaseArrowRainAt(int index)
        {
            int last = --_activeArrowRainCount;
            if (index != last)
            {
                var tmp = _arrowRainZones[index];
                _arrowRainZones[index] = _arrowRainZones[last];
                _arrowRainZones[last] = tmp;
            }
        }
    }
}

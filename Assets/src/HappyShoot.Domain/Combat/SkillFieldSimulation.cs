using System;
using HappyShoot.Domain.Common;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Combat
{
    /// <summary>
    /// Pure C# zero-allocation, seeded-deterministic simulation engine for all 6 delayed/persistent skill families:
    /// Fireball, MeteorStrike, Blizzard, GlacialCataclysm, ArrowRain/StellarRain, and WindGlaive/PhantomGlaive.
    /// Migrates all flight timers, collisions, gravity pulls, giant spikes, and boomerang sweeps out of Unity View Update().
    /// </summary>
    public sealed partial class SkillFieldSimulation : IDisposable
    {
        public const int MaxComets = 40;
        public const int MaxStormZones = 10;
        public const int MaxGiantSpikes = 16;
        public const int MaxArrowRainZones = 8;
        public const int MaxBoomerangs = 48;

        private readonly EventBus _eventBus;
        private readonly IRandomSource _random;

        private readonly ActiveCometField[] _comets = new ActiveCometField[MaxComets];
        private readonly ActiveStormZoneField[] _stormZones = new ActiveStormZoneField[MaxStormZones];
        private readonly ActiveGiantSpikeField[] _giantSpikes = new ActiveGiantSpikeField[MaxGiantSpikes];
        private readonly ActiveArrowRainZoneField[] _arrowRainZones = new ActiveArrowRainZoneField[MaxArrowRainZones];
        private readonly ActiveBoomerangField[] _boomerangs = new ActiveBoomerangField[MaxBoomerangs];

        private int _activeCometCount;
        private int _activeStormZoneCount;
        private int _activeGiantSpikeCount;
        private int _activeArrowRainCount;
        private int _activeBoomerangCount;
        private int _nextId = 1;
        private bool _disposed;

        private bool _liveBlizzardVortex = true;
        private bool _liveCataclysmVortex;
        private bool _liveCataclysmShatter;
        private float _liveCataclysmPullForce = -1f;

        public int ActiveCometCount => _activeCometCount;
        public int ActiveStormZoneCount => _activeStormZoneCount;
        public int ActiveGiantSpikeCount => _activeGiantSpikeCount;
        public int ActiveArrowRainCount => _activeArrowRainCount;
        public int ActiveBoomerangCount => _activeBoomerangCount;

        public ActiveCometField GetActiveComet(int index) => _comets[index];
        public ActiveStormZoneField GetActiveStormZone(int index) => _stormZones[index];
        public ActiveGiantSpikeField GetActiveGiantSpike(int index) => _giantSpikes[index];
        public ActiveArrowRainZoneField GetActiveArrowRain(int index) => _arrowRainZones[index];
        public ActiveBoomerangField GetActiveBoomerang(int index) => _boomerangs[index];

        public SkillFieldSimulation(EventBus eventBus, IRandomSource random = null)
        {
            _eventBus = eventBus;
            _random = random ?? new SystemRandomSource();

            for (int i = 0; i < MaxComets; i++) _comets[i] = new ActiveCometField();
            for (int i = 0; i < MaxStormZones; i++) _stormZones[i] = new ActiveStormZoneField();
            for (int i = 0; i < MaxGiantSpikes; i++) _giantSpikes[i] = new ActiveGiantSpikeField();
            for (int i = 0; i < MaxArrowRainZones; i++) _arrowRainZones[i] = new ActiveArrowRainZoneField();
            for (int i = 0; i < MaxBoomerangs; i++) _boomerangs[i] = new ActiveBoomerangField();

            SubscribeEvents();
        }

        private void SubscribeEvents()
        {
            if (_eventBus == null) return;
            _eventBus.Subscribe<FireballLaunchedEvent>(OnFireballLaunched);
            _eventBus.Subscribe<MeteorStrikeLaunchedEvent>(OnMeteorStrikeLaunched);
            _eventBus.Subscribe<BlizzardExecutedEvent>(OnBlizzardExecuted);
            _eventBus.Subscribe<GlacialCataclysmExecutedEvent>(OnGlacialCataclysmExecuted);
            _eventBus.Subscribe<ArrowRainExecutedEvent>(OnArrowRainExecuted);
            _eventBus.Subscribe<StellarRainExecutedEvent>(OnStellarRainExecuted);
            _eventBus.Subscribe<WindGlaiveExecutedEvent>(OnWindGlaiveExecuted);
            _eventBus.Subscribe<PhantomGlaiveExecutedEvent>(OnPhantomGlaiveExecuted);
            _eventBus.Subscribe<SkillZoneLiveTuningEvent>(OnZoneLiveTuning);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            if (_eventBus == null) return;

            _eventBus.Unsubscribe<FireballLaunchedEvent>(OnFireballLaunched);
            _eventBus.Unsubscribe<MeteorStrikeLaunchedEvent>(OnMeteorStrikeLaunched);
            _eventBus.Unsubscribe<BlizzardExecutedEvent>(OnBlizzardExecuted);
            _eventBus.Unsubscribe<GlacialCataclysmExecutedEvent>(OnGlacialCataclysmExecuted);
            _eventBus.Unsubscribe<ArrowRainExecutedEvent>(OnArrowRainExecuted);
            _eventBus.Unsubscribe<StellarRainExecutedEvent>(OnStellarRainExecuted);
            _eventBus.Unsubscribe<WindGlaiveExecutedEvent>(OnWindGlaiveExecuted);
            _eventBus.Unsubscribe<PhantomGlaiveExecutedEvent>(OnPhantomGlaiveExecuted);
            _eventBus.Unsubscribe<SkillZoneLiveTuningEvent>(OnZoneLiveTuning);
        }

        public void ClearAll()
        {
            for (int i = 0; i < _activeCometCount; i++) _comets[i].HitMonsterIds.Clear();
            for (int i = 0; i < _activeBoomerangCount; i++)
            {
                _boomerangs[i].HitOutward.Clear();
                _boomerangs[i].HitReturn.Clear();
            }
            _activeCometCount = 0;
            _activeStormZoneCount = 0;
            _activeGiantSpikeCount = 0;
            _activeArrowRainCount = 0;
            _activeBoomerangCount = 0;
        }

        public void Tick(
            float dt,
            PlayerEntity activeLeader,
            SpatialGrid2D<MonsterEntity> monsterGrid,
            bool isSideScrollMode = false,
            Func<int, CompanionType, Vector2D?> companionPosResolver = null)
        {
            if (dt <= 0f) return;

            TickComets(dt, activeLeader, monsterGrid);
            TickStormZones(dt, activeLeader, monsterGrid, isSideScrollMode);
            TickGiantSpikes(dt, activeLeader, monsterGrid);
            TickArrowRainZones(dt, activeLeader, monsterGrid);
            TickBoomerangs(dt, activeLeader, monsterGrid, companionPosResolver);
        }

        private void OnFireballLaunched(FireballLaunchedEvent evt)
        {
            if (_activeCometCount >= MaxComets) return;
            var c = _comets[_activeCometCount++];
            Vector2D diff = evt.TargetPosition - evt.StartPosition;
            float dist = diff.Magnitude;
            float speed = evt.Speed > 0f ? evt.Speed : 18f;
            Vector2D dir = dist > 0.001f ? (diff / dist) : Vector2D.Right;

            c.Id = _nextId++;
            c.IsMeteor = false;
            c.StartPos = evt.StartPosition;
            c.TargetPos = evt.TargetPosition;
            c.Position = evt.StartPosition;
            c.Direction = dir;
            c.Speed = speed;
            c.Elapsed = 0f;
            c.TotalDuration = Math.Clamp(dist / speed, 0.08f, 0.60f);
            c.DistanceTravelled = 0f;
            c.MaxDistance = dist;
            c.Radius = evt.Radius;
            c.Damage = evt.Damage;
            c.PiercesRemaining = 0;
            c.BaseAngleDeg = (float)(Math.Atan2(dir.Y, dir.X) * (180.0 / Math.PI));
            c.HitMonsterIds.Clear();
        }

        private void OnMeteorStrikeLaunched(MeteorStrikeLaunchedEvent evt)
        {
            if (_activeCometCount >= MaxComets) return;
            var c = _comets[_activeCometCount++];
            Vector2D diff = evt.TargetPosition - evt.StartPosition;
            float dist = diff.Magnitude;
            Vector2D dir = dist > 0.001f ? (diff / dist) : Vector2D.Right;

            c.Id = _nextId++;
            c.IsMeteor = true;
            c.StartPos = evt.StartPosition;
            c.TargetPos = evt.TargetPosition;
            c.Position = evt.StartPosition;
            c.Direction = dir;
            c.Speed = evt.Speed > 0f ? evt.Speed : 15f;
            c.Elapsed = 0f;
            c.TotalDuration = 0f;
            c.DistanceTravelled = 0f;
            c.MaxDistance = Math.Max(dist + 4.0f, 10.0f);
            c.Radius = evt.Radius;
            c.Damage = evt.Damage;
            c.PiercesRemaining = evt.MaxPierces;
            c.BaseAngleDeg = (float)(Math.Atan2(dir.Y, dir.X) * (180.0 / Math.PI));
            c.HitMonsterIds.Clear();
        }

        private void OnWindGlaiveExecuted(WindGlaiveExecutedEvent evt)
        {
            Vector2D baseDir = evt.TargetDirection.SqrMagnitude > 0.0001f ? evt.TargetDirection.Normalized : Vector2D.Right;
            float baseAngleDeg = (float)(Math.Atan2(baseDir.Y, baseDir.X) * (180.0 / Math.PI));
            int count = Math.Max(1, evt.GlaiveCount);
            float outwardTime = Math.Max(0.25f, evt.MaxDistance / Math.Max(1f, evt.Speed));
            float returnTime = outwardTime * 0.85f;

            for (int i = 0; i < count; i++)
            {
                if (_activeBoomerangCount >= MaxBoomerangs) break;
                float offsetAngle = count > 1 ? (-15f + (30f / (count - 1)) * i) : 0f;
                float finalRad = (baseAngleDeg + offsetAngle) * ((float)Math.PI / 180f);
                Vector2D dir = new Vector2D((float)Math.Cos(finalRad), (float)Math.Sin(finalRad));

                var g = _boomerangs[_activeBoomerangCount++];
                g.Id = _nextId++;
                g.IsPhantom = false;
                g.IsPrimaryBlade = true;
                g.StartPos = evt.Origin;
                g.TargetPeakPos = evt.Origin + dir * evt.MaxDistance;
                g.Position = evt.Origin;
                g.OutwardDuration = outwardTime;
                g.ReturnDuration = returnTime;
                g.ElapsedTime = 0f;
                g.Damage = evt.Damage;
                g.BladeScale = 1.0f;
                g.RotationAngleDeg = _random.NextRange(0f, 360f);
                g.IsReturning = false;
                g.ReturnCasterId = evt.ReturnCasterId;
                g.IsCompanionReturn = evt.IsCompanionReturn;
                g.CompanionType = evt.CompanionType;
                g.HitOutward.Clear();
                g.HitReturn.Clear();
            }
        }

        private void OnPhantomGlaiveExecuted(PhantomGlaiveExecutedEvent evt)
        {
            Vector2D baseDir = evt.TargetDirection.SqrMagnitude > 0.0001f ? evt.TargetDirection.Normalized : Vector2D.Right;
            float baseAngleDeg = (float)(Math.Atan2(baseDir.Y, baseDir.X) * (180.0 / Math.PI));
            float outwardTime = Math.Max(0.25f, evt.MaxDistance / Math.Max(1f, evt.Speed));
            float returnTime = outwardTime * 0.85f;
            float bladeScale = Math.Max(0.1f, evt.BladeScale);

            int phantomCount = Math.Clamp(evt.PhantomCount, 1, 7);
            int totalGlaives = 1 + phantomCount;
            float fanSpread = Math.Min(64f, 16f + phantomCount * 7f);

            for (int i = 0; i < totalGlaives; i++)
            {
                if (_activeBoomerangCount >= MaxBoomerangs) break;
                float offsetAngle = 0f;
                if (i > 0)
                {
                    offsetAngle = phantomCount == 1
                        ? 14f
                        : -fanSpread * 0.5f + (fanSpread / (phantomCount - 1)) * (i - 1);
                }

                float finalRad = (baseAngleDeg + offsetAngle) * ((float)Math.PI / 180f);
                Vector2D dir = new Vector2D((float)Math.Cos(finalRad), (float)Math.Sin(finalRad));

                var g = _boomerangs[_activeBoomerangCount++];
                g.Id = _nextId++;
                g.IsPhantom = true;
                g.IsPrimaryBlade = i == 0;
                g.StartPos = evt.Origin;
                g.TargetPeakPos = evt.Origin + dir * (evt.MaxDistance * (i == 0 ? 1.0f : 0.90f));
                g.Position = evt.Origin;
                g.OutwardDuration = outwardTime;
                g.ReturnDuration = returnTime;
                g.ElapsedTime = 0f;
                g.Damage = evt.Damage * (i == 0 ? 1.0f : 0.65f);
                g.BladeScale = bladeScale;
                g.RotationAngleDeg = _random.NextRange(0f, 360f);
                g.IsReturning = false;
                g.ReturnCasterId = 0;
                g.IsCompanionReturn = false;
                g.CompanionType = CompanionType.Ranger;
                g.HitOutward.Clear();
                g.HitReturn.Clear();
            }
        }

        private void TickComets(float dt, PlayerEntity activeLeader, SpatialGrid2D<MonsterEntity> grid)
        {
            for (int i = _activeCometCount - 1; i >= 0; i--)
            {
                var c = _comets[i];
                c.Elapsed += dt;

                if (!c.IsMeteor)
                {
                    float progress = Math.Clamp(c.Elapsed / c.TotalDuration, 0f, 1f);
                    c.Position = Lerp(c.StartPos, c.TargetPos, progress);
                    if (progress >= 1.0f)
                    {
                        Vector2D targetPos = c.TargetPos;
                        float radius = c.Radius;
                        float dmg = c.Damage;
                        ReleaseCometAt(i);

                        SkillCombatResolver.ResolveFireballExplosion(activeLeader, targetPos, radius, dmg, grid, _eventBus);
                        _eventBus?.Publish(new SkillCometExplodedEvent(isMeteor: false, targetPos, radius));
                        _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.Fireball, volume: 0.90f));
                    }
                }
                else
                {
                    c.DistanceTravelled += c.Speed * dt;
                    c.Position = c.StartPos + c.Direction * c.DistanceTravelled;

                    bool hit = SkillCombatResolver.CheckMeteorCometCollision(c.Position, 0.7f, c.HitMonsterIds, grid);
                    if (hit)
                    {
                        Vector2D hitPos = c.Position;
                        float radius = c.Radius;
                        float dmg = c.Damage;
                        SkillCombatResolver.ResolveMeteorExplosion(activeLeader, hitPos, radius, dmg, grid, _eventBus);
                        _eventBus?.Publish(new SkillCometExplodedEvent(isMeteor: true, hitPos, radius));

                        if (c.PiercesRemaining > 0) c.PiercesRemaining--;
                        else ReleaseCometAt(i);
                    }
                    else if (c.DistanceTravelled >= c.MaxDistance)
                    {
                        Vector2D endPos = c.Position;
                        float radius = c.Radius;
                        float dmg = c.Damage;
                        ReleaseCometAt(i);

                        SkillCombatResolver.ResolveMeteorExplosion(activeLeader, endPos, radius, dmg, grid, _eventBus);
                        _eventBus?.Publish(new SkillCometExplodedEvent(isMeteor: true, endPos, radius));
                    }
                }
            }
        }

        private void TickBoomerangs(
            float dt,
            PlayerEntity activeLeader,
            SpatialGrid2D<MonsterEntity> grid,
            Func<int, CompanionType, Vector2D?> companionPosResolver)
        {
            Vector2D leaderPos = activeLeader != null ? activeLeader.Position : Vector2D.Zero;

            for (int i = _activeBoomerangCount - 1; i >= 0; i--)
            {
                var g = _boomerangs[i];
                g.ElapsedTime += dt;
                g.RotationAngleDeg += 1440f * dt;

                if (!g.IsReturning)
                {
                    float t = Math.Clamp(g.ElapsedTime / g.OutwardDuration, 0f, 1f);
                    float smoothT = (float)Math.Sin(t * Math.PI * 0.5);
                    g.Position = Lerp(g.StartPos, g.TargetPeakPos, smoothT);

                    SkillCombatResolver.ResolveWindGlaiveSweep(
                        activeLeader, g.Position, g.BladeScale, g.Damage, g.HitOutward, grid, _eventBus, g.IsPhantom);

                    if (t >= 1.0f)
                    {
                        g.IsReturning = true;
                        g.ElapsedTime = 0f;
                        g.StartPos = g.Position;
                    }
                }
                else
                {
                    Vector2D returnTarget = leaderPos;
                    if (g.IsCompanionReturn && companionPosResolver != null)
                    {
                        Vector2D? compPos = companionPosResolver(g.ReturnCasterId, g.CompanionType);
                        if (compPos.HasValue) returnTarget = compPos.Value;
                    }

                    float t = Math.Clamp(g.ElapsedTime / g.ReturnDuration, 0f, 1f);
                    g.Position = Lerp(g.StartPos, returnTarget, t * t);

                    SkillCombatResolver.ResolveWindGlaiveSweep(
                        activeLeader, g.Position, g.BladeScale, g.Damage, g.HitReturn, grid, _eventBus, g.IsPhantom);

                    float distSq = (g.Position - returnTarget).SqrMagnitude;
                    if (t >= 1.0f || distSq < 0.25f)
                    {
                        int casterId = g.ReturnCasterId;
                        bool isComp = g.IsCompanionReturn;
                        CompanionType compType = g.CompanionType;
                        ReleaseBoomerangAt(i);
                        _eventBus?.Publish(new GlaiveCaughtEvent(casterId, isComp, compType));
                    }
                }
            }
        }

        private static Vector2D Lerp(Vector2D a, Vector2D b, float t)
        {
            return new Vector2D(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);
        }

        private void ReleaseCometAt(int index)
        {
            int last = --_activeCometCount;
            _comets[index].HitMonsterIds.Clear();
            if (index != last)
            {
                var tmp = _comets[index];
                _comets[index] = _comets[last];
                _comets[last] = tmp;
            }
        }

        private void ReleaseBoomerangAt(int index)
        {
            int last = --_activeBoomerangCount;
            _boomerangs[index].HitOutward.Clear();
            _boomerangs[index].HitReturn.Clear();
            if (index != last)
            {
                var tmp = _boomerangs[index];
                _boomerangs[index] = _boomerangs[last];
                _boomerangs[last] = tmp;
            }
        }
    }
}

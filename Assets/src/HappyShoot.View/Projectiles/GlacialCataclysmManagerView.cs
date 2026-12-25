using System.Collections.Generic;
using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Cameras;
using HappyShoot.View.Monsters;
using HappyShoot.View.Player;
using HappyShoot.View.SideScroll;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Projectiles
{
    /// <summary>
    /// Pure presentation View for Wizard's Evolved Ultimate Skill: Glacial Cataclysm.
    /// Delegates all combat, gravity pull, deep freeze, shatter, and smart targeting to Domain SkillCombatResolver,
    /// backed by O(1) Stack-based PooledActiveList zone pooling.
    /// </summary>
    public class GlacialCataclysmManagerView : MonoBehaviour
    {
        public static GlacialCataclysmManagerView Instance { get; private set; }

        private const int MaxZones = 3;
        private const int RegularSpikesPerZone = 6;
        private const int GiantSpikesPerZone = 2;

        private readonly PooledActiveList<CataclysmZoneVisual> _zonePool = new PooledActiveList<CataclysmZoneVisual>(MaxZones);
        private readonly List<CataclysmZoneVisual> _allZones = new List<CataclysmZoneVisual>(MaxZones);
        private readonly System.Random _targetRng = new System.Random();

        private EventBus _eventBus;
        private MonsterSpawnerView _spawnerView;
        private PlayerView _playerView;
        private GameSessionEntity _gameSession;
        private GlacialCataclysmShatterFxView _shatterFxView;
        private float _currentDecalOpacity = 0.35f;

        private bool IsSideScrollMode => _gameSession != null
            ? _gameSession.IsSideScrollMode
            : (SideScrollModeController.Instance != null && SideScrollModeController.Instance.IsActive);

        public void SetGameSession(GameSessionEntity session) => _gameSession = session;

        public void Initialize(EventBus eventBus, MonsterSpawnerView spawnerView, PlayerView playerView)
        {
            Instance = this;
            _eventBus = eventBus;
            _spawnerView = spawnerView;
            _playerView = playerView;

            _eventBus?.Subscribe<GlacialCataclysmExecutedEvent>(OnGlacialCataclysmExecuted);

            var cfg = Config.SkillConfigRepository.Instance?.GetConfig()?.GlacialCataclysm;
            if (cfg != null) _currentDecalOpacity = cfg.DecalOpacity;

            PrewarmPool();

            var fxGo = new GameObject("CataclysmShatterFx");
            fxGo.transform.SetParent(transform, false);
            _shatterFxView = fxGo.AddComponent<GlacialCataclysmShatterFxView>();
            _shatterFxView.Initialize();

            if (cfg != null)
            {
                SetVortexEnabled(cfg.EnableVortex);
                SetShatterEnabled(cfg.EnableShatter);
            }
        }

        private void OnDestroy()
        {
            _eventBus?.Unsubscribe<GlacialCataclysmExecutedEvent>(OnGlacialCataclysmExecuted);
            if (Instance == this) Instance = null;
        }

        public void SetDecalOpacity(float opacity)
        {
            _currentDecalOpacity = Mathf.Clamp(opacity, 0.05f, 1.0f);
            for (int i = 0; i < _allZones.Count; i++) _allZones[i].DecalOpacity = _currentDecalOpacity;
        }

        public void SetVortexEnabled(bool enabled)
        {
            for (int i = 0; i < _allZones.Count; i++)
            {
                _allZones[i].EnableVortex = enabled;
                if (_allZones[i].VortexPivot != null)
                    _allZones[i].VortexPivot.gameObject.SetActive(enabled && _allZones[i].IsActive);
            }
        }

        public void SetShatterEnabled(bool enabled)
        {
            for (int i = 0; i < _allZones.Count; i++) _allZones[i].EnableShatter = enabled;
        }

        public void SetPullForce(float pullForce)
        {
            for (int i = 0; i < _allZones.Count; i++) _allZones[i].PullForce = pullForce;
        }

        private void PrewarmPool()
        {
            if (_allZones.Count > 0) return;

            var runeSprite = BlizzardSpriteHelper.GetOrCreateRuneCircleSprite();
            var vortexSprite = BlizzardSpriteHelper.GetOrCreateVortexSprite();
            var icicleSprite = BlizzardSpriteHelper.GetOrCreateIcicleSprite();

            _zonePool.Prewarm(MaxZones, z =>
            {
                var zoneGo = new GameObject($"GlacialCataclysmZone_{z}");
                zoneGo.transform.SetParent(transform, false);

                var zone = new CataclysmZoneVisual
                {
                    RootGo = zoneGo,
                    RootTransform = zoneGo.transform,
                    DecalOpacity = _currentDecalOpacity,
                    EnableVortex = false,
                    IsActive = false
                };

                var runePivot = new GameObject("RunePivot");
                runePivot.transform.SetParent(zoneGo.transform, false);
                var runeSub = new GameObject("RuneVisual");
                runeSub.transform.SetParent(runePivot.transform, false);
                var runeSr = runeSub.AddComponent<SpriteRenderer>();
                runeSr.sprite = runeSprite;
                runeSr.color = new Color(0.35f, 0.88f, 1.0f, _currentDecalOpacity);
                SortingLayerHelper.ApplyLayer(runeSr, SortingLayerHelper.GroundDecalId, 5);
                zone.RuneCirclePivot = runePivot.transform;
                zone.RuneCircleTransform = runeSub.transform;
                zone.RuneCircleRenderer = runeSr;

                var vortexPivot = new GameObject("VortexPivot");
                vortexPivot.transform.SetParent(zoneGo.transform, false);
                var vortexSub = new GameObject("VortexVisual");
                vortexSub.transform.SetParent(vortexPivot.transform, false);
                var vortexSr = vortexSub.AddComponent<SpriteRenderer>();
                vortexSr.sprite = vortexSprite;
                vortexSr.color = new Color(0.65f, 0.92f, 1.0f, 0.70f);
                SortingLayerHelper.ApplyLayer(vortexSr, SortingLayerHelper.VfxProjectilesId, 16);
                zone.VortexPivot = vortexPivot.transform;
                zone.VortexTransform = vortexSub.transform;
                zone.VortexRenderer = vortexSr;

                for (int i = 0; i < RegularSpikesPerZone; i++)
                    zone.Spikes.Add(CreateSpikeVisual(zoneGo.transform, $"Spike_{i}", icicleSprite, isGiant: false));

                for (int i = 0; i < GiantSpikesPerZone; i++)
                    zone.Spikes.Add(CreateSpikeVisual(zoneGo.transform, $"GiantSpike_{i}", icicleSprite, isGiant: true));

                zoneGo.SetActive(false);
                _allZones.Add(zone);
                return zone;
            });
        }

        private static FallingGlacialSpike CreateSpikeVisual(Transform parent, string name, Sprite sprite, bool isGiant)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = isGiant ? Color.white : new Color(0.85f, 0.98f, 1.0f, 0.95f);
            SortingLayerHelper.ApplyLayer(sr, SortingLayerHelper.VfxProjectilesId, isGiant ? 23 : 22);
            go.SetActive(false);

            return new FallingGlacialSpike { Transform = go.transform, Renderer = sr, IsActive = false, IsGiant = isGiant };
        }

        private void OnGlacialCataclysmExecuted(GlacialCataclysmExecutedEvent e)
        {
            var targetZone = _zonePool.Acquire(recycleOldestWhenFull: true);
            if (targetZone == null) return;

            Vector2D spawnCenter2D = e.CenterPosition;
            if (IsSideScrollMode && _spawnerView?.MonsterGrid != null)
            {
                Vector2D searchOrigin = _playerView != null && _playerView.Entity != null
                    ? _playerView.Entity.Position
                    : e.CenterPosition;
                spawnCenter2D = SkillCombatResolver.ComputeClusterCenter(searchOrigin, 12f, e.CenterPosition, _spawnerView.MonsterGrid);
            }

            targetZone.Center = new Vector3(spawnCenter2D.X, spawnCenter2D.Y, 0f);
            targetZone.Radius = e.Radius;
            targetZone.Duration = e.Duration;
            targetZone.Elapsed = 0f;
            targetZone.TickInterval = e.TickInterval;
            targetZone.NextTick = 0f;
            targetZone.DamagePerTick = e.DamagePerTick;
            targetZone.SlowFactor = e.SlowFactor;
            targetZone.ChillDuration = e.ChillDuration;
            targetZone.PullForce = e.PullForce;
            targetZone.GiantSpikeDamage = e.GiantSpikeDamage;
            targetZone.GiantSpikeInterval = e.GiantSpikeInterval;
            targetZone.NextGiantSpike = 0.5f;
            targetZone.ShatterDamage = e.ShatterDamage;
            targetZone.DecalOpacity = _currentDecalOpacity;
            targetZone.EnableVortex = e.EnableVortex;
            targetZone.EnableShatter = e.EnableShatter;
            targetZone.IsActive = true;

            targetZone.RootTransform.position = targetZone.Center;
            targetZone.RootGo.SetActive(true);

            bool hideDecal = IsSideScrollMode;
            float scaleDiameter = e.Radius * 2.0f;
            if (targetZone.RuneCirclePivot != null)
            {
                targetZone.RuneCirclePivot.gameObject.SetActive(!hideDecal);
                if (!hideDecal)
                {
                    targetZone.RuneCirclePivot.localScale = new Vector3(scaleDiameter, scaleDiameter * 0.64f, 1f);
                    targetZone.RuneCircleTransform.localScale = Vector3.one;
                    targetZone.RuneCircleTransform.localRotation = Quaternion.identity;
                }
            }

            bool showVortex = e.EnableVortex && !IsSideScrollMode;
            if (targetZone.VortexPivot != null)
            {
                targetZone.VortexPivot.gameObject.SetActive(showVortex);
                if (showVortex)
                {
                    targetZone.VortexPivot.localScale = new Vector3(scaleDiameter * 1.20f, scaleDiameter * 1.20f * 0.64f, 1f);
                    targetZone.VortexTransform.localScale = Vector3.one;
                    targetZone.VortexTransform.localRotation = Quaternion.identity;
                }
            }

            for (int i = 0; i < targetZone.Spikes.Count; i++)
            {
                var spike = targetZone.Spikes[i];
                if (!spike.IsGiant) ResetRegularSpike(targetZone, spike);
                else { spike.IsActive = false; spike.Transform.gameObject.SetActive(false); }
            }

            CameraFollowView.Instance?.TriggerShake("cataclysm_launch", duration: 0.20f, intensity: 0.25f);
        }

        private Vector3 GetSpikeTargetPosition(CataclysmZoneVisual zone, bool isGiant)
        {
            if (IsSideScrollMode && _spawnerView?.MonsterGrid != null)
            {
                var center2D = new Vector2D(zone.Center.x, zone.Center.y);
                if (SkillCombatResolver.TrySelectSmartSpikeTarget(center2D, zone.Radius, isGiant, _targetRng, _spawnerView.MonsterGrid, out var smartPos))
                {
                    float spreadX = isGiant ? Random.Range(-0.20f, 0.20f) : Random.Range(-0.45f, 0.45f);
                    float spreadY = isGiant ? Random.Range(-0.10f, 0.10f) : Random.Range(-0.25f, 0.25f);
                    return new Vector3(smartPos.X + spreadX, smartPos.Y + spreadY, 0f);
                }
            }

            if (isGiant)
            {
                Vector2 circle = Random.insideUnitCircle * 0.65f;
                return zone.Center + new Vector3(circle.x * zone.Radius, circle.y * zone.Radius * 0.64f, 0f);
            }
            Vector2 c = Random.insideUnitCircle;
            return zone.Center + new Vector3(c.x * zone.Radius * 0.85f, c.y * zone.Radius * 0.55f, 0f);
        }

        private void ResetRegularSpike(CataclysmZoneVisual zone, FallingGlacialSpike spike)
        {
            Vector3 groundTarget = GetSpikeTargetPosition(zone, isGiant: false);
            spike.TargetPos = groundTarget;
            spike.StartPos = groundTarget + new Vector3(Random.Range(-0.15f, 0.15f), Random.Range(4.5f, 6.5f), 0f);
            spike.Transform.position = spike.StartPos;
            spike.Transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-4f, 4f));
            spike.Transform.localScale = Vector3.one * Random.Range(1.1f, 1.4f);
            spike.Progress = Random.Range(0f, 0.30f);
            spike.Speed = Random.Range(3.2f, 4.8f);
            spike.IsActive = true;
            spike.Transform.gameObject.SetActive(true);
        }

        private void TriggerGiantSpike(CataclysmZoneVisual zone)
        {
            for (int i = RegularSpikesPerZone; i < zone.Spikes.Count; i++)
            {
                var giant = zone.Spikes[i];
                if (!giant.IsGiant || giant.IsActive) continue;

                Vector3 groundTarget = GetSpikeTargetPosition(zone, isGiant: true);
                giant.TargetPos = groundTarget;
                giant.StartPos = groundTarget + new Vector3(0f, 7.5f, 0f);
                giant.Transform.position = giant.StartPos;
                giant.Transform.localRotation = Quaternion.identity;
                giant.Transform.localScale = Vector3.one * 2.8f;
                giant.Progress = 0f;
                giant.Speed = 4.0f;
                giant.IsActive = true;
                giant.Transform.gameObject.SetActive(true);
                return;
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || _zonePool.ActiveCount == 0) return;

            bool sideScroll = IsSideScrollMode;

            for (int z = _zonePool.ActiveCount - 1; z >= 0; z--)
            {
                var zone = _zonePool[z];
                zone.Elapsed += dt;
                zone.NextTick -= dt;
                zone.NextGiantSpike -= dt;

                UpdateZoneVisuals(zone, dt, sideScroll, out float remaining);

                if (zone.PullForce > 0.05f && _spawnerView?.MonsterGrid != null)
                {
                    SkillCombatResolver.ApplyCataclysmGravityPull(
                        new Vector2D(zone.Center.x, zone.Center.y), zone.Radius, zone.PullForce, dt, _spawnerView.MonsterGrid);
                }

                if (zone.NextGiantSpike <= 0f && remaining > 0.8f)
                {
                    zone.NextGiantSpike = zone.GiantSpikeInterval;
                    TriggerGiantSpike(zone);
                }

                UpdateZoneSpikes(zone, dt, remaining);

                if (zone.NextTick <= 0f)
                {
                    zone.NextTick = zone.TickInterval;
                    SkillCombatResolver.ResolveCataclysmTick(
                        _playerView?.Entity, new Vector2D(zone.Center.x, zone.Center.y), zone.Radius,
                        zone.DamagePerTick, zone.SlowFactor, zone.ChillDuration, sideScroll,
                        _spawnerView?.MonsterGrid, _eventBus);
                }

                if (zone.Elapsed >= zone.Duration)
                {
                    TriggerCataclysmShatter(zone);
                    zone.IsActive = false;
                    zone.RootGo.SetActive(false);
                    _zonePool.ReleaseAt(z);
                }
            }
        }

        private static void UpdateZoneVisuals(CataclysmZoneVisual zone, float dt, bool hideDecal, out float remaining)
        {
            if (zone.RuneCirclePivot != null && zone.RuneCirclePivot.gameObject.activeSelf == hideDecal)
                zone.RuneCirclePivot.gameObject.SetActive(!hideDecal);

            float pulse = 1f + 0.045f * Mathf.Sin(zone.Elapsed * 6f);
            if (!hideDecal)
            {
                zone.RuneCircleTransform.Rotate(0f, 0f, 35f * dt);
                if (zone.RuneCirclePivot != null)
                    zone.RuneCirclePivot.localScale = new Vector3(zone.Radius * 2.0f * pulse, zone.Radius * 2.0f * 0.64f * pulse, 1f);
            }

            bool hideVortex = hideDecal || !zone.EnableVortex;
            if (zone.VortexPivot != null && zone.VortexPivot.gameObject.activeSelf == hideVortex)
                zone.VortexPivot.gameObject.SetActive(!hideVortex);

            if (!hideVortex)
            {
                zone.VortexTransform.Rotate(0f, 0f, -140f * dt);
                if (zone.VortexPivot != null)
                    zone.VortexPivot.localScale = new Vector3(zone.Radius * 2.40f * pulse, zone.Radius * 2.40f * 0.64f * pulse, 1f);
            }

            remaining = zone.Duration - zone.Elapsed;
            float fadeIn = Mathf.Clamp01(zone.Elapsed / 0.25f);
            float fadeOut = remaining < 0.6f ? Mathf.Clamp01(remaining / 0.6f) : 1.0f;
            float alpha = fadeIn * fadeOut;

            if (!hideDecal && zone.RuneCircleRenderer != null)
            {
                Color rc = zone.RuneCircleRenderer.color;
                rc.a = Utils.SkillVfxOpacityHelper.Apply(zone.DecalOpacity * alpha);
                zone.RuneCircleRenderer.color = rc;
            }
            if (!hideVortex && zone.VortexRenderer != null)
            {
                Color vc = zone.VortexRenderer.color;
                vc.a = Utils.SkillVfxOpacityHelper.Apply(0.75f * alpha);
                zone.VortexRenderer.color = vc;
            }
        }

        private void UpdateZoneSpikes(CataclysmZoneVisual zone, float dt, float remaining)
        {
            for (int i = 0; i < zone.Spikes.Count; i++)
            {
                var spike = zone.Spikes[i];
                if (!spike.IsActive) continue;

                spike.Progress += spike.Speed * dt;
                if (spike.Progress >= 1.0f)
                {
                    if (spike.IsGiant)
                    {
                        CameraFollowView.Instance?.TriggerShake("giant_spike", duration: 0.16f, intensity: 0.30f);
                        SkillCombatResolver.ResolveCataclysmGiantSpikeImpact(
                            _playerView?.Entity, new Vector2D(spike.TargetPos.x, spike.TargetPos.y),
                            splashRadius: 2.6f, zone.GiantSpikeDamage, freezeDuration: 1.5f,
                            _spawnerView?.MonsterGrid, _eventBus);
                        spike.IsActive = false;
                        spike.Transform.gameObject.SetActive(false);
                    }
                    else if (remaining > 0.5f)
                    {
                        ResetRegularSpike(zone, spike);
                    }
                    else
                    {
                        spike.IsActive = false;
                        spike.Transform.gameObject.SetActive(false);
                    }
                }
                else
                {
                    spike.Transform.position = Vector3.Lerp(spike.StartPos, spike.TargetPos, spike.Progress);
                }
            }
        }

        private void TriggerCataclysmShatter(CataclysmZoneVisual zone)
        {
            if (!zone.EnableShatter) return;

            CameraFollowView.Instance?.TriggerShake("cataclysm_shatter", duration: 0.32f, intensity: 0.50f);
            HitStopManager.Instance?.TriggerTieredHitStop(HitStopTier.Heavy, 0.055f, 0.08f);
            _shatterFxView?.PlayShatter(zone.Center, zone.Radius);

            SkillCombatResolver.ResolveCataclysmShatter(
                _playerView?.Entity, new Vector2D(zone.Center.x, zone.Center.y),
                zone.Radius, zone.ShatterDamage, _spawnerView?.MonsterGrid, _eventBus);
        }
    }
}

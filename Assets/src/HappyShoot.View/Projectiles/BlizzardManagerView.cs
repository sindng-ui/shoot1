using System.Collections.Generic;
using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Cameras;
using HappyShoot.View.Monsters;
using HappyShoot.View.SideScroll;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Projectiles
{
    /// <summary>
    /// Pure presentation View for Wizard's Blizzard storm visuals, backed by O(1) Stack-based zone pooling.
    /// Delegates all elliptical/circular damage and chill tick combat to Domain SkillCombatResolver.
    /// </summary>
    public class BlizzardManagerView : MonoBehaviour
    {
        public static BlizzardManagerView Instance { get; private set; }

        private sealed class FallingIcicle
        {
            public Transform Transform;
            public SpriteRenderer Renderer;
            public Vector3 StartPos;
            public Vector3 TargetPos;
            public float Progress;
            public float Speed;
            public bool IsActive;
        }

        private sealed class BlizzardZone
        {
            public Vector3 Center;
            public float Radius;
            public float Duration;
            public float Elapsed;
            public float TickInterval;
            public float NextTick;
            public float DamagePerTick;
            public float SlowFactor;
            public float ChillDuration;
            public float DecalOpacity;
            public bool EnableVortex;
            public bool IsActive;

            public Transform RootTransform;
            public GameObject RootGo;
            public Transform RuneCirclePivot;
            public Transform RuneCircleTransform;
            public SpriteRenderer RuneCircleRenderer;
            public Transform VortexPivot;
            public Transform VortexTransform;
            public SpriteRenderer VortexRenderer;

            public readonly List<FallingIcicle> Icicles = new List<FallingIcicle>(8);
        }

        private const int MaxZones = 6;
        private const int IciclesPerZone = 6;
        private readonly PooledActiveList<BlizzardZone> _zonePool = new PooledActiveList<BlizzardZone>(MaxZones);
        private readonly List<BlizzardZone> _allZones = new List<BlizzardZone>(MaxZones);

        private EventBus _eventBus;
        private MonsterSpawnerView _spawnerView;
        private Player.PlayerView _playerView;
        private GameSessionEntity _gameSession;
        private float _currentDecalOpacity = 0.35f;

        private bool IsSideScrollMode => _gameSession != null
            ? _gameSession.IsSideScrollMode
            : (SideScrollModeController.Instance != null && SideScrollModeController.Instance.IsActive);

        public void SetGameSession(GameSessionEntity session) => _gameSession = session;

        public void Initialize(EventBus eventBus, MonsterSpawnerView spawnerView = null, Player.PlayerView playerView = null)
        {
            Instance = this;
            _eventBus = eventBus;
            _spawnerView = spawnerView;
            _playerView = playerView;

            _eventBus?.Subscribe<BlizzardExecutedEvent>(OnBlizzardExecuted);

            var cfg = Config.SkillConfigRepository.Instance?.GetConfig()?.Blizzard;
            if (cfg != null) _currentDecalOpacity = cfg.DecalOpacity;

            PrewarmPool();
            if (cfg != null) SetVortexEnabled(cfg.EnableVortex);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            _eventBus?.Unsubscribe<BlizzardExecutedEvent>(OnBlizzardExecuted);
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

        private void PrewarmPool()
        {
            if (_allZones.Count > 0) return;

            BlizzardSpriteHelper.ClearCache();
            var runeSprite = BlizzardSpriteHelper.GetOrCreateRuneCircleSprite();
            var vortexSprite = BlizzardSpriteHelper.GetOrCreateVortexSprite();
            var icicleSprite = BlizzardSpriteHelper.GetOrCreateIcicleSprite();

            _zonePool.Prewarm(MaxZones, z =>
            {
                var zoneGo = new GameObject($"BlizzardZone_{z + 1}");
                zoneGo.transform.SetParent(transform, false);

                var runePivotGo = new GameObject("RuneCirclePivot");
                runePivotGo.transform.SetParent(zoneGo.transform, false);
                var runeGo = new GameObject("RuneCircle");
                runeGo.transform.SetParent(runePivotGo.transform, false);
                var runeSr = runeGo.AddComponent<SpriteRenderer>();
                runeSr.sprite = runeSprite;
                runeSr.color = new Color(0.55f, 0.82f, 0.95f, 0.35f);
                SortingLayerHelper.ApplyLayer(runeSr, SortingLayerHelper.GroundDecalId, 5);

                var vortexPivotGo = new GameObject("VortexPivot");
                vortexPivotGo.transform.SetParent(zoneGo.transform, false);
                var vortexGo = new GameObject("Vortex");
                vortexGo.transform.SetParent(vortexPivotGo.transform, false);
                var vortexSr = vortexGo.AddComponent<SpriteRenderer>();
                vortexSr.sprite = vortexSprite;
                vortexSr.color = new Color(0.70f, 0.95f, 1.0f, 0.75f);
                SortingLayerHelper.ApplyLayer(vortexSr, SortingLayerHelper.VfxProjectilesId, 16);

                var zone = new BlizzardZone
                {
                    RootGo = zoneGo,
                    RootTransform = zoneGo.transform,
                    RuneCirclePivot = runePivotGo.transform,
                    RuneCircleTransform = runeGo.transform,
                    RuneCircleRenderer = runeSr,
                    VortexPivot = vortexPivotGo.transform,
                    VortexTransform = vortexGo.transform,
                    VortexRenderer = vortexSr,
                    IsActive = false
                };

                for (int i = 0; i < IciclesPerZone; i++)
                {
                    var icicleGo = new GameObject($"Icicle_{i + 1}");
                    icicleGo.transform.SetParent(zoneGo.transform, false);
                    var icicleSr = icicleGo.AddComponent<SpriteRenderer>();
                    icicleSr.sprite = icicleSprite;
                    icicleSr.color = new Color(0.90f, 0.98f, 1.0f, 0.95f);
                    SortingLayerHelper.ApplyLayer(icicleSr, SortingLayerHelper.VfxProjectilesId, 22);
                    icicleGo.SetActive(false);

                    zone.Icicles.Add(new FallingIcicle { Transform = icicleGo.transform, Renderer = icicleSr, IsActive = false });
                }

                zoneGo.SetActive(false);
                _allZones.Add(zone);
                return zone;
            });
        }

        private void OnBlizzardExecuted(BlizzardExecutedEvent e)
        {
            var targetZone = _zonePool.Acquire(recycleOldestWhenFull: true);
            if (targetZone == null) return;

            targetZone.Center = new Vector3(e.CenterPosition.X, e.CenterPosition.Y, 0f);
            targetZone.Radius = e.Radius;
            targetZone.Duration = e.Duration;
            targetZone.Elapsed = 0f;
            targetZone.TickInterval = e.TickInterval;
            targetZone.NextTick = 0f;
            targetZone.DamagePerTick = e.DamagePerTick;
            targetZone.SlowFactor = e.SlowFactor;
            targetZone.ChillDuration = e.ChillDuration;
            targetZone.DecalOpacity = _currentDecalOpacity;
            targetZone.EnableVortex = e.EnableVortex;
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

            bool showVortex = e.EnableVortex && !hideDecal;
            if (targetZone.VortexPivot != null)
            {
                targetZone.VortexPivot.gameObject.SetActive(showVortex);
                if (showVortex)
                {
                    targetZone.VortexPivot.localScale = new Vector3(scaleDiameter * 1.15f, scaleDiameter * 1.15f * 0.64f, 1f);
                    targetZone.VortexTransform.localScale = Vector3.one;
                    targetZone.VortexTransform.localRotation = Quaternion.identity;
                }
            }

            for (int i = 0; i < targetZone.Icicles.Count; i++) ResetIcicle(targetZone, targetZone.Icicles[i]);

            CameraFollowView.Instance?.TriggerShake("blizzard", duration: 0.14f, intensity: 0.18f, isHeavy: false);
        }

        private static void ResetIcicle(BlizzardZone zone, FallingIcicle icicle)
        {
            Vector2 randomCircle = Random.insideUnitCircle;
            Vector3 groundTarget = zone.Center + new Vector3(randomCircle.x * zone.Radius * 0.78f, randomCircle.y * zone.Radius * 0.50f, 0f);
            icicle.TargetPos = groundTarget;
            icicle.StartPos = groundTarget + new Vector3(Random.Range(-0.2f, 0.2f), Random.Range(3.5f, 5.5f), 0f);
            icicle.Transform.position = icicle.StartPos;
            icicle.Transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-3f, 3f));
            icicle.Transform.localScale = Vector3.one * Random.Range(0.85f, 1.15f);
            icicle.Progress = Random.Range(0f, 0.35f);
            icicle.Speed = Random.Range(2.8f, 4.2f);
            icicle.IsActive = true;
            icicle.Transform.gameObject.SetActive(true);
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

                if (zone.RuneCirclePivot != null && zone.RuneCirclePivot.gameObject.activeSelf == sideScroll)
                    zone.RuneCirclePivot.gameObject.SetActive(!sideScroll);

                float pulse = 1f + 0.035f * Mathf.Sin(zone.Elapsed * 5f);
                if (!sideScroll)
                {
                    zone.RuneCircleTransform.Rotate(0f, 0f, 25f * dt);
                    if (zone.RuneCirclePivot != null)
                        zone.RuneCirclePivot.localScale = new Vector3(zone.Radius * 2.0f * pulse, zone.Radius * 2.0f * 0.64f * pulse, 1f);
                }

                bool hideVortex = sideScroll || !zone.EnableVortex;
                if (zone.VortexPivot != null && zone.VortexPivot.gameObject.activeSelf == hideVortex)
                    zone.VortexPivot.gameObject.SetActive(!hideVortex);

                if (!hideVortex)
                {
                    zone.VortexTransform.Rotate(0f, 0f, -100f * dt);
                    if (zone.VortexPivot != null)
                        zone.VortexPivot.localScale = new Vector3(zone.Radius * 2.30f * pulse, zone.Radius * 2.30f * 0.64f * pulse, 1f);
                }

                float remaining = zone.Duration - zone.Elapsed;
                float alphaMultiplier = Mathf.Clamp01(zone.Elapsed / 0.25f) * (remaining < 0.5f ? Mathf.Clamp01(remaining / 0.5f) : 1.0f);

                if (!sideScroll && zone.RuneCircleRenderer != null)
                {
                    Color rc = zone.RuneCircleRenderer.color;
                    rc.a = Utils.SkillVfxOpacityHelper.Apply(zone.DecalOpacity * alphaMultiplier);
                    zone.RuneCircleRenderer.color = rc;
                }
                if (!hideVortex && zone.VortexRenderer != null)
                {
                    Color vc = zone.VortexRenderer.color;
                    vc.a = Utils.SkillVfxOpacityHelper.Apply(0.70f * alphaMultiplier);
                    zone.VortexRenderer.color = vc;
                }

                for (int i = 0; i < zone.Icicles.Count; i++)
                {
                    var icicle = zone.Icicles[i];
                    if (!icicle.IsActive) continue;

                    icicle.Progress += icicle.Speed * dt;
                    if (icicle.Progress >= 1.0f)
                    {
                        if (remaining > 0.4f) ResetIcicle(zone, icicle);
                        else { icicle.IsActive = false; icicle.Transform.gameObject.SetActive(false); }
                    }
                    else
                    {
                        icicle.Transform.position = Vector3.Lerp(icicle.StartPos, icicle.TargetPos, icicle.Progress);
                    }
                }

                if (zone.NextTick <= 0f)
                {
                    zone.NextTick = zone.TickInterval;
                    SkillCombatResolver.ResolveBlizzardTick(
                        _playerView?.Entity, new Vector2D(zone.Center.x, zone.Center.y), zone.Radius,
                        zone.DamagePerTick, zone.SlowFactor, zone.ChillDuration, sideScroll,
                        _spawnerView?.MonsterGrid, _eventBus);
                }

                if (zone.Elapsed >= zone.Duration)
                {
                    zone.IsActive = false;
                    zone.RootGo.SetActive(false);
                    _zonePool.ReleaseAt(z);
                }
            }
        }
    }
}

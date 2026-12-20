using System.Collections.Generic;
using UnityEngine;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Cameras;
using HappyShoot.View.Monsters;
using HappyShoot.View.SideScroll;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Projectiles
{
    /// <summary>
    /// Presentation View managing the visual animation, persistent storm zone, and damage/chill ticks for Wizard's Blizzard.
    /// Spawns rotating frost rune circles, swirling blizzard winds, and plunging crystal icicles.
    /// When chilled enemies die within the storm, they shatter into ice shards.
    /// Strictly modular and under 500 lines.
    /// </summary>
    public class BlizzardManagerView : MonoBehaviour
    {
        public static BlizzardManagerView Instance { get; private set; }

        private static bool IsSideScrollMode => SideScrollModeController.Instance != null && SideScrollModeController.Instance.IsActive;

        private class FallingIcicle
        {
            public Transform Transform;
            public SpriteRenderer Renderer;
            public Vector3 StartPos;
            public Vector3 TargetPos;
            public float Progress;
            public float Speed;
            public bool IsActive;
        }

        private class BlizzardZone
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

            public List<FallingIcicle> Icicles = new List<FallingIcicle>(8);
        }

        private const int MaxZones = 6;
        private const int IciclesPerZone = 6;
        private readonly List<BlizzardZone> _zones = new List<BlizzardZone>(MaxZones);
        private readonly List<MonsterEntity> _queryBuffer = new List<MonsterEntity>(32);

        private EventBus _eventBus;
        private MonsterSpawnerView _spawnerView;
        private Player.PlayerView _playerView;

        public void Initialize(EventBus eventBus, MonsterSpawnerView spawnerView = null, Player.PlayerView playerView = null)
        {
            Instance = this;
            _eventBus = eventBus;
            _spawnerView = spawnerView;
            _playerView = playerView;

            if (_eventBus != null)
            {
                _eventBus.Subscribe<BlizzardExecutedEvent>(OnBlizzardExecuted);
            }

            var cfg = Config.SkillConfigRepository.Instance?.GetConfig()?.Blizzard;
            if (cfg != null)
            {
                _currentDecalOpacity = cfg.DecalOpacity;
            }

            PrewarmPool();

            if (cfg != null)
            {
                SetVortexEnabled(cfg.EnableVortex);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;

            if (_eventBus != null)
            {
                _eventBus.Unsubscribe<BlizzardExecutedEvent>(OnBlizzardExecuted);
            }
        }

        private float _currentDecalOpacity = 0.35f;

        /// <summary>
        /// Real-time live adjustment for Blizzard ground rune circle decal opacity (0.05~1.0).
        /// </summary>
        public void SetDecalOpacity(float opacity)
        {
            _currentDecalOpacity = Mathf.Clamp(opacity, 0.05f, 1.0f);
            for (int i = 0; i < _zones.Count; i++)
            {
                _zones[i].DecalOpacity = _currentDecalOpacity;
            }
        }

        /// <summary>
        /// Real-time live toggle for Blizzard vortex visual effect across active and pooled zones.
        /// </summary>
        public void SetVortexEnabled(bool enabled)
        {
            for (int i = 0; i < _zones.Count; i++)
            {
                _zones[i].EnableVortex = enabled;
                if (_zones[i].VortexPivot != null)
                {
                    _zones[i].VortexPivot.gameObject.SetActive(enabled && _zones[i].IsActive);
                }
            }
        }

        private void PrewarmPool()
        {
            if (_zones.Count > 0) return;

            BlizzardSpriteHelper.ClearCache();
            var runeSprite = BlizzardSpriteHelper.GetOrCreateRuneCircleSprite();
            var vortexSprite = BlizzardSpriteHelper.GetOrCreateVortexSprite();
            var icicleSprite = BlizzardSpriteHelper.GetOrCreateIcicleSprite();

            for (int z = 0; z < MaxZones; z++)
            {
                var zoneGo = new GameObject($"BlizzardZone_{z + 1}");
                zoneGo.transform.SetParent(transform, false);

                // 1. Ground Frost Rune Circle (Decal with Top-Down Ellipse Perspective Pivot)
                var runePivotGo = new GameObject("RuneCirclePivot");
                runePivotGo.transform.SetParent(zoneGo.transform, false);

                var runeGo = new GameObject("RuneCircle");
                runeGo.transform.SetParent(runePivotGo.transform, false);
                var runeSr = runeGo.AddComponent<SpriteRenderer>();
                runeSr.sprite = runeSprite;
                runeSr.color = new Color(0.55f, 0.82f, 0.95f, 0.35f);
                Utils.SortingLayerHelper.ApplyLayer(runeSr, Utils.SortingLayerHelper.GroundDecalId, 5);

                // 2. Swirling Frost Vortex (with Top-Down Ellipse Perspective Pivot)
                var vortexPivotGo = new GameObject("VortexPivot");
                vortexPivotGo.transform.SetParent(zoneGo.transform, false);

                var vortexGo = new GameObject("Vortex");
                vortexGo.transform.SetParent(vortexPivotGo.transform, false);
                var vortexSr = vortexGo.AddComponent<SpriteRenderer>();
                vortexSr.sprite = vortexSprite;
                vortexSr.color = new Color(0.70f, 0.95f, 1.0f, 0.75f);
                Utils.SortingLayerHelper.ApplyLayer(vortexSr, Utils.SortingLayerHelper.VfxProjectilesId, 16);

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

                // 3. Falling Icicles
                for (int i = 0; i < IciclesPerZone; i++)
                {
                    var icicleGo = new GameObject($"Icicle_{i + 1}");
                    icicleGo.transform.SetParent(zoneGo.transform, false);
                    var icicleSr = icicleGo.AddComponent<SpriteRenderer>();
                    icicleSr.sprite = icicleSprite;
                    icicleSr.color = new Color(0.90f, 0.98f, 1.0f, 0.95f);
                    Utils.SortingLayerHelper.ApplyLayer(icicleSr, Utils.SortingLayerHelper.VfxProjectilesId, 22);
                    icicleGo.SetActive(false);

                    zone.Icicles.Add(new FallingIcicle
                    {
                        Transform = icicleGo.transform,
                        Renderer = icicleSr,
                        IsActive = false
                    });
                }

                zoneGo.SetActive(false);
                _zones.Add(zone);
            }
        }

        private void OnBlizzardExecuted(BlizzardExecutedEvent e)
        {
            BlizzardZone targetZone = null;
            for (int i = 0; i < _zones.Count; i++)
            {
                if (!_zones[i].IsActive)
                {
                    targetZone = _zones[i];
                    break;
                }
            }

            if (targetZone == null) targetZone = _zones[0]; // Recycle oldest

            targetZone.Center = new Vector3((float)e.CenterPosition.X, (float)e.CenterPosition.Y, 0f);
            targetZone.Radius = e.Radius;
            targetZone.Duration = e.Duration;
            targetZone.Elapsed = 0f;
            targetZone.TickInterval = e.TickInterval;
            targetZone.NextTick = 0f; // Instant initial tick
            targetZone.DamagePerTick = e.DamagePerTick;
            targetZone.SlowFactor = e.SlowFactor;
            targetZone.ChillDuration = e.ChillDuration;
            targetZone.DecalOpacity = _currentDecalOpacity;
            targetZone.EnableVortex = e.EnableVortex;
            targetZone.IsActive = true;

            targetZone.RootTransform.position = targetZone.Center;
            targetZone.RootGo.SetActive(true);

            // Scale visuals to match radius with top-down perspective (Y: 0.64x ellipse)
            // In horizontal side-scrolling mode, hide the ground rune circle decal completely!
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
                    targetZone.VortexPivot.localScale = new Vector3(scaleDiameter * 1.15f, scaleDiameter * 1.15f * 0.64f, 1f);
                    targetZone.VortexTransform.localScale = Vector3.one;
                    targetZone.VortexTransform.localRotation = Quaternion.identity;
                }
            }

            // Initialize Falling Icicles
            for (int i = 0; i < targetZone.Icicles.Count; i++)
            {
                ResetIcicle(targetZone, targetZone.Icicles[i]);
            }

            CameraFollowView.Instance?.TriggerShake("blizzard", duration: 0.14f, intensity: 0.18f);
        }

        private void ResetIcicle(BlizzardZone zone, FallingIcicle icicle)
        {
            Vector2 randomCircle = Random.insideUnitCircle;
            Vector3 groundTarget = zone.Center + new Vector3(randomCircle.x * zone.Radius * 0.78f, randomCircle.y * zone.Radius * 0.50f, 0f);
            float dropHeight = Random.Range(3.5f, 5.5f);

            icicle.TargetPos = groundTarget;
            icicle.StartPos = groundTarget + new Vector3(Random.Range(-0.2f, 0.2f), dropHeight, 0f);
            icicle.Transform.position = icicle.StartPos;
            icicle.Transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-3f, 3f));
            icicle.Transform.localScale = Vector3.one * Random.Range(0.85f, 1.15f);
            icicle.Progress = Random.Range(0f, 0.35f); // Stagger initial drop
            icicle.Speed = Random.Range(2.8f, 4.2f);
            icicle.IsActive = true;
            icicle.Transform.gameObject.SetActive(true);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            for (int z = 0; z < _zones.Count; z++)
            {
                var zone = _zones[z];
                if (!zone.IsActive) continue;

                zone.Elapsed += dt;
                zone.NextTick -= dt;

                // 1. Visual Rotations & Pulsing
                bool hideDecal = IsSideScrollMode;
                if (zone.RuneCirclePivot != null && zone.RuneCirclePivot.gameObject.activeSelf == hideDecal)
                {
                    zone.RuneCirclePivot.gameObject.SetActive(!hideDecal);
                }

                float pulse = 1f + 0.035f * Mathf.Sin(zone.Elapsed * 5f);
                if (!hideDecal)
                {
                    // Child transforms rotate freely while parent pivots maintain the fixed ground ellipse perspective!
                    zone.RuneCircleTransform.Rotate(0f, 0f, 25f * dt);
                    if (zone.RuneCirclePivot != null)
                    {
                        zone.RuneCirclePivot.localScale = new Vector3(zone.Radius * 2.0f * pulse, zone.Radius * 2.0f * 0.64f * pulse, 1f);
                    }
                }

                // Swirling vortex visual calculations are skipped entirely if vortex is disabled or in side-scroll mode!
                bool hideVortex = IsSideScrollMode || !zone.EnableVortex;
                if (zone.VortexPivot != null && zone.VortexPivot.gameObject.activeSelf == hideVortex)
                {
                    zone.VortexPivot.gameObject.SetActive(!hideVortex);
                }

                if (!hideVortex)
                {
                    zone.VortexTransform.Rotate(0f, 0f, -100f * dt);
                    if (zone.VortexPivot != null)
                    {
                        zone.VortexPivot.localScale = new Vector3(zone.Radius * 2.30f * pulse, zone.Radius * 2.30f * 0.64f * pulse, 1f);
                    }
                }

                // Fade in smoothly over 0.25s and fade out near end of duration (0.5s)
                float remaining = zone.Duration - zone.Elapsed;
                float fadeIn = Mathf.Clamp01(zone.Elapsed / 0.25f);
                float fadeOut = remaining < 0.5f ? Mathf.Clamp01(remaining / 0.5f) : 1.0f;
                float alphaMultiplier = fadeIn * fadeOut;

                if (!hideDecal && zone.RuneCircleRenderer != null)
                {
                    Color rc = zone.RuneCircleRenderer.color;
                    rc.a = zone.DecalOpacity * alphaMultiplier;
                    zone.RuneCircleRenderer.color = rc;
                }

                if (!hideVortex && zone.VortexRenderer != null)
                {
                    Color vc = zone.VortexRenderer.color;
                    vc.a = 0.70f * alphaMultiplier;
                    zone.VortexRenderer.color = vc;
                }

                // 2. Animate Falling Icicles
                for (int i = 0; i < zone.Icicles.Count; i++)
                {
                    var icicle = zone.Icicles[i];
                    if (!icicle.IsActive) continue;

                    icicle.Progress += icicle.Speed * dt;
                    if (icicle.Progress >= 1.0f)
                    {
                        // Landed! Recycle new drop if zone still active
                        if (remaining > 0.4f)
                        {
                            ResetIcicle(zone, icicle);
                        }
                        else
                        {
                            icicle.IsActive = false;
                            icicle.Transform.gameObject.SetActive(false);
                        }
                    }
                    else
                    {
                        icicle.Transform.position = Vector3.Lerp(icicle.StartPos, icicle.TargetPos, icicle.Progress);
                    }
                }

                // 3. Periodic Damage & Chill Application Ticks
                if (zone.NextTick <= 0f)
                {
                    zone.NextTick = zone.TickInterval;
                    ApplyBlizzardTick(zone);
                }

                // 4. Expiration
                if (zone.Elapsed >= zone.Duration)
                {
                    zone.IsActive = false;
                    zone.RootGo.SetActive(false);
                }
            }
        }

        private void ApplyBlizzardTick(BlizzardZone zone)
        {
            if (_spawnerView == null || _spawnerView.MonsterGrid == null) return;

            Vector2D center2D = new Vector2D(zone.Center.x, zone.Center.y);
            // Spatial grid query uses circular bounding radius
            int hitCount = _spawnerView.MonsterGrid.QueryRadiusNonAlloc(center2D, zone.Radius, _queryBuffer);

            // Elliptical hit test conforming to the perspective (Y: 0.64x in top-down, full circle in side-scroll)
            float rx = zone.Radius;
            float ry = IsSideScrollMode ? zone.Radius : zone.Radius * 0.64f;
            float invRx = 1f / rx;
            float invRy = 1f / ry;

            for (int i = 0; i < hitCount; i++)
            {
                var monster = _queryBuffer[i];
                if (monster != null && monster.IsActive && !monster.IsDead)
                {
                    float dx = (float)(monster.Position.X - center2D.X);
                    float dy = (float)(monster.Position.Y - center2D.Y);
                    float normX = dx * invRx;
                    float normY = dy * invRy;

                    // Exclude monsters outside the visual elliptical blizzard zone
                    if (normX * normX + normY * normY > 1.0f)
                    {
                        continue;
                    }

                    // 1. Apply Slow / Chill (SlowFactor: e.g. 0.40f -> 40% slow, 0.60f with m_ice1)
                    monster.ApplyChill(zone.ChillDuration, zone.SlowFactor);

                    // 2. Resolve Damage via CombatHitResolver (supports Leech/Chain/Detonate & Ice Awakenings)
                    var caster = _playerView?.Entity;
                    var rune = HappyShoot.Domain.Skills.CombatHitResolver.FindSkillRune(caster, "blizzard");
                    HappyShoot.Domain.Skills.CombatHitResolver.ResolveHit(
                        caster, monster, zone.DamagePerTick, DamageType.Ice,
                        center2D, _spawnerView.MonsterGrid, _eventBus, rune, "blizzard");
                }
            }
        }
    }
}

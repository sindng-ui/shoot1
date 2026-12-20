using System.Collections.Generic;
using UnityEngine;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Cameras;
using HappyShoot.View.Monsters;
using HappyShoot.View.Player;
using HappyShoot.View.SideScroll;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Projectiles
{
    /// <summary>
    /// Presentation View for Wizard's Evolved Ultimate Skill: Glacial Cataclysm.
    /// Features:
    /// 1. Massive permafrost rune circle ground decal with soft etherial opacity and fade in/out.
    /// 2. Swirling vortex winds with gravity pull drawing surrounding monsters toward the eye.
    /// 3. Plunging giant glacial spikes that deal heavy splash damage and inflict 100% deep freeze.
    /// 4. Cataclysmic permafrost shatter explosion upon storm expiration bursting into 8 flying shards.
    /// Strictly modular and under 500 lines.
    /// </summary>
    public class GlacialCataclysmManagerView : MonoBehaviour
    {
        public static GlacialCataclysmManagerView Instance { get; private set; }

        private static bool IsSideScrollMode => SideScrollModeController.Instance != null && SideScrollModeController.Instance.IsActive;

        private class FallingGlacialSpike
        {
            public Transform Transform;
            public SpriteRenderer Renderer;
            public Vector3 StartPos;
            public Vector3 TargetPos;
            public float Progress;
            public float Speed;
            public bool IsActive;
            public bool IsGiant;
        }

        private class CataclysmZone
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
            public float PullForce;
            public float GiantSpikeDamage;
            public float GiantSpikeInterval;
            public float NextGiantSpike;
            public float ShatterDamage;
            public float DecalOpacity;
            public bool EnableVortex;
            public bool EnableShatter;
            public bool IsActive;

            public Transform RootTransform;
            public GameObject RootGo;
            public Transform RuneCirclePivot;
            public Transform RuneCircleTransform;
            public SpriteRenderer RuneCircleRenderer;
            public Transform VortexPivot;
            public Transform VortexTransform;
            public SpriteRenderer VortexRenderer;

            public List<FallingGlacialSpike> Spikes = new List<FallingGlacialSpike>(8);
        }

        private const int MaxZones = 3;
        private const int RegularSpikesPerZone = 6;
        private const int GiantSpikesPerZone = 2;

        private readonly List<CataclysmZone> _zones = new List<CataclysmZone>(MaxZones);
        private readonly List<MonsterEntity> _queryBuffer = new List<MonsterEntity>(48);
        private readonly List<MonsterEntity> _targetQueryBuffer = new List<MonsterEntity>(48);

        private EventBus _eventBus;
        private MonsterSpawnerView _spawnerView;
        private PlayerView _playerView;
        private GlacialCataclysmShatterFxView _shatterFxView;
        private float _currentDecalOpacity = 0.35f;

        public void Initialize(EventBus eventBus, MonsterSpawnerView spawnerView, PlayerView playerView)
        {
            Instance = this;
            _eventBus = eventBus;
            _spawnerView = spawnerView;
            _playerView = playerView;

            if (_eventBus != null)
            {
                _eventBus.Subscribe<GlacialCataclysmExecutedEvent>(OnGlacialCataclysmExecuted);
            }

            var cfg = Config.SkillConfigRepository.Instance?.GetConfig()?.GlacialCataclysm;
            if (cfg != null)
            {
                _currentDecalOpacity = cfg.DecalOpacity;
            }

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
            if (_eventBus != null)
            {
                _eventBus.Unsubscribe<GlacialCataclysmExecutedEvent>(OnGlacialCataclysmExecuted);
            }
            if (Instance == this) Instance = null;
        }

        public void SetDecalOpacity(float opacity)
        {
            _currentDecalOpacity = Mathf.Clamp(opacity, 0.05f, 1.0f);
            for (int i = 0; i < _zones.Count; i++)
            {
                _zones[i].DecalOpacity = _currentDecalOpacity;
            }
        }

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

        public void SetShatterEnabled(bool enabled)
        {
            for (int i = 0; i < _zones.Count; i++)
            {
                _zones[i].EnableShatter = enabled;
            }
        }

        public void SetPullForce(float pullForce)
        {
            for (int i = 0; i < _zones.Count; i++)
            {
                _zones[i].PullForce = pullForce;
            }
        }

        private void PrewarmPool()
        {
            if (_zones.Count > 0) return;

            var runeSprite = BlizzardSpriteHelper.GetOrCreateRuneCircleSprite();
            var vortexSprite = BlizzardSpriteHelper.GetOrCreateVortexSprite();
            var icicleSprite = BlizzardSpriteHelper.GetOrCreateIcicleSprite();

            for (int z = 0; z < MaxZones; z++)
            {
                var zoneGo = new GameObject($"GlacialCataclysmZone_{z}");
                zoneGo.transform.SetParent(transform, false);

                var zone = new CataclysmZone
                {
                    RootGo = zoneGo,
                    RootTransform = zoneGo.transform,
                    DecalOpacity = _currentDecalOpacity,
                    EnableVortex = false,
                    IsActive = false
                };

                // 1. Rune Circle Decal Pivot & Renderer (2.5D Ellipse Y 0.64x)
                var runePivot = new GameObject("RunePivot");
                runePivot.transform.SetParent(zoneGo.transform, false);
                var runeSub = new GameObject("RuneVisual");
                runeSub.transform.SetParent(runePivot.transform, false);
                var runeSr = runeSub.AddComponent<SpriteRenderer>();
                runeSr.sprite = runeSprite;
                // Deep arcane celestial cyan opal tone for Evolved skill
                runeSr.color = new Color(0.35f, 0.88f, 1.0f, _currentDecalOpacity);
                Utils.SortingLayerHelper.ApplyLayer(runeSr, Utils.SortingLayerHelper.GroundDecalId, 5);

                zone.RuneCirclePivot = runePivot.transform;
                zone.RuneCircleTransform = runeSub.transform;
                zone.RuneCircleRenderer = runeSr;

                // 2. Swirling Vortex Pivot & Renderer
                var vortexPivot = new GameObject("VortexPivot");
                vortexPivot.transform.SetParent(zoneGo.transform, false);
                var vortexSub = new GameObject("VortexVisual");
                vortexSub.transform.SetParent(vortexPivot.transform, false);
                var vortexSr = vortexSub.AddComponent<SpriteRenderer>();
                vortexSr.sprite = vortexSprite;
                vortexSr.color = new Color(0.65f, 0.92f, 1.0f, 0.70f);
                Utils.SortingLayerHelper.ApplyLayer(vortexSr, Utils.SortingLayerHelper.VfxProjectilesId, 16);

                zone.VortexPivot = vortexPivot.transform;
                zone.VortexTransform = vortexSub.transform;
                zone.VortexRenderer = vortexSr;

                // 3. Falling Regular Spikes Pool
                for (int i = 0; i < RegularSpikesPerZone; i++)
                {
                    var spikeGo = new GameObject($"Spike_{i}");
                    spikeGo.transform.SetParent(zoneGo.transform, false);
                    var sr = spikeGo.AddComponent<SpriteRenderer>();
                    sr.sprite = icicleSprite;
                    sr.color = new Color(0.85f, 0.98f, 1.0f, 0.95f);
                    Utils.SortingLayerHelper.ApplyLayer(sr, Utils.SortingLayerHelper.VfxProjectilesId, 22);
                    spikeGo.SetActive(false);

                    zone.Spikes.Add(new FallingGlacialSpike
                    {
                        Transform = spikeGo.transform,
                        Renderer = sr,
                        IsActive = false,
                        IsGiant = false
                    });
                }

                // 4. Giant Glacial Spikes Pool (Massive ice monoliths)
                for (int i = 0; i < GiantSpikesPerZone; i++)
                {
                    var giantGo = new GameObject($"GiantSpike_{i}");
                    giantGo.transform.SetParent(zoneGo.transform, false);
                    var sr = giantGo.AddComponent<SpriteRenderer>();
                    sr.sprite = icicleSprite;
                    sr.color = new Color(0.95f, 1.0f, 1.0f, 1.0f);
                    Utils.SortingLayerHelper.ApplyLayer(sr, Utils.SortingLayerHelper.VfxProjectilesId, 23);
                    giantGo.SetActive(false);

                    zone.Spikes.Add(new FallingGlacialSpike
                    {
                        Transform = giantGo.transform,
                        Renderer = sr,
                        IsActive = false,
                        IsGiant = true
                    });
                }

                zoneGo.SetActive(false);
                _zones.Add(zone);
            }
        }

        private void OnGlacialCataclysmExecuted(GlacialCataclysmExecutedEvent e)
        {
            CataclysmZone targetZone = null;
            for (int i = 0; i < _zones.Count; i++)
            {
                if (!_zones[i].IsActive)
                {
                    targetZone = _zones[i];
                    break;
                }
            }

            if (targetZone == null) targetZone = _zones[0]; // Recycle oldest

            Vector3 spawnCenter = new Vector3((float)e.CenterPosition.X, (float)e.CenterPosition.Y, 0f);
            if (IsSideScrollMode && _spawnerView?.MonsterGrid != null)
            {
                // In horizontal side-scroll mode, re-center on enemy cluster
                Vector2D searchOrigin = _playerView != null ? _playerView.Entity.Position : new Vector2D(e.CenterPosition.X, e.CenterPosition.Y);
                int count = _spawnerView.MonsterGrid.QueryRadiusNonAlloc(searchOrigin, 12f, _targetQueryBuffer);
                Vector2D sumPos = Vector2D.Zero;
                int livingCount = 0;
                for (int i = 0; i < count; i++)
                {
                    var m = _targetQueryBuffer[i];
                    if (m != null && m.IsActive && !m.IsDead)
                    {
                        sumPos += m.Position;
                        livingCount++;
                    }
                }
                if (livingCount > 0)
                {
                    Vector2D avgPos = sumPos * (1.0f / livingCount);
                    spawnCenter = new Vector3((float)avgPos.X, (float)avgPos.Y, 0f);
                }
            }

            targetZone.Center = spawnCenter;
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
            targetZone.NextGiantSpike = 0.5f; // First giant spike slams shortly after spawn
            targetZone.ShatterDamage = e.ShatterDamage;
            targetZone.DecalOpacity = _currentDecalOpacity;
            targetZone.EnableVortex = e.EnableVortex;
            targetZone.EnableShatter = e.EnableShatter;
            targetZone.IsActive = true;

            targetZone.RootTransform.position = targetZone.Center;
            targetZone.RootGo.SetActive(true);

            // Scale visuals to match radius with top-down perspective (Y: 0.64x)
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
                    targetZone.VortexPivot.localScale = new Vector3(scaleDiameter * 1.20f, scaleDiameter * 1.20f * 0.64f, 1f);
                    targetZone.VortexTransform.localScale = Vector3.one;
                    targetZone.VortexTransform.localRotation = Quaternion.identity;
                }
            }

            // Reset Regular Spikes
            for (int i = 0; i < targetZone.Spikes.Count; i++)
            {
                var spike = targetZone.Spikes[i];
                if (!spike.IsGiant)
                {
                    ResetRegularSpike(targetZone, spike);
                }
                else
                {
                    spike.IsActive = false;
                    spike.Transform.gameObject.SetActive(false);
                }
            }

            CameraFollowView.Instance?.TriggerShake("cataclysm_launch", duration: 0.20f, intensity: 0.25f);
        }

        private Vector3 GetSpikeTargetPosition(CataclysmZone zone, bool isGiant)
        {
            if (IsSideScrollMode && _spawnerView?.MonsterGrid != null)
            {
                Vector2D center2D = new Vector2D(zone.Center.x, zone.Center.y);
                float searchRadius = Mathf.Max(zone.Radius * 1.4f, 8.5f);
                int count = _spawnerView.MonsterGrid.QueryRadiusNonAlloc(center2D, searchRadius, _targetQueryBuffer);
                MonsterEntity bestTarget = null;
                float bestScore = float.MinValue;
                int livingCount = 0;

                for (int i = 0; i < count; i++)
                {
                    var m = _targetQueryBuffer[i];
                    if (m == null || !m.IsActive || m.IsDead) continue;
                    _targetQueryBuffer[livingCount++] = m;
                    if (isGiant)
                    {
                        float dist = (float)(m.Position - center2D).Magnitude;
                        float score = m.MaxHealth * 0.5f - dist * 4f;
                        if (score > bestScore) { bestScore = score; bestTarget = m; }
                    }
                }

                if (!isGiant && livingCount > 0)
                    bestTarget = _targetQueryBuffer[Random.Range(0, livingCount)];

                if (bestTarget != null)
                {
                    float spreadX = isGiant ? Random.Range(-0.20f, 0.20f) : Random.Range(-0.45f, 0.45f);
                    float spreadY = isGiant ? Random.Range(-0.10f, 0.10f) : Random.Range(-0.25f, 0.25f);
                    return new Vector3((float)bestTarget.Position.X + spreadX, (float)bestTarget.Position.Y + spreadY, 0f);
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

        private void ResetRegularSpike(CataclysmZone zone, FallingGlacialSpike spike)
        {
            Vector3 groundTarget = GetSpikeTargetPosition(zone, isGiant: false);
            float dropHeight = Random.Range(4.5f, 6.5f);

            spike.TargetPos = groundTarget;
            spike.StartPos = groundTarget + new Vector3(Random.Range(-0.15f, 0.15f), dropHeight, 0f);
            spike.Transform.position = spike.StartPos;
            spike.Transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-4f, 4f));
            spike.Transform.localScale = Vector3.one * Random.Range(1.1f, 1.4f);
            spike.Progress = Random.Range(0f, 0.30f);
            spike.Speed = Random.Range(3.2f, 4.8f);
            spike.IsActive = true;
            spike.Transform.gameObject.SetActive(true);
        }

        private void TriggerGiantSpike(CataclysmZone zone)
        {
            FallingGlacialSpike giant = null;
            for (int i = 0; i < zone.Spikes.Count; i++)
            {
                if (zone.Spikes[i].IsGiant && !zone.Spikes[i].IsActive)
                {
                    giant = zone.Spikes[i];
                    break;
                }
            }
            if (giant == null) return;

            Vector3 groundTarget = GetSpikeTargetPosition(zone, isGiant: true);
            float dropHeight = 7.5f;

            giant.TargetPos = groundTarget;
            giant.StartPos = groundTarget + new Vector3(0f, dropHeight, 0f);
            giant.Transform.position = giant.StartPos;
            giant.Transform.localRotation = Quaternion.identity;
            giant.Transform.localScale = Vector3.one * 2.8f; // Massive Glacial Monolith!
            giant.Progress = 0f;
            giant.Speed = 4.0f;
            giant.IsActive = true;
            giant.Transform.gameObject.SetActive(true);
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
                zone.NextGiantSpike -= dt;

                // 1. Visual Rotations & Pulsing
                bool hideDecal = IsSideScrollMode;
                if (zone.RuneCirclePivot != null && zone.RuneCirclePivot.gameObject.activeSelf == hideDecal)
                {
                    zone.RuneCirclePivot.gameObject.SetActive(!hideDecal);
                }

                float pulse = 1f + 0.045f * Mathf.Sin(zone.Elapsed * 6f);
                if (!hideDecal)
                {
                    zone.RuneCircleTransform.Rotate(0f, 0f, 35f * dt);
                    if (zone.RuneCirclePivot != null)
                    {
                        zone.RuneCirclePivot.localScale = new Vector3(zone.Radius * 2.0f * pulse, zone.Radius * 2.0f * 0.64f * pulse, 1f);
                    }
                }

                bool hideVortex = IsSideScrollMode || !zone.EnableVortex;
                if (zone.VortexPivot != null && zone.VortexPivot.gameObject.activeSelf == hideVortex)
                {
                    zone.VortexPivot.gameObject.SetActive(!hideVortex);
                }

                if (!hideVortex)
                {
                    zone.VortexTransform.Rotate(0f, 0f, -140f * dt); // Faster vortex rotation
                    if (zone.VortexPivot != null)
                    {
                        zone.VortexPivot.localScale = new Vector3(zone.Radius * 2.40f * pulse, zone.Radius * 2.40f * 0.64f * pulse, 1f);
                    }
                }

                // Smooth Alpha Fade
                float remaining = zone.Duration - zone.Elapsed;
                float fadeIn = Mathf.Clamp01(zone.Elapsed / 0.25f);
                float fadeOut = remaining < 0.6f ? Mathf.Clamp01(remaining / 0.6f) : 1.0f;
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
                    vc.a = 0.75f * alphaMultiplier;
                    zone.VortexRenderer.color = vc;
                }

                // 2. Gravity Vortex Pull
                if (zone.PullForce > 0.05f && _spawnerView?.MonsterGrid != null)
                {
                    Vector2D center2D = new Vector2D(zone.Center.x, zone.Center.y);
                    int mCount = _spawnerView.MonsterGrid.QueryRadiusNonAlloc(center2D, zone.Radius, _queryBuffer);
                    for (int i = 0; i < mCount; i++)
                    {
                        var m = _queryBuffer[i];
                        if (m != null && m.IsActive && !m.IsDead)
                        {
                            Vector2D diff = center2D - m.Position;
                            float dist = (float)diff.Magnitude;
                            if (dist > 0.35f)
                            {
                                Vector2D pullDir = diff / dist;
                                float pullStep = zone.PullForce * dt * Mathf.Clamp01(dist / zone.Radius);
                                m.ApplyDisplacement(pullDir * pullStep);
                            }
                        }
                    }
                }

                // 3. Giant Glacial Spike Trigger
                if (zone.NextGiantSpike <= 0f && remaining > 0.8f)
                {
                    zone.NextGiantSpike = zone.GiantSpikeInterval;
                    TriggerGiantSpike(zone);
                }

                // 4. Animate Spikes (Regular & Giant)
                for (int i = 0; i < zone.Spikes.Count; i++)
                {
                    var spike = zone.Spikes[i];
                    if (!spike.IsActive) continue;

                    spike.Progress += spike.Speed * dt;
                    if (spike.Progress >= 1.0f)
                    {
                        // Impact!
                        if (spike.IsGiant)
                        {
                            OnGiantSpikeImpact(zone, spike.TargetPos);
                            spike.IsActive = false;
                            spike.Transform.gameObject.SetActive(false);
                        }
                        else
                        {
                            if (remaining > 0.5f) ResetRegularSpike(zone, spike);
                            else
                            {
                                spike.IsActive = false;
                                spike.Transform.gameObject.SetActive(false);
                            }
                        }
                    }
                    else
                    {
                        spike.Transform.position = Vector3.Lerp(spike.StartPos, spike.TargetPos, spike.Progress);
                    }
                }

                // 5. Periodic Blizzard Damage Tick
                if (zone.NextTick <= 0f)
                {
                    zone.NextTick = zone.TickInterval;
                    ApplyCataclysmTick(zone);
                }

                // 6. Storm Expiration & Cataclysm Shatter Burst
                if (zone.Elapsed >= zone.Duration)
                {
                    TriggerCataclysmShatter(zone);
                    zone.IsActive = false;
                    zone.RootGo.SetActive(false);
                }
            }
        }

        private void OnGiantSpikeImpact(CataclysmZone zone, Vector3 impactPos)
        {
            CameraFollowView.Instance?.TriggerShake("giant_spike", duration: 0.16f, intensity: 0.30f);
            if (_spawnerView?.MonsterGrid == null) return;

            Vector2D impact2D = new Vector2D(impactPos.x, impactPos.y);
            float splashRadius = 2.6f;
            int count = _spawnerView.MonsterGrid.QueryRadiusNonAlloc(impact2D, splashRadius, _queryBuffer);

            var caster = _playerView?.Entity;
            var rune = HappyShoot.Domain.Skills.CombatHitResolver.FindSkillRune(caster, "glacial_cataclysm");
            for (int i = 0; i < count; i++)
            {
                var monster = _queryBuffer[i];
                if (monster != null && monster.IsActive && !monster.IsDead)
                {
                    // 100% Deep Freeze for 1.5 seconds!
                    monster.ApplyFreeze(1.5f);
                    HappyShoot.Domain.Skills.CombatHitResolver.ResolveHit(
                        caster, monster, zone.GiantSpikeDamage, DamageType.Ice,
                        impact2D, _spawnerView.MonsterGrid, _eventBus, rune, "glacial_cataclysm");
                }
            }
        }

        private void ApplyCataclysmTick(CataclysmZone zone)
        {
            if (_spawnerView?.MonsterGrid == null) return;

            Vector2D center2D = new Vector2D(zone.Center.x, zone.Center.y);
            int hitCount = _spawnerView.MonsterGrid.QueryRadiusNonAlloc(center2D, zone.Radius, _queryBuffer);

            float rx = zone.Radius;
            float ry = IsSideScrollMode ? zone.Radius : zone.Radius * 0.64f;
            float invRx = 1f / rx;
            float invRy = 1f / ry;

            var caster = _playerView?.Entity;
            var rune = HappyShoot.Domain.Skills.CombatHitResolver.FindSkillRune(caster, "glacial_cataclysm");
            for (int i = 0; i < hitCount; i++)
            {
                var monster = _queryBuffer[i];
                if (monster != null && monster.IsActive && !monster.IsDead)
                {
                    float dx = (float)(monster.Position.X - center2D.X);
                    float dy = (float)(monster.Position.Y - center2D.Y);
                    float normX = dx * invRx;
                    float normY = dy * invRy;

                    if ((normX * normX + normY * normY) <= 1.0f)
                    {
                        monster.ApplyChill(zone.ChillDuration, zone.SlowFactor);
                        HappyShoot.Domain.Skills.CombatHitResolver.ResolveHit(
                            caster, monster, zone.DamagePerTick, DamageType.Ice,
                            center2D, _spawnerView.MonsterGrid, _eventBus, rune, "glacial_cataclysm");
                    }
                }
            }
        }

        private void TriggerCataclysmShatter(CataclysmZone zone)
        {
            if (!zone.EnableShatter) return;

            CameraFollowView.Instance?.TriggerShake("cataclysm_shatter", duration: 0.32f, intensity: 0.50f);
            Utils.HitStopManager.Instance?.TriggerTieredHitStop(Utils.HitStopTier.Heavy, 0.055f, 0.08f);

            // 💥 Play massive high-visibility visual shatter effect (Flash + Shockwave Ring + 16 Shards)
            _shatterFxView?.PlayShatter(zone.Center, zone.Radius);

            if (_spawnerView?.MonsterGrid == null) return;
            Vector2D center2D = new Vector2D(zone.Center.x, zone.Center.y);
            int count = _spawnerView.MonsterGrid.QueryRadiusNonAlloc(center2D, zone.Radius * 1.15f, _queryBuffer);

            var caster = _playerView?.Entity;
            var rune = HappyShoot.Domain.Skills.CombatHitResolver.FindSkillRune(caster, "glacial_cataclysm");
            for (int i = 0; i < count; i++)
            {
                var monster = _queryBuffer[i];
                if (monster != null && monster.IsActive && !monster.IsDead)
                {
                    monster.ApplyChill(duration: 2.5f, slowFactor: 0.40f);
                    HappyShoot.Domain.Skills.CombatHitResolver.ResolveHit(
                        caster, monster, zone.ShatterDamage, DamageType.Ice,
                        center2D, _spawnerView.MonsterGrid, _eventBus, rune, "glacial_cataclysm");
                }
            }
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Cameras;
using HappyShoot.View.Monsters;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Projectiles
{
    /// <summary>
    /// Presentation View for Arrow Rain & Stellar Rain visuals, backed by O(1) Stack zone pooling.
    /// Delegates per-arrow landing splash damage to Domain SkillCombatResolver.
    /// </summary>
    public class ArrowRainManagerView : MonoBehaviour
    {
        private sealed class FallingArrow
        {
            public Transform Transform;
            public SpriteRenderer Renderer;
            public Vector3 StartPos;
            public Vector3 TargetPos;
            public float FallProgress;
            public float FallSpeed;
            public float LandTimer;
            public bool IsActive;
            public bool HasLanded;
        }

        private sealed class RainZone
        {
            public GameObject RootGo;
            public Vector3 Center;
            public float Radius;
            public float DamagePerArrow;
            public float Elapsed;
            public float Duration;
            public int ActiveArrowLimit;
            public readonly List<FallingArrow> Arrows = new List<FallingArrow>(64);
            public Transform ZoneIndicator;
            public SpriteRenderer IndicatorRenderer;
        }

        private const int MaxZones = 6;
        private const int ArrowsPerZone = 64;
        private const float IndicatorDuration = 0.60f;

        private readonly PooledActiveList<RainZone> _zonePool = new PooledActiveList<RainZone>(MaxZones);
        private MonsterSpawnerView _spawnerView;
        private Player.PlayerView _playerView;
        private EventBus _eventBus;

        public void Initialize(EventBus eventBus, MonsterSpawnerView spawnerView = null, Player.PlayerView playerView = null)
        {
            _eventBus = eventBus;
            _spawnerView = spawnerView;
            _playerView = playerView;

            if (_eventBus != null)
            {
                _eventBus.Subscribe<ArrowRainExecutedEvent>(OnArrowRainExecuted);
                _eventBus.Subscribe<StellarRainExecutedEvent>(OnStellarRainExecuted);
            }

            PrewarmPool();
        }

        private void OnDestroy()
        {
            if (_eventBus != null)
            {
                _eventBus.Unsubscribe<ArrowRainExecutedEvent>(OnArrowRainExecuted);
                _eventBus.Unsubscribe<StellarRainExecutedEvent>(OnStellarRainExecuted);
            }
        }

        private void PrewarmPool()
        {
            if (_zonePool.TotalCreated > 0) return;

            var arrowSprite = SpriteHelper.GetOrCreateBoneSprite();
            var circleSprite = SpriteHelper.GetOrCreateCircleSprite();

            _zonePool.Prewarm(MaxZones, z =>
            {
                var zoneGo = new GameObject($"ArrowRainZone_{z + 1}");
                zoneGo.transform.SetParent(transform, false);

                var indicatorGo = new GameObject("ZoneIndicator");
                indicatorGo.transform.SetParent(zoneGo.transform, false);
                var indSr = indicatorGo.AddComponent<SpriteRenderer>();
                indSr.sprite = circleSprite;
                indSr.color = new Color(0.2f, 0.8f, 0.4f, 0.25f);
                SortingLayerHelper.ApplyLayer(indSr, SortingLayerHelper.GroundDecalId, 5);

                var zone = new RainZone
                {
                    RootGo = zoneGo,
                    ZoneIndicator = indicatorGo.transform,
                    IndicatorRenderer = indSr
                };

                for (int a = 0; a < ArrowsPerZone; a++)
                {
                    var arrowGo = new GameObject($"RainArrow_{a + 1}");
                    arrowGo.transform.SetParent(zoneGo.transform, false);
                    arrowGo.transform.localScale = new Vector3(0.85f, 0.85f, 1f);
                    var sr = arrowGo.AddComponent<SpriteRenderer>();
                    sr.sprite = arrowSprite;
                    sr.color = new Color(0.3f, 0.95f, 0.5f, 1f);
                    SortingLayerHelper.ApplyLayer(sr, SortingLayerHelper.VfxProjectilesId, 16);
                    arrowGo.SetActive(false);

                    zone.Arrows.Add(new FallingArrow { Transform = arrowGo.transform, Renderer = sr });
                }

                zoneGo.SetActive(false);
                return zone;
            });
        }

        private void OnArrowRainExecuted(ArrowRainExecutedEvent evt)
        {
            SpawnRainZone(evt.CenterPosition, evt.Radius, evt.Duration, evt.ArrowCount, evt.DamagePerArrow, isStellar: false);
        }

        private void OnStellarRainExecuted(StellarRainExecutedEvent evt)
        {
            SpawnRainZone(evt.TargetCenter, evt.Radius, evt.Duration, evt.ArrowCount, evt.Damage, isStellar: true);
        }

        private void SpawnRainZone(Vector2D center, float radius, float duration, int arrowCount, float damagePerArrow, bool isStellar = false)
        {
            var zone = _zonePool.Acquire();
            if (zone == null) return;

            zone.Center = new Vector3(center.X, center.Y, 0f);
            zone.Radius = radius;
            zone.DamagePerArrow = damagePerArrow;
            zone.Duration = duration > 0f ? duration : 1.5f;
            zone.Elapsed = 0f;

            zone.ZoneIndicator.position = zone.Center;
            zone.ZoneIndicator.localScale = Vector3.one * (radius * 2f);
            zone.IndicatorRenderer.color = new Color(0.2f, 0.8f, 0.4f, 0.25f);
            zone.ZoneIndicator.gameObject.SetActive(true);
            zone.RootGo.SetActive(true);

            CameraFollowView.Instance?.TriggerShake(isStellar ? "stellar_rain" : "arrow_rain", duration: isStellar ? 0.16f : 0.12f, intensity: isStellar ? 0.20f : 0.14f, isHeavy: isStellar);

            int activeArrowCount = Mathf.Clamp(arrowCount > 0 ? arrowCount : 32, 16, ArrowsPerZone);
            zone.ActiveArrowLimit = activeArrowCount;
            float staggerDuration = zone.Duration * 0.90f;

            for (int a = 0; a < zone.Arrows.Count; a++)
            {
                var arrow = zone.Arrows[a];
                if (a < activeArrowCount)
                {
                    float r = Random.Range(0f, radius * 0.90f);
                    float angle = Random.Range(0f, Mathf.PI * 2f);
                    Vector3 landPos = zone.Center + new Vector3(Mathf.Cos(angle) * r, Mathf.Sin(angle) * r, 0f);
                    Vector3 startPos = landPos + new Vector3(Random.Range(-0.4f, -0.2f), Random.Range(4.5f, 6.0f), 0f);

                    arrow.StartPos = startPos;
                    arrow.TargetPos = landPos;
                    arrow.FallProgress = -((float)a / activeArrowCount * staggerDuration);
                    arrow.FallSpeed = Random.Range(8.0f, 10.5f);
                    arrow.LandTimer = 0.35f;
                    arrow.Transform.position = startPos;
                    arrow.HasLanded = false;

                    Vector3 dir = (landPos - startPos).normalized;
                    arrow.Transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
                    arrow.Renderer.color = new Color(0.3f, 0.95f, 0.5f, 1f);
                    arrow.Transform.gameObject.SetActive(false);
                    arrow.IsActive = true;
                }
                else
                {
                    arrow.IsActive = false;
                    arrow.Transform.gameObject.SetActive(false);
                }
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || _zonePool.ActiveCount == 0) return;

            for (int z = _zonePool.ActiveCount - 1; z >= 0; z--)
            {
                var zone = _zonePool[z];
                zone.Elapsed += dt;
                bool anyArrowAlive = false;

                if (zone.ZoneIndicator != null && zone.ZoneIndicator.gameObject.activeSelf)
                {
                    if (zone.Elapsed < IndicatorDuration)
                    {
                        float alpha = Utils.SkillVfxOpacityHelper.Apply(Mathf.Lerp(0.25f, 0.0f, zone.Elapsed / IndicatorDuration));
                        zone.IndicatorRenderer.color = new Color(0.2f, 0.8f, 0.4f, alpha);
                    }
                    else
                    {
                        zone.ZoneIndicator.gameObject.SetActive(false);
                    }
                }

                for (int a = 0; a < zone.ActiveArrowLimit; a++)
                {
                    var arrow = zone.Arrows[a];
                    if (!arrow.IsActive) continue;

                    arrow.FallProgress += dt * arrow.FallSpeed;
                    if (arrow.FallProgress < 0f)
                    {
                        anyArrowAlive = true;
                        continue;
                    }

                    if (!arrow.Transform.gameObject.activeSelf) arrow.Transform.gameObject.SetActive(true);

                    if (arrow.FallProgress < 1f)
                    {
                        arrow.Transform.position = Vector3.Lerp(arrow.StartPos, arrow.TargetPos, arrow.FallProgress);
                        anyArrowAlive = true;
                    }
                    else
                    {
                        arrow.Transform.position = arrow.TargetPos;
                        if (!arrow.HasLanded)
                        {
                            arrow.HasLanded = true;
                            SkillCombatResolver.ResolveArrowRainImpact(
                                _playerView?.Entity, new Vector2D(arrow.TargetPos.x, arrow.TargetPos.y),
                                impactRadius: 0.85f, zone.DamagePerArrow, _spawnerView?.MonsterGrid, _eventBus);
                        }

                        arrow.LandTimer -= dt;
                        arrow.Renderer.color = new Color(0.3f, 0.95f, 0.5f, Utils.SkillVfxOpacityHelper.Apply(Mathf.Clamp01(arrow.LandTimer / 0.35f)));

                        if (arrow.LandTimer > 0f) anyArrowAlive = true;
                        else
                        {
                            arrow.IsActive = false;
                            arrow.Transform.gameObject.SetActive(false);
                        }
                    }
                }

                if (!anyArrowAlive && zone.Elapsed >= zone.Duration)
                {
                    zone.RootGo.SetActive(false);
                    _zonePool.ReleaseAt(z);
                }
            }
        }
    }
}

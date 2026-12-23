using System.Collections.Generic;
using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Cameras;
using HappyShoot.View.CharacterMotion;
using HappyShoot.View.Monsters;
using HappyShoot.View.Player;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Projectiles
{
    /// <summary>
    /// Presentation View Manager for Ranger signature Wind Glaive & Phantom Glaive.
    /// Uses O(1) Stack-backed PooledActiveList and delegates collision sweeps to Domain SkillCombatResolver.
    /// </summary>
    public class WindGlaiveManagerView : MonoBehaviour
    {
        private sealed class ActiveGlaive
        {
            public GameObject GameObject;
            public Transform Tf;
            public SpriteRenderer Renderer;
            public Vector2 StartPos;
            public Vector2 TargetPeakPos;
            public float OutwardDuration;
            public float ReturnDuration;
            public float ElapsedTime;
            public float Damage;
            public float BladeScale = 1.0f;
            public bool IsReturning;
            public float RotationAngle;
            public Transform ReturnTarget;
            public HeroCharacterRigView ReturnRigView;
            public readonly HashSet<int> HitMonstersOutward = new HashSet<int>();
            public readonly HashSet<int> HitMonstersReturn = new HashSet<int>();
        }

        public static WindGlaiveManagerView Instance { get; private set; }

        private PlayerView _playerView;
        private MonsterSpawnerView _spawnerView;
        private EventBus _eventBus;
        private readonly PooledActiveList<ActiveGlaive> _glaivePool = new PooledActiveList<ActiveGlaive>(32);
        private System.Func<int, ActiveGlaive> _createGlaiveFactory;

        private void Awake()
        {
            Instance = this;
            _createGlaiveFactory = CreateGlaiveVisual;
        }

        public void Initialize(PlayerView playerView, EventBus eventBus, MonsterSpawnerView spawnerView = null)
        {
            _playerView = playerView;
            _eventBus = eventBus;
            _spawnerView = spawnerView;

            _createGlaiveFactory ??= CreateGlaiveVisual;
            _glaivePool.Prewarm(16, _createGlaiveFactory);
            _eventBus?.Subscribe<WindGlaiveExecutedEvent>(OnWindGlaiveExecuted);
            _eventBus?.Subscribe<PhantomGlaiveExecutedEvent>(OnPhantomGlaiveExecuted);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            _eventBus?.Unsubscribe<WindGlaiveExecutedEvent>(OnWindGlaiveExecuted);
            _eventBus?.Unsubscribe<PhantomGlaiveExecutedEvent>(OnPhantomGlaiveExecuted);
        }

        private ActiveGlaive CreateGlaiveVisual(int index)
        {
            var go = new GameObject($"WindGlaive_{index}");
            go.transform.SetParent(transform, false);
            go.transform.localScale = Vector3.one * 0.70f;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = SkillSpriteHelper.GetOrCreateWindGlaiveSprite();
            SortingLayerHelper.ApplyLayer(sr, SortingLayerHelper.VfxProjectilesId, 18);
            go.SetActive(false);

            return new ActiveGlaive { GameObject = go, Tf = go.transform, Renderer = sr };
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || _glaivePool.ActiveCount == 0) return;

            Vector2 playerPos = _playerView != null ? (Vector2)_playerView.transform.position : Vector2.zero;

            for (int i = _glaivePool.ActiveCount - 1; i >= 0; i--)
            {
                var g = _glaivePool[i];
                g.ElapsedTime += dt;
                g.RotationAngle += 1440f * dt;

                if (!g.IsReturning)
                {
                    float t = Mathf.Clamp01(g.ElapsedTime / g.OutwardDuration);
                    float smoothT = Mathf.Sin(t * Mathf.PI * 0.5f);
                    Vector2 currentPos = Vector2.Lerp(g.StartPos, g.TargetPeakPos, smoothT);
                    g.Tf.position = new Vector3(currentPos.x, currentPos.y, -0.2f);
                    g.Tf.rotation = Quaternion.Euler(0f, 0f, g.RotationAngle);

                    SkillCombatResolver.ResolveWindGlaiveSweep(
                        _playerView?.Entity, new Vector2D(currentPos.x, currentPos.y),
                        g.BladeScale, g.Damage, g.HitMonstersOutward, _spawnerView?.MonsterGrid, _eventBus);

                    if (t >= 1.0f)
                    {
                        g.IsReturning = true;
                        g.ElapsedTime = 0f;
                        g.StartPos = currentPos;
                    }
                }
                else
                {
                    Vector2 returnTargetPos = g.ReturnTarget != null ? (Vector2)g.ReturnTarget.position : playerPos;
                    float t = Mathf.Clamp01(g.ElapsedTime / g.ReturnDuration);
                    Vector2 currentPos = Vector2.Lerp(g.StartPos, returnTargetPos, t * t);
                    g.Tf.position = new Vector3(currentPos.x, currentPos.y, -0.2f);
                    g.Tf.rotation = Quaternion.Euler(0f, 0f, g.RotationAngle);

                    SkillCombatResolver.ResolveWindGlaiveSweep(
                        _playerView?.Entity, new Vector2D(currentPos.x, currentPos.y),
                        g.BladeScale, g.Damage, g.HitMonstersReturn, _spawnerView?.MonsterGrid, _eventBus);

                    if (t >= 1.0f || Vector2.Distance(currentPos, returnTargetPos) < 0.5f)
                    {
                        g.ReturnRigView?.TriggerGlaiveCatch();
                        g.GameObject.SetActive(false);
                        _glaivePool.ReleaseAt(i);
                    }
                }
            }
        }

        public void LaunchGlaive(
            Vector2 origin,
            Vector2 baseDir,
            float damage,
            float maxDistance,
            float speed,
            int count,
            Transform returnTarget = null)
        {
            if (baseDir.sqrMagnitude < 0.01f) baseDir = Vector2.right;
            baseDir.Normalize();

            float baseAngle = Mathf.Atan2(baseDir.y, baseDir.x) * Mathf.Rad2Deg;
            count = Mathf.Max(1, count);

            float outwardTime = Mathf.Max(0.25f, maxDistance / Mathf.Max(1f, speed));
            float returnTime = outwardTime * 0.85f;

            for (int i = 0; i < count; i++)
            {
                float offsetAngle = count > 1 ? (-15f + (30f / (count - 1)) * i) : 0f;
                float finalAngle = (baseAngle + offsetAngle) * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(finalAngle), Mathf.Sin(finalAngle));
                Vector2 peakPos = origin + dir * maxDistance;

                var glaive = _glaivePool.Acquire(_createGlaiveFactory ??= CreateGlaiveVisual);
                glaive.StartPos = origin;
                glaive.TargetPeakPos = peakPos;
                glaive.OutwardDuration = outwardTime;
                glaive.ReturnDuration = returnTime;
                glaive.ElapsedTime = 0f;
                glaive.Damage = damage;
                glaive.BladeScale = 1.0f;
                glaive.IsReturning = false;
                glaive.RotationAngle = Random.Range(0f, 360f);
                glaive.ReturnTarget = returnTarget;
                glaive.ReturnRigView = returnTarget != null
                    ? returnTarget.GetComponent<HeroCharacterRigView>()
                    : _playerView?.RigView;
                glaive.HitMonstersOutward.Clear();
                glaive.HitMonstersReturn.Clear();

                glaive.Tf.position = new Vector3(origin.x, origin.y, -0.2f);
                glaive.Tf.localScale = Vector3.one * 0.70f;
                glaive.Renderer.color = Color.white;
                glaive.GameObject.SetActive(true);
            }

            CameraFollowView.Instance?.TriggerShake("glaive", duration: 0.10f, intensity: 0.14f, isHeavy: false);
        }

        private void OnWindGlaiveExecuted(WindGlaiveExecutedEvent evt)
        {
            LaunchGlaive(
                new Vector2(evt.Origin.X, evt.Origin.Y),
                new Vector2(evt.TargetDirection.X, evt.TargetDirection.Y),
                evt.Damage, evt.MaxDistance, evt.Speed, evt.GlaiveCount, returnTarget: null);
        }

        private void OnPhantomGlaiveExecuted(PhantomGlaiveExecutedEvent evt)
        {
            Vector2 origin = new Vector2(evt.Origin.X, evt.Origin.Y);
            Vector2 baseDir = new Vector2(evt.TargetDirection.X, evt.TargetDirection.Y).normalized;
            if (baseDir.sqrMagnitude < 0.01f) baseDir = Vector2.right;

            float baseAngle = Mathf.Atan2(baseDir.y, baseDir.x) * Mathf.Rad2Deg;
            float outwardTime = Mathf.Max(0.25f, evt.MaxDistance / Mathf.Max(1f, evt.Speed));
            float returnTime = outwardTime * 0.85f;
            float bladeScale = Mathf.Max(0.1f, evt.BladeScale);

            int phantomCount = Mathf.Clamp(evt.PhantomCount, 1, 7);
            int totalGlaives = 1 + phantomCount;
            float fanSpread = Mathf.Min(64f, 16f + phantomCount * 7f);

            for (int i = 0; i < totalGlaives; i++)
            {
                float offsetAngle = 0f;
                if (i > 0)
                {
                    offsetAngle = phantomCount == 1
                        ? 14f
                        : -fanSpread * 0.5f + (fanSpread / (phantomCount - 1)) * (i - 1);
                }

                float finalAngle = (baseAngle + offsetAngle) * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(finalAngle), Mathf.Sin(finalAngle));
                Vector2 peakPos = origin + dir * (evt.MaxDistance * (i == 0 ? 1.0f : 0.90f));

                var glaive = _glaivePool.Acquire(_createGlaiveFactory ??= CreateGlaiveVisual);
                glaive.StartPos = origin;
                glaive.TargetPeakPos = peakPos;
                glaive.OutwardDuration = outwardTime;
                glaive.ReturnDuration = returnTime;
                glaive.ElapsedTime = 0f;
                glaive.Damage = evt.Damage * (i == 0 ? 1.0f : 0.65f);
                glaive.BladeScale = bladeScale;
                glaive.IsReturning = false;
                glaive.RotationAngle = Random.Range(0f, 360f);
                glaive.ReturnTarget = null;
                glaive.ReturnRigView = _playerView?.RigView;
                glaive.HitMonstersOutward.Clear();
                glaive.HitMonstersReturn.Clear();

                glaive.Tf.position = new Vector3(origin.x, origin.y, -0.2f);
                glaive.Tf.localScale = Vector3.one * (0.70f * bladeScale);
                glaive.Renderer.color = (i == 0) ? Color.white : new Color(0.35f, 1.0f, 0.85f, 0.85f);
                glaive.GameObject.SetActive(true);
            }

            CameraFollowView.Instance?.TriggerShake("phantom_glaive", duration: 0.12f, intensity: 0.18f, isHeavy: false);
        }
    }
}

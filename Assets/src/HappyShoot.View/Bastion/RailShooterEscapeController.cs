using System;
using System.Collections.Generic;
using UnityEngine;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Background;
using HappyShoot.View.Cameras;
using HappyShoot.View.Companion;
using HappyShoot.View.Monsters;
using HappyShoot.View.Player;
using HappyShoot.View.Projectiles;
using HappyShoot.View.UI;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Bastion
{
    /// <summary>
    /// Master controller for Act 2 Step 5 (Moving Rail-Shooter Escape Finale).
    /// Orchestrates the 45-second high-speed carriage chase timeline, aerial pursuit monster spawns,
    /// carriage speed lines, and the final jump into the dimension portal.
    /// Strictly modular and under 350 lines.
    /// </summary>
    public class RailShooterEscapeController : MonoBehaviour
    {
        public static RailShooterEscapeController Instance { get; private set; }

        public bool IsEscapeActive { get; private set; }
        public DimensionalCarriageView ActiveCarriageView { get; private set; }
        public DimensionalCarriageEntity ActiveCarriageEntity => ActiveCarriageView != null ? ActiveCarriageView.Entity : null;

        private PlayerView _playerView;
        private CompanionManagerView _companionManager;
        private MonsterSpawnerView _spawnerView;
        private EnemyProjectileManagerView _enemyProjManager;
        private StageVictoryUiView _victoryUiView;
        private GameOverResultUiView _gameOverUiView;
        private CarriageEscapeProgressBarView _progressBarView;
        private EventBus _eventBus;

        private float _spawnTimer = 0f;
        private bool _isVictoryTriggered = false;
        private readonly List<MonsterEntity> _carriageHitBuffer = new List<MonsterEntity>(32);

        // Speed line visual FX pool (0-GC procedural horizontal streaks)
        private const int SpeedLineCount = 12;
        private Transform[] _speedLineTransforms;
        private float[] _speedLineVelocities;

        private void Awake()
        {
            Instance = this;
        }

        public void Initialize(
            PlayerView playerView,
            CompanionManagerView companionManager,
            MonsterSpawnerView spawnerView,
            EnemyProjectileManagerView enemyProjManager,
            StageVictoryUiView victoryUiView,
            GameOverResultUiView gameOverUiView,
            CarriageEscapeProgressBarView progressBarView,
            EventBus eventBus)
        {
            _playerView = playerView;
            _companionManager = companionManager;
            _spawnerView = spawnerView;
            _enemyProjManager = enemyProjManager;
            _victoryUiView = victoryUiView;
            _gameOverUiView = gameOverUiView;
            _progressBarView = progressBarView;
            _eventBus = eventBus;

            SetupSpeedLines();

            _eventBus?.Subscribe<CarriageDamagedEvent>(OnCarriageDamaged);
            _eventBus?.Subscribe<CarriageDestroyedEvent>(OnCarriageDestroyed);
            _eventBus?.Subscribe<CarriageEscapedEvent>(OnCarriageEscaped);
        }

        private void OnDestroy()
        {
            ReleaseEscapeLocks();
            if (Instance == this) Instance = null;
            _eventBus?.Unsubscribe<CarriageDamagedEvent>(OnCarriageDamaged);
            _eventBus?.Unsubscribe<CarriageDestroyedEvent>(OnCarriageDestroyed);
            _eventBus?.Unsubscribe<CarriageEscapedEvent>(OnCarriageEscaped);
        }

        private void SetEscapeLocks(bool locked)
        {
            if (_playerView != null)
            {
                var inputHandler = _playerView.GetComponent<PlayerInputHandler>();
                if (inputHandler != null) inputHandler.IsInputLocked = locked;
            }
            if (_companionManager != null)
            {
                if (_companionManager.WarriorView != null) _companionManager.WarriorView.IsMountedOnCarriage = locked;
                if (_companionManager.RangerView != null) _companionManager.RangerView.IsMountedOnCarriage = locked;
                if (_companionManager.WizardView != null) _companionManager.WizardView.IsMountedOnCarriage = locked;
            }
        }

        private void ReleaseEscapeLocks()
        {
            SetEscapeLocks(false);
            BackgroundManager.Instance?.SetAutoScrollVelocity(Vector2.zero);
            _enemyProjManager?.SetActiveCarriage(null);
            ActiveCarriageView?.DismountHeroes();
        }

        private void SetupSpeedLines()
        {
            var root = new GameObject("RailSpeedLines").transform;
            root.SetParent(transform, false);

            _speedLineTransforms = new Transform[SpeedLineCount];
            _speedLineVelocities = new float[SpeedLineCount];
            var sprite = DimensionalCarriageSpriteHelper.GetOrCreateSpeedLineSprite();

            for (int i = 0; i < SpeedLineCount; i++)
            {
                var lineGo = new GameObject($"SpeedLine_{i}");
                lineGo.transform.SetParent(root, false);
                var sr = lineGo.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                SortingLayerHelper.ApplyLayer(sr, SortingLayerHelper.VfxProjectilesId, 15);
                sr.color = new Color(1f, 1f, 1f, UnityEngine.Random.Range(0.2f, 0.5f));

                float y = UnityEngine.Random.Range(-5f, 5f);
                float x = UnityEngine.Random.Range(-12f, 12f);
                lineGo.transform.position = new Vector3(x, y, 0f);
                lineGo.transform.localScale = new Vector3(UnityEngine.Random.Range(1.5f, 3.5f), 1f, 1f);

                _speedLineTransforms[i] = lineGo.transform;
                _speedLineVelocities[i] = UnityEngine.Random.Range(24f, 38f);
                lineGo.SetActive(false);
            }
        }

        public void StartEscape()
        {
            if (IsEscapeActive) return;

            IsEscapeActive = true;
            _isVictoryTriggered = false;
            _spawnTimer = 0f;

            Debug.Log("[RailShooterEscapeController] Act 2 Step 5: Dimensional Carriage Escape Started!");

            // 0. Clear lingering enemy projectiles & lock movement so player/companions stay cleanly mounted
            _enemyProjManager?.ClearAll();

            // 1. Spawn Carriage at fixed screen center-left (-2.5, -0.5)
            SpawnCarriage();

            // 2. Mount Player and Companions onto Carriage and bind carriage hit receiver
            SetEscapeLocks(true);
            _enemyProjManager?.SetActiveCarriage(ActiveCarriageEntity);
            ActiveCarriageView?.MountHeroes();

            // 3. Show Escape HUD Progress Bar
            _progressBarView?.Show();

            // 4. Activate Speed Lines
            for (int i = 0; i < SpeedLineCount; i++)
            {
                if (_speedLineTransforms[i] != null)
                {
                    _speedLineTransforms[i].gameObject.SetActive(true);
                }
            }

            // 4.5. Start High-Speed Ground Scroll & Parallax Dust (-14 m/s -> -22 m/s)
            BackgroundManager.Instance?.SetAutoScrollVelocity(new Vector2(-14f, 0f));

            // 5. Play intense chase BGM / SFX
            _eventBus?.Publish(new PlayBgmEvent(BgmTrackType.Act2Escape, 1.0f, 0.7f));
            _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.WeaponEvolve, 1.4f));
        }

        private void SpawnCarriage()
        {
            if (ActiveCarriageView != null) return;

            var carriagePos = new Vector2D(-2.5f, -0.5f);
            var carriageEntity = new DimensionalCarriageEntity(carriagePos, maxHealth: 3000f, defenseArmor: 10f, targetDuration: 45f, eventBus: _eventBus);

            var carriageGo = new GameObject("DimensionalCarriage");
            carriageGo.transform.position = new Vector3(carriagePos.X, carriagePos.Y, 0f);
            ActiveCarriageView = carriageGo.AddComponent<DimensionalCarriageView>();
            ActiveCarriageView.Initialize(carriageEntity, _playerView, _companionManager, _eventBus);
        }

        private void Update()
        {
            if (!IsEscapeActive || _isVictoryTriggered) return;

            float dt = Time.deltaTime;

            // 1. Update High-Speed Lines & Accelerating Ground Scroll
            UpdateSpeedLines(dt);
            if (ActiveCarriageEntity != null)
            {
                float scrollSpeed = Mathf.Lerp(-14f, -22f, ActiveCarriageEntity.Progress);
                BackgroundManager.Instance?.SetAutoScrollVelocity(new Vector2(scrollSpeed, 0f));
            }

            // 2. Timeline Waves Spawn Management & Carriage Contact Collision
            if (ActiveCarriageEntity != null && !ActiveCarriageEntity.IsDestroyed && !ActiveCarriageEntity.IsEscaped)
            {
                CheckCarriageMonsterCollisions();

                _spawnTimer -= dt;
                if (_spawnTimer <= 0f)
                {
                    float elapsed = ActiveCarriageEntity.ElapsedEscapeTime;

                    if (elapsed < 15f)
                    {
                        // Wave 1: Fast Bat & Gargoyle Squads
                        _spawnTimer = 2.2f;
                        SpawnPursuitSquad(MonsterType.Bat, MonsterType.PursuitGargoyle);
                    }
                    else if (elapsed < 30f)
                    {
                        // Wave 2: Fire Imp barrage & Wraiths
                        _spawnTimer = 2.5f;
                        SpawnPursuitSquad(MonsterType.FireImp, MonsterType.Wraith);
                    }
                    else
                    {
                        // Wave 3: Elite Gargoyle rush & Reapers
                        _spawnTimer = 2.8f;
                        SpawnPursuitSquad(MonsterType.PursuitGargoyle, MonsterType.Reaper);
                    }
                }
            }
        }

        private void UpdateSpeedLines(float dt)
        {
            for (int i = 0; i < SpeedLineCount; i++)
            {
                var tf = _speedLineTransforms[i];
                if (tf == null || !tf.gameObject.activeSelf) continue;

                float speed = _speedLineVelocities[i];
                tf.position += Vector3.left * (speed * dt);

                if (tf.position.x < -14f)
                {
                    float resetX = UnityEngine.Random.Range(13f, 18f);
                    float resetY = UnityEngine.Random.Range(-5.5f, 5.5f);
                    tf.position = new Vector3(resetX, resetY, 0f);
                }
            }
        }

        private void SpawnPursuitSquad(MonsterType typeA, MonsterType typeB)
        {
            if (_spawnerView == null) return;

            // Spawn from right off-screen (x = 11 to 13) or top-right (y = 3 to 6)
            float rightX = UnityEngine.Random.Range(11.5f, 13.5f);
            float topY = UnityEngine.Random.Range(2.5f, 5.5f);
            float botY = UnityEngine.Random.Range(-5.5f, -2.5f);

            _spawnerView.SpawnSiegeMonster(typeA, new Vector2D(rightX, topY));
            _spawnerView.SpawnSiegeMonster(typeB, new Vector2D(rightX, botY));
            _spawnerView.SpawnSiegeMonster(typeA, new Vector2D(rightX + 1.5f, 0f));
        }

        private void CheckCarriageMonsterCollisions()
        {
            if (_spawnerView == null || _spawnerView.MonsterGrid == null || ActiveCarriageEntity == null) return;

            _carriageHitBuffer.Clear();
            int hitCount = _spawnerView.MonsterGrid.QueryRadiusNonAlloc(ActiveCarriageEntity.Position, 1.8f, _carriageHitBuffer);
            for (int i = 0; i < hitCount; i++)
            {
                var m = _carriageHitBuffer[i];
                if (m == null || !m.IsActive || m.IsDead) continue;

                float contactDmg = m.ContactDamage > 0f ? m.ContactDamage : 15f;
                ActiveCarriageEntity.TakeDamage(contactDmg);

                // Bounce pursuer slightly rightwards so carriage collision feels physical
                Vector2D away = m.Position - ActiveCarriageEntity.Position;
                Vector2D pushDir = away.SqrMagnitude > 0.001f ? away.Normalized : Vector2D.Right;
                m.ApplyDisplacement(pushDir * 1.4f);
                _spawnerView.MonsterGrid.UpdatePosition(m);
            }
        }

        private void OnCarriageDamaged(CarriageDamagedEvent evt)
        {
            CameraFollowView.Instance?.TriggerShake("carriage_hit", 0.16f, 0.24f);
            CameraFollowView.Instance?.TriggerDirectionalKick(Vector2.left, 0.18f);
        }

        private void OnCarriageDestroyed(CarriageDestroyedEvent evt)
        {
            IsEscapeActive = false;
            ReleaseEscapeLocks();
            _progressBarView?.Hide();

            Debug.LogWarning("[RailShooterEscapeController] Carriage Destroyed! Game Over.");
            _gameOverUiView?.ShowGameOverPopup();
        }

        private void OnCarriageEscaped(CarriageEscapedEvent evt)
        {
            if (_isVictoryTriggered) return;
            _isVictoryTriggered = true;
            IsEscapeActive = false;
            ReleaseEscapeLocks();
            _progressBarView?.Hide();

            Debug.Log("[RailShooterEscapeController] Carriage entered the portal! Act 2 Complete!");

            _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.WeaponEvolve, 1.6f));

            // Complete Stage Victory!
            if (_victoryUiView != null)
            {
                _victoryUiView.ShowVictoryPopup();
            }
        }
    }
}

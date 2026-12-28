using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Player;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Projectiles
{
    /// <summary>
    /// Pure presentation View for Enemy Projectiles backed by Domain EnemyProjectileSimulation
    /// (96-slot O(1) Stack&lt;int&gt; free-list and O(active) physics/collision simulation).
    /// </summary>
    public class EnemyProjectileManagerView : MonoBehaviour
    {
        public enum ProjectileType
        {
            Bone = 0,
            DarkSlash = 1
        }

        private const int PoolCapacity = EnemyProjectileSimulation.DefaultCapacity;
        private readonly EnemyProjectileSimulation _simulation = new EnemyProjectileSimulation(PoolCapacity);
        private readonly GameObject[] _gameObjects = new GameObject[PoolCapacity];
        private readonly Transform[] _transforms = new Transform[PoolCapacity];
        private readonly SpriteRenderer[] _renderers = new SpriteRenderer[PoolCapacity];

        private Sprite _boneSprite;
        private Sprite _darkSlashSprite;
        private Sprite _mortarShellSprite;
        private PlayerView _playerView;
        private ArcaneCoreEntity _coreEntity;
        private DimensionalCarriageEntity _carriageEntity;
        private ISpatialGrid2D _monsterGrid;
        private EventBus _eventBus;
        private static readonly Color ReflectedTintColor = new Color(0.35f, 1.0f, 1.0f, 1f);

        public int ActiveCount => _simulation.ActiveCount;
        public EnemyProjectileSimulation Simulation => _simulation;
        public float EnemyTimeScale { get; set; } = 1.0f;
        public float ProjectileSpeedMultiplier { get; set; } = 1.0f;
        public void SetActiveCore(ArcaneCoreEntity core) => _coreEntity = core;
        public void SetActiveCarriage(DimensionalCarriageEntity carriage) => _carriageEntity = carriage;
        public void SetMonsterGrid(ISpatialGrid2D monsterGrid) => _monsterGrid = monsterGrid;

        public void SetEventBus(EventBus eventBus)
        {
            if (_eventBus != null)
            {
                _eventBus.Unsubscribe<SolarWheelInterceptPulseEvent>(OnSolarWheelInterceptPulse);
            }
            _eventBus = eventBus;
            if (_eventBus != null)
            {
                _eventBus.Subscribe<SolarWheelInterceptPulseEvent>(OnSolarWheelInterceptPulse);
            }
        }

        public void ClearAll() => _simulation.ClearAll();

        public int ClearProjectilesAround(Vector2 center, float radius)
        {
            return _simulation.ClearEnemyProjectilesInRadius(new Vector2D(center.x, center.y), radius, _eventBus);
        }

        public bool InterceptSingleProjectileAround(Vector2 center, float radius)
        {
            return _simulation.TryInterceptSingleEnemyProjectile(new Vector2D(center.x, center.y), radius, _eventBus);
        }

        private void OnSolarWheelInterceptPulse(SolarWheelInterceptPulseEvent evt)
        {
            _simulation.TryInterceptSingleEnemyProjectile(evt.Center, evt.Radius, _eventBus);
        }

        public void Initialize(PlayerView playerView)
        {
            _playerView = playerView;
            _boneSprite = SpriteHelper.GetOrCreateBoneSprite();
            _darkSlashSprite = SpriteHelper.GetOrCreateDarkSlashSprite();
            _mortarShellSprite = SiegeMonsterSpriteHelper.GetOrCreateMortarShellSprite();

            _simulation.OnSlotDespawned += OnSlotDespawned;

            for (int i = 0; i < PoolCapacity; i++)
            {
                var go = new GameObject($"EnemyProj_{i + 1}");
                go.transform.SetParent(transform, false);
                go.transform.localScale = Vector3.one * 0.75f;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = _boneSprite;
                SortingLayerHelper.ApplyLayer(sr, SortingLayerHelper.VfxProjectilesId, 12);
                go.SetActive(false);

                _gameObjects[i] = go;
                _transforms[i] = go.transform;
                _renderers[i] = sr;
            }
        }

        private void OnDestroy()
        {
            if (_eventBus != null)
            {
                _eventBus.Unsubscribe<SolarWheelInterceptPulseEvent>(OnSolarWheelInterceptPulse);
            }
            _simulation.OnSlotDespawned -= OnSlotDespawned;
        }

        private void OnSlotDespawned(int slotIndex)
        {
            if (slotIndex >= 0 && slotIndex < PoolCapacity && _gameObjects[slotIndex] != null)
            {
                _gameObjects[slotIndex].SetActive(false);
            }
        }

        public void SpawnBoneProjectile(Vector2 spawnPos, Vector2 direction, float speed = 2.75f, float damage = 10f, bool isBossOrElite = false, bool enforceNonBossBudget = false)
        {
            SpawnVisual(spawnPos, direction, speed, damage, 4.0f, 0.18f, EnemyProjectileKind.Bone, _boneSprite, Vector3.one * 0.75f, isBossOrElite, enforceNonBossBudget);
        }

        public void SpawnDarkSlashProjectile(Vector2 spawnPos, Vector2 direction, float speed = 4.4f, float damage = 20f, bool isBossOrElite = false, bool enforceNonBossBudget = false)
        {
            SpawnVisual(spawnPos, direction, speed, damage, 3.8f, 0.15f, EnemyProjectileKind.DarkSlash, _darkSlashSprite, Vector3.one * 0.70f, isBossOrElite, enforceNonBossBudget);
        }

        public void SpawnSoulOrbProjectile(Vector2 spawnPos, Vector2 direction, float speed = 3.2f, float damage = 28f, bool isBossOrElite = false, bool enforceNonBossBudget = false)
        {
            var sprite = Phase3MonsterSpriteHelper.GetOrCreateSoulOrbSprite();
            SpawnVisual(spawnPos, direction, speed, damage, 4.0f, 0.22f, EnemyProjectileKind.SoulOrb, sprite, Vector3.one * 1.15f, isBossOrElite, enforceNonBossBudget);
        }

        public void SpawnMortarShellProjectile(Vector2 spawnPos, Vector2 direction, float speed = 3.2f, float damage = 25f, bool isBossOrElite = false, bool enforceNonBossBudget = false)
        {
            var sprite = _mortarShellSprite ?? SiegeMonsterSpriteHelper.GetOrCreateMortarShellSprite();
            SpawnVisual(spawnPos, direction, speed, damage, 5.0f, 0.35f, EnemyProjectileKind.MortarShell, sprite, Vector3.one * 1.25f, isBossOrElite, enforceNonBossBudget);
        }

        public void SpawnBossFlameProjectile(Vector2 spawnPos, Vector2 direction, float speed = 3.5f, float damage = 25f, bool isBossOrElite = true, bool enforceNonBossBudget = false)
        {
            var sprite = Phase3MonsterSpriteHelper.GetOrCreateSoulOrbSprite();
            SpawnVisual(spawnPos, direction, speed, damage, 3.2f, 0.28f, EnemyProjectileKind.BossFlame, sprite, Vector3.one * 1.35f, isBossOrElite, enforceNonBossBudget);
        }

        private void SpawnVisual(
            Vector2 spawnPos, Vector2 direction, float speed, float damage,
            float lifetime, float hitRadiusSqr, EnemyProjectileKind kind, Sprite sprite, Vector3 scale,
            bool isBossOrElite, bool enforceNonBossBudget)
        {
            if (direction.sqrMagnitude < 0.001f) direction = Vector2.left;
            else direction.Normalize();

            int idx = _simulation.Spawn(
                new Vector2D(spawnPos.x, spawnPos.y),
                new Vector2D(direction.x, direction.y),
                speed * Mathf.Max(0.5f, ProjectileSpeedMultiplier), damage, lifetime, hitRadiusSqr, kind,
                isBossOrElite, enforceNonBossBudget);

            if (idx < 0) return;

            var tf = _transforms[idx];
            tf.position = spawnPos;
            tf.localScale = scale;
            tf.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);

            _renderers[idx].sprite = sprite;
            _renderers[idx].color = Color.white;
            _gameObjects[idx].SetActive(true);
        }

        private void Update()
        {
            _simulation.Update(Time.deltaTime, _playerView?.Entity, _coreEntity, _carriageEntity, _monsterGrid, _eventBus, EnemyTimeScale);
            if (_simulation.ActiveCount == 0) return;

            var active = _simulation.ActiveIndices;
            for (int i = 0; i < active.Count; i++)
            {
                int slotIdx = active[i];
                ref readonly var slot = ref _simulation.GetSlot(slotIdx);
                var tf = _transforms[slotIdx];
                tf.position = new Vector3(slot.Position.X, slot.Position.Y, 0f);
                if (slot.IsReflected)
                {
                    _renderers[slotIdx].color = ReflectedTintColor;
                    tf.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(slot.Velocity.Y, slot.Velocity.X) * Mathf.Rad2Deg);
                }
            }
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using HappyShoot.View.Player;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Projectiles
{
    /// <summary>
    /// Ultra high-performance 0-allocation pooled manager for Enemy Projectiles.
    /// Supports Skeleton Bone Arrows and Dark Knight Void Slashes.
    /// Strictly modular and under 180 lines (500-line architecture rule).
    /// </summary>
    public class EnemyProjectileManagerView : MonoBehaviour
    {
        public enum ProjectileType
        {
            Bone = 0,
            DarkSlash = 1
        }

        private struct EnemyProjectile
        {
            public Vector2 Position;
            public Vector2 Velocity;
            public float Damage;
            public float Lifetime;
            public float HitRadiusSqr;
            public ProjectileType Type;
            public bool IsActive;
        }

        private const int PoolCapacity = 96;
        private readonly EnemyProjectile[] _projectiles = new EnemyProjectile[PoolCapacity];
        private readonly GameObject[] _gameObjects = new GameObject[PoolCapacity];
        private readonly Transform[] _transforms = new Transform[PoolCapacity];
        private readonly SpriteRenderer[] _renderers = new SpriteRenderer[PoolCapacity];

        private Sprite _boneSprite;
        private Sprite _darkSlashSprite;
        private Sprite _mortarShellSprite;
        private PlayerView _playerView;
        private HappyShoot.Domain.Entities.ArcaneCoreEntity _coreEntity;
        private HappyShoot.Domain.Entities.DimensionalCarriageEntity _carriageEntity;

        public void SetActiveCore(HappyShoot.Domain.Entities.ArcaneCoreEntity core) => _coreEntity = core;
        public void SetActiveCarriage(HappyShoot.Domain.Entities.DimensionalCarriageEntity carriage) => _carriageEntity = carriage;

        public void ClearAll()
        {
            for (int i = 0; i < PoolCapacity; i++)
            {
                if (_projectiles[i].IsActive)
                {
                    Despawn(i);
                }
            }
        }

        public void Initialize(PlayerView playerView)
        {
            _playerView = playerView;
            _boneSprite = SpriteHelper.GetOrCreateBoneSprite();
            _darkSlashSprite = SpriteHelper.GetOrCreateDarkSlashSprite();
            _mortarShellSprite = Utils.SiegeMonsterSpriteHelper.GetOrCreateMortarShellSprite();

            for (int i = 0; i < PoolCapacity; i++)
            {
                var go = new GameObject($"EnemyProj_{i + 1}");
                go.transform.SetParent(transform, false);
                go.transform.localScale = Vector3.one * 0.75f;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = _boneSprite;
                Utils.SortingLayerHelper.ApplyLayer(sr, Utils.SortingLayerHelper.VfxProjectilesId, 12);
                go.SetActive(false);

                _gameObjects[i] = go;
                _transforms[i] = go.transform;
                _renderers[i] = sr;
                _projectiles[i] = default;
            }
        }

        public void SpawnBoneProjectile(Vector2 spawnPos, Vector2 direction, float speed = 2.75f, float damage = 10f)
        {
            SpawnGeneric(spawnPos, direction, speed, damage, 4.0f, 0.18f, ProjectileType.Bone, _boneSprite, Vector3.one * 0.75f);
        }

        public void SpawnDarkSlashProjectile(Vector2 spawnPos, Vector2 direction, float speed = 4.4f, float damage = 20f)
        {
            SpawnGeneric(spawnPos, direction, speed, damage, 3.8f, 0.15f, ProjectileType.DarkSlash, _darkSlashSprite, Vector3.one * 0.70f);
        }

        public void SpawnSoulOrbProjectile(Vector2 spawnPos, Vector2 direction, float speed = 3.2f, float damage = 28f)
        {
            var sprite = Utils.Phase3MonsterSpriteHelper.GetOrCreateSoulOrbSprite();
            SpawnGeneric(spawnPos, direction, speed, damage, 4.0f, 0.22f, ProjectileType.Bone, sprite, Vector3.one * 1.15f);
        }

        public void SpawnMortarShellProjectile(Vector2 spawnPos, Vector2 direction, float speed = 3.2f, float damage = 25f)
        {
            var sprite = _mortarShellSprite ?? Utils.SiegeMonsterSpriteHelper.GetOrCreateMortarShellSprite();
            SpawnGeneric(spawnPos, direction, speed, damage, 5.0f, 0.35f, ProjectileType.Bone, sprite, Vector3.one * 1.25f);
        }

        public void SpawnBossFlameProjectile(Vector2 spawnPos, Vector2 direction, float speed = 3.5f, float damage = 25f)
        {
            var sprite = Utils.Phase3MonsterSpriteHelper.GetOrCreateSoulOrbSprite();
            SpawnGeneric(spawnPos, direction, speed, damage, 3.2f, 0.28f, ProjectileType.Bone, sprite, Vector3.one * 1.35f);
        }

        private void SpawnGeneric(Vector2 spawnPos, Vector2 direction, float speed, float damage, float lifetime, float hitRadiusSqr, ProjectileType type, Sprite sprite, Vector3 scale)
        {
            if (direction.sqrMagnitude < 0.001f) direction = Vector2.left;
            else direction.Normalize();

            for (int i = 0; i < PoolCapacity; i++)
            {
                if (!_projectiles[i].IsActive)
                {
                    _projectiles[i].IsActive = true;
                    _projectiles[i].Position = spawnPos;
                    _projectiles[i].Velocity = direction * speed;
                    _projectiles[i].Damage = damage;
                    _projectiles[i].Lifetime = lifetime;
                    _projectiles[i].HitRadiusSqr = hitRadiusSqr;
                    _projectiles[i].Type = type;

                    var tf = _transforms[i];
                    tf.position = spawnPos;
                    tf.localScale = scale;

                    float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
                    tf.rotation = Quaternion.Euler(0f, 0f, angle);

                    _renderers[i].sprite = sprite;
                    _renderers[i].color = Color.white;
                    _gameObjects[i].SetActive(true);
                    return;
                }
            }
        }

        private void Update()
        {
            bool hasPlayer = _playerView != null && _playerView.Entity != null && !_playerView.Entity.IsDead;
            bool hasCore = _coreEntity != null && _coreEntity.IsActive && !_coreEntity.IsDead;
            bool hasCarriage = _carriageEntity != null && !_carriageEntity.IsDestroyed && !_carriageEntity.IsEscaped;
            if (!hasPlayer && !hasCore && !hasCarriage) return;

            Vector2 playerPos = hasPlayer ? new Vector2(_playerView.Entity.Position.X, _playerView.Entity.Position.Y) : Vector2.zero;
            Vector2 corePos = hasCore ? new Vector2(_coreEntity.Position.X, _coreEntity.Position.Y) : Vector2.zero;
            Vector2 carriagePos = hasCarriage ? new Vector2(_carriageEntity.Position.X, _carriageEntity.Position.Y) : Vector2.zero;
            float dt = Time.deltaTime;

            for (int i = 0; i < PoolCapacity; i++)
            {
                if (!_projectiles[i].IsActive) continue;

                _projectiles[i].Lifetime -= dt;
                if (_projectiles[i].Lifetime <= 0f)
                {
                    Despawn(i);
                    continue;
                }

                // Fast vector math
                Vector2 nextPos = _projectiles[i].Position + _projectiles[i].Velocity * dt;
                _projectiles[i].Position = nextPos;
                _transforms[i].position = nextPos;

                // Collision check against Dimensional Carriage during Rail-Shooter escape
                if (hasCarriage)
                {
                    float wdx = nextPos.x - carriagePos.x;
                    float wdy = nextPos.y - carriagePos.y;
                    if (wdx * wdx + wdy * wdy <= (_projectiles[i].HitRadiusSqr + 1.82f))
                    {
                        _carriageEntity.TakeDamage(_projectiles[i].Damage);
                        Despawn(i);
                        continue;
                    }
                }

                // Collision check against Arcane Core first if alive
                if (hasCore)
                {
                    float cdx = nextPos.x - corePos.x;
                    float cdy = nextPos.y - corePos.y;
                    if (cdx * cdx + cdy * cdy <= (_projectiles[i].HitRadiusSqr + 0.64f))
                    {
                        _coreEntity.TakeDamage(_projectiles[i].Damage);
                        Despawn(i);
                        continue;
                    }
                }

                // Collision check against player
                if (hasPlayer)
                {
                    float dx = nextPos.x - playerPos.x;
                    float dy = nextPos.y - playerPos.y;
                    if (dx * dx + dy * dy <= _projectiles[i].HitRadiusSqr)
                    {
                        _playerView.Entity.TakeDamage(_projectiles[i].Damage);
                        Despawn(i);
                    }
                }
            }
        }

        private void Despawn(int index)
        {
            _projectiles[index].IsActive = false;
            _gameObjects[index].SetActive(false);
        }
    }
}

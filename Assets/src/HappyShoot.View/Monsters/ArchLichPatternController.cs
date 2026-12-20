using UnityEngine;
using HappyShoot.Domain.Entities;
using HappyShoot.View.Effects;
using HappyShoot.View.Player;
using HappyShoot.View.Projectiles;

namespace HappyShoot.View.Monsters
{
    /// <summary>
    /// AI and menacing combat pattern controller for the Final Boss (Arch-Lich Malakar).
    /// Orchestrates 8-way soul spirals, triple death slashes, and undead escort summonings.
    /// Strictly modular and under 500 lines.
    /// </summary>
    public class ArchLichPatternController : MonoBehaviour
    {
        private MonsterEntity _lichEntity;
        private PlayerView _playerView;
        private EnemyProjectileManagerView _projManager;
        private MonsterSpawner _domainSpawner;
        private System.Action<MonsterEntity> _onMinionSpawned;

        private float _soulSpiralTimer;
        private const float SoulSpiralInterval = 2.2f;
        private float _spiralAngleOffset;
        private bool _isWindingUpSpiral;
        private float _spiralWindupTimer;

        private float _deathSlashTimer;
        private const float DeathSlashInterval = 4.2f;
        private int _slashesLeft;
        private float _slashBurstSubTimer;
        private bool _isWindingUpSlash;
        private float _slashWindupTimer;

        private float _summonTimer;
        private const float SummonInterval = 9.0f;
        private bool _isWindingUpSummon;
        private float _summonWindupTimer;
        private Vector2 _pendingSummonOrigin;

        public void Initialize(
            MonsterEntity lichEntity,
            PlayerView playerView,
            EnemyProjectileManagerView projManager,
            MonsterSpawner domainSpawner,
            System.Action<MonsterEntity> onMinionSpawned)
        {
            _lichEntity = lichEntity;
            _playerView = playerView;
            _projManager = projManager;
            _domainSpawner = domainSpawner;
            _onMinionSpawned = onMinionSpawned;

            _soulSpiralTimer = 1.0f;
            _deathSlashTimer = 2.5f;
            _summonTimer = 4.0f;
        }

        public void Clear()
        {
            _lichEntity = null;
            _isWindingUpSpiral = false;
            _isWindingUpSlash = false;
            _isWindingUpSummon = false;
            _slashesLeft = 0;
        }

        private void Update()
        {
            if (_lichEntity == null || !_lichEntity.IsActive || _lichEntity.IsDead) return;
            if (_playerView == null || _playerView.Entity == null || _playerView.Entity.IsDead) return;

            float dt = Time.deltaTime;
            Vector2 bossPos = new Vector2(_lichEntity.Position.X, _lichEntity.Position.Y);
            Vector2 playerPos = new Vector2(_playerView.Entity.Position.X, _playerView.Entity.Position.Y);

            // 1. 8-Way Soul Barrage Spiral with 0.45s Telegraph
            if (_isWindingUpSpiral)
            {
                _spiralWindupTimer -= dt;
                if (_spiralWindupTimer <= 0f)
                {
                    _isWindingUpSpiral = false;
                    _spiralAngleOffset += 22.5f;
                    if (_projManager != null)
                    {
                        const int projCount = 8;
                        for (int i = 0; i < projCount; i++)
                        {
                            float angleDeg = (360f / projCount) * i + _spiralAngleOffset;
                            float rad = angleDeg * Mathf.Deg2Rad;
                            Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                            _projManager.SpawnSoulOrbProjectile(bossPos, dir, speed: 3.4f, damage: 32f);
                        }
                    }
                }
            }
            else
            {
                _soulSpiralTimer -= dt;
                if (_soulSpiralTimer <= 0f)
                {
                    _soulSpiralTimer = SoulSpiralInterval;
                    _isWindingUpSpiral = true;
                    _spiralWindupTimer = 0.45f;
                    AttackTelegraphManagerView.Instance?.SpawnCircleTelegraph(bossPos, 2.8f, 0.45f, new Color(0.75f, 0.25f, 1.0f, 0.82f), playSound: false);
                }
            }

            // 2. Triple Death Slash with 0.40s Line Telegraph
            if (_isWindingUpSlash)
            {
                _slashWindupTimer -= dt;
                if (_slashWindupTimer <= 0f)
                {
                    _isWindingUpSlash = false;
                    _slashesLeft = 3;
                    _slashBurstSubTimer = 0f;
                }
            }
            else
            {
                _deathSlashTimer -= dt;
                if (_deathSlashTimer <= 0f && _slashesLeft <= 0)
                {
                    _deathSlashTimer = DeathSlashInterval;
                    _isWindingUpSlash = true;
                    _slashWindupTimer = 0.40f;
                    Vector2 aimDir = (playerPos - bossPos).sqrMagnitude > 0.01f ? (playerPos - bossPos).normalized : Vector2.left;
                    AttackTelegraphManagerView.Instance?.SpawnLineTelegraph(bossPos, aimDir, 12f, 0.9f, 0.40f, new Color(1.0f, 0.2f, 0.5f, 0.85f));
                }
            }

            if (_slashesLeft > 0)
            {
                _slashBurstSubTimer -= dt;
                if (_slashBurstSubTimer <= 0f)
                {
                    _slashBurstSubTimer = 0.22f; // Fast 0.22s burst
                    _slashesLeft--;

                    Vector2 toPlayer = (playerPos - bossPos).normalized;
                    if (toPlayer.sqrMagnitude < 0.01f) toPlayer = Vector2.left;

                    // Slight angular fan spread (-10 deg, 0 deg, +10 deg)
                    float spreadAngle = (_slashesLeft - 1) * 12f;
                    Vector2 slashDir = Quaternion.Euler(0f, 0f, spreadAngle) * toPlayer;

                    _projManager?.SpawnDarkSlashProjectile(bossPos, slashDir, speed: 4.5f, damage: 38f);
                }
            }

            // 3. Summon Undead Escort with 0.55s Summoning Circle Telegraphs
            if (_isWindingUpSummon)
            {
                _summonWindupTimer -= dt;
                if (_summonWindupTimer <= 0f)
                {
                    _isWindingUpSummon = false;
                    if (_domainSpawner != null)
                    {
                        SpawnMinion(_pendingSummonOrigin + new Vector2(-2.0f, 1.5f), MonsterType.Wraith);
                        SpawnMinion(_pendingSummonOrigin + new Vector2(2.0f, -1.5f), MonsterType.Wraith);
                        SpawnMinion(_pendingSummonOrigin + new Vector2(0f, 2.5f), MonsterType.Necromancer);
                    }
                }
            }
            else
            {
                _summonTimer -= dt;
                if (_summonTimer <= 0f)
                {
                    _summonTimer = SummonInterval;
                    _isWindingUpSummon = true;
                    _summonWindupTimer = 0.55f;
                    _pendingSummonOrigin = bossPos;
                    Color summonCol = new Color(0.30f, 0.85f, 1.0f, 0.80f);
                    AttackTelegraphManagerView.Instance?.SpawnCircleTelegraph(bossPos + new Vector2(-2.0f, 1.5f), 1.1f, 0.55f, summonCol, playSound: true);
                    AttackTelegraphManagerView.Instance?.SpawnCircleTelegraph(bossPos + new Vector2(2.0f, -1.5f), 1.1f, 0.55f, summonCol, playSound: false);
                    AttackTelegraphManagerView.Instance?.SpawnCircleTelegraph(bossPos + new Vector2(0f, 2.5f), 1.2f, 0.55f, summonCol, playSound: false);
                }
            }
        }

        private void SpawnMinion(Vector2 pos, MonsterType type)
        {
            var def = MonsterDefinition.FromConfig(type, null);
            var minion = _domainSpawner.SpawnByDefinition(def, new Domain.Spatial.Vector2D(pos.x, pos.y), hpMultiplier: 1.2f);
            _onMinionSpawned?.Invoke(minion);
        }
    }
}

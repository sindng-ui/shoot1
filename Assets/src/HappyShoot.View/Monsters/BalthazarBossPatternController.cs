using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Cameras;
using HappyShoot.View.Effects;
using HappyShoot.View.Player;
using HappyShoot.View.Projectiles;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Monsters
{
    /// <summary>
    /// Menacing 2-phase boss pattern controller for Act 2 Boss: Iron Warlord Balthazar.
    /// Phase 1 (Dread Juggernaut): 180° Flamethrower Barrage and Core-Sniping Siege Laser.
    /// Phase 2 (Berserk Balthazar): Leap Shockwave Earthquake and Berserk Whirlwind Rush.
    /// Strictly modular and under 400 lines.
    /// </summary>
    public class BalthazarBossPatternController : MonoBehaviour, IBossPatternController
    {
        private MonsterEntity _bossEntity;
        private PlayerView _playerView;
        private EnemyProjectileManagerView _enemyProjManager;
        private ArcaneCoreEntity _coreEntity;
        private EventBus _eventBus;
        private bool _drivenExternally;

        public bool IsPhase2 { get; private set; }
        public MonsterType SupportedBoss => IsPhase2 ? MonsterType.BossBerserkBalthazar : MonsterType.BossDreadJuggernaut;
        public bool IsActive => _bossEntity != null && _bossEntity.IsActive && !_bossEntity.IsDead;

        public bool Supports(MonsterType type)
        {
            return type == MonsterType.BossDreadJuggernaut || type == MonsterType.BossBerserkBalthazar;
        }

        // Phase 1 Timers (Tank)
        private float _flameThrowerTimer = 3.0f;
        private const float FlameInterval = 5.5f;
        private float _siegeLaserTimer = 6.0f;
        private const float SiegeLaserInterval = 8.5f;

        // Laser state
        private bool _isChargingLaser = false;
        private float _laserChargeTimer = 0f;
        private const float LaserChargeDuration = 2.5f;
        private LineRenderer _laserLine;
        private static Material _sharedLaserMaterial;

        // Telegraph windups
        private bool _isWindingUpFlame = false;
        private float _flameWindupTimer = 0f;
        private const float FlameWindupDuration = 0.55f;
        private bool _isWindingUpWhirlwind = false;
        private float _whirlwindWindupTimer = 0f;
        private const float WhirlwindWindupDuration = 0.45f;

        // Phase 2 Timers (Berserk Warlord)
        private float _leapTimer = 3.0f;
        private const float LeapInterval = 5.0f;
        private float _whirlwindTimer = 7.0f;
        private const float WhirlwindInterval = 9.0f;

        // Leap state
        private bool _isLeaping = false;
        private float _leapProgress = 0f;
        private Vector3 _leapStartPos;
        private Vector3 _leapTargetPos;

        public void Bind(in BossPatternBindContext ctx)
        {
            _drivenExternally = true;
            Clear();
            bool isPhase2 = ctx.Boss != null && ctx.Boss.Type == MonsterType.BossBerserkBalthazar;
            Initialize(ctx.Boss, isPhase2, ctx.PlayerView, ctx.EnemyProjManager, ctx.CoreEntity, ctx.EventBus);
        }

        public void Initialize(
            MonsterEntity bossEntity,
            bool isPhase2,
            PlayerView playerView,
            EnemyProjectileManagerView enemyProjManager,
            ArcaneCoreEntity coreEntity,
            EventBus eventBus)
        {
            _bossEntity = bossEntity;
            IsPhase2 = isPhase2;
            _playerView = playerView;
            _enemyProjManager = enemyProjManager;
            _coreEntity = coreEntity;
            _eventBus = eventBus;

            if (!isPhase2 && _laserLine == null)
            {
                CreateLaserLine();
            }
        }

        public void Clear()
        {
            _bossEntity = null;
            _isChargingLaser = false;
            _isWindingUpFlame = false;
            _isWindingUpWhirlwind = false;
            _isLeaping = false;
            _flameThrowerTimer = 3.0f;
            _siegeLaserTimer = 6.0f;
            _leapTimer = 3.0f;
            _whirlwindTimer = 7.0f;
            if (_laserLine != null) _laserLine.enabled = false;
        }

        private void CreateLaserLine()
        {
            var lineGo = new GameObject("SiegeLaserAimLine");
            lineGo.transform.SetParent(transform, false);
            _laserLine = lineGo.AddComponent<LineRenderer>();
            _laserLine.startWidth = 0.12f;
            _laserLine.endWidth = 0.12f;
            _laserLine.positionCount = 2;
            _laserLine.useWorldSpace = true;

            if (_sharedLaserMaterial == null)
            {
                var shader = Shader.Find("Sprites/Default");
                if (shader != null)
                {
                    _sharedLaserMaterial = new Material(shader)
                    {
                        name = "Shared_BalthazarSiegeLaserMat",
                        color = new Color(1f, 0.2f, 0.2f, 0.85f)
                    };
                }
            }
            if (_sharedLaserMaterial != null) _laserLine.sharedMaterial = _sharedLaserMaterial;
            _laserLine.startColor = new Color(1f, 0.2f, 0.2f, 0.85f);
            _laserLine.endColor = new Color(1f, 0.4f, 0.1f, 0.85f);
            SortingLayerHelper.ApplyLayer(_laserLine, SortingLayerHelper.VfxProjectilesId, 25);
            _laserLine.enabled = false;
        }

        private void OnDestroy()
        {
            if (_laserLine != null)
            {
                Destroy(_laserLine.gameObject);
            }
        }

        private void Update()
        {
            if (_drivenExternally) return;
            Tick(Time.deltaTime);
        }

        public void Tick(float dt)
        {
            if (_bossEntity == null || !_bossEntity.IsActive || _bossEntity.IsDead || dt <= 0f)
            {
                if (_laserLine != null) _laserLine.enabled = false;
                return;
            }

            if (_bossEntity.IsBossGroggy || _bossEntity.IsInPhaseBreather)
            {
                if (_laserLine != null) _laserLine.enabled = false;
                return;
            }

            float scaledDt = dt * _bossEntity.BossPhaseTempoMultiplier;
            if (!IsPhase2)
            {
                UpdatePhase1Tank(scaledDt);
            }
            else
            {
                UpdatePhase2Berserk(scaledDt);
            }
        }

        private void UpdatePhase1Tank(float dt)
        {
            Vector2 bossPos = new Vector2(_bossEntity.Position.X, _bossEntity.Position.Y);

            // 1. Siege Laser Charging & Firing
            if (_isChargingLaser)
            {
                _laserChargeTimer -= dt;
                Vector2 targetPos = (_coreEntity != null && _coreEntity.IsActive && !_coreEntity.IsDead)
                    ? new Vector2(_coreEntity.Position.X, _coreEntity.Position.Y)
                    : (_playerView != null && _playerView.Entity != null ? new Vector2(_playerView.Entity.Position.X, _playerView.Entity.Position.Y) : bossPos + Vector2.left * 10f);

                if (_laserLine != null)
                {
                    _laserLine.enabled = true;
                    _laserLine.SetPosition(0, new Vector3(bossPos.x, bossPos.y, 0f));
                    _laserLine.SetPosition(1, new Vector3(targetPos.x, targetPos.y, 0f));

                    // Flicker pulse during charging
                    float alpha = 0.5f + Mathf.PingPong(Time.time * 8f, 0.5f);
                    Color c = new Color(1f, 0.15f, 0.15f, alpha);
                    _laserLine.startColor = c;
                    _laserLine.endColor = c;
                }

                if (_laserChargeTimer <= 0f)
                {
                    FireSiegeLaser(bossPos, targetPos);
                    _isChargingLaser = false;
                    if (_laserLine != null) _laserLine.enabled = false;
                }
                return;
            }

            _siegeLaserTimer -= dt;
            if (_siegeLaserTimer <= 0f)
            {
                _siegeLaserTimer = SiegeLaserInterval;
                _isChargingLaser = true;
                _laserChargeTimer = LaserChargeDuration;
                return;
            }

            // 2. 180° Flamethrower Barrage with 0.55s Cone Telegraph
            if (_isWindingUpFlame)
            {
                _flameWindupTimer -= dt;
                if (_flameWindupTimer <= 0f)
                {
                    _isWindingUpFlame = false;
                    SpawnFlamethrowerSweep(bossPos);
                }
                return;
            }

            _flameThrowerTimer -= dt;
            if (_flameThrowerTimer <= 0f)
            {
                _flameThrowerTimer = FlameInterval;
                _isWindingUpFlame = true;
                _flameWindupTimer = FlameWindupDuration;
                Vector2 baseDir = _bossEntity.FacingDirection.X < 0 ? Vector2.left : Vector2.right;
                AttackTelegraphManagerView.Instance?.SpawnConeTelegraph(bossPos, baseDir, 8.5f, 140f, FlameWindupDuration, new Color(1f, 0.45f, 0.1f, 0.85f));
            }
        }

        private void SpawnFlamethrowerSweep(Vector2 bossPos)
        {
            if (_enemyProjManager == null) return;

            Vector2 baseDir = _bossEntity.FacingDirection.X < 0 ? Vector2.left : Vector2.right;
            float baseAngle = Mathf.Atan2(baseDir.y, baseDir.x) * Mathf.Rad2Deg;

            const int bulletCount = 7;
            const float spreadArc = 140f;
            float startAngle = baseAngle - spreadArc * 0.5f;
            float step = spreadArc / (bulletCount - 1);

            for (int i = 0; i < bulletCount; i++)
            {
                float angle = startAngle + step * i;
                float rad = angle * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                _enemyProjManager.SpawnBossFlameProjectile(bossPos, dir, speed: 4.5f, damage: 28f);
            }

            _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.Fireball, 0.9f));
        }

        private void FireSiegeLaser(Vector2 bossPos, Vector2 targetPos)
        {
            BossCombatResolver.ResolveBalthazarSiegeLaser(
                new Vector2D(bossPos.x, bossPos.y),
                new Vector2D(targetPos.x, targetPos.y),
                _playerView?.Entity,
                _coreEntity,
                _eventBus,
                _bossEntity);

            CameraFollowView.Instance?.TriggerShake("siege_laser", 0.25f, 0.32f);
            HitStopManager.Instance?.TriggerTieredHitStop(HitStopTier.Heavy, 0.045f, 0.12f);
            _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.MagicExplosion, 1.4f));
        }

        private void UpdatePhase2Berserk(float dt)
        {
            Vector2 bossPos = new Vector2(_bossEntity.Position.X, _bossEntity.Position.Y);

            // 1. Leap Earthquake Handling
            if (_isLeaping)
            {
                _leapProgress += dt / 0.85f;
                if (_leapProgress >= 1.0f)
                {
                    // Land with shockwave
                    _isLeaping = false;
                    _bossEntity.SetPosition(new HappyShoot.Domain.Spatial.Vector2D(_leapTargetPos.x, _leapTargetPos.y));
                    transform.position = _leapTargetPos;
                    TriggerLandingShockwave(_leapTargetPos);
                }
                else
                {
                    // Parabolic arc jump
                    float height = Mathf.Sin(_leapProgress * Mathf.PI) * 3.5f;
                    Vector3 currentGround = Vector3.Lerp(_leapStartPos, _leapTargetPos, _leapProgress);
                    transform.position = new Vector3(currentGround.x, currentGround.y + height, 0f);
                }
                return;
            }

            _leapTimer -= dt;
            if (_leapTimer <= 0f)
            {
                _leapTimer = LeapInterval;
                StartLeap(bossPos);
                return;
            }

            // 2. Berserk Whirlwind Rush with 0.45s Circle Telegraph
            if (_isWindingUpWhirlwind)
            {
                _whirlwindWindupTimer -= dt;
                if (_whirlwindWindupTimer <= 0f)
                {
                    _isWindingUpWhirlwind = false;
                    TriggerBerserkRush();
                }
                return;
            }

            _whirlwindTimer -= dt;
            if (_whirlwindTimer <= 0f)
            {
                _whirlwindTimer = WhirlwindInterval;
                _isWindingUpWhirlwind = true;
                _whirlwindWindupTimer = WhirlwindWindupDuration;
                AttackTelegraphManagerView.Instance?.SpawnCircleTelegraph(bossPos, 5.5f, WhirlwindWindupDuration, new Color(0.95f, 0.15f, 0.35f, 0.85f));
            }
        }

        private void StartLeap(Vector2 bossPos)
        {
            _isLeaping = true;
            _leapProgress = 0f;
            _leapStartPos = transform.position;

            // Target player or core randomly
            bool targetCore = (_coreEntity != null && _coreEntity.IsActive && !_coreEntity.IsDead && Random.value > 0.5f);
            if (targetCore)
            {
                _leapTargetPos = new Vector3(_coreEntity.Position.X, _coreEntity.Position.Y, 0f);
            }
            else if (_playerView != null && _playerView.Entity != null)
            {
                _leapTargetPos = new Vector3(_playerView.Entity.Position.X, _playerView.Entity.Position.Y, 0f);
            }
            else
            {
                _leapTargetPos = _leapStartPos + Vector3.left * 4f;
            }

            AttackTelegraphManagerView.Instance?.SpawnCircleTelegraph(
                new Vector2(_leapTargetPos.x, _leapTargetPos.y), 4.5f, 0.85f, new Color(1f, 0.25f, 0.1f, 0.85f));
            _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.SlashAttack, 1.2f));
        }

        private void TriggerLandingShockwave(Vector3 landPos)
        {
            BossCombatResolver.ResolveBalthazarLeapShockwave(
                new Vector2D(landPos.x, landPos.y), 4.5f, _playerView?.Entity, _coreEntity);

            CameraFollowView.Instance?.TriggerShake("balthazar_leap", 0.28f, 0.34f);
            HitStopManager.Instance?.TriggerTieredHitStop(HitStopTier.Heavy, 0.05f, 0.10f);
            _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.MagicExplosion, 1.2f));
        }

        private void TriggerBerserkRush()
        {
            // 8-directional (12-directional in Phase C) radial axe slashes
            if (_enemyProjManager == null) return;
            Vector2 bossPos = new Vector2(_bossEntity.Position.X, _bossEntity.Position.Y);

            int count = _bossEntity.BossPhase >= BossCombatPhase.PhaseC ? 12 : 8;
            for (int i = 0; i < count; i++)
            {
                float rad = (360f / count) * i * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                _enemyProjManager.SpawnDarkSlashProjectile(bossPos, dir, speed: 4.8f, damage: 30f);
            }

            _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.SlashAttack, 1.4f));
        }
    }
}

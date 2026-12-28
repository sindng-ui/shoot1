using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Effects;
using HappyShoot.View.Player;
using HappyShoot.View.Projectiles;

namespace HappyShoot.View.Monsters
{
    /// <summary>
    /// Dedicated 3-Phase Pure C# IBossPatternController for Act 1 Boss 2 (Dragon Fiend).
    /// Phase A (100~65%): 120° Flame Breath + 2 Magma Zones.
    /// Phase B (65~30%): Telegraphed Swoop Dash (COUNTERPLAY: Freeze/Shock/GuardBreak during windup interrupts
    ///                   and awards massive TacticalInterrupt Break!) + 8-Way Fireball Ring.
    /// Phase C (30~0%): 1.32x Tempo + Cross Flame Breath + 4x Magma Drop Salvo.
    /// </summary>
    public sealed class DragonFiendPatternController : IBossPatternController
    {
        private MonsterEntity _boss;
        private PlayerView _playerView;
        private EnemyProjectileManagerView _enemyProj;
        private MonsterSpawner _spawner;
        private EventBus _eventBus;

        private float _breathTimer;
        private float _magmaTimer;
        private float _swoopTimer;
        private float _ringTimer;

        private bool _isWindingUpBreath;
        private float _breathWindupTimer;
        private Vector2 _pendingBreathDir;

        private bool _isWindingUpSwoop;
        private float _swoopWindupTimer;
        private bool _isSwooping;
        private float _swoopDurationTimer;
        private Vector2D _swoopDirection;

        public MonsterType SupportedBoss => MonsterType.Boss2;
        public bool IsActive => _boss != null && _boss.IsActive && !_boss.IsDead;
        public bool IsWindingUpSwoop => _isWindingUpSwoop;
        public bool Supports(MonsterType type) => type == MonsterType.Boss2;

        public void Bind(in BossPatternBindContext ctx)
        {
            Clear();
            _boss = ctx.Boss;
            _playerView = ctx.PlayerView;
            _enemyProj = ctx.EnemyProjManager;
            _spawner = ctx.DomainSpawner;
            _eventBus = ctx.EventBus;

            _breathTimer = 1.8f;
            _magmaTimer = 3.6f;
            _swoopTimer = 4.2f;
            _ringTimer = 5.4f;
        }

        public void Clear()
        {
            _boss = null;
            _playerView = null;
            _enemyProj = null;
            _spawner = null;
            _eventBus = null;
            _isWindingUpBreath = false;
            _isWindingUpSwoop = false;
            _isSwooping = false;
        }

        public void Tick(float dt)
        {
            if (!IsActive || dt <= 0f) return;
            if (_playerView == null || _playerView.Entity == null || _playerView.Entity.IsDead) return;

            if (_boss.IsBossGroggy || _boss.IsInPhaseBreather)
            {
                _isWindingUpBreath = false;
                _isWindingUpSwoop = false;
                _isSwooping = false;
                return;
            }

            float scaledDt = dt * _boss.BossPhaseTempoMultiplier;
            BossCombatPhase phase = _boss.BossPhase;
            Vector2D bossPos = _boss.Position;
            Vector2D playerPos = _playerView.Entity.Position;

            // 1. Active Swoop Dash & Counterplay Interruption Window
            if (_isWindingUpSwoop)
            {
                if (_boss.IsFrozen || _boss.IsShocked || _boss.IsGuardBroken)
                {
                    _isWindingUpSwoop = false;
                    _boss.ApplyBossBreakDamage(BossBreakSource.TacticalInterrupt);
                    _eventBus?.Publish(new BattleBannerEvent(
                        "활공 돌진 차단!", "차징 저지 성공 — 보스 브레이크 게이지 대폭 축적!", "lightning", 2.0f, colorTheme: 3));
                    return;
                }

                _swoopWindupTimer -= dt;
                if (_swoopWindupTimer <= 0f)
                {
                    _isWindingUpSwoop = false;
                    _isSwooping = true;
                    _swoopDurationTimer = 0.45f;
                    _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.BossRoar, 0.9f));
                }
                return;
            }

            if (_isSwooping)
            {
                _swoopDurationTimer -= dt;
                _boss.SetPosition(_boss.Position + _swoopDirection * (11.5f * dt));
                if (_swoopDurationTimer <= 0f)
                {
                    _isSwooping = false;
                    FireRadialRing(_boss.Position, 8, 4.6f, 26f);
                }
                return;
            }

            // 2. 120° Flame Breath (Cross Breath in Phase C)
            if (_isWindingUpBreath)
            {
                _breathWindupTimer -= dt;
                if (_breathWindupTimer <= 0f)
                {
                    _isWindingUpBreath = false;
                    if (phase == BossCombatPhase.PhaseC)
                    {
                        FireCrossBreath(bossPos);
                    }
                    else
                    {
                        FireFlameBreathCone(bossPos, _pendingBreathDir);
                    }
                }
                return;
            }

            _breathTimer -= scaledDt;
            if (_breathTimer <= 0f)
            {
                _breathTimer = phase == BossCombatPhase.PhaseC ? 3.5f : 4.2f;
                _isWindingUpBreath = true;
                _breathWindupTimer = 0.50f;
                Vector2 toP = new Vector2(playerPos.X - bossPos.X, playerPos.Y - bossPos.Y);
                _pendingBreathDir = toP.sqrMagnitude > 0.01f ? toP.normalized : Vector2.left;
                AttackTelegraphManagerView.Instance?.SpawnConeTelegraph(
                    new Vector2(bossPos.X, bossPos.Y), _pendingBreathDir, 8.5f, 120f, 0.50f, new Color(1.0f, 0.36f, 0.10f, 0.85f));
                return;
            }

            // 3. Magma Drop Zones (2 in Phase A/B, 4 in Phase C)
            _magmaTimer -= scaledDt;
            if (_magmaTimer <= 0f)
            {
                _magmaTimer = phase == BossCombatPhase.PhaseC ? 4.8f : 6.0f;
                SpawnMagmaZones(playerPos, phase == BossCombatPhase.PhaseC ? 4 : 2);
            }

            // 4. Phase B+: Swoop Dash + Ring Fireballs
            if (phase >= BossCombatPhase.PhaseB)
            {
                _swoopTimer -= scaledDt;
                if (_swoopTimer <= 0f)
                {
                    _swoopTimer = phase == BossCombatPhase.PhaseC ? 5.6f : 6.8f;
                    BeginSwoopWindup(bossPos, playerPos);
                    return;
                }

                _ringTimer -= scaledDt;
                if (_ringTimer <= 0f)
                {
                    _ringTimer = phase == BossCombatPhase.PhaseC ? 4.2f : 5.2f;
                    FireRadialRing(bossPos, phase == BossCombatPhase.PhaseC ? 10 : 8, 4.4f, 28f);
                }
            }
        }

        private void BeginSwoopWindup(Vector2D bossPos, Vector2D playerPos)
        {
            Vector2D diff = playerPos - bossPos;
            _swoopDirection = diff.SqrMagnitude > 0.01f ? diff.Normalized : Vector2D.Left;
            _isWindingUpSwoop = true;
            _swoopWindupTimer = 0.65f;
            AttackTelegraphManagerView.Instance?.SpawnLineTelegraph(
                new Vector2(bossPos.X, bossPos.Y),
                new Vector2(_swoopDirection.X, _swoopDirection.Y),
                9.5f, 1.4f, 0.65f, new Color(1.0f, 0.25f, 0.15f, 0.88f));
        }

        private void FireFlameBreathCone(Vector2D origin, Vector2 baseDir)
        {
            if (_enemyProj == null) return;
            float baseAngle = Mathf.Atan2(baseDir.y, baseDir.x) * Mathf.Rad2Deg;
            const int count = 7;
            const float arc = 120f;
            float step = arc / (count - 1);
            float start = baseAngle - arc * 0.5f;
            Vector2 o = new Vector2(origin.X, origin.Y);

            for (int i = 0; i < count; i++)
            {
                float rad = (start + step * i) * Mathf.Deg2Rad;
                _enemyProj.SpawnBossFlameProjectile(o, new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)), speed: 4.8f, damage: 30f);
            }
            _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.Fireball, 1.0f));
        }

        private void FireCrossBreath(Vector2D origin)
        {
            if (_enemyProj == null) return;
            Vector2 o = new Vector2(origin.X, origin.Y);
            for (int dirIdx = 0; dirIdx < 4; dirIdx++)
            {
                float baseAngle = dirIdx * 90f + 45f;
                for (int s = -1; s <= 1; s++)
                {
                    float rad = (baseAngle + s * 14f) * Mathf.Deg2Rad;
                    _enemyProj.SpawnBossFlameProjectile(o, new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)), speed: 5.2f, damage: 32f);
                }
            }
            _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.Fireball, 1.15f));
        }

        private void FireRadialRing(Vector2D origin, int count, float speed, float damage)
        {
            if (_enemyProj == null) return;
            Vector2 o = new Vector2(origin.X, origin.Y);
            float step = (Mathf.PI * 2f) / count;
            for (int i = 0; i < count; i++)
            {
                float a = step * i;
                _enemyProj.SpawnBossFlameProjectile(o, new Vector2(Mathf.Cos(a), Mathf.Sin(a)), speed, damage);
            }
        }

        private void SpawnMagmaZones(Vector2D playerPos, int count)
        {
            if (_spawner == null) return;
            for (int i = 0; i < count; i++)
            {
                float a = (Mathf.PI * 2f / count) * i + 0.4f;
                Vector2D zPos = playerPos + new Vector2D(Mathf.Cos(a) * 2.6f, Mathf.Sin(a) * 2.6f);
                _spawner.HazardZones.SpawnZone(MonsterHazardKind.MagmaEmber, zPos, radius: 2.2f, duration: 3.8f, damagePerTick: 14f);
            }
        }
    }
}

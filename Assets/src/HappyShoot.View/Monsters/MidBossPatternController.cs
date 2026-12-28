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
    /// Reusable OCP IBossVariantPatternController for Act 3 Mid-Boss (Magma Colossus)
    /// and Act 4 Mid-Boss (Void Executor). Strictly 0-GC in Tick(dt) and pauses on Groggy / Phase Breather.
    /// </summary>
    public sealed class MidBossPatternController : IBossVariantPatternController
    {
        private readonly BossVariantId _variant;
        private MonsterEntity _boss;
        private PlayerView _playerView;
        private EnemyProjectileManagerView _enemyProj;
        private MonsterSpawner _spawner;
        private EventBus _eventBus;

        private float _primaryTimer;
        private float _secondaryTimer;
        private float _specialTimer;
        private bool _isWindingUpSlam;
        private float _slamWindupTimer;
        private Vector2D _slamCenter;
        private int _pendingSlamChain;

        public BossVariantId SupportedVariant => _variant;
        public MonsterType SupportedBoss => BossEncounterCatalog.GetVariant(_variant).ChassisType;
        public bool IsActive => _boss != null && _boss.IsActive && !_boss.IsDead;

        public MidBossPatternController(BossVariantId variant)
        {
            _variant = variant;
        }

        public bool Supports(MonsterType type) => false;
        public bool SupportsVariant(BossVariantId variant) => variant == _variant && variant != BossVariantId.None;

        public void Bind(in BossPatternBindContext ctx)
        {
            Clear();
            _boss = ctx.Boss;
            _playerView = ctx.PlayerView;
            _enemyProj = ctx.EnemyProjManager;
            _spawner = ctx.DomainSpawner;
            _eventBus = ctx.EventBus;

            _primaryTimer = 1.8f;
            _secondaryTimer = 3.2f;
            _specialTimer = 5.2f;
        }

        public void Clear()
        {
            _boss = null;
            _playerView = null;
            _enemyProj = null;
            _spawner = null;
            _eventBus = null;
            _isWindingUpSlam = false;
            _pendingSlamChain = 0;
        }

        public void Tick(float dt)
        {
            if (!IsActive || dt <= 0f) return;
            if (_playerView == null || _playerView.Entity == null || _playerView.Entity.IsDead) return;

            if (_boss.IsBossGroggy || _boss.IsInPhaseBreather)
            {
                _isWindingUpSlam = false;
                _pendingSlamChain = 0;
                return;
            }

            float scaledDt = dt * _boss.BossPhaseTempoMultiplier;
            if (_variant == BossVariantId.MagmaColossus)
            {
                TickMagmaColossus(dt, scaledDt);
            }
            else if (_variant == BossVariantId.VoidExecutor)
            {
                TickVoidExecutor(dt, scaledDt);
            }
        }

        private void TickMagmaColossus(float rawDt, float scaledDt)
        {
            BossCombatPhase phase = _boss.BossPhase;
            Vector2D bossPos = _boss.Position;
            Vector2D playerPos = _playerView.Entity.Position;

            if (_isWindingUpSlam)
            {
                _slamWindupTimer -= rawDt;
                if (_slamWindupTimer <= 0f)
                {
                    _isWindingUpSlam = false;
                    BossCombatResolver.ResolveBossHazardTick(_slamCenter, 3.6f, 42f, 1.0f, _playerView.Entity);
                    FireRadial(bossPos, phase == BossCombatPhase.PhaseC ? 10 : 6, 4.6f, 32f, isFlame: true);
                    _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.MagicExplosion, 1.05f));

                    if (_pendingSlamChain > 0)
                    {
                        _pendingSlamChain--;
                        BeginColossusSlam(playerPos);
                    }
                }
                return;
            }

            _primaryTimer -= scaledDt;
            if (_primaryTimer <= 0f)
            {
                _primaryTimer = phase == BossCombatPhase.PhaseC ? 4.4f : 5.4f;
                _pendingSlamChain = phase == BossCombatPhase.PhaseC ? 2 : 0;
                BeginColossusSlam(bossPos);
                return;
            }

            _secondaryTimer -= scaledDt;
            if (_secondaryTimer <= 0f)
            {
                _secondaryTimer = 3.6f;
                FireFan(bossPos, playerPos, 5, 65f, 4.9f, 34f, isFlame: true);
            }

            if (phase >= BossCombatPhase.PhaseB)
            {
                _specialTimer -= scaledDt;
                if (_specialTimer <= 0f)
                {
                    _specialTimer = 5.6f;
                    if (_spawner != null)
                    {
                        _spawner.HazardZones.SpawnZone(MonsterHazardKind.MagmaEmber, playerPos + new Vector2D(2.0f, 0f), radius: 2.4f, duration: 4.0f, damagePerTick: 16f);
                        _spawner.HazardZones.SpawnZone(MonsterHazardKind.MagmaEmber, playerPos + new Vector2D(-2.0f, 0f), radius: 2.4f, duration: 4.0f, damagePerTick: 16f);
                    }
                }
            }
        }

        private void BeginColossusSlam(Vector2D center)
        {
            _isWindingUpSlam = true;
            _slamWindupTimer = 0.60f;
            _slamCenter = center;
            AttackTelegraphManagerView.Instance?.SpawnCircleTelegraph(
                new Vector2(center.X, center.Y), 3.6f, 0.60f, new Color(1.0f, 0.42f, 0.12f, 0.85f));
        }

        private void TickVoidExecutor(float rawDt, float scaledDt)
        {
            BossCombatPhase phase = _boss.BossPhase;
            Vector2D bossPos = _boss.Position;
            Vector2D playerPos = _playerView.Entity.Position;

            _primaryTimer -= scaledDt;
            if (_primaryTimer <= 0f)
            {
                _primaryTimer = phase == BossCombatPhase.PhaseC ? 3.8f : 4.8f;
                // Safe 2.8m buffer blink ambush + twin X-Slash
                Vector2D diff = bossPos - playerPos;
                Vector2D dir = diff.SqrMagnitude > 0.01f ? diff.Normalized : Vector2D.Right;
                Vector2D blinkPos = playerPos + new Vector2D(-dir.X * 2.8f, -dir.Y * 2.8f);
                Vector2D prevPos = _boss.Position;
                _boss.SetPosition(blinkPos);
                _eventBus?.Publish(new MonsterBlinkEvent(_boss.Id, prevPos, blinkPos, _boss.Type));
                FireFan(blinkPos, playerPos, phase == BossCombatPhase.PhaseC ? 5 : 3, 44f, 5.4f, 38f, isFlame: false);
            }

            if (phase >= BossCombatPhase.PhaseB)
            {
                _secondaryTimer -= scaledDt;
                if (_secondaryTimer <= 0f)
                {
                    _secondaryTimer = phase == BossCombatPhase.PhaseC ? 3.4f : 4.4f;
                    FireRadial(bossPos, phase == BossCombatPhase.PhaseC ? 10 : 6, 4.5f, 34f, isFlame: false);
                }

                _specialTimer -= scaledDt;
                if (_specialTimer <= 0f)
                {
                    _specialTimer = 6.2f;
                    _spawner?.HazardZones.SpawnZone(MonsterHazardKind.SummonCircle, playerPos, radius: 2.5f, duration: 3.6f, damagePerTick: 15f);
                }
            }
        }

        private void FireFan(Vector2D origin, Vector2D target, int count, float arc, float speed, float damage, bool isFlame)
        {
            if (_enemyProj == null) return;
            Vector2 dir = new Vector2(target.X - origin.X, target.Y - origin.Y);
            if (dir.sqrMagnitude < 0.001f) dir = Vector2.left;
            float baseAngle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            float step = count > 1 ? arc / (count - 1) : 0f;
            float start = baseAngle - arc * 0.5f;
            Vector2 o = new Vector2(origin.X, origin.Y);

            for (int i = 0; i < count; i++)
            {
                float rad = (start + step * i) * Mathf.Deg2Rad;
                Vector2 v = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                if (isFlame) _enemyProj.SpawnBossFlameProjectile(o, v, speed, damage);
                else _enemyProj.SpawnDarkSlashProjectile(o, v, speed, damage, isBossOrElite: true);
            }
        }

        private void FireRadial(Vector2D origin, int count, float speed, float damage, bool isFlame)
        {
            if (_enemyProj == null) return;
            Vector2 o = new Vector2(origin.X, origin.Y);
            float step = (Mathf.PI * 2f) / count;
            for (int i = 0; i < count; i++)
            {
                float a = step * i;
                Vector2 v = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                if (isFlame) _enemyProj.SpawnBossFlameProjectile(o, v, speed, damage);
                else _enemyProj.SpawnSoulOrbProjectile(o, v, speed, damage, isBossOrElite: true);
            }
        }
    }
}

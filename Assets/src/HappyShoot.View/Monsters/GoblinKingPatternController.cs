using System;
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
    /// Dedicated 3-Phase Pure C# IBossPatternController for Act 1 Boss 1 (Goblin King).
    /// Phase A (100~65%): Telegraphed Jump Slam + 3-Way Throwing Axes.
    /// Phase B (65~30%): Adds 3 delayed Golden Bombs + Goblin Escort Summon.
    /// Phase C (30~0%): 1.32x Tempo + Double Jump-Slam Frenzy + 5-Way Throwing Axes.
    /// Strictly 0-GC in Tick(dt) and pauses cleanly on Groggy / Phase Transition Breather.
    /// </summary>
    public sealed class GoblinKingPatternController : IBossPatternController
    {
        private struct PendingBomb
        {
            public bool Active;
            public Vector2D Position;
            public float Radius;
            public float Remaining;
        }

        private const int MaxPendingBombs = 4;
        private readonly PendingBomb[] _bombs = new PendingBomb[MaxPendingBombs];

        private MonsterEntity _boss;
        private PlayerView _playerView;
        private EnemyProjectileManagerView _enemyProj;
        private MonsterSpawner _spawner;
        private EventBus _eventBus;
        private Action<MonsterEntity> _onMinionSpawned;

        private float _axeTimer;
        private float _slamTimer;
        private float _bombTimer;
        private float _summonTimer;
        private bool _isWindingUpSlam;
        private float _slamWindupTimer;
        private Vector2D _pendingSlamTarget;
        private int _followUpSlamsRemaining;

        public MonsterType SupportedBoss => MonsterType.Boss;
        public bool IsActive => _boss != null && _boss.IsActive && !_boss.IsDead;
        public bool Supports(MonsterType type) => type == MonsterType.Boss;

        public void Bind(in BossPatternBindContext ctx)
        {
            Clear();
            _boss = ctx.Boss;
            _playerView = ctx.PlayerView;
            _enemyProj = ctx.EnemyProjManager;
            _spawner = ctx.DomainSpawner;
            _eventBus = ctx.EventBus;
            _onMinionSpawned = ctx.OnMinionSpawned;

            _axeTimer = 1.6f;
            _slamTimer = 3.2f;
            _bombTimer = 4.6f;
            _summonTimer = 7.5f;
        }

        public void Clear()
        {
            _boss = null;
            _playerView = null;
            _enemyProj = null;
            _spawner = null;
            _eventBus = null;
            _onMinionSpawned = null;
            _isWindingUpSlam = false;
            _followUpSlamsRemaining = 0;
            for (int i = 0; i < MaxPendingBombs; i++) _bombs[i].Active = false;
        }

        public void Tick(float dt)
        {
            if (!IsActive || dt <= 0f) return;
            if (_playerView == null || _playerView.Entity == null || _playerView.Entity.IsDead) return;

            UpdatePendingBombs(dt);

            if (_boss.IsBossGroggy || _boss.IsInPhaseBreather)
            {
                _isWindingUpSlam = false;
                _followUpSlamsRemaining = 0;
                return;
            }

            float scaledDt = dt * _boss.BossPhaseTempoMultiplier;
            BossCombatPhase phase = _boss.BossPhase;
            Vector2D bossPos = _boss.Position;
            Vector2D playerPos = _playerView.Entity.Position;

            // 1. Telegraphed Jump Slam (Double Slam in Phase C)
            if (_isWindingUpSlam)
            {
                _slamWindupTimer -= dt;
                if (_slamWindupTimer <= 0f)
                {
                    _isWindingUpSlam = false;
                    ExecuteJumpSlam();
                    if (_followUpSlamsRemaining > 0)
                    {
                        _followUpSlamsRemaining--;
                        BeginJumpSlamWindup(playerPos);
                    }
                }
                return;
            }

            _slamTimer -= scaledDt;
            if (_slamTimer <= 0f)
            {
                _slamTimer = phase == BossCombatPhase.PhaseC ? 4.4f : 5.4f;
                _followUpSlamsRemaining = phase == BossCombatPhase.PhaseC ? 1 : 0;
                BeginJumpSlamWindup(playerPos);
                return;
            }

            // 2. Throwing Axes Fan (3-way Phase A/B, 5-way Phase C)
            _axeTimer -= scaledDt;
            if (_axeTimer <= 0f)
            {
                _axeTimer = phase == BossCombatPhase.PhaseC ? 2.5f : 3.1f;
                FireAxeFan(bossPos, playerPos, phase == BossCombatPhase.PhaseC ? 5 : 3);
            }

            // 3. Phase B+: Golden Bomb Toss (3 delayed ground blasts)
            if (phase >= BossCombatPhase.PhaseB)
            {
                _bombTimer -= scaledDt;
                if (_bombTimer <= 0f)
                {
                    _bombTimer = phase == BossCombatPhase.PhaseC ? 5.2f : 6.4f;
                    TossGoldenBombs(playerPos);
                }

                // 4. Phase B+: Goblin Escort Summon
                _summonTimer -= scaledDt;
                if (_summonTimer <= 0f)
                {
                    _summonTimer = 10.5f;
                    SummonGoblinEscorts(bossPos);
                }
            }
        }

        private void BeginJumpSlamWindup(Vector2D targetPos)
        {
            _isWindingUpSlam = true;
            _slamWindupTimer = 0.65f;
            _pendingSlamTarget = targetPos;
            AttackTelegraphManagerView.Instance?.SpawnCircleTelegraph(
                new Vector2(targetPos.X, targetPos.Y), 3.4f, 0.65f, new Color(1.0f, 0.55f, 0.14f, 0.85f));
            _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.SlashAttack, 1.0f));
        }

        private void ExecuteJumpSlam()
        {
            _boss.SetPosition(_pendingSlamTarget);
            BossCombatResolver.ResolveBossHazardTick(_pendingSlamTarget, 3.4f, 34f, 1.0f, _playerView.Entity);
            _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.MagicExplosion, 0.95f));
        }

        private void FireAxeFan(Vector2D origin, Vector2D target, int count)
        {
            if (_enemyProj == null) return;
            Vector2 dir = new Vector2(target.X - origin.X, target.Y - origin.Y);
            if (dir.sqrMagnitude < 0.001f) dir = Vector2.left;
            float baseAngle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            float spread = count == 5 ? 56f : 34f;
            float step = count > 1 ? spread / (count - 1) : 0f;
            float start = baseAngle - spread * 0.5f;
            Vector2 o = new Vector2(origin.X, origin.Y);

            for (int i = 0; i < count; i++)
            {
                float rad = (start + step * i) * Mathf.Deg2Rad;
                _enemyProj.SpawnDarkSlashProjectile(o, new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)), speed: 4.5f, damage: 22f, isBossOrElite: true);
            }
            _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.SlashAttack, 0.85f));
        }

        private void TossGoldenBombs(Vector2D playerPos)
        {
            const float radius = 2.3f;
            const float fuse = 1.15f;
            for (int b = 0; b < 3; b++)
            {
                float ang = (b * 120f + 25f) * Mathf.Deg2Rad;
                Vector2D pos = playerPos + new Vector2D(Mathf.Cos(ang) * 2.4f, Mathf.Sin(ang) * 2.4f);
                ScheduleBomb(pos, radius, fuse);
                AttackTelegraphManagerView.Instance?.SpawnCircleTelegraph(
                    new Vector2(pos.X, pos.Y), radius, fuse, new Color(1.0f, 0.82f, 0.18f, 0.85f), playSound: b == 0);
            }
        }

        private void ScheduleBomb(Vector2D pos, float radius, float fuse)
        {
            for (int i = 0; i < MaxPendingBombs; i++)
            {
                if (!_bombs[i].Active)
                {
                    _bombs[i] = new PendingBomb { Active = true, Position = pos, Radius = radius, Remaining = fuse };
                    return;
                }
            }
            _bombs[0] = new PendingBomb { Active = true, Position = pos, Radius = radius, Remaining = fuse };
        }

        private void UpdatePendingBombs(float dt)
        {
            for (int i = 0; i < MaxPendingBombs; i++)
            {
                if (!_bombs[i].Active) continue;
                _bombs[i].Remaining -= dt;
                if (_bombs[i].Remaining <= 0f)
                {
                    _bombs[i].Active = false;
                    BossCombatResolver.ResolveBossHazardTick(_bombs[i].Position, _bombs[i].Radius, 30f, 1.0f, _playerView.Entity);
                    _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.Fireball, 0.8f));
                }
            }
        }

        private void SummonGoblinEscorts(Vector2D origin)
        {
            if (_spawner == null || _spawner.ActiveCount >= 1140) return;
            MonsterDefinition def = MonsterDefinition.GetDefinition(MonsterType.Slime);
            MonsterEntity m1 = _spawner.SpawnByDefinition(def, origin + new Vector2D(-2.2f, 1.2f), hpMultiplier: 1.2f);
            MonsterEntity m2 = _spawner.SpawnByDefinition(def, origin + new Vector2D(2.2f, -1.2f), hpMultiplier: 1.2f);
            _onMinionSpawned?.Invoke(m1);
            _onMinionSpawned?.Invoke(m2);
        }
    }
}

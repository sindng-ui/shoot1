using System;
using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Player;
using HappyShoot.View.Projectiles;

namespace HappyShoot.View.Monsters
{
    /// <summary>
    /// Pure C# IBossPatternController for Act 3 Boss (Volcanic Lord Ignis).
    /// Extracted from Act3VolcanoModeController so Ignis executes identically in both Act 3 and Endless Boss Rush.
    /// </summary>
    public sealed class IgnisBossPatternController : IBossPatternController
    {
        private readonly Act3VolcanoSimulation _sim;
        private MonsterEntity _boss;
        private PlayerView _playerView;
        private EnemyProjectileManagerView _enemyProjManager;
        private EventBus _eventBus;
        private Action<Vector2D, float> _onSpawnMagmaPool;
        private float _animTime;

        public MonsterType SupportedBoss => MonsterType.BossIgnisLord;
        public bool IsActive => _boss != null && _boss.IsActive && !_boss.IsDead;

        public IgnisBossPatternController(Act3VolcanoSimulation sharedSimulation = null)
        {
            _sim = sharedSimulation ?? new Act3VolcanoSimulation();
        }

        public bool Supports(MonsterType type) => type == MonsterType.BossIgnisLord;

        public void Bind(in BossPatternBindContext ctx)
        {
            _boss = ctx.Boss;
            _playerView = ctx.PlayerView;
            _enemyProjManager = ctx.EnemyProjManager;
            _eventBus = ctx.EventBus;
            _onSpawnMagmaPool = ctx.OnSpawnMagmaPool;
            _animTime = 0f;
            _sim.ResetBossPatternState();
        }

        public void Tick(float dt)
        {
            if (!IsActive || dt <= 0f) return;

            _animTime += dt;
            var cmd = _sim.UpdateBossPattern(_boss, dt);
            if (cmd.JustEnraged)
            {
                _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.BossRoar, 1.25f));
                _eventBus?.Publish(new BattleBannerEvent(
                    "이그니스 2페이즈: 화산 격노!", "체력 65% 이하 — 화염 링과 용암 분출이 강화됩니다!", "warning", 2.4f, colorTheme: 1));
            }
            if (cmd.JustEnteredPhaseC)
            {
                _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.BossRoar, 1.40f));
                _eventBus?.Publish(new BattleBannerEvent(
                    "이그니스 3페이즈: 초열 붕괴!", "체력 30% 이하 — 광폭 화염 폭풍이 몰아칩니다!", "fire", 2.6f, colorTheme: 1));
            }

            if (cmd.FireEightWayMagma)
            {
                FireRadialFlame(_boss.Position, cmd.IsPhaseC ? 10 : 8, 5.2f, 38f);
            }

            if (cmd.DropTripleLava)
            {
                if (_onSpawnMagmaPool != null && _playerView != null && _playerView.Entity != null)
                {
                    Vector2D playerPos = _playerView.Entity.Position;
                    int lavaCount = cmd.IsPhaseC ? 4 : 3;
                    for (int i = 0; i < lavaCount; i++)
                    {
                        _onSpawnMagmaPool(
                            playerPos + new Vector2D(UnityEngine.Random.Range(-3.5f, 3.5f), UnityEngine.Random.Range(-3.5f, 3.5f)),
                            2.8f);
                    }
                }
                else
                {
                    // Endless Boss Rush fallback when Act 3 magma pool field isn't active: blazing magma salvo
                    FireRadialFlame(_boss.Position, cmd.IsPhaseC ? 8 : 6, 4.6f, 34f);
                }
            }

            if (cmd.PulseFlameRing)
            {
                FireRadialFlame(_boss.Position, cmd.IsPhaseC ? 14 : 12, 6.0f, 42f);
            }
        }

        public void Clear()
        {
            _boss = null;
            _onSpawnMagmaPool = null;
            _animTime = 0f;
            _sim.ResetBossPatternState();
        }

        private void FireRadialFlame(Vector2D origin, int count, float speed, float damage)
        {
            if (_enemyProjManager == null) return;
            Vector2 o = new Vector2(origin.X, origin.Y);
            float step = (Mathf.PI * 2f) / count;
            float offset = _animTime * 0.8f;
            for (int i = 0; i < count; i++)
            {
                float a = offset + step * i;
                _enemyProjManager.SpawnBossFlameProjectile(o, new Vector2(Mathf.Cos(a), Mathf.Sin(a)), speed, damage);
            }
        }
    }
}

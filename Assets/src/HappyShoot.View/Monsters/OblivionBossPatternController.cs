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
    /// Pure C# IBossPatternController for Act 4 Final True Boss (Void Emperor Oblivion).
    /// Extracted from Act4VoidCitadelModeController so Oblivion's 2-phase patterns and Safe-Ring Collapse
    /// run identically in both Act 4 and Endless Boss Rush.
    /// </summary>
    public sealed class OblivionBossPatternController : IBossPatternController
    {
        private readonly Act4VoidSimulation _sim;
        private MonsterEntity _boss;
        private PlayerView _playerView;
        private EnemyProjectileManagerView _enemyProjManager;
        private EventBus _eventBus;
        private float _pendingCollapseTimer;
        private Vector2D _pendingCollapseCenter;
        private bool _pendingCollapseSafeInside;
        private float _animTime;

        public MonsterType SupportedBoss => MonsterType.BossOblivionEmperor;
        public bool IsActive => (_boss != null && _boss.IsActive && !_boss.IsDead) || _pendingCollapseTimer > 0f;

        public OblivionBossPatternController(Act4VoidSimulation sharedSimulation = null)
        {
            _sim = sharedSimulation ?? new Act4VoidSimulation();
        }

        public bool Supports(MonsterType type) => type == MonsterType.BossOblivionEmperor;

        public void Bind(in BossPatternBindContext ctx)
        {
            _boss = ctx.Boss;
            _playerView = ctx.PlayerView;
            _enemyProjManager = ctx.EnemyProjManager;
            _eventBus = ctx.EventBus;
            _pendingCollapseTimer = 0f;
            _animTime = 0f;
            _sim.ResetBossPatternState();
        }

        public void Tick(float dt)
        {
            if (dt <= 0f) return;

            _animTime += dt;

            if (_boss != null && _boss.IsActive && !_boss.IsDead)
            {
                var cmd = _sim.UpdateBossPattern(_boss, dt);
                if (cmd.EnteredPhase2)
                {
                    _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.SupernovaBlast, 1.15f));
                    _eventBus?.Publish(new BattleBannerEvent(
                        "오블리비온 2페이즈: 차원 붕괴!", "안전지대 링을 확인하며 리더 스위칭으로 돌파하세요!", "warning", 2.6f, colorTheme: 2));
                }
                if (cmd.JustEnteredPhaseC)
                {
                    _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.SupernovaBlast, 1.35f));
                    _eventBus?.Publish(new BattleBannerEvent(
                        "오블리비온 3페이즈: 절대 공허!", "체력 30% 이하 — 최종 공허 붕괴를 돌파하세요!", "portal", 2.8f, colorTheme: 2));
                }

                if (cmd.FireCrossLasers)
                {
                    FireRadialVoid(_boss.Position, cmd.IsPhaseC ? 16 : 8, 6.4f, 44f);
                }
                if (cmd.FireSpiralBarrage)
                {
                    FireRadialVoid(_boss.Position, cmd.IsPhaseC ? 16 : 12, 5.0f, 36f);
                }
                if (cmd.PulseSafeRingCollapse)
                {
                    _pendingCollapseCenter = _boss.Position;
                    _pendingCollapseSafeInside = cmd.SafeInsideRing;
                    _pendingCollapseTimer = 1.5f;
                    AttackTelegraphManagerView.Instance?.SpawnCircleTelegraph(
                        new Vector2(_pendingCollapseCenter.X, _pendingCollapseCenter.Y), 6.0f, 1.5f,
                        cmd.SafeInsideRing ? new Color(0.25f, 0.95f, 0.65f, 0.85f) : new Color(0.75f, 0.22f, 1.0f, 0.85f));
                }
            }

            if (_pendingCollapseTimer > 0f)
            {
                _pendingCollapseTimer -= dt;
                if (_pendingCollapseTimer <= 0f)
                {
                    if (_playerView != null && _playerView.Entity != null)
                    {
                        Act4VoidSimulation.ResolveSafeRingCollapse(
                            _pendingCollapseCenter, 6.0f, _pendingCollapseSafeInside, _playerView.Entity, 55f);
                    }
                    _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.SupernovaBlast, 0.95f));
                }
            }
        }

        public void Clear()
        {
            _boss = null;
            _pendingCollapseTimer = 0f;
            _animTime = 0f;
            _sim.ResetBossPatternState();
        }

        private void FireRadialVoid(Vector2D origin, int count, float speed, float damage)
        {
            if (_enemyProjManager == null) return;
            Vector2 o = new Vector2(origin.X, origin.Y);
            float step = (Mathf.PI * 2f) / count;
            float offset = _animTime * 0.8f;
            for (int i = 0; i < count; i++)
            {
                float a = offset + step * i;
                _enemyProjManager.SpawnSoulOrbProjectile(o, new Vector2(Mathf.Cos(a), Mathf.Sin(a)), speed, damage);
            }
        }
    }
}

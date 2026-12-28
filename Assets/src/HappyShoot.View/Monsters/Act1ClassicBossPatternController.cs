using HappyShoot.Domain.Entities;
using HappyShoot.View.Projectiles;

namespace HappyShoot.View.Monsters
{
    /// <summary>
    /// IBossPatternController adapter unifying BossLaserBeamManagerView and BossHazardZoneManagerView
    /// for Act 1 Bosses (Goblin King, Dragon Fiend, Arch-Lich Malakar) and Endless Boss Rush.
    /// Drives both managers externally via Tick(dt) to guarantee deterministic execution with zero double-ticking.
    /// </summary>
    public sealed class Act1ClassicBossPatternController : IBossPatternController
    {
        private readonly BossLaserBeamManagerView _laserManager;
        private readonly BossHazardZoneManagerView _hazardManager;
        private readonly bool _includeClassicBoss1And2;
        private MonsterEntity _boss;

        public MonsterType SupportedBoss => MonsterType.Boss;
        public bool IsActive => _boss != null && _boss.IsActive && !_boss.IsDead;

        public Act1ClassicBossPatternController(
            BossLaserBeamManagerView laserManager,
            BossHazardZoneManagerView hazardManager,
            bool includeClassicBoss1And2 = true)
        {
            _laserManager = laserManager;
            _hazardManager = hazardManager;
            _includeClassicBoss1And2 = includeClassicBoss1And2;
            if (_laserManager != null) _laserManager.DrivenExternally = true;
            if (_hazardManager != null) _hazardManager.DrivenExternally = true;
        }

        public bool Supports(MonsterType type)
        {
            if (type == MonsterType.Boss3) return true;
            return _includeClassicBoss1And2 && (type == MonsterType.Boss || type == MonsterType.Boss2);
        }

        public void Bind(in BossPatternBindContext ctx)
        {
            _boss = ctx.Boss;
            if (_laserManager != null)
            {
                _laserManager.DrivenExternally = true;
                _laserManager.SetActiveBoss(_boss);
            }
            if (_hazardManager != null)
            {
                _hazardManager.DrivenExternally = true;
                _hazardManager.SetActiveBoss(_boss);
            }
        }

        public void Tick(float dt)
        {
            if (!IsActive || dt <= 0f) return;
            if (_boss.IsBossGroggy || _boss.IsInPhaseBreather) return;
            _laserManager?.TickExternal(dt);
            _hazardManager?.TickExternal(dt);
        }

        public void Clear()
        {
            _boss = null;
            _laserManager?.ClearBoss();
            _hazardManager?.ClearBoss();
        }
    }
}

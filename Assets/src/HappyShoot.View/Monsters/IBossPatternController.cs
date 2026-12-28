using System;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Player;
using HappyShoot.View.Projectiles;

namespace HappyShoot.View.Monsters
{
    /// <summary>
    /// Zero-GC value context passed by ref ('in') when binding a boss entity to an IBossPatternController.
    /// </summary>
    public readonly struct BossPatternBindContext
    {
        public readonly MonsterEntity Boss;
        public readonly PlayerView PlayerView;
        public readonly EnemyProjectileManagerView EnemyProjManager;
        public readonly MonsterSpawner DomainSpawner;
        public readonly ArcaneCoreEntity CoreEntity;
        public readonly EventBus EventBus;
        public readonly Action<MonsterEntity> OnMinionSpawned;
        public readonly Action<Vector2D, float> OnSpawnMagmaPool;

        public BossPatternBindContext(
            MonsterEntity boss,
            PlayerView playerView,
            EnemyProjectileManagerView enemyProjManager = null,
            MonsterSpawner domainSpawner = null,
            ArcaneCoreEntity coreEntity = null,
            EventBus eventBus = null,
            Action<MonsterEntity> onMinionSpawned = null,
            Action<Vector2D, float> onSpawnMagmaPool = null)
        {
            Boss = boss;
            PlayerView = playerView;
            EnemyProjManager = enemyProjManager;
            DomainSpawner = domainSpawner;
            CoreEntity = coreEntity;
            EventBus = eventBus;
            OnMinionSpawned = onMinionSpawned;
            OnSpawnMagmaPool = onSpawnMagmaPool;
        }
    }

    /// <summary>
    /// Unified plug-in contract for all boss pattern controllers (Act 1~4 &amp; Endless Boss Rush).
    /// Driven deterministically by BossPatternDispatcher.Tick(dt) with zero global singletons.
    /// </summary>
    public interface IBossPatternController
    {
        MonsterType SupportedBoss { get; }
        bool IsActive { get; }
        bool Supports(MonsterType type);
        void Bind(in BossPatternBindContext ctx);
        void Tick(float dt);
        void Clear();
    }

    /// <summary>
    /// ISP extension for named Mid-Boss / Variant Boss controllers (e.g. Magma Colossus, Void Executor)
    /// dispatched by BossVariantId without altering the 29-species MonsterType table.
    /// </summary>
    public interface IBossVariantPatternController : IBossPatternController
    {
        BossVariantId SupportedVariant { get; }
        bool SupportsVariant(BossVariantId variant);
    }
}

using System;
using System.Collections.Generic;
using NUnit.Framework;
using HappyShoot.Domain.Common;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Leveling;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Skills.Effects;
using HappyShoot.Domain.Skills.Targeters;
using HappyShoot.Domain.Skills.Triggers;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Tests
{
    [TestFixture]
    public class Phase4SpatialAndSessionTests
    {
        private static MonsterEntity CreateMonster(int id, Vector2D pos, float hp = 100f)
        {
            var m = new MonsterEntity();
            m.Initialize(id, "Slime", hp, 2f, 10f, 5, 5, pos);
            return m;
        }

        [Test]
        public void AppVersion_UpdatedToV080()
        {
            var ver = Version.Parse(AppVersion.Current.TrimStart('v'));
            Assert.That(ver, Is.GreaterThanOrEqualTo(new Version(0, 8, 0)));
            Assert.That(AppVersion.VersionText, Does.Contain(AppVersion.Current));
        }

        [Test]
        public void SpatialGrid2D_UnregisterPrunesEmptyCellsImmediately_AndPoolsBuckets()
        {
            var grid = new SpatialGrid2D<MonsterEntity>(cellSize: 2.0f);
            var m = CreateMonster(1, new Vector2D(3f, 5f));

            grid.Register(m);
            Assert.That(grid.OccupiedCellCount, Is.EqualTo(1));
            Assert.That(grid.PooledBucketCount, Is.EqualTo(0));

            grid.Unregister(m);
            Assert.That(grid.OccupiedCellCount, Is.EqualTo(0));
            Assert.That(grid.PooledBucketCount, Is.EqualTo(1));
        }

        [Test]
        public void SpatialGrid2D_UpdatePositionAcrossCells_ReusesPooledBuckets_ZeroLeak()
        {
            var grid = new SpatialGrid2D<MonsterEntity>(cellSize: 2.0f);
            var m = CreateMonster(1, new Vector2D(0f, 0f));
            grid.Register(m);

            for (int step = 1; step <= 250; step++)
            {
                m.SetPosition(new Vector2D(step * 4.0f, step * 2.0f));
                grid.UpdatePosition(m);
            }

            Assert.That(grid.OccupiedCellCount, Is.EqualTo(1));
            Assert.That(grid.PooledBucketCount, Is.EqualTo(0)); // Immediately reused bucket on every cell transition!

            var results = new List<MonsterEntity>(8);
            int found = grid.QueryRadiusNonAlloc(m.Position, 1.0f, results);
            Assert.That(found, Is.EqualTo(1));
            Assert.That(results[0].Id, Is.EqualTo(1));

            grid.Unregister(m);
            Assert.That(grid.OccupiedCellCount, Is.EqualTo(0));
            Assert.That(grid.PooledBucketCount, Is.EqualTo(1));
        }

        [Test]
        public void SpatialGrid2D_SwapBackRemoval_PreservesRemainingCellOccupants()
        {
            var grid = new SpatialGrid2D<MonsterEntity>(cellSize: 4.0f);
            var m1 = CreateMonster(1, new Vector2D(0.5f, 0.5f));
            var m2 = CreateMonster(2, new Vector2D(1.0f, 0.5f));
            var m3 = CreateMonster(3, new Vector2D(1.5f, 0.5f));

            grid.Register(m1);
            grid.Register(m2);
            grid.Register(m3);
            Assert.That(grid.OccupiedCellCount, Is.EqualTo(1));

            // Remove middle element (swap-back with m3)
            grid.Unregister(m2);
            Assert.That(grid.OccupiedCellCount, Is.EqualTo(1));

            var buf = new List<MonsterEntity>(8);
            int found = grid.QueryRadiusNonAlloc(new Vector2D(1f, 0.5f), 3.0f, buf);
            Assert.That(found, Is.EqualTo(2));
            Assert.That(buf, Has.Exactly(1).Matches<MonsterEntity>(x => x.Id == 1));
            Assert.That(buf, Has.Exactly(1).Matches<MonsterEntity>(x => x.Id == 3));
        }

        [Test]
        public void SpatialGrid2D_RegisterIsIdempotent_DoesNotDuplicateEntity()
        {
            var grid = new SpatialGrid2D<MonsterEntity>(cellSize: 2.0f);
            var m = CreateMonster(7, new Vector2D(2f, 2f));

            grid.Register(m);
            grid.Register(m);

            var buf = new List<MonsterEntity>(8);
            int found = grid.QueryRadiusNonAlloc(new Vector2D(2f, 2f), 2.0f, buf);
            Assert.That(found, Is.EqualTo(1));
        }

        [Test]
        public void SpatialGrid2D_Clear_RecyclesAllOccupiedBucketsToPool()
        {
            var grid = new SpatialGrid2D<MonsterEntity>(cellSize: 2.0f);
            for (int i = 0; i < 20; i++)
            {
                grid.Register(CreateMonster(i + 1, new Vector2D(i * 10f, 0f)));
            }

            Assert.That(grid.OccupiedCellCount, Is.EqualTo(20));
            grid.Clear();

            Assert.That(grid.OccupiedCellCount, Is.EqualTo(0));
            Assert.That(grid.PooledBucketCount, Is.EqualTo(20));
            Assert.That(grid.PruneEmptyCells(), Is.EqualTo(0));
        }

        [Test]
        public void GameSessionEntity_ActModeStateMachine_TransitionsAndPublishesEvents()
        {
            var bus = new EventBus();
            var session = new GameSessionEntity(bus);
            var modeEvents = new List<GameModeChangedEvent>();
            bus.Subscribe<GameModeChangedEvent>(e => modeEvents.Add(e));

            session.StartGame(GameAct.Act1, GamePlayMode.TopDownSurvival);
            Assert.That(session.CurrentAct, Is.EqualTo(GameAct.Act1));
            Assert.That(session.CurrentMode, Is.EqualTo(GamePlayMode.TopDownSurvival));
            Assert.That(session.AllowPartySwitching, Is.True);
            Assert.That(session.AllowStandardSpawning, Is.True);

            session.EnterSideScrollMode();
            Assert.That(session.IsSideScrollMode, Is.True);
            Assert.That(session.AllowPartySwitching, Is.False);
            Assert.That(session.AllowStandardSpawning, Is.False);

            session.ExitSideScrollMode();
            Assert.That(session.CurrentMode, Is.EqualTo(GamePlayMode.TopDownSurvival));
            Assert.That(session.AllowPartySwitching, Is.True);

            session.StartBastionDefense();
            Assert.That(session.CurrentAct, Is.EqualTo(GameAct.Act2));
            Assert.That(session.IsBastionDefense, Is.True);
            Assert.That(session.AllowPartySwitching, Is.True);
            Assert.That(session.AllowStandardSpawning, Is.False);

            session.StartCarriageEscape();
            Assert.That(session.CurrentAct, Is.EqualTo(GameAct.Act2));
            Assert.That(session.IsCarriageEscape, Is.True);
            Assert.That(session.AllowPartySwitching, Is.False);

            session.EnterSandboxMode();
            Assert.That(session.IsSandboxMode, Is.True);
            Assert.That(session.AllowStandardSpawning, Is.False);

            Assert.That(modeEvents.Count, Is.EqualTo(6));
            Assert.That(modeEvents[3].PreviousAct, Is.EqualTo(GameAct.Act1));
            Assert.That(modeEvents[3].NewAct, Is.EqualTo(GameAct.Act2));
        }

        [Test]
        public void GameSessionEntity_ResetSession_RestoresDefaultActAndMode()
        {
            var bus = new EventBus();
            var session = new GameSessionEntity(bus);
            session.StartBastionDefense();
            session.AddGold(100);
            session.Update(65f);

            session.ResetSession();

            Assert.That(session.CurrentState, Is.EqualTo(GameState.Playing));
            Assert.That(session.CurrentAct, Is.EqualTo(GameAct.Act1));
            Assert.That(session.CurrentMode, Is.EqualTo(GamePlayMode.TopDownSurvival));
            Assert.That(session.GoldEarned, Is.EqualTo(0));
            Assert.That(session.GetFormattedTime(), Is.EqualTo("00:00"));
        }

        [Test]
        public void GameSessionEntity_GetFormattedTime_CachesReferenceWithinSameSecond()
        {
            var bus = new EventBus();
            var session = new GameSessionEntity(bus);
            session.StartGame();

            session.Update(62.1f);
            string first = session.GetFormattedTime();
            session.Update(0.4f); // 62.5s (still 01:02)
            string second = session.GetFormattedTime();

            Assert.That(first, Is.EqualTo("01:02"));
            Assert.That(ReferenceEquals(first, second), Is.True);

            session.Update(0.6f); // 63.1s (now 01:03)
            string third = session.GetFormattedTime();
            Assert.That(third, Is.EqualTo("01:03"));
            Assert.That(ReferenceEquals(first, third), Is.False);
        }

        [Test]
        public void PlayerEntity_AndSkillRewardManager_PublishPlayerLoadoutChangedEvent()
        {
            var bus = new EventBus();
            int loadoutEvents = 0;
            bus.Subscribe<PlayerLoadoutChangedEvent>(_ => loadoutEvents++);

            var player = PlayerClassFactory.CreatePlayer(1, CharacterClassType.Wizard, Vector2D.Zero, bus, "fireball");
            int afterCreate = loadoutEvents;
            Assert.That(afterCreate, Is.GreaterThanOrEqualTo(1));

            var rewardMgr = new SkillRewardManager();
            rewardMgr.RegisterPassive("passive_fang", "Fang", "+15%", 5, (p, lv) => { });
            var rewards = rewardMgr.RollRewards(player, 3);
            Assert.That(rewards.Count, Is.GreaterThan(0));

            rewardMgr.ApplyReward(player, rewards[0]);
            Assert.That(loadoutEvents, Is.GreaterThan(afterCreate));

            int beforeRemove = loadoutEvents;
            player.RemoveSkill("fireball");
            Assert.That(loadoutEvents, Is.GreaterThan(beforeRemove));
        }

        [Test]
        public void SpatialGrid2D_PoolCap_BoundsBucketCacheUnderMassiveChurn()
        {
            var grid = new SpatialGrid2D<MonsterEntity>(cellSize: 1.0f);
            for (int i = 0; i < 600; i++)
            {
                grid.Register(CreateMonster(i + 1, new Vector2D(i * 5f, 0f)));
            }
            Assert.That(grid.OccupiedCellCount, Is.EqualTo(600));

            grid.Clear();
            Assert.That(grid.OccupiedCellCount, Is.EqualTo(0));
            Assert.That(grid.PooledBucketCount, Is.LessThanOrEqualTo(512));
        }

        [Test]
        public void SpatialGrid2D_QueryRadiusNonAlloc_RespectsExactRadiusBoundary()
        {
            var grid = new SpatialGrid2D<MonsterEntity>(cellSize: 2.0f);
            var inside = CreateMonster(1, new Vector2D(2.9f, 0f));
            var outside = CreateMonster(2, new Vector2D(5.0f, 0f));
            grid.Register(inside);
            grid.Register(outside);

            var buf = new List<MonsterEntity>(8);
            int count = grid.QueryRadiusNonAlloc(Vector2D.Zero, 3.0f, buf);
            Assert.That(count, Is.EqualTo(1));
            Assert.That(buf[0].Id, Is.EqualTo(1));
        }

        [Test]
        public void GameSessionEntity_SetSameMode_DoesNotPublishDuplicateEvent()
        {
            var bus = new EventBus();
            var session = new GameSessionEntity(bus);
            int count = 0;
            bus.Subscribe<GameModeChangedEvent>(_ => count++);

            session.SetMode(GameAct.Act2, GamePlayMode.BastionDefense);
            session.SetMode(GameAct.Act2, GamePlayMode.BastionDefense);

            Assert.That(count, Is.EqualTo(1));
        }
    }
}

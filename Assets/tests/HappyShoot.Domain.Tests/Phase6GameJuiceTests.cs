using System.Collections.Generic;
using NUnit.Framework;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Common;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Forge;
using HappyShoot.Domain.Settings;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Spatial;
using HappyShoot.Domain.UI;

namespace HappyShoot.Domain.Tests
{
    [TestFixture]
    public class Phase6GameJuiceTests
    {
        private sealed class MemorySettingsStorage : ISettingsStorage
        {
            private readonly Dictionary<string, int> _ints = new Dictionary<string, int>();
            private readonly Dictionary<string, float> _floats = new Dictionary<string, float>();

            public int GetInt(string key, int defaultValue) => _ints.TryGetValue(key, out int v) ? v : defaultValue;
            public void SetInt(string key, int value) => _ints[key] = value;
            public float GetFloat(string key, float defaultValue) => _floats.TryGetValue(key, out float v) ? v : defaultValue;
            public void SetFloat(string key, float value) => _floats[key] = value;
            public void Save() { }
        }

        [SetUp]
        public void SetUp()
        {
            GameJuiceRuntime.ResetToDefault();
            GameSettings.InitializeStorage(new MemorySettingsStorage());
        }

        [TearDown]
        public void TearDown()
        {
            GameJuiceRuntime.ResetToDefault();
            GameSettings.InitializeStorage(new MemorySettingsStorage());
        }

        [Test]
        public void AppVersion_UpdatedToV095()
        {
            var ver = System.Version.Parse(AppVersion.Current.TrimStart('v'));
            Assert.That(ver, Is.GreaterThanOrEqualTo(new System.Version(0, 9, 5)));
            Assert.That(AppVersion.VersionText, Does.Contain(AppVersion.Current));
        }

        [Test]
        public void GameJuiceConfig_ApplyPresets_SetsExpectedValues()
        {
            var cfg = new GameJuiceConfigData();

            cfg.ApplyPreset(GameJuicePreset.Off);
            Assert.That(cfg.EnableHitStop, Is.False);
            Assert.That(cfg.EnableKnockback, Is.False);
            Assert.That(cfg.EnableShockwave, Is.False);
            Assert.That(cfg.KnockbackMultiplier, Is.EqualTo(0f));

            cfg.ApplyPreset(GameJuicePreset.Subtle);
            Assert.That(cfg.EnableKnockback, Is.True);
            Assert.That(cfg.HeavyShakeOnly, Is.True);
            Assert.That(cfg.ShakeIntensityMultiplier, Is.LessThan(1.0f));

            cfg.ApplyPreset(GameJuicePreset.Overdrive);
            Assert.That(cfg.HeavyShakeOnly, Is.False);
            Assert.That(cfg.KnockbackMultiplier, Is.GreaterThan(1.5f));
            Assert.That(cfg.ShockwaveStrength, Is.GreaterThan(1.5f));
            Assert.That(cfg.FinisherSlowMoScale, Is.LessThan(0.20f));

            cfg.ApplyPreset(GameJuicePreset.Standard);
            Assert.That(cfg.HeavyShakeOnly, Is.True);
            Assert.That(cfg.KnockbackMultiplier, Is.EqualTo(1.0f));
            Assert.That(cfg.ShockwaveStrength, Is.EqualTo(1.0f));
        }

        [Test]
        public void HitWeightClassifier_ClassifiesDotLightMediumHeavyUltimateAndCritUpgrade()
        {
            var dot = HitWeightClassifier.Classify("fireball", DamageType.BurnDot, false);
            Assert.That(dot.Tier, Is.EqualTo(HitWeightTier.Dot));
            Assert.That(dot.KnockbackImpulse, Is.EqualTo(0f));

            var light = HitWeightClassifier.Classify("bow", DamageType.Arrow, false);
            Assert.That(light.Tier, Is.EqualTo(HitWeightTier.Light));
            Assert.That(light.KnockbackImpulse, Is.GreaterThan(0f));

            var med = HitWeightClassifier.Classify("slash", DamageType.Default, false);
            Assert.That(med.Tier, Is.EqualTo(HitWeightTier.Medium));

            var heavy = HitWeightClassifier.Classify("earthshaker", DamageType.Default, false);
            Assert.That(heavy.Tier, Is.EqualTo(HitWeightTier.Heavy));

            var heavyCrit = HitWeightClassifier.Classify("earthshaker", DamageType.Default, true);
            Assert.That(heavyCrit.Tier, Is.EqualTo(HitWeightTier.Ultimate));
            Assert.That(heavyCrit.KnockbackImpulse, Is.GreaterThan(heavy.KnockbackImpulse));
            Assert.That(heavyCrit.PoiseDamage, Is.GreaterThan(heavy.PoiseDamage));
        }

        [Test]
        public void MonsterEntity_ApplyHitImpact_AppliesDampedKnockbackAndStopsCleanly()
        {
            var monster = new MonsterEntity();
            monster.Initialize(1, "Slime", 100f, 0f, 5f, 1, 1, new Vector2D(2f, 0f), null, MonsterType.Slime);

            monster.ApplyHitImpact(new Vector2D(1f, 0f), impulse: 8f, poiseDamage: 20f, carryDamage: 30f, isCritical: false, isGuardBlocked: false);
            Assert.That(monster.KnockbackVelocity.X, Is.GreaterThan(5f));
            Assert.That(monster.IsHitstunned, Is.True);

            monster.UpdateAI(new Vector2D(0f, 0f), 0.10f);
            Assert.That(monster.Position.X, Is.GreaterThan(2.2f));

            // After 0.6s total damping, velocity settles cleanly to zero
            for (int i = 0; i < 6; i++) monster.UpdateAI(new Vector2D(0f, 0f), 0.10f);
            Assert.That(monster.KnockbackVelocity.SqrMagnitude, Is.EqualTo(0f));
        }

        [Test]
        public void MonsterEntity_SideScrollMode_KnockbackOnlyAffectsXAxis()
        {
            var monster = new MonsterEntity();
            monster.Initialize(2, "Slime", 100f, 0f, 5f, 1, 1, new Vector2D(5f, -1.8f), null, MonsterType.Slime);
            monster.IsSideScrollMode = true;
            monster.SideScrollBaseY = -1.8f;

            monster.ApplyHitImpact(new Vector2D(1f, 1f), impulse: 9f, poiseDamage: 20f, carryDamage: 0f, isCritical: false, isGuardBlocked: false);
            monster.UpdateAI(new Vector2D(0f, 0f), 0.08f);

            Assert.That(monster.Position.X, Is.GreaterThan(5.0f));
            Assert.That(monster.Position.Y, Is.EqualTo(-1.8f).Within(1e-4f));
        }

        [Test]
        public void MonsterEntity_WeightResistance_BossResistsKnockbackMuchMoreThanSlime()
        {
            var slime = new MonsterEntity();
            slime.Initialize(3, "Slime", 100f, 2f, 5f, 1, 1, Vector2D.Zero, null, MonsterType.Slime);

            var boss = new MonsterEntity();
            boss.Initialize(4, "Goblin King", 2000f, 2f, 20f, 50, 100, Vector2D.Zero, null, MonsterType.Boss);

            slime.ApplyHitImpact(Vector2D.Right, 8f, 20f, 0f, false, false);
            boss.ApplyHitImpact(Vector2D.Right, 8f, 20f, 0f, false, false);

            Assert.That(slime.KnockbackVelocity.X, Is.GreaterThan(boss.KnockbackVelocity.X * 10f));
        }

        [Test]
        public void MonsterEntity_Poise_HeavyMonsterAbsorbsLightHitsThenBreaksOnThreshold()
        {
            var golem = new MonsterEntity();
            golem.Initialize(5, "Golem", 500f, 1.2f, 20f, 5, 5, Vector2D.Zero, null, MonsterType.Golem);
            Assert.That(golem.MaxPoise, Is.GreaterThan(0f));

            bool broken1 = golem.ApplyHitImpact(Vector2D.Right, 5f, poiseDamage: 20f, 0f, false, false);
            Assert.That(broken1, Is.False);
            Assert.That(golem.CurrentPoise, Is.GreaterThan(0f));
            float heldSpeed = golem.KnockbackVelocity.X;

            bool broken2 = golem.ApplyHitImpact(Vector2D.Right, 5f, poiseDamage: 65f, 0f, true, false);
            Assert.That(broken2, Is.True);
            Assert.That(golem.CurrentPoise, Is.EqualTo(0f));
            Assert.That(golem.IsPoiseBroken, Is.True);
            Assert.That(golem.KnockbackVelocity.X, Is.GreaterThan(heldSpeed * 2f));
        }

        [Test]
        public void MonsterEntity_Poise_RegeneratesAfterDelay()
        {
            var golem = new MonsterEntity();
            golem.Initialize(6, "Golem", 500f, 1.2f, 20f, 5, 5, Vector2D.Zero, null, MonsterType.Golem);

            golem.ApplyHitImpact(Vector2D.Right, 6f, poiseDamage: 100f, 0f, true, false);
            Assert.That(golem.CurrentPoise, Is.EqualTo(0f));

            // Advance past 3.0s poise regeneration delay
            golem.UpdateAI(new Vector2D(10f, 0f), 3.2f);
            Assert.That(golem.CurrentPoise, Is.EqualTo(golem.MaxPoise));
            Assert.That(golem.IsPoiseBroken, Is.False);
        }

        [Test]
        public void MonsterEntity_ShieldBlock_ReducesKnockbackAndSetsWasBlockedFlag()
        {
            var bus = new EventBus();
            MonsterDamagedEvent? captured = null;
            bus.Subscribe<MonsterDamagedEvent>(e => captured = e);

            var phalanx = new MonsterEntity();
            phalanx.Initialize(7, "Ironclad Phalanx", 1000f, 1.5f, 20f, 10, 10, Vector2D.Zero, bus, MonsterType.IroncladPhalanx);
            // FacingDirection defaults to Right (+X), source at (+2, 0) hits the frontal shield
            phalanx.TakeDamageWithImpact(100f, false, DamageType.Arrow, new Vector2D(2f, 0f), HitWeightTier.Light, 6f, 20f, 100f);

            Assert.That(captured.HasValue, Is.True);
            Assert.That(captured.Value.WasBlockedByShield, Is.True);
            Assert.That(captured.Value.Damage, Is.EqualTo(15f).Within(0.01f));
        }

        [Test]
        public void MonsterSpawner_KnockbackBowling_DamagesAndPushesCollidedNeighbor()
        {
            var bus = new EventBus();
            var grid = new SpatialGrid2D<MonsterEntity>(2.0f);
            var spawner = new MonsterSpawner(grid, bus, initialPoolSize: 8);

            var front = spawner.SpawnMonster("Slime", 100f, 0f, 5f, 1, 1, new Vector2D(1.0f, 0f), MonsterType.Slime);
            var back = spawner.SpawnMonster("Slime", 100f, 0f, 5f, 1, 1, new Vector2D(1.6f, 0f), MonsterType.Slime);

            front.TakeDamageWithImpact(40f, true, DamageType.Default, Vector2D.Zero, HitWeightTier.Heavy, 11f, 40f, 40f);
            spawner.Update(new Vector2D(-10f, 0f), 0.05f);

            Assert.That(back.CurrentHealth, Is.LessThan(100f));
            Assert.That(back.KnockbackVelocity.X, Is.GreaterThan(0f));
        }

        [Test]
        public void MonsterSpawner_KnockbackBowling_RespectsCooldownAndFrameBudget()
        {
            var grid = new SpatialGrid2D<MonsterEntity>(2.0f);
            var spawner = new MonsterSpawner(grid, null, initialPoolSize: 8);

            var a = spawner.SpawnMonster("Slime", 200f, 0f, 5f, 1, 1, new Vector2D(1.0f, 0f), MonsterType.Slime);
            var b = spawner.SpawnMonster("Slime", 200f, 0f, 5f, 1, 1, new Vector2D(1.4f, 0f), MonsterType.Slime);

            a.ApplyHitImpact(Vector2D.Right, 12f, 20f, carryDamage: 40f, isCritical: true, isGuardBlocked: false);
            int zeroBudget = 0;
            int hitsZero = a.TryResolveKnockbackBowling(grid, ref zeroBudget);
            Assert.That(hitsZero, Is.EqualTo(0));
            Assert.That(b.CurrentHealth, Is.EqualTo(200f));

            int budget = 4;
            int hits = a.TryResolveKnockbackBowling(grid, ref budget);
            Assert.That(hits, Is.EqualTo(1));
            Assert.That(budget, Is.EqualTo(3));

            // Cooldown prevents immediate double bowling in same frame
            int hitsAgain = a.TryResolveKnockbackBowling(grid, ref budget);
            Assert.That(hitsAgain, Is.EqualTo(0));
        }

        [Test]
        public void MonsterEntity_LightArrowImpulse_DoesNotTriggerBowling()
        {
            var grid = new SpatialGrid2D<MonsterEntity>(2.0f);
            var spawner = new MonsterSpawner(grid, null, initialPoolSize: 8);

            var a = spawner.SpawnMonster("Slime", 100f, 0f, 5f, 1, 1, new Vector2D(1.0f, 0f), MonsterType.Slime);
            var b = spawner.SpawnMonster("Slime", 100f, 0f, 5f, 1, 1, new Vector2D(1.4f, 0f), MonsterType.Slime);

            a.ApplyHitImpact(Vector2D.Right, impulse: 2.6f, poiseDamage: 10f, carryDamage: 25f, isCritical: false, isGuardBlocked: false);
            int budget = 8;
            int hits = a.TryResolveKnockbackBowling(grid, ref budget);
            Assert.That(hits, Is.EqualTo(0));
            Assert.That(b.CurrentHealth, Is.EqualTo(100f));
        }

        [Test]
        public void MonsterEntity_TakeDamageWithImpact_PublishesHitDirectionAndKillingBlow()
        {
            var bus = new EventBus();
            MonsterDamagedEvent? dmgEvt = null;
            MonsterDiedEvent? diedEvt = null;
            bus.Subscribe<MonsterDamagedEvent>(e => dmgEvt = e);
            bus.Subscribe<MonsterDiedEvent>(e => diedEvt = e);

            var golem = new MonsterEntity();
            golem.Initialize(8, "Golem", 50f, 1f, 10f, 5, 5, new Vector2D(4f, 0f), bus, MonsterType.Golem);
            golem.TakeDamageWithImpact(80f, true, DamageType.Default, new Vector2D(0f, 0f), HitWeightTier.Heavy, 8f, 80f, 80f);

            Assert.That(dmgEvt.HasValue, Is.True);
            Assert.That(dmgEvt.Value.HitDirection.X, Is.GreaterThan(0.95f));
            Assert.That(dmgEvt.Value.IsKillingBlow, Is.True);
            Assert.That(dmgEvt.Value.IsPoiseBreak, Is.True);

            Assert.That(diedEvt.HasValue, Is.True);
            Assert.That(diedEvt.Value.DeathImpulseDir.X, Is.GreaterThan(0.95f));
            Assert.That(diedEvt.Value.WasCriticalKill, Is.True);
            Assert.That(diedEvt.Value.IsElite, Is.True);
        }

        [Test]
        public void MonsterEntity_OnDespawn_ResetsKnockbackPoiseAndHitstun()
        {
            var golem = new MonsterEntity();
            golem.Initialize(9, "Golem", 300f, 1f, 10f, 5, 5, Vector2D.Zero, null, MonsterType.Golem);
            golem.ApplyHitImpact(Vector2D.Right, 10f, 100f, 50f, true, false);
            Assert.That(golem.KnockbackVelocity.SqrMagnitude, Is.GreaterThan(0f));

            golem.OnDespawn();
            Assert.That(golem.KnockbackVelocity.SqrMagnitude, Is.EqualTo(0f));
            Assert.That(golem.HitstunTimer, Is.EqualTo(0f));
            Assert.That(golem.CurrentPoise, Is.EqualTo(0f));
            Assert.That(golem.IsPoiseBroken, Is.False);
        }

        [Test]
        public void CombatHitResolver_AppliesKnockbackToMonsterAndSkipsDotKnockback()
        {
            var bus = new EventBus();
            var grid = new SpatialGrid2D<ISpatialEntity>(2.0f);
            var player = PlayerClassFactory.CreatePlayer(1, CharacterClassType.Warrior, Vector2D.Zero, bus);

            var m1 = new MonsterEntity();
            m1.Initialize(10, "Slime", 200f, 1f, 5f, 1, 1, new Vector2D(2f, 0f), bus, MonsterType.Slime);
            grid.Register(m1);

            CombatHitResolver.ResolveHit(player, m1, 30f, DamageType.Default, Vector2D.Zero, grid, bus, RuneModifiers.None, "slash");
            Assert.That(m1.KnockbackVelocity.X, Is.GreaterThan(1.0f));

            var m2 = new MonsterEntity();
            m2.Initialize(11, "Slime", 200f, 1f, 5f, 1, 1, new Vector2D(3f, 0f), bus, MonsterType.Slime);
            grid.Register(m2);

            CombatHitResolver.ResolveHit(player, m2, 10f, DamageType.BurnDot, Vector2D.Zero, grid, bus, RuneModifiers.None, "fireball");
            Assert.That(m2.KnockbackVelocity.SqrMagnitude, Is.EqualTo(0f));
        }

        [Test]
        public void DamageTextEntity_ParabolicBounce_RisesThenDeceleratesAndExpires()
        {
            var entity = new DamageTextEntity();
            entity.Initialize(101, new Vector2D(0f, 0f), 120f, isCritical: true, DamageType.Default, false, HitWeightTier.Heavy);

            entity.Update(0.10f);
            float y1 = entity.Position.Y;
            Assert.That(y1, Is.GreaterThan(0.25f));

            entity.Update(0.30f);
            float y2 = entity.Position.Y;
            Assert.That(y2, Is.GreaterThan(y1));

            entity.Update(0.50f);
            Assert.That(entity.IsActive, Is.False);
        }

        [Test]
        public void GameSettings_ShockwaveAndJuiceIntensity_PersistAndFireEvent()
        {
            int changes = 0;
            System.Action handler = () => changes++;
            GameSettings.OnSettingsChanged += handler;
            try
            {
                GameSettings.SetShockwaveEnabled(false);
                GameSettings.SetGameJuiceIntensity(2);

                Assert.That(GameSettings.ShockwaveEnabled, Is.False);
                Assert.That(GameSettings.GameJuiceIntensity, Is.EqualTo(2));
                Assert.That(changes, Is.EqualTo(2));

                GameSettings.Load();
                Assert.That(GameSettings.ShockwaveEnabled, Is.False);
                Assert.That(GameSettings.GameJuiceIntensity, Is.EqualTo(2));
            }
            finally
            {
                GameSettings.OnSettingsChanged -= handler;
            }
        }

        [Test]
        public void SkillConfigData_HeavySkillsHaveNonZeroDefaultShake_LightSkillsStayZero()
        {
            var cfg = new SkillConfigData();
            Assert.That(cfg.Bow.CameraShakeScale, Is.EqualTo(0f));
            Assert.That(cfg.Blizzard.CameraShakeScale, Is.EqualTo(0f));
            Assert.That(cfg.Orbital.CameraShakeScale, Is.EqualTo(0f));

            Assert.That(cfg.Slash.CameraShakeScale, Is.GreaterThan(0f));
            Assert.That(cfg.GroundStomp.CameraShakeScale, Is.GreaterThan(0f));
            Assert.That(cfg.Fireball.CameraShakeScale, Is.GreaterThan(0f));
            Assert.That(cfg.Earthshaker.CameraShakeScale, Is.GreaterThan(0f));
            Assert.That(cfg.MeteorStrike.CameraShakeScale, Is.GreaterThan(0f));
            Assert.That(cfg.GameJuice, Is.Not.Null);
        }
    }
}

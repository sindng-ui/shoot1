using System;
using System.Collections.Generic;
using NUnit.Framework;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Common;
using HappyShoot.Domain.Gems;
using HappyShoot.Domain.Settings;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Tests
{
    [TestFixture]
    public class Phase9PerformanceOptimizationTests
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
            CharacterMotionRuntime.ResetToDefault();
            GameSettings.InitializeStorage(new MemorySettingsStorage());
        }

        [TearDown]
        public void TearDown()
        {
            GameJuiceRuntime.ResetToDefault();
            CharacterMotionRuntime.ResetToDefault();
            GameSettings.InitializeStorage(new MemorySettingsStorage());
        }

        [Test]
        public void GemManager_CompactExcessGems_MergesNearbyRestingGemsWithExactExpConservation()
        {
            var manager = new GemManager(eventBus: null, initialCapacity: 400, seed: 42);

            // Spawn 300 resting gems across 6 spatial clusters (far from player at origin)
            int expectedTotalExp = 0;
            for (int i = 0; i < 300; i++)
            {
                int cluster = i % 6;
                float x = 20f + cluster * 8f + (i % 5) * 0.2f;
                float y = 10f + (cluster % 2) * 8f + (i % 3) * 0.2f;
                int expVal = (i % 4) + 1;
                manager.SpawnGem(new Vector2D(x, y), expVal);
                expectedTotalExp += expVal;
            }

            // Spawn 1 actively magnetized gem inside one of the clusters - must NOT be merged!
            var magnetizedGem = manager.SpawnGem(new Vector2D(20.1f, 10.1f), 7);
            magnetizedGem.TriggerVacuumSuction();
            expectedTotalExp += 7;

            Assert.That(manager.ActiveCount, Is.EqualTo(301));

            int merged = manager.CompactExcessGems(Vector2D.Zero, safeMinDistFromPlayer: 5f);

            Assert.That(merged, Is.GreaterThanOrEqualTo(280), "Clustered resting gems should compact sharply.");
            Assert.That(manager.ActiveCount, Is.LessThanOrEqualTo(25));
            Assert.That(magnetizedGem.IsActive, Is.True, "Magnetized gems must never be despawned by compaction.");
            Assert.That(magnetizedGem.ExpValue, Is.EqualTo(7), "Magnetized gem value must stay untouched.");

            int actualTotalExp = 0;
            for (int i = 0; i < manager.ActiveGems.Count; i++)
            {
                actualTotalExp += manager.ActiveGems[i].ExpValue;
            }
            Assert.That(actualTotalExp, Is.EqualTo(expectedTotalExp), "Total EXP must be 100% conserved during compaction.");
        }

        [Test]
        public void GemManager_AutoMerge_TriggersDuringUpdateAboveThreshold()
        {
            var manager = new GemManager(eventBus: null, initialCapacity: 320, seed: 7);

            int expectedTotalExp = 0;
            for (int i = 0; i < GemManager.AutoMergeThreshold + 20; i++)
            {
                // Place gems outside pickup radius (1.5m) in 3 tight clusters
                int c = i % 3;
                manager.SpawnGem(new Vector2D(15f + c * 6f, 0.2f * (i % 4)), 2);
                expectedTotalExp += 2;
            }

            // Advance past AutoMergeInterval (0.65s)
            manager.Update(Vector2D.Zero, pickupRadius: 1.5f, deltaTime: 0.40f);
            manager.Update(Vector2D.Zero, pickupRadius: 1.5f, deltaTime: 0.30f);

            Assert.That(manager.ActiveCount, Is.LessThan(20), "Update should auto-merge resting gems once threshold & interval are met.");

            int actualTotalExp = 0;
            for (int i = 0; i < manager.ActiveGems.Count; i++)
            {
                actualTotalExp += manager.ActiveGems[i].ExpValue;
            }
            Assert.That(actualTotalExp, Is.EqualTo(expectedTotalExp));
        }

        [Test]
        public void GameSettings_PerformancePreset_PersistsAndAppliesRuntimeConfigs()
        {
            var juice = new GameJuiceConfigData();
            var motion = new CharacterMotionConfigData();

            // 0 = Performance
            GameSettings.SetPerformancePreset(0);
            Assert.That(GameSettings.PerformancePreset, Is.EqualTo(0));
            GameSettings.Load();
            Assert.That(GameSettings.PerformancePreset, Is.EqualTo(0));

            GameSettings.ApplyPerformancePresetToRuntime(0, juice, motion);
            Assert.That(juice.EnableHitStop, Is.False);
            Assert.That(juice.EnableShockwave, Is.False);
            Assert.That(juice.EnableFinisherSlowMo, Is.False);
            Assert.That(juice.EnableCorpseLaunchAndDecal, Is.False);
            Assert.That(motion.EnableMonsterPartMotion, Is.False);

            // 1 = Balanced
            GameSettings.SetPerformancePreset(1);
            GameSettings.ApplyPerformancePresetToRuntime(1, juice, motion);
            Assert.That(juice.EnableHitStop, Is.True);
            Assert.That(juice.EnableShockwave, Is.True);
            Assert.That(juice.HeavyShakeOnly, Is.True);
            Assert.That(motion.EnableMonsterPartMotion, Is.True);

            // 2 = FullJuice
            GameSettings.SetPerformancePreset(2);
            GameSettings.ApplyPerformancePresetToRuntime(2, juice, motion);
            Assert.That(juice.HeavyShakeOnly, Is.False);
            Assert.That(juice.KnockbackMultiplier, Is.GreaterThan(1.5f));
            Assert.That(motion.EnableMonsterPartMotion, Is.True);
        }

        [Test]
        public void AppVersion_UpdatedToV110()
        {
            var ver = Version.Parse(AppVersion.Current.TrimStart('v'));
            Assert.That(ver, Is.GreaterThanOrEqualTo(new Version(1, 1, 0)));
            Assert.That(AppVersion.VersionText, Does.Contain(AppVersion.Current));
        }
    }
}

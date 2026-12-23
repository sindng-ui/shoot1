using NUnit.Framework;
using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Effects;
using HappyShoot.View.Monsters;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Tests
{
    [TestFixture]
    public class Phase9PerformanceOptimizationViewTests
    {
        [TearDown]
        public void TearDown()
        {
            MonsterMotionChoreographer.IsCrowdLodActive = false;
            CharacterMotionRuntime.ResetToDefault();
            GameJuiceRuntime.ResetToDefault();
        }

        [Test]
        public void HitFlashMaterialHelper_ApplyPresetFlash_UsesSharedMaterialWithZeroPropertyBlock()
        {
            var go = new GameObject("PresetFlashTestMonster");
            try
            {
                var sr = go.AddComponent<SpriteRenderer>();
                HitFlashMaterialHelper.ApplyHitFlashMaterial(sr);
                Material baseMat = sr.sharedMaterial;

                HitFlashMaterialHelper.ApplyPresetFlash(sr, HitFlashPreset.White);
                Assert.IsFalse(sr.HasPropertyBlock(), "Preset flash must not attach a MaterialPropertyBlock (SRP Batcher safe).");
                Assert.AreNotSame(baseMat, sr.sharedMaterial, "White preset must use a distinct shared preset material.");

                HitFlashMaterialHelper.ApplyPresetFlash(sr, HitFlashPreset.CritGold);
                Assert.IsFalse(sr.HasPropertyBlock());

                HitFlashMaterialHelper.ClearPresetFlash(sr);
                Assert.AreSame(baseMat, sr.sharedMaterial, "ClearPresetFlash must restore the shared base material.");
                Assert.IsFalse(sr.HasPropertyBlock());
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void HitImpactParticleAndSlashVfx_RespectPerFrameSpawnBudget()
        {
            var impactGo = new GameObject("ImpactBudgetTest");
            var slashGo = new GameObject("SlashBudgetTest");
            try
            {
                var bus = new EventBus();
                var impactMgr = impactGo.AddComponent<HitImpactParticleManagerView>();
                impactMgr.Initialize(bus);
                var slashMgr = slashGo.AddComponent<SlashHitVfxManagerView>();
                slashMgr.Initialize(bus);

                for (int i = 0; i < 50; i++)
                {
                    bus.Publish(new MonsterDamagedEvent(
                        i + 1, 35f, 65f, 100f, new Vector2D(i * 0.2f, 0f),
                        isCritical: false, damageType: DamageType.Default));
                }

                int activeShards = CountActiveChildren(impactGo.transform);
                int activeSlashes = CountActiveChildren(slashGo.transform);

                Assert.Greater(activeShards, 0);
                Assert.LessOrEqual(activeShards, 18, "HitImpactParticleManagerView must cap shard spawns per frame.");
                Assert.Greater(activeSlashes, 0);
                Assert.LessOrEqual(activeSlashes, 12, "SlashHitVfxManagerView must cap slash spark spawns per frame.");
            }
            finally
            {
                Object.DestroyImmediate(slashGo);
                Object.DestroyImmediate(impactGo);
            }
        }

        [Test]
        public void MonsterMotionChoreographer_CrowdLod_HidesBatWingsAndPreservesBossParts()
        {
            var batGo = new GameObject("LodBatRoot");
            var batSr = batGo.AddComponent<SpriteRenderer>();
            var batShadow = new GameObject("BlobShadow");
            batShadow.transform.SetParent(batGo.transform, false);
            var batShadowSr = batShadow.AddComponent<SpriteRenderer>();

            var bossGo = new GameObject("LodBossRoot");
            var bossSr = bossGo.AddComponent<SpriteRenderer>();
            var bossShadow = new GameObject("BlobShadow");
            bossShadow.transform.SetParent(bossGo.transform, false);
            var bossShadowSr = bossShadow.AddComponent<SpriteRenderer>();

            try
            {
                var batChoreo = new MonsterMotionChoreographer();
                batChoreo.Initialize(batGo.transform, batSr, batShadow, batShadowSr);
                var batEntity = new MonsterEntity();
                batEntity.Initialize(1, "Bat", 50f, 3f, 5f, 1, 1, Vector2D.Zero, null, MonsterType.Bat);

                var bossChoreo = new MonsterMotionChoreographer();
                bossChoreo.Initialize(bossGo.transform, bossSr, bossShadow, bossShadowSr);
                var bossEntity = new MonsterEntity();
                bossEntity.Initialize(2, "Boss", 1000f, 2f, 20f, 50, 100, Vector2D.Zero, null, MonsterType.BossOblivionEmperor);

                MonsterMotionChoreographer.IsCrowdLodActive = true;
                batChoreo.OnBind(MonsterType.Bat, batShadow);
                batChoreo.UpdateMotion(batEntity, 0.016f, 0.5f, false, false, 1.2f, out _, out _, out _, out _);
                Assert.IsFalse(batChoreo.AreWingsActive, "Bat child wings must hide under Crowd LOD.");

                bossChoreo.OnBind(MonsterType.BossOblivionEmperor, bossShadow);
                bossChoreo.UpdateMotion(bossEntity, 0.016f, 0.5f, false, false, 4.0f, out _, out _, out _, out _);
                Assert.IsTrue(bossChoreo.AreBossPartsActive, "Boss articulated parts must stay active under Crowd LOD.");

                // Disabling Crowd LOD restores Bat wings cleanly
                MonsterMotionChoreographer.IsCrowdLodActive = false;
                batChoreo.UpdateMotion(batEntity, 0.016f, 0.6f, false, false, 1.2f, out _, out _, out _, out _);
                Assert.IsTrue(batChoreo.AreWingsActive, "Bat wings must resume when Crowd LOD turns off.");
            }
            finally
            {
                Object.DestroyImmediate(bossGo);
                Object.DestroyImmediate(batGo);
            }
        }

        private static int CountActiveChildren(Transform parent)
        {
            int count = 0;
            for (int i = 0; i < parent.childCount; i++)
            {
                if (parent.GetChild(i).gameObject.activeSelf) count++;
            }
            return count;
        }
    }
}

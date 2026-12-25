using NUnit.Framework;
using UnityEngine;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.LevelDesign;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Effects;
using HappyShoot.View.LevelDesign;
using HappyShoot.View.Monsters;
using HappyShoot.View.Utils;
using HappyShoot.View.World;

namespace HappyShoot.View.Tests
{
    [TestFixture]
    public class Phase11BArtAndVfxViewTests
    {
        [Test]
        public void Phase11BArtLoader_LoadsAll20PngAssetsGpuOnly()
        {
            Phase11BArtLoader.ClearCache();

            MonsterType[] act34Types =
            {
                MonsterType.MagmaSlime,
                MonsterType.ObsidianGolem,
                MonsterType.CinderWyvern,
                MonsterType.BossIgnisLord,
                MonsterType.VoidStalker,
                MonsterType.RiftWeaver,
                MonsterType.AbyssalKnight,
                MonsterType.BossOblivionEmperor
            };
            for (int i = 0; i < act34Types.Length; i++)
            {
                var sp = Phase11BArtLoader.TryGetAct34Monster(act34Types[i]);
                Assert.IsNotNull(sp, $"Act 3-4 monster PNG for {act34Types[i]} must load.");
                Assert.IsFalse(sp.texture.isReadable, $"Act 3-4 monster texture for {act34Types[i]} must be GPU-only.");
            }

            FieldObjectType[] foTypes =
            {
                FieldObjectType.ExplosiveBarrel,
                FieldObjectType.HealingShrine,
                FieldObjectType.PowerPylon,
                FieldObjectType.GoldMagnetObelisk
            };
            for (int i = 0; i < foTypes.Length; i++)
            {
                var sp = Phase11BArtLoader.TryGetFieldObject(foTypes[i]);
                Assert.IsNotNull(sp, $"Field Object PNG for {foTypes[i]} must load.");
                Assert.IsFalse(sp.texture.isReadable, $"Field Object texture for {foTypes[i]} must be GPU-only.");
            }

            BattleRuleBreakerType[] rbTypes =
            {
                BattleRuleBreakerType.MirrorReflector,
                BattleRuleBreakerType.OverdriveFrenzy,
                BattleRuleBreakerType.ChronoStasis,
                BattleRuleBreakerType.SingularityCore,
                BattleRuleBreakerType.CursedShrine
            };
            for (int i = 0; i < rbTypes.Length; i++)
            {
                var sp = Phase11BArtLoader.TryGetRuleBreakerOrb(rbTypes[i]);
                Assert.IsNotNull(sp, $"Rule-Breaker orb PNG for {rbTypes[i]} must load.");
                Assert.IsFalse(sp.texture.isReadable, $"Rule-Breaker orb texture for {rbTypes[i]} must be GPU-only.");
            }

            Sprite[] specialVfx =
            {
                Phase11BArtLoader.MirrorShieldRing,
                Phase11BArtLoader.SingularityVortex,
                Phase11BArtLoader.VoidRiftPortal,
                Phase11BArtLoader.MagmaPoolSurface
            };
            for (int i = 0; i < specialVfx.Length; i++)
            {
                Assert.IsNotNull(specialVfx[i], $"Special Phase 11B VFX PNG #{i} must load.");
                Assert.IsFalse(specialVfx[i].texture.isReadable, $"Special Phase 11B VFX texture #{i} must be GPU-only.");
            }
        }

        [Test]
        public void Act34AndFieldObjectHelpers_PreferHighResPngSpritesOverProceduralFallback()
        {
            var ignis = Act3Act4MonsterSpriteHelper.GetSprite(MonsterType.BossIgnisLord);
            var oblivion = Act3Act4MonsterSpriteHelper.GetSprite(MonsterType.BossOblivionEmperor);
            var shrine = FieldObjectSpriteHelper.GetSprite(FieldObjectType.HealingShrine);

            Assert.AreSame(Phase11BArtLoader.TryGetAct34Monster(MonsterType.BossIgnisLord), ignis);
            Assert.AreSame(Phase11BArtLoader.TryGetAct34Monster(MonsterType.BossOblivionEmperor), oblivion);
            Assert.AreSame(Phase11BArtLoader.TryGetFieldObject(FieldObjectType.HealingShrine), shrine);
            Assert.Greater(ignis.texture.width, 64);
            Assert.Greater(shrine.texture.width, 64);
        }

        [Test]
        public void MonsterView_EliteAffixAndGoblin_PreserveTintAcrossUpdateAndResetOnRebind()
        {
            var go = new GameObject("EliteAffixTestMonster");
            try
            {
                var view = go.AddComponent<MonsterView>();
                var awake = typeof(MonsterView).GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                awake?.Invoke(view, null);

                var sr = go.GetComponent<SpriteRenderer>();

                // 1) Bind as Barrage Elite -> tint must survive UpdateView and 3 orbiting orbs + aura must activate
                var elite = new MonsterEntity();
                elite.Initialize(101, "Barrage Skeleton", 500f, 2f, 10f, 5, 5, Vector2D.Zero, null, MonsterType.Skeleton);
                elite.ApplyEliteAffix(EliteAffixType.Barrage);
                view.Bind(elite);
                view.UpdateView(isVisibleOnScreen: true, dt: 0.016f, udt: 0.016f, visualScale: 1f);

                Assert.AreNotEqual(Color.white, view.BaseOriginalColor, "Elite affix tint must be saved in _originalColor.");
                Assert.AreEqual(view.BaseOriginalColor, sr.color, "Elite affix tint must NOT be wiped back to white on UpdateView.");
                Assert.IsTrue(view.EliteAffixVisual.IsActive);
                Assert.IsTrue(view.EliteAffixVisual.HasAuraVisible);
                Assert.AreEqual(3, view.EliteAffixVisual.ActiveOrbitCount);

                // 2) Bind as Fleeing Golden Goblin -> golden crown visible
                var goblin = new MonsterEntity();
                goblin.Initialize(102, "Treasure Goblin", 300f, 3f, 0f, 10, 100, Vector2D.Zero, null, MonsterType.BomberGoblin);
                goblin.ConfigureAsTreasureGoblin(300f, 3.2f, 150);
                view.Bind(goblin);
                Assert.IsTrue(view.EliteAffixVisual.HasCrownVisible);

                // 3) Rebind as normal non-elite mob -> color resets to white & elite visuals hide cleanly
                var normal = new MonsterEntity();
                normal.Initialize(103, "Slime", 40f, 1.5f, 5f, 1, 1, Vector2D.Zero, null, MonsterType.Slime);
                view.Bind(normal);
                Assert.AreEqual(Color.white, view.BaseOriginalColor);
                Assert.IsFalse(view.EliteAffixVisual.IsActive);
                Assert.IsFalse(view.EliteAffixVisual.HasAuraVisible);
                Assert.IsFalse(view.EliteAffixVisual.HasCrownVisible);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void BattleMoodVignetteView_IsZeroBlurZeroOverdrawWhenIdleAndSwitchesMoods()
        {
            var rootGo = new GameObject("MoodVignetteTestRoot", typeof(RectTransform));
            try
            {
                var mood = rootGo.AddComponent<BattleMoodVignetteView>();
                mood.Initialize(null, null, null);

                // Idle -> 0% overdraw
                mood.EvaluateMood(null, null, null, 0.1f);
                Assert.AreEqual(BattleMoodKind.None, mood.ActiveMood);
                Assert.IsFalse(mood.IsVignetteEnabled);
                Assert.IsFalse(mood.AreSpeedLinesEnabled);

                // Activate Fever -> golden mood + speedlines
                var bus = new EventBus();
                var player = new PlayerEntity(1, CharacterStats.Default, Vector2D.Zero, bus);
                var fever = new FeverGaugeSystem(bus);
                for (int i = 0; i < 60 && !fever.IsFeverActive; i++) fever.RegisterKill(isBoss: false, isElite: true, player);
                Assert.IsTrue(fever.IsFeverActive);

                mood.EvaluateMood(player, null, fever, 0.25f);
                Assert.AreEqual(BattleMoodKind.Fever, mood.ActiveMood);
                Assert.IsTrue(mood.IsVignetteEnabled);
            }
            finally
            {
                Object.DestroyImmediate(rootGo);
            }
        }

        [Test]
        public void ElementalReactionVfxManagerView_DifferentiatesAllThreeReactionsZeroGc()
        {
            var go = new GameObject("ReactionVfxTest");
            try
            {
                var bus = new EventBus();
                var view = go.AddComponent<ElementalReactionVfxManagerView>();
                view.Initialize(bus);

                bus.Publish(new ElementalReactionTriggeredEvent(ElementalReactionType.Melt, Vector2D.Zero, 100f, 1, 1, false, CharacterClassType.Wizard));
                Sprite meltSprite = view.LastTriggeredRingSprite;

                bus.Publish(new ElementalReactionTriggeredEvent(ElementalReactionType.Overload, Vector2D.Zero, 100f, 2, 1, false, CharacterClassType.Wizard));
                Sprite overloadSprite = view.LastTriggeredRingSprite;

                bus.Publish(new ElementalReactionTriggeredEvent(ElementalReactionType.Superconduct, Vector2D.Zero, 100f, 3, 1, true, CharacterClassType.Wizard));
                Sprite superconductSprite = view.LastTriggeredRingSprite;

                Assert.AreEqual(3, view.ActiveVfxCount);
                Assert.AreNotSame(meltSprite, overloadSprite);
                Assert.AreNotSame(overloadSprite, superconductSprite);
                Assert.AreNotSame(meltSprite, superconductSprite);
                Assert.IsFalse(meltSprite.texture.isReadable);
                Assert.IsFalse(overloadSprite.texture.isReadable);
                Assert.IsFalse(superconductSprite.texture.isReadable);

                view.Tick(1.0f);
                Assert.AreEqual(0, view.ActiveVfxCount);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void BattleEventManagerView_UsesCustomOrbAndShieldSprites()
        {
            var go = new GameObject("BattleEventVisualsTest");
            try
            {
                var bus = new EventBus();
                var view = go.AddComponent<BattleEventManagerView>();
                var session = new GameSessionEntity(bus);
                view.Initialize(null, null, null, null, null, session, null, bus,
                    new WavePacingDirector(bus), new BattleEventDirector(bus),
                    new FeverGaugeSystem(bus), new RelicManager(bus), new RunBountyManager(bus));

                Assert.AreSame(Phase11BArtLoader.MirrorShieldRing, view.MirrorShieldSprite);
                Assert.AreSame(Phase11BArtLoader.SingularityVortex, view.SingularitySprite);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}

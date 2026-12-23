using System.Collections.Generic;
using NUnit.Framework;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Skills.Triggers;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Tests
{
    [TestFixture]
    public class Phase7StageAMotionTests
    {
        private sealed class FixedTargeter : ISkillTargeter
        {
            public bool HasTarget = true;
            public Vector2D TargetPosition = new Vector2D(3f, 4f);

            public bool TryFindTargets(SkillContext context, float range, IList<Vector2D> targetPositionsBuffer)
            {
                targetPositionsBuffer.Clear();
                if (!HasTarget) return false;
                targetPositionsBuffer.Add(TargetPosition);
                return true;
            }
        }

        private sealed class CountingEffect : ISkillEffect
        {
            public int ApplyCount { get; private set; }

            public void ApplyEffect(SkillContext context, IList<Vector2D> targetPositions)
            {
                ApplyCount++;
            }
        }

        [SetUp]
        public void SetUp()
        {
            CharacterMotionRuntime.ResetToDefault();
        }

        [TearDown]
        public void TearDown()
        {
            CharacterMotionRuntime.ResetToDefault();
        }

        [Test]
        public void CooldownTrigger_RemainingSeconds_DecreasesAndClampsToZero()
        {
            var trigger = new CooldownTrigger(1.0f);
            trigger.OnTriggered();
            Assert.AreEqual(1.0f, trigger.RemainingSeconds, 0.001f);

            Assert.IsFalse(trigger.CanTrigger(0.4f));
            Assert.AreEqual(0.6f, trigger.RemainingSeconds, 0.001f);

            Assert.IsTrue(trigger.CanTrigger(0.8f));
            Assert.AreEqual(0.0f, trigger.RemainingSeconds, 0.001f);
        }

        [Test]
        public void CompositeSkill_PreAnticipation_FiresOnceWithinLeadWindow_AndResetsOnTrigger()
        {
            var bus = new EventBus();
            var received = new List<SkillAnticipationEvent>();
            bus.Subscribe<SkillAnticipationEvent>(e => received.Add(e));

            var trigger = new CooldownTrigger(1.0f);
            trigger.OnTriggered();
            var targeter = new FixedTargeter { TargetPosition = new Vector2D(0f, 5f) };
            var effect = new CountingEffect();
            var skill = new CompositeSkill("slash", "Slash", trigger, targeter, effect);

            var ctx = new SkillContext
            {
                CasterId = 7,
                CasterPosition = Vector2D.Zero,
                AimDirection = Vector2D.Right,
                EventBus = bus
            };

            // Outside lead window (remaining 0.50s > 0.09s)
            skill.Update(0.50f, ctx);
            Assert.AreEqual(0, received.Count);
            Assert.AreEqual(0, effect.ApplyCount);

            // Enter lead window (remaining 0.06s <= 0.09s) -> fires once
            skill.Update(0.44f, ctx);
            Assert.AreEqual(1, received.Count);
            Assert.AreEqual("slash", received[0].SkillId);
            Assert.AreEqual(7, received[0].CasterId);
            Assert.IsFalse(received[0].IsCompanion);
            Assert.AreEqual(1f, received[0].AimDirection.Y, 0.01f);

            // Still in lead window (remaining 0.03s) -> must NOT duplicate
            skill.Update(0.03f, ctx);
            Assert.AreEqual(1, received.Count);
            Assert.AreEqual(0, effect.ApplyCount);

            // Cooldown completes -> effect executes and anticipation resets
            skill.Update(0.04f, ctx);
            Assert.AreEqual(1, effect.ApplyCount);

            // Next cycle enters lead window -> fires a second time
            skill.Update(0.95f, ctx);
            Assert.AreEqual(2, received.Count);
        }

        [Test]
        public void CompositeSkill_PreAnticipation_SkipsShortCooldownSkillsBelowThreshold()
        {
            var bus = new EventBus();
            int anticipationCount = 0;
            bus.Subscribe<SkillAnticipationEvent>(_ => anticipationCount++);

            var trigger = new CooldownTrigger(0.20f); // Below 0.25s threshold (e.g. orbital)
            trigger.OnTriggered();
            var skill = new CompositeSkill("orbital", "Orbital", trigger, new FixedTargeter(), new CountingEffect());
            var ctx = new SkillContext { CasterId = 1, EventBus = bus };

            skill.Update(0.15f, ctx);
            Assert.AreEqual(0, anticipationCount);
        }

        [Test]
        public void CompositeSkill_PreAnticipation_DisabledInConfig_DoesNotPublish()
        {
            CharacterMotionRuntime.ActiveConfig.EnablePreAnticipation = false;

            var bus = new EventBus();
            int anticipationCount = 0;
            bus.Subscribe<SkillAnticipationEvent>(_ => anticipationCount++);

            var trigger = new CooldownTrigger(1.0f);
            trigger.OnTriggered();
            var skill = new CompositeSkill("fireball", "Fireball", trigger, new FixedTargeter(), new CountingEffect());
            var ctx = new SkillContext { CasterId = 1, EventBus = bus };

            skill.Update(0.95f, ctx);
            Assert.AreEqual(0, anticipationCount);
        }

        [Test]
        public void CompositeSkill_PreAnticipation_DoesNotDelayActualSkillExecution()
        {
            var bus = new EventBus();
            var trigger = new CooldownTrigger(1.0f);
            trigger.OnTriggered();
            var effect = new CountingEffect();
            var skill = new CompositeSkill("slash", "Slash", trigger, new FixedTargeter(), effect);
            var ctx = new SkillContext { CasterId = 1, EventBus = bus };

            // Exact 1.0s elapsed across anticipation window must trigger immediately with 0ms delay
            skill.Update(0.94f, ctx);
            Assert.AreEqual(0, effect.ApplyCount);
            skill.Update(0.06f, ctx);
            Assert.AreEqual(1, effect.ApplyCount);
        }

        [Test]
        public void CompanionSkillInstance_TryConsumeAnticipation_FiresOnceAndResetsOnTrigger()
        {
            var inst = new CompanionSkillInstance("fireball", initialLevel: 1);
            Assert.IsTrue(inst.IsReady);
            Assert.IsFalse(inst.TryConsumeAnticipation(0.09f));

            inst.Trigger(1.0f);
            inst.Tick(0.50f);
            Assert.IsFalse(inst.TryConsumeAnticipation(0.09f));

            inst.Tick(0.44f); // Remaining = 0.06s <= 0.09s
            Assert.IsTrue(inst.TryConsumeAnticipation(0.09f));
            Assert.IsFalse(inst.TryConsumeAnticipation(0.09f), "Must only consume once per cycle.");

            // Reset on next Trigger
            inst.Trigger(1.0f);
            inst.Tick(0.95f);
            Assert.IsTrue(inst.TryConsumeAnticipation(0.09f));
        }

        [Test]
        public void CharacterMotionConfigData_DefaultsAndLeadClamping_WorkAsExpected()
        {
            var cfg = new CharacterMotionConfigData();
            Assert.IsTrue(cfg.EnablePreAnticipation);
            Assert.IsTrue(cfg.EnablePaperFlipTurn);
            Assert.IsTrue(cfg.EnableSlashRibbonMesh);
            Assert.IsTrue(cfg.EnableCompanionFullMotion);
            Assert.AreEqual(0.09f, cfg.GetClampedLeadSeconds(), 0.001f);

            cfg.AnticipationLeadSeconds = 0.001f;
            Assert.AreEqual(0.03f, cfg.GetClampedLeadSeconds(), 0.001f);

            cfg.AnticipationLeadSeconds = 5.0f;
            Assert.AreEqual(0.20f, cfg.GetClampedLeadSeconds(), 0.001f);

            cfg.MotionPlaybackScale = 0.01f;
            Assert.AreEqual(0.10f, cfg.GetClampedPlaybackScale(), 0.001f);
        }

        [Test]
        public void CharacterMotionRuntime_ActiveConfig_AndResetToDefault_WorkSafely()
        {
            CharacterMotionRuntime.ActiveConfig = null;
            Assert.IsNotNull(CharacterMotionRuntime.ActiveConfig);

            CharacterMotionRuntime.ActiveConfig.CuteBounceScale = 1.6f;
            Assert.AreEqual(1.6f, CharacterMotionRuntime.ActiveConfig.GetClampedCuteBounceScale(), 0.001f);

            CharacterMotionRuntime.ResetToDefault();
            Assert.AreEqual(1.0f, CharacterMotionRuntime.ActiveConfig.CuteBounceScale, 0.001f);
        }

        [Test]
        public void SkillConfigData_ContainsNonNullCharacterMotionConfig()
        {
            var data = new SkillConfigData();
            Assert.IsNotNull(data.CharacterMotion);
            Assert.IsTrue(data.CharacterMotion.EnablePreAnticipation);
        }
    }
}

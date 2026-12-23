using System;
using HappyShoot.Domain.Entities;

namespace HappyShoot.Domain.Combat
{
    public enum MonsterMotionArchetype
    {
        SlimeHop = 0,
        WingedFlap = 1,
        ArmedMelee = 2,
        HeavyBrute = 3,
        BossOverlord = 4,
        Standard = 5
    }

    /// <summary>
    /// Zero-GC frame sample describing responsive monster/boss secondary motion & telegraph cues.
    /// </summary>
    public struct MonsterMotionSample
    {
        public float JumpHeight;
        public float SquashX;
        public float SquashY;
        public float TiltZ;
        public float WingAngleDeg;
        public float WeaponWindupDeg;
        public bool DangerGlintActive;
        public float BossEnragePulse;
    }

    /// <summary>
    /// Pure C# zero-GC math kernel for Phase 7 Stage F monster & boss responsive parts motion:
    /// - Slime parabolic hops with 2.5D shadow separation
    /// - Bat/Wyvern/Gargoyle energetic left/right wing flapping
    /// - Skeleton/DarkKnight/Reaper weapon bob & pre-attack danger eye-glint
    /// - 4+ Major Bosses articulated limb/weapon/turret slam rhythm & <50% HP enrage roar pulse
    /// </summary>
    public static class MonsterStageFMotionMath
    {
        public static MonsterMotionArchetype ClassifyArchetype(MonsterType type) => type switch
        {
            MonsterType.Slime or MonsterType.MagmaSlime => MonsterMotionArchetype.SlimeHop,
            MonsterType.Bat or MonsterType.PursuitGargoyle or MonsterType.CinderWyvern or MonsterType.Wraith => MonsterMotionArchetype.WingedFlap,
            MonsterType.Skeleton or MonsterType.DarkKnight or MonsterType.Reaper or MonsterType.IroncladPhalanx or MonsterType.AbyssalKnight or MonsterType.VoidStalker => MonsterMotionArchetype.ArmedMelee,
            MonsterType.Golem or MonsterType.Abomination or MonsterType.BatteringRamGolem or MonsterType.ObsidianGolem or MonsterType.BoneMortar => MonsterMotionArchetype.HeavyBrute,
            MonsterType.Boss or MonsterType.Boss2 or MonsterType.Boss3 or MonsterType.BossDreadJuggernaut or MonsterType.BossBerserkBalthazar or MonsterType.BossIgnisLord or MonsterType.BossOblivionEmperor => MonsterMotionArchetype.BossOverlord,
            _ => MonsterMotionArchetype.Standard
        };

        public static MonsterMotionSample EvaluateMotion(
            MonsterType type,
            float animTimer,
            float hpRatio,
            bool isTelegraphing,
            float telegraphProgress = 0f)
        {
            var arch = ClassifyArchetype(type);
            var sample = new MonsterMotionSample();
            float safeHp = Math.Clamp(hpRatio, 0f, 1f);
            float tele = Math.Clamp(telegraphProgress, 0f, 1f);

            switch (arch)
            {
                case MonsterMotionArchetype.SlimeHop:
                {
                    // Parabolic cute bounce with brief anticipation squash before liftoff
                    float cycle = (animTimer * 0.45f) % 1.0f;
                    if (cycle < 0.22f)
                    {
                        float crouch = MathF.Sin((cycle / 0.22f) * MathF.PI);
                        sample.JumpHeight = 0f;
                        sample.SquashX = 0.16f * crouch;
                        sample.SquashY = -0.18f * crouch;
                    }
                    else
                    {
                        float airU = (cycle - 0.22f) / 0.78f;
                        float arc = MathF.Sin(airU * MathF.PI);
                        sample.JumpHeight = arc * 0.34f;
                        sample.SquashX = -0.10f * arc;
                        sample.SquashY = 0.14f * arc;
                        sample.TiltZ = MathF.Cos(airU * MathF.PI) * 5.0f;
                    }
                    break;
                }

                case MonsterMotionArchetype.WingedFlap:
                {
                    float flap = MathF.Sin(animTimer * 3.1f);
                    sample.JumpHeight = 0.20f + (MathF.Sin(animTimer * 1.55f) * 0.12f);
                    sample.WingAngleDeg = flap * 40.0f;
                    sample.SquashY = flap * 0.06f;
                    sample.SquashX = -sample.SquashY * 0.5f;
                    sample.TiltZ = flap * 4.5f;
                    sample.DangerGlintActive = isTelegraphing;
                    break;
                }

                case MonsterMotionArchetype.ArmedMelee:
                {
                    float stride = MathF.Sin(animTimer * 1.35f);
                    sample.JumpHeight = MathF.Abs(stride) * 0.06f;
                    sample.TiltZ = stride * 4.2f;
                    if (isTelegraphing)
                    {
                        sample.WeaponWindupDeg = -44.0f * (0.4f + 0.6f * tele);
                        sample.SquashX = 0.10f * tele;
                        sample.SquashY = -0.08f * tele;
                        sample.DangerGlintActive = true;
                    }
                    else
                    {
                        sample.WeaponWindupDeg = stride * 12.0f;
                    }
                    break;
                }

                case MonsterMotionArchetype.HeavyBrute:
                {
                    float march = MathF.Sin(animTimer * 0.85f);
                    float stepImpact = MathF.Max(0f, -MathF.Cos(animTimer * 1.7f));
                    sample.JumpHeight = MathF.Max(0f, MathF.Sin(animTimer * 1.7f)) * 0.08f;
                    sample.SquashX = 0.08f * stepImpact;
                    sample.SquashY = -0.07f * stepImpact;
                    sample.TiltZ = march * 3.2f;
                    sample.DangerGlintActive = isTelegraphing;
                    break;
                }

                case MonsterMotionArchetype.BossOverlord:
                {
                    bool enraged = safeHp > 0f && safeHp <= 0.50f;
                    float tempo = enraged ? 1.55f : 1.0f;
                    float heave = MathF.Sin(animTimer * 0.95f * tempo);
                    sample.JumpHeight = MathF.Abs(heave) * (enraged ? 0.14f : 0.07f);
                    sample.SquashY = heave * (enraged ? 0.09f : 0.05f);
                    sample.SquashX = -sample.SquashY * 0.65f;
                    sample.TiltZ = MathF.Sin(animTimer * 0.65f * tempo) * (enraged ? 5.5f : 2.5f);
                    sample.WeaponWindupDeg = isTelegraphing
                        ? (-52.0f * (0.4f + 0.6f * tele))
                        : (MathF.Sin(animTimer * 1.4f * tempo) * (enraged ? 28.0f : 16.0f));
                    sample.BossEnragePulse = enraged ? (0.5f + 0.5f * MathF.Sin(animTimer * 4.5f)) : 0f;
                    sample.DangerGlintActive = isTelegraphing || enraged;
                    break;
                }

                default:
                {
                    float bob = MathF.Abs(MathF.Sin(animTimer * 1.3f));
                    sample.JumpHeight = bob * 0.06f;
                    sample.DangerGlintActive = isTelegraphing;
                    break;
                }
            }

            return sample;
        }

        public static void ComputeMonsterShadowScale(
            float baseScaleX,
            float baseScaleY,
            float jumpHeight,
            out float outScaleX,
            out float outScaleY,
            out float outAlpha)
        {
            float safeH = Math.Max(0f, jumpHeight);
            float shrink = Math.Clamp(1.0f - (safeH * 0.72f), 0.45f, 1.0f);
            outScaleX = baseScaleX * shrink;
            outScaleY = baseScaleY * shrink;
            outAlpha = 0.44f * Math.Clamp(1.0f - (safeH * 0.65f), 0.35f, 1.0f);
        }
    }
}

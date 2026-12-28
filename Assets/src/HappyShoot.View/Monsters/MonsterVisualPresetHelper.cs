using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.View.Assets;

namespace HappyShoot.View.Monsters
{
    /// <summary>
    /// Resolves per-MonsterType sprite/scale/shadow presets (via MonsterVisualRegistry O(1) lookup),
    /// archetype-driven jelly animation curves, native art facing, and status tints (zero MonsterType switches).
    /// </summary>
    public static class MonsterVisualPresetHelper
    {
        public static float ApplyMonsterSpriteAndShadow(MonsterType type, SpriteRenderer sr, GameObject shadowGo)
        {
            ref readonly MonsterVisualSpec spec = ref MonsterVisualRegistry.GetSpec(type);
            sr.sprite = MonsterVisualRegistry.GetSprite(type);

            if (shadowGo != null)
            {
                shadowGo.transform.localPosition = spec.ShadowLocalPosition;
                shadowGo.transform.localScale = spec.ShadowLocalScale;
            }
            sr.color = Color.white;
            return spec.BaseScale;
        }

        public static void EvaluateIdleJellyMotion(MonsterType type, float animTimer, out float squashX, out float squashY, out float tiltZ)
        {
            squashX = 0f;
            squashY = 0f;
            tiltZ = 0f;

            ref readonly MonsterArchetypeSpec spec = ref MonsterArchetypeCatalog.Get(type);
            if (spec.IsSuicideBomber)
            {
                float bombHop = Mathf.Sin(animTimer * 2.0f);
                tiltZ = bombHop * 7.0f;
                squashY = (Mathf.Abs(bombHop) - 0.5f) * 0.15f;
                squashX = -squashY * 0.6f;
                return;
            }

            switch (spec.MotionArchetype)
            {
                case MonsterMotionArchetype.SlimeHop:
                {
                    float hop = Mathf.Abs(Mathf.Sin(animTimer * 1.4f));
                    squashY = (hop - 0.5f) * 0.16f;
                    squashX = -squashY * 0.7f;
                    break;
                }
                case MonsterMotionArchetype.WingedFlap:
                {
                    float flutter = Mathf.Sin(animTimer * 2.2f);
                    squashY = flutter * 0.12f;
                    squashX = -squashY * 0.5f;
                    tiltZ = flutter * 6f;
                    break;
                }
                case MonsterMotionArchetype.ArmedMelee:
                {
                    float stride = Mathf.Sin(animTimer * 1.15f);
                    tiltZ = stride * 3.5f;
                    squashY = Mathf.Abs(stride) * 0.055f;
                    squashX = -squashY * 0.4f;
                    break;
                }
                case MonsterMotionArchetype.HeavyBrute:
                {
                    float step = Mathf.Sin(animTimer * 0.75f);
                    tiltZ = step * 2.4f;
                    float stompImpact = Mathf.Max(0f, Mathf.Sin(animTimer * 1.3f));
                    squashY = -stompImpact * 0.05f;
                    squashX = stompImpact * 0.04f;
                    break;
                }
                case MonsterMotionArchetype.BossOverlord:
                {
                    float pulse = Mathf.Sin(animTimer * 0.75f);
                    squashY = pulse * 0.09f;
                    squashX = -pulse * 0.06f;
                    break;
                }
                default:
                {
                    float bob = Mathf.Sin(animTimer * 1.3f);
                    squashY = bob * 0.05f;
                    squashX = -squashY * 0.45f;
                    tiltZ = Mathf.Sin(animTimer * 1.0f) * 2.5f;
                    break;
                }
            }
        }

        public static bool IsOriginalArtFacingRight(MonsterType type)
        {
            return MonsterVisualRegistry.GetSpec(type).NativeFacingRight;
        }

        public static Color ResolveStatusTint(MonsterEntity entity, Color originalColor)
        {
            if (entity == null) return originalColor;
            if (entity.IsBossGroggy) return new Color(1.0f, 0.90f, 0.35f, 1f);
            if (entity.IsMarked) return new Color(1.0f, 0.42f, 0.78f);
            if (entity.IsChilled) return new Color(0.45f, 0.85f, 1.0f);
            if (entity.IsBurning) return new Color(1.0f, 0.55f, 0.35f);
            if (entity.IsShocked) return new Color(1.0f, 0.95f, 0.45f);
            return originalColor;
        }
    }
}

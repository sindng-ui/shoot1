using UnityEngine;
using HappyShoot.Domain.Entities;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Monsters
{
    /// <summary>
    /// Resolves per-MonsterType sprite/scale/shadow presets, jelly animation curves, native art facing, and status tints.
    /// </summary>
    public static class MonsterVisualPresetHelper
    {
        public static float ApplyMonsterSpriteAndShadow(MonsterType type, SpriteRenderer sr, GameObject shadowGo)
        {
            float baseScale;
            Vector3 shadowPos;
            Vector3 shadowScale;

            switch (type)
            {
                case MonsterType.Bat:
                    sr.sprite = SpriteHelper.GetOrCreateBatSprite();
                    baseScale = 1.2f; shadowPos = new Vector3(0f, -0.45f, 0f); shadowScale = new Vector3(0.9f, 0.45f, 1f);
                    break;
                case MonsterType.Skeleton:
                    sr.sprite = SpriteHelper.GetOrCreateSkeletonSprite();
                    baseScale = 1.4f; shadowPos = new Vector3(0f, -0.36f, 0f); shadowScale = new Vector3(1.2f, 0.6f, 1f);
                    break;
                case MonsterType.Golem:
                    sr.sprite = SpriteHelper.GetOrCreateGolemSprite();
                    baseScale = 2.0f; shadowPos = new Vector3(0f, -0.55f, 0f); shadowScale = new Vector3(2.0f, 0.95f, 1f);
                    break;
                case MonsterType.Boss:
                    sr.sprite = BossSpriteHelper.GetOrCreateBoss1Sprite();
                    baseScale = 3.2f; shadowPos = new Vector3(0f, -0.85f, 0f); shadowScale = new Vector3(3.2f, 1.4f, 1f);
                    break;
                case MonsterType.Boss2:
                    sr.sprite = BossSpriteHelper.GetOrCreateBoss2Sprite();
                    baseScale = 3.2f; shadowPos = new Vector3(0f, -0.85f, 0f); shadowScale = new Vector3(3.2f, 1.4f, 1f);
                    break;
                case MonsterType.FireImp:
                    sr.sprite = SpriteHelper.GetOrCreateFireImpSprite();
                    baseScale = 1.5f; shadowPos = new Vector3(0f, -0.35f, 0f); shadowScale = new Vector3(1.1f, 0.55f, 1f);
                    break;
                case MonsterType.ToxicSpider:
                    sr.sprite = SpriteHelper.GetOrCreateToxicSpiderSprite();
                    baseScale = 1.8f; shadowPos = new Vector3(0f, -0.40f, 0f); shadowScale = new Vector3(2.0f, 0.80f, 1f);
                    break;
                case MonsterType.DarkKnight:
                    sr.sprite = SpriteHelper.GetOrCreateDarkKnightSprite();
                    baseScale = 2.4f; shadowPos = new Vector3(0f, -0.60f, 0f); shadowScale = new Vector3(2.2f, 1.0f, 1f);
                    break;
                case MonsterType.Wraith:
                    sr.sprite = Phase3MonsterSpriteHelper.GetOrCreateWraithSprite();
                    baseScale = 1.4f; shadowPos = new Vector3(0f, -0.35f, 0f); shadowScale = new Vector3(1.1f, 0.5f, 1f);
                    break;
                case MonsterType.Necromancer:
                    sr.sprite = Phase3MonsterSpriteHelper.GetOrCreateNecromancerSprite();
                    baseScale = 1.6f; shadowPos = new Vector3(0f, -0.40f, 0f); shadowScale = new Vector3(1.3f, 0.6f, 1f);
                    break;
                case MonsterType.Abomination:
                    sr.sprite = Phase3MonsterSpriteHelper.GetOrCreateAbominationSprite();
                    baseScale = 2.3f; shadowPos = new Vector3(0f, -0.60f, 0f); shadowScale = new Vector3(2.2f, 1.0f, 1f);
                    break;
                case MonsterType.Reaper:
                    sr.sprite = Phase3MonsterSpriteHelper.GetOrCreateReaperSprite();
                    baseScale = 1.8f; shadowPos = new Vector3(0f, -0.45f, 0f); shadowScale = new Vector3(1.5f, 0.7f, 1f);
                    break;
                case MonsterType.Boss3:
                    sr.sprite = BossSpriteHelper.GetOrCreateBoss3Sprite();
                    baseScale = 3.6f; shadowPos = new Vector3(0f, -0.90f, 0f); shadowScale = new Vector3(3.6f, 1.5f, 1f);
                    break;
                case MonsterType.BatteringRamGolem:
                    sr.sprite = SiegeMonsterSpriteHelper.GetOrCreateBatteringRamGolemSprite();
                    baseScale = 2.4f; shadowPos = new Vector3(0f, -0.65f, 0f); shadowScale = new Vector3(2.4f, 1.1f, 1f);
                    break;
                case MonsterType.BomberGoblin:
                    sr.sprite = SiegeMonsterSpriteHelper.GetOrCreateBomberGoblinSprite();
                    baseScale = 1.3f; shadowPos = new Vector3(0f, -0.32f, 0f); shadowScale = new Vector3(1.2f, 0.55f, 1f);
                    break;
                case MonsterType.IroncladPhalanx:
                    sr.sprite = SiegeMonsterSpriteHelper.GetOrCreateIroncladPhalanxSprite();
                    baseScale = 1.8f; shadowPos = new Vector3(0f, -0.45f, 0f); shadowScale = new Vector3(1.7f, 0.75f, 1f);
                    break;
                case MonsterType.BoneMortar:
                    sr.sprite = SiegeMonsterSpriteHelper.GetOrCreateBoneMortarSprite();
                    baseScale = 1.6f; shadowPos = new Vector3(0f, -0.40f, 0f); shadowScale = new Vector3(1.5f, 0.65f, 1f);
                    break;
                case MonsterType.BossDreadJuggernaut:
                    sr.sprite = BalthazarSpriteHelper.GetDreadJuggernautSprite();
                    baseScale = 4.0f; shadowPos = new Vector3(0f, -0.95f, 0f); shadowScale = new Vector3(4.2f, 1.8f, 1f);
                    break;
                case MonsterType.BossBerserkBalthazar:
                    sr.sprite = BalthazarSpriteHelper.GetBerserkBalthazarSprite();
                    baseScale = 3.2f; shadowPos = new Vector3(0f, -0.75f, 0f); shadowScale = new Vector3(3.2f, 1.4f, 1f);
                    break;
                case MonsterType.PursuitGargoyle:
                    sr.sprite = CustomMonsterSpriteLoader.TryGetCustomMonsterSprite(MonsterType.PursuitGargoyle)
                        ?? Phase3MonsterSpriteHelper.GetOrCreateWraithSprite();
                    baseScale = 1.65f; shadowPos = new Vector3(0f, -0.45f, 0f); shadowScale = new Vector3(1.5f, 0.7f, 1f);
                    break;
                case MonsterType.MagmaSlime:
                    sr.sprite = Act3Act4MonsterSpriteHelper.GetSprite(type);
                    baseScale = 1.6f; shadowPos = new Vector3(0f, -0.35f, 0f); shadowScale = new Vector3(1.3f, 0.65f, 1f);
                    break;
                case MonsterType.ObsidianGolem:
                    sr.sprite = Act3Act4MonsterSpriteHelper.GetSprite(type);
                    baseScale = 2.4f; shadowPos = new Vector3(0f, -0.60f, 0f); shadowScale = new Vector3(2.3f, 1.05f, 1f);
                    break;
                case MonsterType.CinderWyvern:
                    sr.sprite = Act3Act4MonsterSpriteHelper.GetSprite(type);
                    baseScale = 1.85f; shadowPos = new Vector3(0f, -0.50f, 0f); shadowScale = new Vector3(1.6f, 0.7f, 1f);
                    break;
                case MonsterType.BossIgnisLord:
                    sr.sprite = Act3Act4MonsterSpriteHelper.GetSprite(type);
                    baseScale = 3.9f; shadowPos = new Vector3(0f, -0.95f, 0f); shadowScale = new Vector3(3.8f, 1.6f, 1f);
                    break;
                case MonsterType.VoidStalker:
                    sr.sprite = Act3Act4MonsterSpriteHelper.GetSprite(type);
                    baseScale = 1.65f; shadowPos = new Vector3(0f, -0.40f, 0f); shadowScale = new Vector3(1.35f, 0.65f, 1f);
                    break;
                case MonsterType.RiftWeaver:
                    sr.sprite = Act3Act4MonsterSpriteHelper.GetSprite(type);
                    baseScale = 1.75f; shadowPos = new Vector3(0f, -0.42f, 0f); shadowScale = new Vector3(1.45f, 0.68f, 1f);
                    break;
                case MonsterType.AbyssalKnight:
                    sr.sprite = Act3Act4MonsterSpriteHelper.GetSprite(type);
                    baseScale = 2.45f; shadowPos = new Vector3(0f, -0.62f, 0f); shadowScale = new Vector3(2.3f, 1.05f, 1f);
                    break;
                case MonsterType.BossOblivionEmperor:
                    sr.sprite = Act3Act4MonsterSpriteHelper.GetSprite(type);
                    baseScale = 4.2f; shadowPos = new Vector3(0f, -1.0f, 0f); shadowScale = new Vector3(4.0f, 1.7f, 1f);
                    break;
                case MonsterType.Slime:
                default:
                    sr.sprite = SpriteHelper.GetOrCreateSlimeSprite();
                    baseScale = 1.4f; shadowPos = new Vector3(0f, -0.32f, 0f); shadowScale = new Vector3(1.2f, 0.6f, 1f);
                    break;
            }

            if (shadowGo != null)
            {
                shadowGo.transform.localPosition = shadowPos;
                shadowGo.transform.localScale = shadowScale;
            }
            sr.color = Color.white;
            return baseScale;
        }

        public static void EvaluateIdleJellyMotion(MonsterType type, float animTimer, out float squashX, out float squashY, out float tiltZ)
        {
            squashX = 0f;
            squashY = 0f;
            tiltZ = 0f;

            switch (type)
            {
                case MonsterType.Slime:
                    float hop = Mathf.Abs(Mathf.Sin(animTimer * 1.4f));
                    squashY = (hop - 0.5f) * 0.16f;
                    squashX = -squashY * 0.7f;
                    break;
                case MonsterType.Bat:
                    float flutter = Mathf.Sin(animTimer * 2.2f);
                    squashY = flutter * 0.12f;
                    squashX = -squashY * 0.5f;
                    tiltZ = flutter * 6f;
                    break;
                case MonsterType.Skeleton:
                    float waddle = Mathf.Sin(animTimer * 1.1f);
                    tiltZ = waddle * 4.0f;
                    squashY = Mathf.Abs(waddle) * 0.05f;
                    squashX = -squashY * 0.4f;
                    break;
                case MonsterType.Golem:
                    float golemStep = Mathf.Sin(animTimer * 0.65f);
                    tiltZ = golemStep * 2.0f;
                    float stompImpact = Mathf.Max(0f, Mathf.Sin(animTimer * 1.3f));
                    squashY = -stompImpact * 0.05f;
                    squashX = stompImpact * 0.04f;
                    break;
                case MonsterType.Boss:
                case MonsterType.Boss2:
                case MonsterType.Boss3:
                case MonsterType.BossIgnisLord:
                case MonsterType.BossOblivionEmperor:
                    float pulse = Mathf.Sin(animTimer * 0.75f);
                    squashY = pulse * 0.09f;
                    squashX = -pulse * 0.06f;
                    break;
                case MonsterType.FireImp:
                    float impBob = Mathf.Sin(animTimer * 1.2f);
                    squashY = impBob * 0.06f;
                    squashX = -squashY * 0.5f;
                    tiltZ = Mathf.Sin(animTimer * 0.9f) * 3.5f;
                    break;
                case MonsterType.ToxicSpider:
                    float crawl = Mathf.Sin(animTimer * 1.6f);
                    squashY = Mathf.Abs(crawl) * 0.03f;
                    squashX = -squashY * 0.3f;
                    tiltZ = crawl * 1.5f;
                    break;
                case MonsterType.DarkKnight:
                    float stomp = Mathf.Sin(animTimer * 1.2f);
                    squashY = Mathf.Abs(stomp) * 0.06f;
                    squashX = -squashY * 0.4f;
                    tiltZ = stomp * 3f;
                    break;
                case MonsterType.BatteringRamGolem:
                    float ramStep = Mathf.Sin(animTimer * 0.9f);
                    tiltZ = ramStep * 3.0f;
                    squashY = Mathf.Abs(ramStep) * 0.08f;
                    squashX = -squashY * 0.4f;
                    break;
                case MonsterType.BomberGoblin:
                    float bombHop = Mathf.Sin(animTimer * 2.0f);
                    tiltZ = bombHop * 7.0f;
                    squashY = (Mathf.Abs(bombHop) - 0.5f) * 0.15f;
                    squashX = -squashY * 0.6f;
                    break;
                case MonsterType.IroncladPhalanx:
                    float shieldMarch = Mathf.Sin(animTimer * 0.8f);
                    tiltZ = shieldMarch * 1.5f;
                    squashY = Mathf.Abs(shieldMarch) * 0.04f;
                    squashX = -squashY * 0.3f;
                    break;
                case MonsterType.BoneMortar:
                    float mortStep = Mathf.Sin(animTimer * 1.0f);
                    tiltZ = mortStep * 3.5f;
                    squashY = Mathf.Abs(mortStep) * 0.05f;
                    squashX = -squashY * 0.4f;
                    break;
            }
        }

        public static bool IsOriginalArtFacingRight(MonsterType type)
        {
            return type == MonsterType.Skeleton
                || type == MonsterType.Golem
                || type == MonsterType.FireImp
                || type == MonsterType.BatteringRamGolem
                || type == MonsterType.BomberGoblin
                || type == MonsterType.IroncladPhalanx
                || type == MonsterType.BoneMortar;
        }

        public static Color ResolveStatusTint(MonsterEntity entity, Color originalColor)
        {
            if (entity == null) return originalColor;
            if (entity.IsMarked) return new Color(1.0f, 0.42f, 0.78f);
            if (entity.IsChilled) return new Color(0.45f, 0.85f, 1.0f);
            if (entity.IsBurning) return new Color(1.0f, 0.55f, 0.35f);
            if (entity.IsShocked) return new Color(1.0f, 0.95f, 0.45f);
            return originalColor;
        }
    }
}

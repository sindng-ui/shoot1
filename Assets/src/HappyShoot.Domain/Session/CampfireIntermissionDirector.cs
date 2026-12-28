using System;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Gems;
using HappyShoot.Domain.LevelDesign;
using HappyShoot.Domain.Progression;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Session
{
    public readonly struct CampfireActBriefing
    {
        public readonly GameAct TargetAct;
        public readonly string ActNameKo;
        public readonly string MidBossNameKo;
        public readonly string FinalBossNameKo;
        public readonly string TacticalTipKo;
        public readonly string LeaderBattleCryKo;

        public CampfireActBriefing(
            GameAct targetAct,
            string actNameKo,
            string midBossNameKo,
            string finalBossNameKo,
            string tacticalTipKo,
            string leaderBattleCryKo)
        {
            TargetAct = targetAct;
            ActNameKo = actNameKo;
            MidBossNameKo = midBossNameKo;
            FinalBossNameKo = finalBossNameKo;
            TacticalTipKo = tacticalTipKo;
            LeaderBattleCryKo = leaderBattleCryKo;
        }
    }

    public readonly struct CampfireShopOffer
    {
        public readonly int SlotIndex;
        public readonly string TitleKo;
        public readonly string DescriptionKo;
        public readonly int GoldCost;
        public readonly bool Purchased;

        public CampfireShopOffer(int slotIndex, string titleKo, string descriptionKo, int goldCost, bool purchased = false)
        {
            SlotIndex = slotIndex;
            TitleKo = titleKo;
            DescriptionKo = descriptionKo;
            GoldCost = goldCost;
            Purchased = purchased;
        }

        public CampfireShopOffer WithPurchased() =>
            new CampfireShopOffer(SlotIndex, TitleKo, DescriptionKo, GoldCost, purchased: true);
    }

    /// <summary>
    /// Zero-GC Pure Domain director for Killer Feature #3 (Campfire Intermission between continuous Acts)
    /// and Bonus A (20s "Campfire Warmth" departure buff + leader battle cry).
    /// </summary>
    public sealed class CampfireIntermissionDirector
    {
        public const float DefaultDurationSeconds = 15.0f;
        public const float WarmthBuffDurationSeconds = 20.0f;
        public const int ShopOfferCount = 3;

        private readonly CampfireShopOffer[] _offers = new CampfireShopOffer[ShopOfferCount];

        public bool IsActive { get; private set; }
        public GameAct NextAct { get; private set; } = GameAct.Act2;
        public float RemainingSeconds { get; private set; }
        public CampfireActBriefing ActiveBriefing { get; private set; }
        public int PurchasesThisStop { get; private set; }

        public CampfireShopOffer GetOffer(int slotIndex)
        {
            if ((uint)slotIndex >= ShopOfferCount) return default;
            return _offers[slotIndex];
        }

        public static CampfireActBriefing GetBriefingForAct(GameAct nextAct)
        {
            switch (nextAct)
            {
                case GameAct.Act2:
                    return new CampfireActBriefing(
                        GameAct.Act2, "Act 2: 아케인 요새 수호", "공성 돌격대 & 철갑 방패병", "강철 군주 발타자르",
                        "코어 수리 키트를 확보하고 시즈 레이저를 몸으로 막아 브레이크를 노리세요!",
                        "불빛은 꺼지지 않는다 — 아케인 요새를 끝까지 지켜내자!");
                case GameAct.Act3:
                    return new CampfireActBriefing(
                        GameAct.Act3, "Act 3: 화산 심연 (4.5분)", "마그마 콜로서스 (115초)", "화산 군주 이그니스 (240초)",
                        "냉각 수정으로 용암 피해를 무효화하고 화상 적에게 빙결·번개로 융해/과부하를 터뜨리세요!",
                        "작열하는 칼데라라도 우리 원정대의 기세를 꺾을 순 없다!");
                case GameAct.Act4:
                    return new CampfireActBriefing(
                        GameAct.Act4, "Act 4: 공허 성채 최종 결전 (5분)", "공허 집행관 (130초)", "공허 황제 오블리비온 (265초)",
                        "차원 안정기와 공허 균열 파괴로 태그-인 쿨다운을 초기화하며 트라이니티 버스트를 연계하세요!",
                        "드디어 마지막 관문이다 — 모든 힘을 모아 공허를 종결하자!");
                default:
                    return new CampfireActBriefing(
                        GameAct.Act1, "Act 1: 어둠의 숲 던전", "고블린 킹 & 드래곤 핀드", "아크리치 말라카르",
                        "고대 피뢰침과 태그-인 공명으로 보스 브레이크를 유도하세요!",
                        "모닥불의 온기를 품고 다시 전장으로!");
            }
        }

        public void BeginIntermission(GameAct nextAct, ExpeditionParty party, float durationSeconds = DefaultDurationSeconds)
        {
            IsActive = true;
            NextAct = nextAct;
            RemainingSeconds = Math.Max(1.0f, durationSeconds);
            ActiveBriefing = GetBriefingForAct(nextAct);
            PurchasesThisStop = 0;

            // Free campfire rest: full heal + revive + Bonus A 20s Campfire Warmth buff!
            if (party != null)
            {
                party.UnlockAllAndFullHealForNextAct();
                var slots = party.Slots;
                for (int i = 0; i < slots.Count; i++)
                {
                    var hero = slots[i]?.Hero;
                    if (hero != null && !hero.IsDead)
                    {
                        hero.SetCampfireWarmthBuff(WarmthBuffDurationSeconds);
                    }
                }
            }

            _offers[0] = new CampfireShopOffer(0, "야영 성물 보급", "해금된 고대 성물 1종 즉시 장착", 280);
            _offers[1] = new CampfireShopOffer(1, "무기 연마 +2Lv", "리더 주력 스킬 레벨 2 강화", 180);
            _offers[2] = new CampfireShopOffer(2, "보석 보급 팩", "보너스 보석 2개 즉시 지급", 150);
        }

        public bool TryPurchaseOffer(
            int slotIndex,
            GameSessionEntity session,
            ExpeditionParty party,
            RelicManager relics,
            GemManager gemManager,
            FeverGaugeSystem fever = null,
            Action<PlayerEntity> onSkillBoost = null)
        {
            if (!IsActive || (uint)slotIndex >= ShopOfferCount || session == null) return false;
            CampfireShopOffer offer = _offers[slotIndex];
            if (offer.Purchased) return false;
            if (!session.TrySpendGold(offer.GoldCost)) return false;

            _offers[slotIndex] = offer.WithPurchased();
            PurchasesThisStop++;

            PlayerEntity leader = party?.ActiveLeader;
            if (slotIndex == 0)
            {
                var rolled = relics?.RollAvailableRelic();
                if (rolled != null) relics.TryEquipRelic(rolled.Id, leader, fever);
                else onSkillBoost?.Invoke(leader);
            }
            else if (slotIndex == 1)
            {
                onSkillBoost?.Invoke(leader);
            }
            else if (slotIndex == 2 && gemManager != null)
            {
                Vector2D pos = leader != null ? leader.Position : Vector2D.Zero;
                gemManager.SpawnGemStone(pos + new Vector2D(-0.3f, 0f), GemType.Ruby);
                gemManager.SpawnGemStone(pos + new Vector2D(0.3f, 0f), GemType.Amethyst);
            }
            return true;
        }

        /// <summary>
        /// Advances the 15s campfire countdown. Returns true once when the countdown completes.
        /// </summary>
        public bool Tick(float unscaledDt)
        {
            if (!IsActive || unscaledDt <= 0f) return false;
            RemainingSeconds -= unscaledDt;
            if (RemainingSeconds <= 0f)
            {
                RemainingSeconds = 0f;
                IsActive = false;
                return true;
            }
            return false;
        }

        public void ConfirmDepartNow()
        {
            IsActive = false;
            RemainingSeconds = 0f;
        }

        public void Reset()
        {
            IsActive = false;
            RemainingSeconds = 0f;
            PurchasesThisStop = 0;
        }
    }
}

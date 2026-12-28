using System;
using System.Collections.Generic;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Forge;
using HappyShoot.Domain.Gems;
using HappyShoot.Domain.Progression;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.LevelDesign
{
    public interface IStrategicEventPolicy
    {
        float MerchantSpawnTimeSeconds { get; }
        float MerchantStayDurationSeconds { get; }
        float TrialSpawnTimeSeconds { get; }
        float TrialHoldRadius { get; }
        float TrialRequiredSeconds { get; }
        float TrialPurificationRadius { get; }
        float BloodPactSpawnTimeSeconds { get; }
        float BloodPactMaxHpLossRatio { get; }
        float BloodPactAttackBonus { get; }
        float BloodPactCritBonus { get; }
    }

    public sealed class DefaultStrategicEventPolicy : IStrategicEventPolicy
    {
        public static readonly DefaultStrategicEventPolicy Instance = new DefaultStrategicEventPolicy();

        public float MerchantSpawnTimeSeconds => 90.0f;
        public float MerchantStayDurationSeconds => 25.0f;
        public float TrialSpawnTimeSeconds => 140.0f;
        public float TrialHoldRadius => 6.0f;
        public float TrialRequiredSeconds => 15.0f;
        public float TrialPurificationRadius => 8.0f;
        public float BloodPactSpawnTimeSeconds => 175.0f;
        public float BloodPactMaxHpLossRatio => 0.20f;
        public float BloodPactAttackBonus => 0.28f;
        public float BloodPactCritBonus => 0.12f;
    }

    /// <summary>
    /// Zero-GC Pure C# orchestrator for Phase 18 Strategic Risk-Reward Events:
    /// 1) Wandering Arcane Merchant (Phase 2 in-run gold sink: 3 offers, 25s stay)
    /// 2) Trial Monolith (15s 6m zone hold -> Legendary card + 3 Gems + Bonus B 8m Purification Shockwave & Vacuum)
    /// 3) Blood Pact Altar (1x per run: -20% MaxHP <-> +28% AP & +12% Crit permanently)
    /// </summary>
    public sealed class StrategicEventDirector
    {
        public const int MerchantOfferCount = 3;
        public const float BeaconInteractRadius = 2.0f;

        private readonly IStrategicEventPolicy _policy;
        private readonly EventBus _eventBus;
        private readonly MerchantOfferItem[] _merchantOffers = new MerchantOfferItem[MerchantOfferCount];
        private readonly List<ISpatialEntity> _queryBuffer = new List<ISpatialEntity>(64);

        private float _runElapsed;
        private bool _merchantSpawnedThisRun;
        private bool _trialSpawnedThisRun;
        private bool _bloodPactSpawnedThisRun;
        private bool _merchantPromptCooldown;
        private bool _bloodPactPromptCooldown;

        // Active world beacon states (0-GC struct-like fields)
        public bool IsMerchantActive { get; private set; }
        public Vector2D MerchantPosition { get; private set; }
        public float MerchantRemainingSeconds { get; private set; }

        public bool IsTrialActive { get; private set; }
        public Vector2D TrialPosition { get; private set; }
        public float TrialHoldElapsed { get; private set; }
        public float TrialProgressNormalized => _policy.TrialRequiredSeconds > 0f
            ? Math.Clamp(TrialHoldElapsed / _policy.TrialRequiredSeconds, 0f, 1f) : 0f;
        public bool TrialCompletedThisRun { get; private set; }

        public bool IsBloodPactActive { get; private set; }
        public Vector2D BloodPactPosition { get; private set; }
        public bool BloodPactAcceptedThisRun { get; private set; }

        public IStrategicEventPolicy Policy => _policy;
        public Action<Vector2D> OnTrialLegendaryCardRequested;

        public StrategicEventDirector(IStrategicEventPolicy policy = null, EventBus eventBus = null)
        {
            _policy = policy ?? DefaultStrategicEventPolicy.Instance;
            _eventBus = eventBus;
            ResetMerchantOffers(useEvolutionOffer: false);
        }

        public MerchantOfferItem GetMerchantOffer(int slotIndex)
        {
            if ((uint)slotIndex >= MerchantOfferCount) return default;
            return _merchantOffers[slotIndex];
        }

        public void Reset()
        {
            _runElapsed = 0f;
            _merchantSpawnedThisRun = false;
            _trialSpawnedThisRun = false;
            _bloodPactSpawnedThisRun = false;
            _merchantPromptCooldown = false;
            _bloodPactPromptCooldown = false;
            IsMerchantActive = false;
            MerchantRemainingSeconds = 0f;
            IsTrialActive = false;
            TrialHoldElapsed = 0f;
            TrialCompletedThisRun = false;
            IsBloodPactActive = false;
            BloodPactAcceptedThisRun = false;
            ResetMerchantOffers(useEvolutionOffer: false);
        }

        public void SpawnWanderingMerchant(Vector2D position, bool includeEvolutionPassiveOffer = false)
        {
            _merchantSpawnedThisRun = true;
            IsMerchantActive = true;
            MerchantPosition = position;
            MerchantRemainingSeconds = _policy.MerchantStayDurationSeconds;
            _merchantPromptCooldown = false;
            ResetMerchantOffers(includeEvolutionPassiveOffer);

            _eventBus?.Publish(new StrategicEventSpawnedEvent(StrategicEventKind.WanderingMerchant, position, MerchantRemainingSeconds));
            _eventBus?.Publish(new BattleBannerEvent(
                "방랑 마법 상인 등장!", "25초간 체류합니다 — 인런 골드로 성물·스킬 강화를 구매하세요!", "shop", 2.8f, colorTheme: 4));
        }

        public void SpawnTrialMonolith(Vector2D position)
        {
            _trialSpawnedThisRun = true;
            IsTrialActive = true;
            TrialPosition = position;
            TrialHoldElapsed = 0f;

            _eventBus?.Publish(new StrategicEventSpawnedEvent(StrategicEventKind.TrialMonolith, position, _policy.TrialRequiredSeconds));
            _eventBus?.Publish(new BattleBannerEvent(
                "시련의 비석 출현!", "반경 6m 영역을 15초간 사수하면 전설 카드 + 3색 보석 확정!", "warning", 2.8f, colorTheme: 2));
        }

        public void SpawnBloodPactAltar(Vector2D position)
        {
            if (BloodPactAcceptedThisRun) return;
            _bloodPactSpawnedThisRun = true;
            IsBloodPactActive = true;
            BloodPactPosition = position;
            _bloodPactPromptCooldown = false;

            _eventBus?.Publish(new StrategicEventSpawnedEvent(StrategicEventKind.BloodPactAltar, position, 45.0f));
            _eventBus?.Publish(new BattleBannerEvent(
                "피의 계약 제단 발견!", "최대 체력 -20% 희생 ↔ 영구 공격력 +28% · 치명타 +12%!", "skull", 2.8f, colorTheme: 1));
        }

        public void Update(
            float dt,
            PlayerEntity leader,
            ISpatialGrid2D monsterGrid,
            GemManager gemManager,
            GameSessionEntity session,
            bool allowAutoSchedule = true)
        {
            if (dt <= 0f || leader == null || leader.IsDead) return;
            _runElapsed += dt;

            if (allowAutoSchedule)
            {
                if (!_merchantSpawnedThisRun && _runElapsed >= _policy.MerchantSpawnTimeSeconds)
                {
                    SpawnWanderingMerchant(leader.Position + new Vector2D(5.5f, 2.0f));
                }
                if (!_trialSpawnedThisRun && _runElapsed >= _policy.TrialSpawnTimeSeconds)
                {
                    SpawnTrialMonolith(leader.Position + new Vector2D(-5.5f, 3.0f));
                }
                if (!_bloodPactSpawnedThisRun && !BloodPactAcceptedThisRun && _runElapsed >= _policy.BloodPactSpawnTimeSeconds)
                {
                    SpawnBloodPactAltar(leader.Position + new Vector2D(5.0f, -3.5f));
                }
            }

            Vector2D playerPos = leader.Position;
            float interactR2 = BeaconInteractRadius * BeaconInteractRadius;

            // 1. Wandering Merchant
            if (IsMerchantActive)
            {
                MerchantRemainingSeconds -= dt;
                if (MerchantRemainingSeconds <= 0f)
                {
                    IsMerchantActive = false;
                    MerchantRemainingSeconds = 0f;
                }
                else
                {
                    bool inRange = Vector2D.SqrDistance(playerPos, MerchantPosition) <= interactR2;
                    if (inRange && !_merchantPromptCooldown)
                    {
                        _merchantPromptCooldown = true;
                        _eventBus?.Publish(new MerchantModalRequestedEvent(MerchantPosition));
                    }
                    else if (!inRange && Vector2D.SqrDistance(playerPos, MerchantPosition) > (BeaconInteractRadius + 1.5f) * (BeaconInteractRadius + 1.5f))
                    {
                        _merchantPromptCooldown = false;
                    }
                }
            }

            // 2. Trial Monolith (15s King-of-the-Hill hold inside 6.0m)
            if (IsTrialActive)
            {
                float r2 = _policy.TrialHoldRadius * _policy.TrialHoldRadius;
                bool inside = Vector2D.SqrDistance(playerPos, TrialPosition) <= r2;
                if (inside)
                {
                    TrialHoldElapsed += dt;
                    if (TrialHoldElapsed >= _policy.TrialRequiredSeconds)
                    {
                        CompleteTrialMonolith(leader, monsterGrid, gemManager);
                    }
                }
                else if (TrialHoldElapsed > 0f)
                {
                    TrialHoldElapsed = Math.Max(0f, TrialHoldElapsed - dt * 0.35f);
                }
            }

            // 3. Blood Pact Altar
            if (IsBloodPactActive)
            {
                bool inRange = Vector2D.SqrDistance(playerPos, BloodPactPosition) <= interactR2;
                if (inRange && !_bloodPactPromptCooldown)
                {
                    _bloodPactPromptCooldown = true;
                    _eventBus?.Publish(new BloodPactModalRequestedEvent(BloodPactPosition));
                }
                else if (!inRange && Vector2D.SqrDistance(playerPos, BloodPactPosition) > (BeaconInteractRadius + 1.5f) * (BeaconInteractRadius + 1.5f))
                {
                    _bloodPactPromptCooldown = false;
                }
            }
        }

        public bool TryPurchaseMerchantOffer(
            int slotIndex,
            GameSessionEntity session,
            ExpeditionParty party,
            RelicManager relics,
            FeverGaugeSystem fever = null,
            Action<PlayerEntity> onSkillBoost = null)
        {
            if (!IsMerchantActive || (uint)slotIndex >= MerchantOfferCount || session == null) return false;
            MerchantOfferItem offer = _merchantOffers[slotIndex];
            if (offer.Purchased) return false;
            if (!session.TrySpendGold(offer.GoldCost)) return false;

            _merchantOffers[slotIndex] = offer.WithPurchased();
            PlayerEntity leader = party?.ActiveLeader;

            switch (offer.Kind)
            {
                case MerchantOfferKind.RandomRelic:
                    var rolled = relics?.RollAvailableRelic();
                    if (rolled != null)
                    {
                        relics.TryEquipRelic(rolled.Id, leader, fever);
                    }
                    else
                    {
                        // Fallback if all 3 relic slots are full: +20% permanent gold-refunded skill boost
                        onSkillBoost?.Invoke(leader);
                    }
                    break;

                case MerchantOfferKind.SkillLevelBoost:
                    onSkillBoost?.Invoke(leader);
                    break;

                case MerchantOfferKind.PartyFullHealAndRevive:
                    party?.UnlockAllAndFullHealForNextAct();
                    if (party == null && leader != null) leader.Heal(leader.Stats.MaxHealth);
                    break;

                case MerchantOfferKind.EvolutionPassiveSupply:
                    onSkillBoost?.Invoke(leader);
                    break;
            }

            _eventBus?.Publish(new StrategicEventCompletedEvent(StrategicEventKind.WanderingMerchant, MerchantPosition, offer.GoldCost, 0));
            _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.ChestOpen, 0.95f));
            return true;
        }

        public bool TryAcceptBloodPact(PlayerEntity leader)
        {
            if (!IsBloodPactActive || BloodPactAcceptedThisRun || leader == null || leader.IsDead) return false;
            if (!leader.ApplyBloodPact(_policy.BloodPactMaxHpLossRatio, _policy.BloodPactAttackBonus, _policy.BloodPactCritBonus))
            {
                return false;
            }

            BloodPactAcceptedThisRun = true;
            IsBloodPactActive = false;
            _eventBus?.Publish(new StrategicEventCompletedEvent(StrategicEventKind.BloodPactAltar, BloodPactPosition));
            _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.SupernovaBlast, 1.0f));
            _eventBus?.Publish(new BattleBannerEvent(
                "피의 계약 체결!", "최대 체력 -20% ↔ 영구 공격력 +28% · 치명타 +12% 각성!", "skull", 2.8f, colorTheme: 1));
            return true;
        }

        public void DeclineBloodPact()
        {
            IsBloodPactActive = false;
        }

        private void CompleteTrialMonolith(PlayerEntity leader, ISpatialGrid2D monsterGrid, GemManager gemManager)
        {
            Vector2D origin = TrialPosition;
            IsTrialActive = false;
            TrialCompletedThisRun = true;

            // Bonus B: 8m Purification Shockwave + outward knockback + 12m instant Vacuum!
            if (monsterGrid != null)
            {
                float dmg = 340f * (leader != null ? leader.Stats.AttackPowerMultiplier : 1.0f);
                int count = monsterGrid.QueryRadiusNonAlloc(origin, _policy.TrialPurificationRadius, _queryBuffer);
                for (int i = 0; i < count; i++)
                {
                    if (_queryBuffer[i] is MonsterEntity m && m.IsActive && !m.IsDead)
                    {
                        Vector2D diff = m.Position - origin;
                        Vector2D push = diff.SqrMagnitude > 0.001f ? diff.Normalized : Vector2D.Right;
                        m.ApplyDisplacement(push * 2.5f);
                        CombatHitResolver.ResolveHit(
                            leader, m, dmg, DamageType.Lightning, origin, monsterGrid,
                            _eventBus, RuneModifiers.None, "trial_monolith_blast", isBonusProc: true);
                    }
                }
            }

            if (gemManager != null)
            {
                gemManager.SpawnGemStone(origin + new Vector2D(-0.5f, 0.3f), GemType.Ruby);
                gemManager.SpawnGemStone(origin + new Vector2D(0.5f, 0.3f), GemType.Emerald);
                gemManager.SpawnGemStone(origin + new Vector2D(0f, -0.5f), GemType.Amethyst);
                gemManager.TriggerRadiusVacuum(origin, 12.0f);
            }

            _eventBus?.Publish(new FireballExplodedEvent(origin, _policy.TrialPurificationRadius, 340f));
            _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.SupernovaBlast, 1.15f));
            _eventBus?.Publish(new StrategicEventCompletedEvent(StrategicEventKind.TrialMonolith, origin, 0, gemsAwarded: 3));
            _eventBus?.Publish(new BattleBannerEvent(
                "시련의 비석 완수!", "정화 충격파 + 3색 보석 3개 & 전설 보상 획득!", "trophy", 3.0f, colorTheme: 4));
            OnTrialLegendaryCardRequested?.Invoke(origin);
        }

        private void ResetMerchantOffers(bool useEvolutionOffer)
        {
            _merchantOffers[0] = new MerchantOfferItem(0, MerchantOfferKind.RandomRelic, "고대 성물 보급", "해금된 성물 1종 즉시 장착", 300);
            _merchantOffers[1] = new MerchantOfferItem(1, MerchantOfferKind.SkillLevelBoost, "주력 스킬 강화 +2Lv", "리더 주력 스킬 레벨 2 상승", 200);
            _merchantOffers[2] = useEvolutionOffer
                ? new MerchantOfferItem(2, MerchantOfferKind.EvolutionPassiveSupply, "진화 패시브 보급", "추가 패시브/스킬 보급", 220)
                : new MerchantOfferItem(2, MerchantOfferKind.PartyFullHealAndRevive, "파티 풀회복 + 부활", "전원 HP 100% 회복 및 부활", 120);
        }
    }
}

using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Events
{
    public enum StrategicEventKind
    {
        WanderingMerchant = 0,
        TrialMonolith = 1,
        BloodPactAltar = 2
    }

    public enum MerchantOfferKind
    {
        RandomRelic = 0,
        SkillLevelBoost = 1,
        PartyFullHealAndRevive = 2,
        EvolutionPassiveSupply = 3
    }

    public readonly struct MerchantOfferItem
    {
        public readonly int SlotIndex;
        public readonly MerchantOfferKind Kind;
        public readonly string TitleKo;
        public readonly string DescriptionKo;
        public readonly int GoldCost;
        public readonly bool Purchased;

        public MerchantOfferItem(
            int slotIndex,
            MerchantOfferKind kind,
            string titleKo,
            string descriptionKo,
            int goldCost,
            bool purchased = false)
        {
            SlotIndex = slotIndex;
            Kind = kind;
            TitleKo = titleKo;
            DescriptionKo = descriptionKo;
            GoldCost = goldCost;
            Purchased = purchased;
        }

        public MerchantOfferItem WithPurchased() =>
            new MerchantOfferItem(SlotIndex, Kind, TitleKo, DescriptionKo, GoldCost, purchased: true);
    }

    public readonly struct StrategicEventSpawnedEvent : IDomainEvent
    {
        public readonly StrategicEventKind Kind;
        public readonly Vector2D Position;
        public readonly float DurationSeconds;

        public StrategicEventSpawnedEvent(StrategicEventKind kind, Vector2D position, float durationSeconds)
        {
            Kind = kind;
            Position = position;
            DurationSeconds = durationSeconds;
        }
    }

    public readonly struct StrategicEventCompletedEvent : IDomainEvent
    {
        public readonly StrategicEventKind Kind;
        public readonly Vector2D Position;
        public readonly int GoldSpent;
        public readonly int GemsAwarded;

        public StrategicEventCompletedEvent(StrategicEventKind kind, Vector2D position, int goldSpent = 0, int gemsAwarded = 0)
        {
            Kind = kind;
            Position = position;
            GoldSpent = goldSpent;
            GemsAwarded = gemsAwarded;
        }
    }

    public readonly struct MerchantModalRequestedEvent : IDomainEvent
    {
        public readonly Vector2D Position;
        public MerchantModalRequestedEvent(Vector2D position) { Position = position; }
    }

    public readonly struct BloodPactModalRequestedEvent : IDomainEvent
    {
        public readonly Vector2D Position;
        public BloodPactModalRequestedEvent(Vector2D position) { Position = position; }
    }
}

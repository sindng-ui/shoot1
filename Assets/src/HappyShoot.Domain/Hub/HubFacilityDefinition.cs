using System;
using System.Collections.Generic;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Hub
{
    public enum HubFacilityType
    {
        Campfire = 0,
        BattlePortal = 1,
        MagicForge = 2,
        ExpeditionShop = 3,
        ConstellationAltar = 4,
        TrophyBoard = 5,
        TrainingYard = 6,
        ExpansionSlot = 7
    }

    /// <summary>
    /// Immutable data-driven descriptor for an interactive facility inside the Playable Hub Sanctuary.
    /// Allows future village content to be registered cleanly without modifying core hub orchestration.
    /// </summary>
    public sealed class HubFacilityDefinition
    {
        public string Id { get; }
        public HubFacilityType Type { get; }
        public string DisplayName { get; }
        public string PromptVerb { get; }
        public string Subtitle { get; }
        public Vector2D Position { get; }
        public float InteractRadius { get; }
        public int IslandId { get; }
        public bool RequiresBoss3Clear { get; }
        public bool IsExtensionSlot { get; }
        public string CustomActionId { get; }

        public HubFacilityDefinition(
            string id,
            HubFacilityType type,
            string displayName,
            string promptVerb,
            string subtitle,
            Vector2D position,
            float interactRadius,
            int islandId = 0,
            bool requiresBoss3Clear = false,
            bool isExtensionSlot = false,
            string customActionId = null)
        {
            Id = string.IsNullOrEmpty(id) ? throw new ArgumentException("Facility id cannot be empty.", nameof(id)) : id;
            Type = type;
            DisplayName = displayName ?? string.Empty;
            PromptVerb = promptVerb ?? string.Empty;
            Subtitle = subtitle ?? string.Empty;
            Position = position;
            InteractRadius = interactRadius > 0.25f ? interactRadius : 2.0f;
            IslandId = islandId;
            RequiresBoss3Clear = requiresBoss3Clear;
            IsExtensionSlot = isExtensionSlot;
            CustomActionId = customActionId ?? string.Empty;
        }
    }

    /// <summary>
    /// Data-driven registry holding all interactive facilities in the World-Tree Sky Sanctuary (Concept C).
    /// Supports dynamic plug-in registration for future village buildings and satellite islands.
    /// </summary>
    public sealed class HubFacilityRegistry
    {
        private readonly List<HubFacilityDefinition> _facilities = new List<HubFacilityDefinition>(16);

        public IReadOnlyList<HubFacilityDefinition> Facilities => _facilities;

        public static HubFacilityRegistry CreateDefaultWorldTreeSanctuary()
        {
            var registry = new HubFacilityRegistry();
            registry.RegisterFacility(new HubFacilityDefinition(
                id: "campfire",
                type: HubFacilityType.Campfire,
                displayName: "원정대 모닥불",
                promptVerb: "원정대 편성",
                subtitle: "선발 리더 & 시작 마법",
                position: new Vector2D(0f, 0.05f),
                interactRadius: 2.1f,
                islandId: 0));

            registry.RegisterFacility(new HubFacilityDefinition(
                id: "battle_portal",
                type: HubFacilityType.BattlePortal,
                displayName: "차원 전장 포탈",
                promptVerb: "즉시 출격",
                subtitle: "진입 즉시 출격 · [R] 전장 변경",
                position: new Vector2D(0f, 3.85f),
                interactRadius: 2.3f,
                islandId: 0));

            registry.RegisterFacility(new HubFacilityDefinition(
                id: "magic_forge",
                type: HubFacilityType.MagicForge,
                displayName: "마법 대장간",
                promptVerb: "대장간 열기",
                subtitle: "룬 각인 & 보석 교환",
                position: new Vector2D(-4.9f, 0.95f),
                interactRadius: 2.3f,
                islandId: 0));

            registry.RegisterFacility(new HubFacilityDefinition(
                id: "expedition_shop",
                type: HubFacilityType.ExpeditionShop,
                displayName: "원정대 보급 마차",
                promptVerb: "공용 강화",
                subtitle: "골드 영구 업그레이드",
                position: new Vector2D(5.1f, 0.85f),
                interactRadius: 2.3f,
                islandId: 0));

            registry.RegisterFacility(new HubFacilityDefinition(
                id: "trophy_board",
                type: HubFacilityType.TrophyBoard,
                displayName: "영광의 트로피 비석",
                promptVerb: "도전과제",
                subtitle: "15종 원정 마일스톤",
                position: new Vector2D(-4.0f, -2.65f),
                interactRadius: 2.1f,
                islandId: 0));

            registry.RegisterFacility(new HubFacilityDefinition(
                id: "constellation_altar",
                type: HubFacilityType.ConstellationAltar,
                displayName: "성좌 관측 제단",
                promptVerb: "성좌 트리",
                subtitle: "영구 성좌 각성 (3보스 클리어)",
                position: new Vector2D(14.6f, 4.0f),
                interactRadius: 2.5f,
                islandId: 1,
                requiresBoss3Clear: true));

            registry.RegisterFacility(new HubFacilityDefinition(
                id: "training_yard",
                type: HubFacilityType.TrainingYard,
                displayName: "훈련 허수아비",
                promptVerb: "스킬 전환",
                subtitle: "실전 화력 & 10초 DPS 측정",
                position: new Vector2D(12.8f, -4.15f),
                interactRadius: 2.5f,
                islandId: 2));

            registry.RegisterFacility(new HubFacilityDefinition(
                id: "expansion_slot_1",
                type: HubFacilityType.ExpansionSlot,
                displayName: "확장 성역 석단",
                promptVerb: "살펴보기",
                subtitle: "향후 마을 컨텐츠 추가 예정",
                position: new Vector2D(15.2f, -5.35f),
                interactRadius: 1.9f,
                islandId: 2,
                isExtensionSlot: true));

            return registry;
        }

        public void RegisterFacility(HubFacilityDefinition def)
        {
            if (def == null) throw new ArgumentNullException(nameof(def));
            for (int i = 0; i < _facilities.Count; i++)
            {
                if (string.Equals(_facilities[i].Id, def.Id, StringComparison.Ordinal))
                {
                    _facilities[i] = def;
                    return;
                }
            }
            _facilities.Add(def);
        }

        public HubFacilityDefinition FindById(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _facilities.Count; i++)
            {
                if (string.Equals(_facilities[i].Id, id, StringComparison.Ordinal))
                {
                    return _facilities[i];
                }
            }
            return null;
        }
    }
}

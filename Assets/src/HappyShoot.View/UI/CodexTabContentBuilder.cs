using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Codex;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.LevelDesign;
using HappyShoot.View.UI.Core;
using HappyShoot.View.Utils;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// Modular Zero-Blur tab content builder extracted from CodexUiView to keep every View file <= 500 lines.
    /// Renders Evolution Recipes (11, with live party Bonus A highlight/auto-sort), Monster Bestiary (29), and Ancient Relics (18).
    /// </summary>
    internal sealed class CodexTabContentBuilder
    {
        private readonly List<EvolutionCodexEntry> _sortedEvoBuffer = new List<EvolutionCodexEntry>(16);

        public void BuildEvolutionRows(Transform contentRoot, CodexProgressTracker tracker, PlayerEntity activeHero)
        {
            ClearChildren(contentRoot);
            CodexProgressTracker.SortEvolutionsForHero(_sortedEvoBuffer, activeHero);

            for (int i = 0; i < _sortedEvoBuffer.Count; i++)
            {
                var entry = _sortedEvoBuffer[i];
                var match = CodexProgressTracker.EvaluateEvolutionStatus(entry, activeHero);
                bool discovered = tracker != null && tracker.IsEvolutionDiscovered(entry.EvolvedSkillId);

                Color rowBg = match switch
                {
                    CodexEvolutionMatchState.ReadyNow => new Color(0.24f, 0.34f, 0.14f, 0.96f),
                    CodexEvolutionMatchState.PartialMatch => new Color(0.16f, 0.24f, 0.34f, 0.96f),
                    CodexEvolutionMatchState.Evolved => new Color(0.28f, 0.18f, 0.38f, 0.96f),
                    _ => new Color(0.13f, 0.15f, 0.22f, 0.94f)
                };

                string badge = match switch
                {
                    CodexEvolutionMatchState.ReadyNow => "<color=#FFE066>[진화 임박!]</color> ",
                    CodexEvolutionMatchState.PartialMatch => "<color=#66E0FF>[재료 보유]</color> ",
                    CodexEvolutionMatchState.Evolved => "<color=#D888FF>[장착 완료]</color> ",
                    _ => (discovered ? "<color=#88FF99>[해금]</color> " : string.Empty)
                };

                string line1 = $"{badge}<b>[{entry.ClassLabelKo}] {entry.BaseSkillNameKo} + {entry.RequiredPassiveNameKo}</b>  →  <color=#FFD700><b>{entry.EvolvedSkillNameKo}</b></color> ({entry.ElementTagKo})";
                string line2 = entry.SummaryKo;

                CreateListRow(contentRoot, $"EvoRow_{entry.EvolvedSkillId}", 72f, rowBg, line1, line2);
            }
        }

        public void BuildBestiaryRows(Transform contentRoot, CodexProgressTracker tracker)
        {
            ClearChildren(contentRoot);
            var list = CodexCatalog.Bestiary;
            for (int i = 0; i < list.Count; i++)
            {
                var entry = list[i];
                int kills = tracker != null ? tracker.GetKillCount(entry.MonsterType) : 0;
                int tier = entry.EvaluateTier(kills);
                int nextGoal = tier == 0 ? entry.Tier1Kills : (tier == 1 ? entry.Tier2Kills : entry.Tier3Kills);

                Color rowBg = entry.IsBoss
                    ? new Color(0.24f, 0.12f, 0.20f, 0.95f)
                    : (tier >= 3 ? new Color(0.14f, 0.24f, 0.18f, 0.95f) : new Color(0.13f, 0.15f, 0.22f, 0.94f));

                string stars = tier switch
                {
                    3 => "<color=#FFD700>★★★ MAX</color>",
                    2 => "<color=#66E0FF>★★☆</color>",
                    1 => "<color=#88FF99>★☆☆</color>",
                    _ => "<color=#888899>☆☆☆</color>"
                };

                string line1 = $"<b>[{entry.ActLabelKo}] {entry.DisplayNameKo}</b> · {entry.TacticalRoleKo}   {stars}   <color=#CCCCCC>처치 {kills:N0} / {nextGoal:N0}</color>";
                string line2 = $"파훼 팁: {entry.CounterplayTipKo}";
                CreateListRow(contentRoot, $"BestiaryRow_{entry.MonsterType}", 68f, rowBg, line1, line2);
            }
        }

        public void BuildRelicRows(Transform contentRoot, RelicManager relicManager)
        {
            ClearChildren(contentRoot);
            if (relicManager == null) return;

            var list = relicManager.AllRelics;
            for (int i = 0; i < list.Count; i++)
            {
                var def = list[i];
                bool unlocked = relicManager.IsUnlocked(def.Id);
                bool equipped = relicManager.HasEquipped(def.Id);

                Color rowBg = equipped
                    ? new Color(0.24f, 0.30f, 0.16f, 0.96f)
                    : (unlocked
                        ? (def.Rarity == RelicRarity.Legendary ? new Color(0.24f, 0.16f, 0.30f, 0.95f) : new Color(0.14f, 0.18f, 0.26f, 0.94f))
                        : new Color(0.10f, 0.10f, 0.14f, 0.88f));

                string rarityTag = def.Rarity == RelicRarity.Legendary ? "<color=#FFBB44>[전설]</color> " : string.Empty;
                string statusTag = equipped
                    ? "<color=#88FF88>[현재 장착]</color>"
                    : (unlocked ? "<color=#66CCFF>[해금 완료]</color>" : $"<color=#9999AA>[잠김 · {def.UnlockHint}]</color>");

                string line1 = $"{rarityTag}<b>{def.DisplayName}</b>   {statusTag}";
                string line2 = def.Description;
                CreateListRow(contentRoot, $"RelicRow_{def.Id}", 68f, rowBg, line1, line2);
            }
        }

        private static void CreateListRow(Transform parent, string name, float height, Color bgColor, string title, string subtitle)
        {
            var rowGo = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            rowGo.transform.SetParent(parent, false);
            var le = rowGo.GetComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;

            var img = rowGo.GetComponent<Image>();
            img.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            img.color = bgColor;
            img.raycastTarget = false;

            var t1 = UiTextFactory.Create(
                rowGo.transform, "Title", title, 16f, TextAlignmentOptions.Left,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -8f), new Vector2(-28f, 26f),
                Color.white, FontStyles.Normal, withOutline: false);
            t1.raycastTarget = false;

            var t2 = UiTextFactory.Create(
                rowGo.transform, "Sub", subtitle, 13.5f, TextAlignmentOptions.Left,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 8f), new Vector2(-28f, 24f),
                new Color(0.84f, 0.88f, 0.96f, 0.95f), FontStyles.Normal, withOutline: false);
            t2.raycastTarget = false;
        }

        private static void ClearChildren(Transform parent)
        {
            if (parent == null) return;
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(parent.GetChild(i).gameObject);
            }
        }
    }
}

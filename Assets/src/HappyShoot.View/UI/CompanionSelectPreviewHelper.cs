using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Progression;
using HappyShoot.View.UI.Core;
using HappyShoot.View.Utils;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// Companion preview cards on the Main Menu using TextMeshProUGUI and sprite icons.
    /// </summary>
    public static class CompanionSelectPreviewHelper
    {
        public static void CreateCompanionPreviewCards(
            Transform parent,
            SkillTreeManager skillTreeManager,
            Action<CharacterClassType> onSelectStartingLeader = null)
        {
            bool warriorUnlocked = skillTreeManager != null && skillTreeManager.IsWarriorUnlocked;
            bool rangerUnlocked = skillTreeManager != null && skillTreeManager.IsRangerUnlocked;

            CreateCompanionCard(
                parent,
                "WarriorCompanionCard",
                new Vector2(-340f, 65f),
                CharacterClassType.Warrior,
                UiIconRichText.WithIcon(UiIconRichText.Warrior, "호위 전사"),
                "근접 대검 베기 호위\n(클릭 시 선발 리더 지정)",
                UiIconRichText.WithIcon(UiIconRichText.Lock, "1회차 클리어 시\n전사 동료 해금"),
                warriorUnlocked,
                onSelectStartingLeader);

            CreateCompanionCard(
                parent,
                "RangerCompanionCard",
                new Vector2(340f, 65f),
                CharacterClassType.Ranger,
                UiIconRichText.WithIcon(UiIconRichText.Ranger, "지원 궁수"),
                "원거리 관통 화살 지원\n(클릭 시 선발 리더 지정)",
                UiIconRichText.WithIcon(UiIconRichText.Lock, "2회차 클리어 시\n궁수 동료 해금"),
                rangerUnlocked,
                onSelectStartingLeader);
        }

        private static void CreateCompanionCard(
            Transform parent,
            string name,
            Vector2 pos,
            CharacterClassType classType,
            string title,
            string unlockedDesc,
            string lockedDesc,
            bool isUnlocked,
            Action<CharacterClassType> onSelectStartingLeader)
        {
            var cardGo = new GameObject(name, typeof(RectTransform));
            cardGo.transform.SetParent(parent, false);
            var cardRt = cardGo.GetComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.anchoredPosition = pos;
            cardRt.sizeDelta = new Vector2(215f, 315f);

            var bg = cardGo.AddComponent<Image>();
            bg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            bg.color = isUnlocked
                ? new Color(0.12f, 0.14f, 0.22f, 0.88f)
                : new Color(0.06f, 0.07f, 0.10f, 0.75f);

            if (isUnlocked && onSelectStartingLeader != null)
            {
                var btn = cardGo.AddComponent<Button>();
                btn.targetGraphic = bg;
                var target = classType;
                btn.onClick.AddListener(() => onSelectStartingLeader(target));
            }

            var outline = cardGo.AddComponent<Outline>();
            outline.effectColor = isUnlocked
                ? (classType == CharacterClassType.Warrior ? new Color(0.85f, 0.45f, 0.35f, 0.6f) : new Color(0.35f, 0.85f, 0.55f, 0.6f))
                : new Color(0.3f, 0.3f, 0.35f, 0.3f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            var avatarGo = new GameObject("Avatar", typeof(RectTransform));
            avatarGo.transform.SetParent(cardGo.transform, false);
            var avatarRt = avatarGo.GetComponent<RectTransform>();
            avatarRt.anchorMin = new Vector2(0.5f, 1f);
            avatarRt.anchorMax = new Vector2(0.5f, 1f);
            avatarRt.pivot = new Vector2(0.5f, 1f);
            avatarRt.anchoredPosition = new Vector2(0f, -20f);
            avatarRt.sizeDelta = new Vector2(96f, 96f);

            var iconImg = avatarGo.AddComponent<Image>();
            iconImg.sprite = HeroSpriteHelper.GetHeroSprite(classType, HeroSpriteHelper.ViewDirection.Front, 32);
            iconImg.color = isUnlocked ? Color.white : new Color(0.2f, 0.2f, 0.25f, 0.6f);
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            var previewAnim = avatarGo.AddComponent<MainMenuHeroPreviewAnimator>();
            previewAnim.Initialize(classType, isUnlocked, classType == CharacterClassType.Warrior ? 1.35f : 2.65f);

            if (isUnlocked && onSelectStartingLeader != null)
            {
                var btn = cardGo.GetComponent<Button>();
                if (btn != null) btn.onClick.AddListener(() => previewAnim.TriggerHappyBounce());
            }

            UiTextFactory.Create(
                cardGo.transform, "Title", title, 17f, TextAlignmentOptions.Center,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -135f), new Vector2(195f, 44f),
                isUnlocked ? Color.white : Color.gray);

            UiTextFactory.Create(
                cardGo.transform, "Desc", isUnlocked ? unlockedDesc : lockedDesc, 13f, TextAlignmentOptions.Center,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -205f), new Vector2(195f, 64f),
                isUnlocked ? new Color(0.75f, 0.85f, 0.95f) : new Color(0.9f, 0.5f, 0.4f));
        }
    }
}

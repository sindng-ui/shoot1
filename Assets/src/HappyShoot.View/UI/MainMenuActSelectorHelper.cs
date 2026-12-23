using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Achievements;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Save;
using HappyShoot.View.UI.Core;
using HappyShoot.View.Utils;

namespace HappyShoot.View.UI
{
    public enum MainMenuLaunchTarget
    {
        Act1 = 1,
        Act2 = 2,
        Act3 = 3,
        Act4 = 4,
        Endless = 5
    }

    /// <summary>
    /// Modular Title Screen Act 1~4 & Endless Mode selector strip + Achievements button with unclaimed badge.
    /// Extracted from CharacterSelectUiView to keep every file strictly under 500 lines.
    /// </summary>
    public sealed class MainMenuActSelectorHelper
    {
        private readonly Button[] _modeButtons = new Button[5];
        private readonly Image[] _modeBgImages = new Image[5];
        private readonly TMP_Text[] _modeLabels = new TMP_Text[5];
        private TMP_Text _achBtnLabel;
        private Image _achBtnBg;
        private MainMenuLaunchTarget _selectedTarget = MainMenuLaunchTarget.Act1;

        public MainMenuLaunchTarget SelectedTarget => _selectedTarget;

        public void SelectTarget(MainMenuLaunchTarget target)
        {
            _selectedTarget = target;
        }

        public void BuildControls(
            Transform safeContentRoot,
            Action<MainMenuLaunchTarget> onTargetSelected,
            Action onOpenAchievements)
        {
            // Compact 5-Mode Selector Bar above main action buttons (48dp+ touch targets)
            var barGo = new GameObject("ActModeSelectorBar", typeof(RectTransform));
            barGo.transform.SetParent(safeContentRoot, false);
            var barRt = barGo.GetComponent<RectTransform>();
            barRt.anchorMin = new Vector2(0.5f, 0f);
            barRt.anchorMax = new Vector2(0.5f, 0f);
            barRt.pivot = new Vector2(0.5f, 0f);
            barRt.anchoredPosition = new Vector2(0f, 224f);
            barRt.sizeDelta = new Vector2(960f, 52f);

            MainMenuLaunchTarget[] targets =
            {
                MainMenuLaunchTarget.Act1,
                MainMenuLaunchTarget.Act2,
                MainMenuLaunchTarget.Act3,
                MainMenuLaunchTarget.Act4,
                MainMenuLaunchTarget.Endless
            };

            const float btnW = 182f;
            const float gap = 10f;
            float startX = -((btnW * 5f + gap * 4f) * 0.5f) + (btnW * 0.5f);

            for (int i = 0; i < 5; i++)
            {
                var target = targets[i];
                var go = new GameObject($"BtnMode_{target}", typeof(RectTransform));
                go.transform.SetParent(barGo.transform, false);
                var rt = go.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(startX + i * (btnW + gap), 0f);
                rt.sizeDelta = new Vector2(btnW, 48f);

                var img = go.AddComponent<Image>();
                img.sprite = SpriteHelper.GetOrCreateWhiteSprite();
                img.color = new Color(0.16f, 0.18f, 0.26f, 0.94f);
                var btn = go.AddComponent<Button>();
                btn.targetGraphic = img;
                btn.onClick.AddListener(() =>
                {
                    _selectedTarget = target;
                    onTargetSelected?.Invoke(target);
                });

                var txt = UiTextFactory.CreateStretch(go.transform, "Label", "", 15f, Color.white);
                _modeButtons[i] = btn;
                _modeBgImages[i] = img;
                _modeLabels[i] = txt;
            }

            // Achievements button anchored top-left (symmetrical with Skill Tree top-right)
            var achGo = new GameObject("BtnOpenAchievements", typeof(RectTransform));
            achGo.transform.SetParent(safeContentRoot, false);
            var achRt = achGo.GetComponent<RectTransform>();
            achRt.anchorMin = new Vector2(0f, 1f);
            achRt.anchorMax = new Vector2(0f, 1f);
            achRt.pivot = new Vector2(0f, 1f);
            achRt.anchoredPosition = new Vector2(36f, -36f);
            achRt.sizeDelta = new Vector2(240f, 58f);
            _achBtnBg = achGo.AddComponent<Image>();
            _achBtnBg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            _achBtnBg.color = new Color(0.42f, 0.30f, 0.12f, 0.96f);
            var achBtn = achGo.AddComponent<Button>();
            achBtn.targetGraphic = _achBtnBg;
            achBtn.onClick.AddListener(() => onOpenAchievements?.Invoke());
            _achBtnLabel = UiTextFactory.CreateStretch(achGo.transform, "Label",
                UiIconRichText.WithIcon(UiIconRichText.Trophy, "도전과제"), 17f, new Color(1.0f, 0.92f, 0.55f));
        }

        public void RefreshStates(UnifiedSaveManager saveMgr, AchievementManager achMgr, bool unlockAllForDev)
        {
            bool act2 = unlockAllForDev || (saveMgr != null && saveMgr.IsActUnlocked(GameAct.Act2));
            bool act3 = unlockAllForDev || (saveMgr != null && saveMgr.IsActUnlocked(GameAct.Act3));
            bool act4 = unlockAllForDev || (saveMgr != null && saveMgr.IsActUnlocked(GameAct.Act4));
            bool endless = unlockAllForDev || (saveMgr != null && saveMgr.IsEndlessUnlocked);

            bool[] unlocked = { true, act2, act3, act4, endless };
            string[] names =
            {
                UiIconRichText.WithIcon(UiIconRichText.Fire, "Act 1 던전"),
                UiIconRichText.WithIcon(UiIconRichText.Bastion, "Act 2 요새"),
                UiIconRichText.WithIcon(UiIconRichText.Explosion, "Act 3 화산"),
                UiIconRichText.WithIcon(UiIconRichText.Portal, "Act 4 공허"),
                UiIconRichText.WithIcon(UiIconRichText.Skull, "무한 모드")
            };
            MainMenuLaunchTarget[] targets =
            {
                MainMenuLaunchTarget.Act1,
                MainMenuLaunchTarget.Act2,
                MainMenuLaunchTarget.Act3,
                MainMenuLaunchTarget.Act4,
                MainMenuLaunchTarget.Endless
            };

            // Fallback to Act 1 if the previously selected mode is now locked (e.g. after toggling Dev Mode OFF)
            int selectedIdx = (int)_selectedTarget - 1;
            if ((uint)selectedIdx >= (uint)unlocked.Length || !unlocked[selectedIdx])
            {
                _selectedTarget = MainMenuLaunchTarget.Act1;
            }

            for (int i = 0; i < 5; i++)
            {
                if (_modeButtons[i] == null) continue;
                bool isSelected = _selectedTarget == targets[i];
                _modeButtons[i].interactable = unlocked[i];

                if (!unlocked[i])
                {
                    _modeBgImages[i].color = new Color(0.14f, 0.14f, 0.18f, 0.78f);
                    _modeLabels[i].text = UiIconRichText.WithIcon(UiIconRichText.Lock, i == 4 ? "무한 (Act1후)" : $"Act {i + 1} 잠김");
                    _modeLabels[i].color = new Color(0.62f, 0.62f, 0.68f);
                }
                else
                {
                    _modeBgImages[i].color = isSelected
                        ? new Color(0.58f, 0.28f, 0.88f, 1.0f)
                        : new Color(0.18f, 0.24f, 0.36f, 0.94f);
                    _modeLabels[i].text = names[i];
                    _modeLabels[i].color = isSelected ? new Color(1.0f, 0.94f, 0.55f) : Color.white;
                }
            }

            if (_achBtnLabel != null)
            {
                int unclaimed = achMgr != null ? achMgr.UnclaimedCount : 0;
                _achBtnLabel.text = unclaimed > 0
                    ? UiIconRichText.WithIcon(UiIconRichText.Trophy, $"도전과제 ({unclaimed}!)")
                    : UiIconRichText.WithIcon(UiIconRichText.Trophy, "도전과제 (15)");
                if (_achBtnBg != null)
                {
                    _achBtnBg.color = unclaimed > 0
                        ? new Color(0.76f, 0.52f, 0.10f, 1.0f)
                        : new Color(0.24f, 0.22f, 0.34f, 0.94f);
                }
            }
        }
    }
}

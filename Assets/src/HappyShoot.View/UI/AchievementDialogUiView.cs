using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Achievements;
using HappyShoot.Domain.Progression;
using HappyShoot.Domain.Stats;
using HappyShoot.View.UI.Core;
using HappyShoot.View.Utils;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// Scrollable 15-Milestone Achievement Dialog mounted on UiLayer.Popup (SafeArea, Zero Blur, 48dp+ buttons).
    /// Supports individual Claim and 1-click Claim All rewards into unified SkillTreeManager wallet.
    /// </summary>
    public sealed class AchievementDialogUiView : MonoBehaviour
    {
        private AchievementManager _achievementManager;
        private SkillTreeManager _wallet;
        private DamageMeterTracker _meter;

        private GameObject _panelRoot;
        private RectTransform _listContent;
        private TMP_Text _summaryText;
        private Button _claimAllBtn;
        private TMP_Text _claimAllLabel;
        private readonly List<GameObject> _rowObjects = new List<GameObject>(16);

        public bool IsOpen => _panelRoot != null && _panelRoot.activeSelf;
        public event Action OnClosed;

        public void Initialize(AchievementManager achievementManager, SkillTreeManager wallet, DamageMeterTracker meter = null)
        {
            _achievementManager = achievementManager;
            _wallet = wallet;
            _meter = meter;
            BuildUi();
            if (_panelRoot != null) _panelRoot.SetActive(false);
        }

        public void Show()
        {
            if (_panelRoot == null) return;
            RefreshList();
            _panelRoot.SetActive(true);
        }

        public void Hide()
        {
            if (_panelRoot != null) _panelRoot.SetActive(false);
            OnClosed?.Invoke();
        }

        private void BuildUi()
        {
            var canvasMgr = UiCanvasManager.EnsureInitialized();
            _panelRoot = canvasMgr.CreateModalRoot(
                UiLayer.Popup, "AchievementDialogPanel", subPriority: 92,
                backdropColor: new Color(0.03f, 0.04f, 0.08f, 0.94f),
                out var safeRoot);

            var frameGo = new GameObject("DialogFrame", typeof(RectTransform));
            frameGo.transform.SetParent(safeRoot, false);
            var frameRt = frameGo.GetComponent<RectTransform>();
            frameRt.sizeDelta = new Vector2(880f, 680f);
            var frameBg = frameGo.AddComponent<Image>();
            frameBg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            frameBg.color = new Color(0.09f, 0.11f, 0.18f, 0.98f);
            var outline = frameGo.AddComponent<Outline>();
            outline.effectColor = new Color(1.0f, 0.84f, 0.25f, 0.85f);
            outline.effectDistance = new Vector2(2f, -2f);

            UiTextFactory.Create(
                frameGo.transform, "Title", UiIconRichText.WithIcon(UiIconRichText.Trophy, "원정대 도전과제 (15종)"), 30f,
                TextAlignmentOptions.Left,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(28f, -18f), new Vector2(460f, 44f),
                new Color(1.0f, 0.88f, 0.30f, 1f), FontStyles.Bold, withOutline: true);

            _summaryText = UiTextFactory.Create(
                frameGo.transform, "Summary", "", 16f, TextAlignmentOptions.Left,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(28f, -64f), new Vector2(460f, 26f),
                new Color(0.80f, 0.88f, 0.98f, 0.95f), FontStyles.Bold);

            // Claim All button
            var claimAllGo = CreateBtn(frameGo.transform, "BtnClaimAll",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-154f, -22f), new Vector2(190f, 52f),
                new Color(0.82f, 0.58f, 0.10f, 1f), OnClaimAllClicked);
            _claimAllBtn = claimAllGo.GetComponent<Button>();
            _claimAllLabel = UiTextFactory.CreateStretch(claimAllGo.transform, "Label",
                UiIconRichText.WithIcon(UiIconRichText.Gold, "모두 수령"), 17f, Color.black);

            // Close button
            var closeGo = CreateBtn(frameGo.transform, "BtnClose",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-24f, -22f), new Vector2(114f, 52f),
                new Color(0.45f, 0.18f, 0.22f, 1f), Hide);
            UiTextFactory.CreateStretch(closeGo.transform, "Label", UiIconRichText.WithIcon(UiIconRichText.Cross, "닫기"), 17f, Color.white);

            // ScrollRect container
            var scrollGo = new GameObject("ScrollArea", typeof(RectTransform));
            scrollGo.transform.SetParent(frameGo.transform, false);
            var scrollRt = scrollGo.GetComponent<RectTransform>();
            scrollRt.anchorMin = new Vector2(0f, 0f);
            scrollRt.anchorMax = new Vector2(1f, 1f);
            scrollRt.offsetMin = new Vector2(24f, 22f);
            scrollRt.offsetMax = new Vector2(-24f, -102f);
            var scrollBg = scrollGo.AddComponent<Image>();
            scrollBg.color = new Color(0.05f, 0.06f, 0.11f, 0.90f);
            scrollGo.AddComponent<RectMask2D>();
            var scrollRect = scrollGo.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.scrollSensitivity = 36f;

            var contentGo = new GameObject("Content", typeof(RectTransform));
            contentGo.transform.SetParent(scrollGo.transform, false);
            _listContent = contentGo.GetComponent<RectTransform>();
            _listContent.anchorMin = new Vector2(0f, 1f);
            _listContent.anchorMax = new Vector2(1f, 1f);
            _listContent.pivot = new Vector2(0.5f, 1f);
            _listContent.sizeDelta = new Vector2(0f, 100f);
            scrollRect.content = _listContent;
        }

        private void RefreshList()
        {
            for (int i = 0; i < _rowObjects.Count; i++)
            {
                if (_rowObjects[i] != null) Destroy(_rowObjects[i]);
            }
            _rowObjects.Clear();

            if (_achievementManager == null) return;
            var snapshots = _achievementManager.BuildSnapshots(_meter);

            int unlockedCount = 0;
            int unclaimedCount = 0;
            const float rowHeight = 82f;
            const float gap = 8f;

            for (int i = 0; i < snapshots.Count; i++)
            {
                var snap = snapshots[i];
                if (snap.IsUnlocked) unlockedCount++;
                if (snap.IsUnlocked && !snap.IsClaimed) unclaimedCount++;

                var rowGo = BuildRow(snap, i * (rowHeight + gap), rowHeight);
                _rowObjects.Add(rowGo);
            }

            _listContent.sizeDelta = new Vector2(0f, snapshots.Count * (rowHeight + gap) + 12f);
            _summaryText.text = $"달성: {unlockedCount} / {snapshots.Count}   |   미수령 보상: {unclaimedCount}건";
            _claimAllBtn.interactable = unclaimedCount > 0;
            _claimAllLabel.text = unclaimedCount > 0
                ? UiIconRichText.WithIcon(UiIconRichText.Gold, $"모두 수령 ({unclaimedCount})")
                : "수령 완료";
        }

        private GameObject BuildRow(AchievementProgressSnapshot snap, float topOffset, float height)
        {
            var def = snap.Definition;
            var rowGo = new GameObject($"AchRow_{def.Id}", typeof(RectTransform));
            rowGo.transform.SetParent(_listContent, false);
            var rt = rowGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -(topOffset + 6f));
            rt.sizeDelta = new Vector2(-16f, height);

            var bg = rowGo.AddComponent<Image>();
            bg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            bg.color = snap.IsClaimed
                ? new Color(0.10f, 0.14f, 0.12f, 0.82f)
                : (snap.IsUnlocked ? new Color(0.18f, 0.16f, 0.10f, 0.96f) : new Color(0.11f, 0.13f, 0.20f, 0.92f));

            UiTextFactory.Create(
                rowGo.transform, "Title", UiIconRichText.WithIcon(def.IconKey, def.Title), 18f,
                TextAlignmentOptions.Left,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(16f, -8f), new Vector2(460f, 26f),
                snap.IsUnlocked ? new Color(1.0f, 0.92f, 0.45f) : Color.white, FontStyles.Bold);

            UiTextFactory.Create(
                rowGo.transform, "Desc", def.Description, 13f, TextAlignmentOptions.Left,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(16f, -34f), new Vector2(460f, 22f),
                new Color(0.78f, 0.84f, 0.94f), FontStyles.Normal);

            // Progress bar
            float ratio = def.TargetValue > 0 ? Mathf.Clamp01((float)snap.CurrentValue / def.TargetValue) : 1f;
            var trackGo = new GameObject("Track", typeof(RectTransform));
            trackGo.transform.SetParent(rowGo.transform, false);
            var trt = trackGo.GetComponent<RectTransform>();
            trt.anchorMin = new Vector2(0f, 0f);
            trt.anchorMax = new Vector2(0f, 0f);
            trt.pivot = new Vector2(0f, 0f);
            trt.anchoredPosition = new Vector2(16f, 10f);
            trt.sizeDelta = new Vector2(360f, 12f);
            trackGo.AddComponent<Image>().color = new Color(0.06f, 0.08f, 0.12f, 0.95f);

            var fillGo = new GameObject("Fill", typeof(RectTransform));
            fillGo.transform.SetParent(trackGo.transform, false);
            var frt = fillGo.GetComponent<RectTransform>();
            frt.anchorMin = Vector2.zero;
            frt.anchorMax = new Vector2(ratio, 1f);
            frt.sizeDelta = Vector2.zero;
            fillGo.AddComponent<Image>().color = snap.IsUnlocked ? new Color(0.30f, 0.92f, 0.50f) : new Color(0.32f, 0.65f, 0.98f);

            UiTextFactory.Create(
                rowGo.transform, "Prog", $"{snap.CurrentValue:N0} / {def.TargetValue:N0}", 12f, TextAlignmentOptions.Left,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(386f, 7f), new Vector2(150f, 18f),
                Color.white, FontStyles.Bold);

            // Reward preview + Claim button
            string rewardStr = $"{UiIconRichText.Tag(UiIconRichText.Gold)}+{def.RewardGold}";
            if (def.RewardRuby > 0) rewardStr += $" {UiIconRichText.Tag(UiIconRichText.Ruby)}+{def.RewardRuby}";
            if (def.RewardEmerald > 0) rewardStr += $" {UiIconRichText.Tag(UiIconRichText.Emerald)}+{def.RewardEmerald}";
            if (def.RewardAmethyst > 0) rewardStr += $" {UiIconRichText.Tag(UiIconRichText.Amethyst)}+{def.RewardAmethyst}";

            UiTextFactory.Create(
                rowGo.transform, "Reward", rewardStr, 13f, TextAlignmentOptions.Right,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-150f, -10f), new Vector2(220f, 24f),
                new Color(1.0f, 0.90f, 0.45f), FontStyles.Bold);

            string idCopy = def.Id;
            Color btnCol = snap.IsClaimed
                ? new Color(0.20f, 0.30f, 0.24f, 0.75f)
                : (snap.IsUnlocked ? new Color(0.22f, 0.74f, 0.38f, 1f) : new Color(0.22f, 0.24f, 0.30f, 0.80f));
            var btnGo = CreateBtn(rowGo.transform, "BtnClaim",
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-14f, 0f), new Vector2(124f, 48f), btnCol,
                () => OnClaimSingleClicked(idCopy));
            btnGo.GetComponent<Button>().interactable = snap.IsUnlocked && !snap.IsClaimed;

            string btnText = snap.IsClaimed ? UiIconRichText.WithIcon(UiIconRichText.Check, "완료") : (snap.IsUnlocked ? "보상 수령" : "진행 중");
            UiTextFactory.CreateStretch(btnGo.transform, "Label", btnText, 14f, Color.white);
            return rowGo;
        }

        private void OnClaimSingleClicked(string id)
        {
            if (_achievementManager != null && _achievementManager.ClaimReward(id, _wallet))
            {
                RefreshList();
            }
        }

        private void OnClaimAllClicked()
        {
            if (_achievementManager == null) return;
            var res = _achievementManager.ClaimAllRewards(_wallet);
            if (res.claimedCount > 0) RefreshList();
        }

        private static GameObject CreateBtn(Transform parent, string name,
            Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size,
            Color color, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = pivot;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            img.color = color;
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(onClick);
            return go;
        }
    }
}

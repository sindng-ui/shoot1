using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Achievements;
using HappyShoot.Domain.Events;
using HappyShoot.View.UI.Core;
using HappyShoot.View.Utils;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// Non-blocking top-right Achievement Unlock toast popup (UiLayer.Overlay, SafeArea, Zero Blur, 0-GC idle).
    /// </summary>
    public sealed class AchievementToastView : MonoBehaviour
    {
        private EventBus _eventBus;
        private readonly Queue<AchievementUnlockedEvent> _queue = new Queue<AchievementUnlockedEvent>(8);
        private GameObject _toastRoot;
        private TMP_Text _headerText;
        private TMP_Text _bodyText;
        private float _remaining;

        public void Initialize(EventBus eventBus)
        {
            _eventBus = eventBus;
            BuildUi();
            _eventBus?.Subscribe<AchievementUnlockedEvent>(OnAchievementUnlocked);
        }

        private void OnDestroy()
        {
            _eventBus?.Unsubscribe<AchievementUnlockedEvent>(OnAchievementUnlocked);
        }

        private void BuildUi()
        {
            var canvasMgr = UiCanvasManager.EnsureInitialized();

            _toastRoot = new GameObject("AchievementToast", typeof(RectTransform));
            var rt = _toastRoot.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-24f, -96f);
            rt.sizeDelta = new Vector2(380f, 76f);
            canvasMgr.Mount(UiLayer.Overlay, rt, subPriority: 40, insideSafeArea: true);

            var bg = _toastRoot.AddComponent<Image>();
            bg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            bg.color = new Color(0.10f, 0.14f, 0.22f, 0.96f);
            bg.raycastTarget = false;

            var outline = _toastRoot.AddComponent<Outline>();
            outline.effectColor = new Color(1.0f, 0.84f, 0.25f, 0.95f);
            outline.effectDistance = new Vector2(2f, -2f);

            _headerText = UiTextFactory.Create(
                _toastRoot.transform, "Header", "", 16f, TextAlignmentOptions.Left,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -8f), new Vector2(-24f, 26f),
                new Color(1.0f, 0.88f, 0.30f, 1f), FontStyles.Bold, withOutline: true);

            _bodyText = UiTextFactory.Create(
                _toastRoot.transform, "Body", "", 13f, TextAlignmentOptions.Left,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 8f), new Vector2(-24f, 34f),
                new Color(0.92f, 0.95f, 1.0f, 0.95f), FontStyles.Bold, withOutline: false);

            _toastRoot.SetActive(false);
        }

        private void OnAchievementUnlocked(AchievementUnlockedEvent evt)
        {
            if (_remaining <= 0f) ShowToast(evt);
            else _queue.Enqueue(evt);
        }

        private void ShowToast(AchievementUnlockedEvent evt)
        {
            if (_toastRoot == null) return;
            _headerText.text = $"{UiIconRichText.Tag(UiIconRichText.Trophy)} 도전과제 달성!  {UiIconRichText.WithIcon(evt.IconKey, evt.Title)}";
            _bodyText.text = $"{evt.Description}  ({UiIconRichText.Tag(UiIconRichText.Gold)}+{evt.RewardGold}G)";
            _remaining = 3.2f;
            _toastRoot.SetActive(true);
        }

        private void Update()
        {
            if (_remaining <= 0f) return;
            _remaining -= Time.unscaledDeltaTime;
            if (_remaining <= 0f)
            {
                if (_queue.Count > 0)
                {
                    ShowToast(_queue.Dequeue());
                }
                else
                {
                    _remaining = 0f;
                    if (_toastRoot != null) _toastRoot.SetActive(false);
                }
            }
        }
    }
}

using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Events;
using HappyShoot.View.UI.Core;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// Celebratory weapon evolution banner mounted on UiLayer.Overlay SafeAreaRoot (subPriority 20).
    /// Uses TextMeshProUGUI and crisp sprite icons.
    /// </summary>
    public class EvolutionPopupView : MonoBehaviour
    {
        [SerializeField] private GameObject _popupRoot;
        [SerializeField] private TMP_Text _evolvedTitleText;
        [SerializeField] private TMP_Text _evolvedDescriptionText;

        private EventBus _eventBus;

        public void Initialize(EventBus eventBus)
        {
            EnsureUiElements();
            BindEventBus(eventBus);
        }

        public void BindEventBus(EventBus eventBus)
        {
            _eventBus = eventBus;
            _eventBus?.Subscribe<SkillEvolvedEvent>(OnSkillEvolved);
            if (_popupRoot != null) _popupRoot.SetActive(false);
        }

        private void OnDestroy()
        {
            _eventBus?.Unsubscribe<SkillEvolvedEvent>(OnSkillEvolved);
        }

        private void OnSkillEvolved(SkillEvolvedEvent evt)
        {
            if (_popupRoot != null) _popupRoot.SetActive(true);

            string bolt = UiIconRichText.Tag(UiIconRichText.Lightning);
            if (_evolvedTitleText != null)
            {
                _evolvedTitleText.text = $"{bolt} 궁극 무기 진화: {evt.EvolvedSkillName} {bolt}";
            }

            if (_evolvedDescriptionText != null)
            {
                _evolvedDescriptionText.text = $"{UiIconRichText.Tag(UiIconRichText.Star)} [{evt.OldSkillId}] 무기가 궁극 형태로 각성했습니다!";
            }

            CancelInvoke(nameof(ClosePopup));
            Invoke(nameof(ClosePopup), 3.0f);
        }

        private void ClosePopup()
        {
            if (_popupRoot != null) _popupRoot.SetActive(false);
        }

        private void EnsureUiElements()
        {
            if (_popupRoot != null) return;

            var canvasMgr = UiCanvasManager.EnsureInitialized();

            _popupRoot = new GameObject("EvolutionBanner", typeof(RectTransform));
            var bannerRt = _popupRoot.GetComponent<RectTransform>();
            bannerRt.anchorMin = new Vector2(0.5f, 0.78f);
            bannerRt.anchorMax = new Vector2(0.5f, 0.78f);
            bannerRt.pivot = new Vector2(0.5f, 0.5f);
            bannerRt.anchoredPosition = Vector2.zero;
            bannerRt.sizeDelta = new Vector2(680f, 122f);
            canvasMgr.Mount(UiLayer.Overlay, bannerRt, subPriority: 20, insideSafeArea: true);

            var img = _popupRoot.AddComponent<Image>();
            img.sprite = Utils.SpriteHelper.GetOrCreateWhiteSprite();
            img.color = new Color(0.12f, 0.08f, 0.25f, 0.95f);
            img.raycastTarget = false;

            var outline = _popupRoot.AddComponent<Outline>();
            outline.effectColor = new Color(1.0f, 0.82f, 0.25f, 0.90f);
            outline.effectDistance = new Vector2(2f, -2f);

            string bolt = UiIconRichText.Tag(UiIconRichText.Lightning);
            _evolvedTitleText = UiTextFactory.Create(
                _popupRoot.transform, "Title", $"{bolt} 궁극 무기 진화 완료 {bolt}", 26f, TextAlignmentOptions.Center,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -22f), new Vector2(640f, 38f),
                new Color(1f, 0.9f, 0.2f, 1f), FontStyles.Bold, withOutline: true);

            _evolvedDescriptionText = UiTextFactory.Create(
                _popupRoot.transform, "Desc", "최고 등급의 궁극 무기로 각성했습니다!", 19f, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 22f), new Vector2(640f, 32f), Color.white, FontStyles.Bold);
        }
    }
}

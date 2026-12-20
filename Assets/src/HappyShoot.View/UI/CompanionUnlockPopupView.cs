using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.View.UI.Core;
using HappyShoot.View.Utils;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// Celebratory companion unlock modal mounted on UiLayer.Popup (subPriority 90, above StageVictoryUI).
    /// Uses TextMeshProUGUI and crisp sprite icons with SafeArea protection.
    /// </summary>
    public class CompanionUnlockPopupView : MonoBehaviour
    {
        private EventBus _eventBus;
        private Action _onClosedCallback;

        private GameObject _popupRoot;
        private Image _avatarImage;
        private TMP_Text _badgeText;
        private TMP_Text _companionTitleText;
        private TMP_Text _roleDescriptionText;
        private TMP_Text _synergyNoticeText;
        private Outline _dialogOutline;
        private Image _confirmBtnImage;

        public void Initialize(EventBus eventBus, Transform parentCanvasTf)
        {
            _eventBus = eventBus;
            BuildUi();
            if (_popupRoot != null) _popupRoot.SetActive(false);
        }

        public void Show(CompanionType type, Action onClosed)
        {
            _onClosedCallback = onClosed;
            if (_popupRoot == null) BuildUi();

            ConfigureContent(type);
            if (_popupRoot != null) _popupRoot.SetActive(true);

            _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.WeaponEvolve, 1.0f));
            TimeScaleManager.PushPause("companion_unlock");
        }

        private void ConfigureContent(CompanionType type)
        {
            bool isWarrior = type == CompanionType.Warrior;
            var classType = isWarrior ? CharacterClassType.Warrior : CharacterClassType.Ranger;

            if (_avatarImage != null)
            {
                _avatarImage.sprite = HeroSpriteHelper.GetHeroSprite(classType, HeroSpriteHelper.ViewDirection.Front, 32);
                _avatarImage.color = Color.white;
            }

            Color themeColor = isWarrior
                ? new Color(1.0f, 0.65f, 0.20f, 1.0f)
                : new Color(0.25f, 0.90f, 0.60f, 1.0f);

            if (_dialogOutline != null)
                _dialogOutline.effectColor = new Color(themeColor.r, themeColor.g, themeColor.b, 0.85f);

            if (_badgeText != null)
            {
                _badgeText.text = isWarrior
                    ? $"{UiIconRichText.Tag(UiIconRichText.Shield)} 1회차 정복 보상: 신규 동료 영입!"
                    : $"{UiIconRichText.Tag(UiIconRichText.Bow)} 2회차 정복 보상: 신규 동료 영입!";
                _badgeText.color = themeColor;
            }

            if (_companionTitleText != null)
                _companionTitleText.text = isWarrior ? "호위 전사 (Warrior)" : "지원 궁수 (Ranger)";

            if (_roleDescriptionText != null)
            {
                _roleDescriptionText.text = isWarrior
                    ? $"{UiIconRichText.Tag(UiIconRichText.Sword)} 대검을 휘둘러 몬스터를 베어 넘기며 마법사를 철통 호위합니다!\n적들이 접근하지 못하도록 근접 공격으로 최전선을 방어합니다."
                    : $"{UiIconRichText.Tag(UiIconRichText.Bow)} 강력한 관통 화살로 마법사의 후방과 사각지대를 엄호 저격합니다!\n원거리에서 적들을 정밀 타격하여 마법사의 전투를 지원합니다.";
            }

            if (_synergyNoticeText != null)
            {
                _synergyNoticeText.text = $"{UiIconRichText.Tag(UiIconRichText.Info)} [원정대 시너지]: 마법사의 모든 스탯 및 레벨업 성장 특전이\n동료에게 실시간 자동 반영되며 전투 중 리더 교대도 가능합니다!";
            }

            if (_confirmBtnImage != null)
            {
                _confirmBtnImage.color = isWarrior
                    ? new Color(0.85f, 0.50f, 0.15f, 1.0f)
                    : new Color(0.18f, 0.65f, 0.45f, 1.0f);
            }
        }

        private void BuildUi()
        {
            var canvasMgr = UiCanvasManager.EnsureInitialized();
            _popupRoot = canvasMgr.CreateModalRoot(
                UiLayer.Popup, "CompanionUnlockPopupRoot", subPriority: 90,
                backdropColor: new Color(0.02f, 0.04f, 0.09f, 0.95f),
                out var safeRoot);

            var dialogGo = new GameObject("DialogFrame", typeof(RectTransform));
            dialogGo.transform.SetParent(safeRoot, false);
            var dialogRt = dialogGo.GetComponent<RectTransform>();
            dialogRt.sizeDelta = new Vector2(760f, 680f);

            var dialogImg = dialogGo.AddComponent<Image>();
            dialogImg.color = new Color(0.08f, 0.11f, 0.18f, 0.98f);

            _dialogOutline = dialogGo.AddComponent<Outline>();
            _dialogOutline.effectColor = new Color(1.0f, 0.8f, 0.3f, 0.85f);
            _dialogOutline.effectDistance = new Vector2(2f, -2f);

            _badgeText = UiTextFactory.CreateCentered(dialogGo.transform, "BadgeText", "", 22f, new Vector2(0f, 286f), new Vector2(680f, 38f), new Color(1.0f, 0.85f, 0.3f));

            string star = UiIconRichText.Tag(UiIconRichText.Star);
            UiTextFactory.CreateCentered(dialogGo.transform, "MainTitle", $"{star} 새로운 동료가 합류했습니다! {star}", 32f, new Vector2(0f, 236f), new Vector2(680f, 50f), Color.white, TextAlignmentOptions.Center, FontStyles.Bold, withOutline: true);

            var avatarFrameGo = new GameObject("AvatarFrame", typeof(RectTransform));
            avatarFrameGo.transform.SetParent(dialogGo.transform, false);
            var frameRt = avatarFrameGo.GetComponent<RectTransform>();
            frameRt.anchoredPosition = new Vector2(0f, 114f);
            frameRt.sizeDelta = new Vector2(170f, 170f);
            avatarFrameGo.AddComponent<Image>().color = new Color(0.14f, 0.18f, 0.28f, 0.95f);
            var frameOutline = avatarFrameGo.AddComponent<Outline>();
            frameOutline.effectColor = new Color(1f, 1f, 1f, 0.35f);
            frameOutline.effectDistance = new Vector2(1.5f, -1.5f);

            var avatarGo = new GameObject("Avatar", typeof(RectTransform));
            avatarGo.transform.SetParent(avatarFrameGo.transform, false);
            avatarGo.GetComponent<RectTransform>().sizeDelta = new Vector2(154f, 154f);
            _avatarImage = avatarGo.AddComponent<Image>();
            _avatarImage.preserveAspect = true;

            _companionTitleText = UiTextFactory.CreateCentered(dialogGo.transform, "CompanionName", "", 29f, new Vector2(0f, -8f), new Vector2(680f, 44f), new Color(1.0f, 0.95f, 0.75f));
            _roleDescriptionText = UiTextFactory.CreateCentered(dialogGo.transform, "DescBox", "", 19f, new Vector2(0f, -82f), new Vector2(660f, 82f), new Color(0.85f, 0.90f, 0.98f), TextAlignmentOptions.Center, FontStyles.Normal);
            _synergyNoticeText = UiTextFactory.CreateCentered(dialogGo.transform, "SynergyBox", "", 17f, new Vector2(0f, -156f), new Vector2(660f, 54f), new Color(0.55f, 0.90f, 0.70f), TextAlignmentOptions.Center, FontStyles.Normal);

            var btnGo = new GameObject("BtnJoinExpedition", typeof(RectTransform));
            btnGo.transform.SetParent(dialogGo.transform, false);
            var btnRt = btnGo.GetComponent<RectTransform>();
            btnRt.anchoredPosition = new Vector2(0f, -242f);
            btnRt.sizeDelta = new Vector2(520f, 66f);
            _confirmBtnImage = btnGo.AddComponent<Image>();
            _confirmBtnImage.color = new Color(0.85f, 0.55f, 0.15f, 1.0f);

            var btn = btnGo.AddComponent<Button>();
            btn.onClick.AddListener(OnConfirmClicked);

            UiTextFactory.CreateStretch(btnGo.transform, "Label", UiIconRichText.WithIcon(UiIconRichText.Sword, "마법 원정대에 합류시키기"), 24f, Color.white);
        }

        private void OnConfirmClicked()
        {
            _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.ChestOpen, 0.8f));
            if (_popupRoot != null) _popupRoot.SetActive(false);
            TimeScaleManager.PopPause("companion_unlock");

            var cb = _onClosedCallback;
            _onClosedCallback = null;
            cb?.Invoke();
        }
    }
}

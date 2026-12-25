using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Leveling;
using HappyShoot.View.UI.Core;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Chests
{
    /// <summary>
    /// Celebratory treasure chest popup mounted on UiLayer.Popup (1920x1080, FullBleed Backdrop + SafeArea Content).
    /// Uses TextMeshProUGUI, crisp sprite icons, dynamic PC/Mobile confirm prompt, and 0.20s input debounce.
    /// </summary>
    public class TreasureChestPopupView : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private GameObject _panelRoot;
        [SerializeField] private TMP_Text _bonusGoldText;
        [SerializeField] private Transform _rewardCardsContainer;
        [SerializeField] private Button _confirmButton;

        private readonly List<GameObject> _spawnedCardObjects = new List<GameObject>(4);
        private EventBus _eventBus;
        private TMP_Text _confirmButtonText;
        private RectTransform _dialogRt;
        private Image _jackpotFlashImg;
        private float _jackpotFlashRemaining;
        private int _lastJackpotTier = 1;
        private float _openUnscaledTime = 0f;
        private int _revealedCardCount;
        private float _nextRevealUnscaledTime;

        public void Initialize(EventBus eventBus)
        {
            _eventBus = eventBus;
            EnsureUiElements();

            if (_eventBus != null)
            {
                _eventBus.Subscribe<TreasureChestOpenedEvent>(OnChestOpened);
            }
            InputDevicePromptHelper.OnTouchModeChanged += OnInputModeChanged;

            if (_panelRoot != null) _panelRoot.SetActive(false);
        }

        private void OnDestroy()
        {
            if (_eventBus != null) _eventBus.Unsubscribe<TreasureChestOpenedEvent>(OnChestOpened);
            InputDevicePromptHelper.OnTouchModeChanged -= OnInputModeChanged;
        }

        private void OnInputModeChanged(bool _)
        {
            if (_confirmButtonText != null)
            {
                string star = UiIconRichText.Tag(UiIconRichText.Star);
                _confirmButtonText.text = $"{star} {InputDevicePromptHelper.ConfirmHint} {star}";
            }
        }

        private void OnChestOpened(TreasureChestOpenedEvent evt) => ShowChestPopup(evt.Rewards, evt.BonusGold, evt.JackpotTier);

        public void ShowChestPopup(IReadOnlyList<SkillRewardOption> rewards, int bonusGold, int jackpotTier = 3)
        {
            EnsureUiElements();
            if (_panelRoot != null) _panelRoot.SetActive(true);
            _openUnscaledTime = Time.unscaledTime;
            _lastJackpotTier = jackpotTier;
            UiMotionHelper.TriggerSpringPopIn(_dialogRt, 0f, 0.22f);
            if (_jackpotFlashImg != null)
            {
                if (jackpotTier >= 3)
                {
                    _jackpotFlashRemaining = 0.26f;
                    _jackpotFlashImg.color = new Color(1.0f, 0.90f, 0.42f, 0.65f);
                    _jackpotFlashImg.gameObject.SetActive(true);
                }
                else
                {
                    _jackpotFlashRemaining = 0f;
                    _jackpotFlashImg.gameObject.SetActive(false);
                }
            }

            if (_bonusGoldText != null)
            {
                string tierBanner = jackpotTier >= 5
                    ? $"{UiIconRichText.Tag(UiIconRichText.Star)} 5성 황금 잭팟!! {UiIconRichText.Tag(UiIconRichText.Star)}  "
                    : (jackpotTier >= 3 ? $"{UiIconRichText.Tag(UiIconRichText.Star)} 3성 트리플 보물!  " : string.Empty);
                _bonusGoldText.text = $"{tierBanner}{UiIconRichText.Tag(UiIconRichText.Gold)} +{bonusGold} GOLD 획득!";
            }

            OnInputModeChanged(InputDevicePromptHelper.IsTouchMode);
            PopulateRewardCards(rewards);
            _revealedCardCount = 0;
            _nextRevealUnscaledTime = Time.unscaledTime + 0.10f;
            for (int i = 0; i < _spawnedCardObjects.Count; i++)
            {
                if (_spawnedCardObjects[i] != null) _spawnedCardObjects[i].SetActive(false);
            }

            HitStopManager.Instance?.CancelHitStop();
            TimeScaleManager.PushPause("chest_popup");
        }

        private void PopulateRewardCards(IReadOnlyList<SkillRewardOption> rewards)
        {
            if (_rewardCardsContainer == null) return;

            for (int i = 0; i < _spawnedCardObjects.Count; i++)
            {
                if (_spawnedCardObjects[i] != null) Destroy(_spawnedCardObjects[i]);
            }
            _spawnedCardObjects.Clear();

            if (rewards != null && rewards.Count > 0)
            {
                for (int i = 0; i < rewards.Count; i++)
                {
                    _spawnedCardObjects.Add(CreateRewardCardItem(_rewardCardsContainer, rewards[i]));
                }
            }
            else
            {
                var noticeGo = new GameObject("MaxSkillNotice", typeof(RectTransform));
                noticeGo.transform.SetParent(_rewardCardsContainer, false);
                noticeGo.GetComponent<RectTransform>().sizeDelta = new Vector2(700f, 120f);

                UiTextFactory.Configure(
                    noticeGo.AddComponent<TextMeshProUGUI>(),
                    $"{UiIconRichText.Tag(UiIconRichText.Star)} 모든 스킬이 최고 레벨에 도달했습니다!\n추가 골드와 경험치가 지급되었습니다.",
                    24f, TextAlignmentOptions.Center, new Color(1f, 0.9f, 0.4f, 1f), FontStyles.Bold);
                _spawnedCardObjects.Add(noticeGo);
            }
        }

        private GameObject CreateRewardCardItem(Transform parent, SkillRewardOption opt)
        {
            var cardGo = new GameObject($"RewardCard_{opt.Id}");
            cardGo.transform.SetParent(parent, false);

            var rt = cardGo.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(700f, 128f);

            var le = cardGo.AddComponent<LayoutElement>();
            le.preferredWidth = 700f;
            le.preferredHeight = 128f;
            le.minWidth = 700f;
            le.minHeight = 128f;

            var bgImg = cardGo.AddComponent<Image>();
            FantasyUiSkinHelper.ApplySlicedFrame(bgImg, FantasyUiSkinHelper.RarityCardFrame, new Color(0.18f, 0.20f, 0.28f, 0.96f));

            var outline = cardGo.AddComponent<Outline>();
            outline.effectColor = new Color(1f, 0.75f, 0.2f, 0.85f);
            outline.effectDistance = new Vector2(2f, -2f);

            var iconFrameGo = new GameObject("IconFrame");
            iconFrameGo.transform.SetParent(cardGo.transform, false);
            var iconFrameRt = iconFrameGo.AddComponent<RectTransform>();
            iconFrameRt.anchorMin = new Vector2(0f, 0.5f);
            iconFrameRt.anchorMax = new Vector2(0f, 0.5f);
            iconFrameRt.pivot = new Vector2(0f, 0.5f);
            iconFrameRt.anchoredPosition = new Vector2(20f, 0f);
            iconFrameRt.sizeDelta = new Vector2(92f, 92f);

            var iconFrameImg = iconFrameGo.AddComponent<Image>();
            FantasyUiSkinHelper.ApplySlicedFrame(iconFrameImg, FantasyUiSkinHelper.PanelSlate, new Color(0.10f, 0.13f, 0.20f, 0.96f));

            var iconOutline = iconFrameGo.AddComponent<Outline>();
            iconOutline.effectColor = new Color(1f, 0.85f, 0.25f, 0.9f);
            iconOutline.effectDistance = new Vector2(1.5f, -1.5f);

            var iconImgGo = new GameObject("IconImage");
            iconImgGo.transform.SetParent(iconFrameGo.transform, false);
            var iconImgRt = iconImgGo.AddComponent<RectTransform>();
            iconImgRt.anchorMin = Vector2.zero;
            iconImgRt.anchorMax = Vector2.one;
            iconImgRt.sizeDelta = new Vector2(-8f, -8f);
            var iconImg = iconImgGo.AddComponent<Image>();
            iconImg.sprite = RewardIconHelper.GetOrCreateRewardIcon(opt.Id, size: 80);
            iconImg.preserveAspect = true;

            UiTextFactory.Create(
                cardGo.transform, "TitleText", opt.Title, 25f, TextAlignmentOptions.MidlineLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(130f, -16f), new Vector2(-148f, 36f),
                new Color(1.0f, 0.88f, 0.25f, 1.0f), FontStyles.Bold);

            UiTextFactory.Create(
                cardGo.transform, "DescText", opt.Description, 20f, TextAlignmentOptions.TopLeft,
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 0f),
                new Vector2(130f, -10f), new Vector2(-148f, -58f),
                new Color(0.92f, 0.94f, 0.98f, 1.0f), FontStyles.Normal);

            if (_lastJackpotTier >= 3)
            {
                UiMotionHelper.AttachShimmer(cardGo.transform, new Color(1f, 0.85f, 0.28f, 1f), _spawnedCardObjects.Count * 0.35f);
            }

            cardGo.SetActive(true);
            return cardGo;
        }

        public void OnConfirmClicked()
        {
            if (_panelRoot != null) _panelRoot.SetActive(false);
            HitStopManager.Instance?.CancelHitStop();
            TimeScaleManager.PopPause("chest_popup");
            Player.PlayerInputHandler.SuppressActionInputs(0.15f);
        }

        private void Update()
        {
            if (_panelRoot == null || !_panelRoot.activeSelf) return;

            if (_jackpotFlashRemaining > 0f && _jackpotFlashImg != null)
            {
                _jackpotFlashRemaining -= Time.unscaledDeltaTime;
                if (_jackpotFlashRemaining <= 0f)
                {
                    _jackpotFlashRemaining = 0f;
                    _jackpotFlashImg.gameObject.SetActive(false);
                }
                else
                {
                    float a = (_jackpotFlashRemaining / 0.26f) * 0.65f;
                    _jackpotFlashImg.color = new Color(1.0f, 0.90f, 0.42f, a);
                }
            }

            if (_revealedCardCount < _spawnedCardObjects.Count && Time.unscaledTime >= _nextRevealUnscaledTime)
            {
                var card = _spawnedCardObjects[_revealedCardCount];
                if (card != null)
                {
                    card.SetActive(true);
                    UiMotionHelper.TriggerPunchScale(card.GetComponent<RectTransform>(), 1.07f, 0.18f);
                }
                _revealedCardCount++;
                _nextRevealUnscaledTime = Time.unscaledTime + 0.18f;
                _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.GemCollect, 0.85f));
            }

            if (Time.unscaledTime - _openUnscaledTime < 0.20f) return;

            bool confirm = false;
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame ||
                    kb.numpadEnterKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame ||
                    kb.digit1Key.wasPressedThisFrame || kb.digit2Key.wasPressedThisFrame || kb.digit3Key.wasPressedThisFrame)
                {
                    confirm = true;
                }
            }

            var gamepad = Gamepad.current;
            if (gamepad != null && gamepad.buttonSouth.wasPressedThisFrame) confirm = true;

            if (confirm)
            {
                if (_revealedCardCount < _spawnedCardObjects.Count)
                {
                    for (int i = 0; i < _spawnedCardObjects.Count; i++)
                    {
                        if (_spawnedCardObjects[i] != null) _spawnedCardObjects[i].SetActive(true);
                    }
                    _revealedCardCount = _spawnedCardObjects.Count;
                }
                else
                {
                    OnConfirmClicked();
                }
            }
        }

        private void EnsureUiElements()
        {
            if (_panelRoot != null) return;

            var canvasMgr = UiCanvasManager.EnsureInitialized();
            _panelRoot = canvasMgr.CreateModalRoot(
                UiLayer.Popup, "ChestPopupPanel", subPriority: 30,
                backdropColor: new Color(0.08f, 0.06f, 0.02f, 0.92f),
                out var safeRoot);

            var dialogGo = new GameObject("DialogBox", typeof(RectTransform));
            dialogGo.transform.SetParent(safeRoot, false);
            var dialogRt = dialogGo.GetComponent<RectTransform>();
            dialogRt.anchorMin = new Vector2(0.5f, 0.5f);
            dialogRt.anchorMax = new Vector2(0.5f, 0.5f);
            dialogRt.sizeDelta = new Vector2(780f, 700f);
            _dialogRt = dialogRt;
            var dialogImg = dialogGo.AddComponent<Image>();
            FantasyUiSkinHelper.ApplySlicedFrame(dialogImg, FantasyUiSkinHelper.PanelOrnateGold, new Color(0.24f, 0.19f, 0.12f, 0.98f));
            var dialogOutline = dialogGo.AddComponent<Outline>();
            dialogOutline.effectColor = new Color(1.0f, 0.80f, 0.25f, 0.90f);
            dialogOutline.effectDistance = new Vector2(3f, -3f);

            string chest = UiIconRichText.Tag(UiIconRichText.Chest);
            UiTextFactory.Create(
                dialogGo.transform, "Title", $"{chest} 보물 상자 개봉! {chest}", 32f, TextAlignmentOptions.Center,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -40f), new Vector2(700f, 48f),
                new Color(1f, 0.88f, 0.25f, 1f), FontStyles.Bold, withOutline: true);

            _bonusGoldText = UiTextFactory.Create(
                dialogGo.transform, "GoldText", $"{UiIconRichText.Tag(UiIconRichText.Gold)} +100 GOLD 획득!", 25f, TextAlignmentOptions.Center,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -94f), new Vector2(700f, 38f),
                new Color(1f, 0.75f, 0.2f, 1f), FontStyles.Bold);

            var containerGo = new GameObject("CardsContainer", typeof(RectTransform));
            containerGo.transform.SetParent(dialogGo.transform, false);
            var cRt = containerGo.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.5f, 0.5f);
            cRt.anchorMax = new Vector2(0.5f, 0.5f);
            cRt.pivot = new Vector2(0.5f, 0.5f);
            cRt.anchoredPosition = new Vector2(0f, 10f);
            cRt.sizeDelta = new Vector2(720f, 430f);

            var vlg = containerGo.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 16f;
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = false;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = false;
            vlg.childForceExpandHeight = false;
            _rewardCardsContainer = containerGo.transform;

            _confirmButton = CreateButton(
                dialogGo.transform, "ClaimBtn",
                $"{UiIconRichText.Tag(UiIconRichText.Star)} {InputDevicePromptHelper.ConfirmHint} {UiIconRichText.Tag(UiIconRichText.Star)}",
                new Vector2(0f, -290f), new Color(0.95f, 0.70f, 0.15f, 1f), OnConfirmClicked, out _confirmButtonText);

            var flashGo = new GameObject("JackpotFlashOverlay", typeof(RectTransform), typeof(Image));
            flashGo.transform.SetParent(dialogGo.transform, false);
            var flashRt = flashGo.GetComponent<RectTransform>();
            flashRt.anchorMin = Vector2.zero;
            flashRt.anchorMax = Vector2.one;
            flashRt.offsetMin = Vector2.zero;
            flashRt.offsetMax = Vector2.zero;
            _jackpotFlashImg = flashGo.GetComponent<Image>();
            _jackpotFlashImg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            _jackpotFlashImg.color = new Color(1.0f, 0.90f, 0.42f, 0f);
            _jackpotFlashImg.raycastTarget = false;
            flashGo.SetActive(false);
        }

        private Button CreateButton(Transform parent, string name, string label, Vector2 anchoredPos, Color btnColor, UnityEngine.Events.UnityAction onClick, out TMP_Text labelTmp)
        {
            var btnGo = new GameObject(name, typeof(RectTransform));
            btnGo.transform.SetParent(parent, false);
            var rt = btnGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(440f, 66f);

            var img = btnGo.AddComponent<Image>();
            FantasyUiSkinHelper.ApplySlicedFrame(img, FantasyUiSkinHelper.ButtonBevel, btnColor);

            var btnOutline = btnGo.AddComponent<Outline>();
            btnOutline.effectColor = new Color(0.4f, 0.25f, 0.05f, 0.9f);
            btnOutline.effectDistance = new Vector2(2f, -2f);

            var btn = btnGo.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(onClick);

            labelTmp = UiTextFactory.CreateStretch(btnGo.transform, "Label", label, 24f, new Color(0.12f, 0.08f, 0.02f, 1.0f));
            return btn;
        }
    }
}

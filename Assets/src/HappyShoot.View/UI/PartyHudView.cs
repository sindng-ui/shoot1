using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.View.Player;
using HappyShoot.View.UI.Core;
using HappyShoot.View.Utils;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// Mobile-optimized 3-hero expedition portrait HUD anchored top-left inside UiLayer.Hud SafeAreaRoot.
    /// Uses TextMeshProUGUI + sprite icons (zero raw emojis), 96x74 touch-friendly slots, 0-GC Update, No Blur.
    /// </summary>
    public class PartyHudView : MonoBehaviour
    {
        private struct HeroSlotUi
        {
            public CharacterClassType ClassType;
            public GameObject Root;
            public Image Background;
            public Outline BorderOutline;
            public Image Portrait;
            public Image HpFill;
            public Image CooldownMask;
            public TMP_Text StatusBadge;
            public Button Button;
            public int CachedStateKey;
            public float CachedHpFill;
            public float CachedCdFill;
            public int CachedHpColorTier;
        }

        private readonly HeroSlotUi[] _slots = new HeroSlotUi[3];
        private PartySwitchController _switchController;
        private EventBus _eventBus;
        private TMP_Text _tagBannerText;
        private float _tagBannerTimer;
        private bool _slotsDirty = true;

        private static readonly Color ActiveBorderColor = new Color(1.0f, 0.86f, 0.25f, 1.0f);
        private static readonly Color UnlockedBorderColor = new Color(0.45f, 0.62f, 0.85f, 0.75f);
        private static readonly Color LockedBorderColor = new Color(0.28f, 0.28f, 0.34f, 0.55f);
        private static readonly Color DownedBorderColor = new Color(0.85f, 0.22f, 0.22f, 0.85f);

        public void Initialize(Canvas parentCanvas, PartySwitchController switchController, EventBus eventBus)
        {
            _switchController = switchController;
            _eventBus = eventBus;

            BuildUi();
            _eventBus?.Subscribe<LeaderSwitchedEvent>(OnLeaderSwitched);
            _eventBus?.Subscribe<TagInSkillExecutedEvent>(OnTagInExecuted);
            _eventBus?.Subscribe<PartyMemberRevivedEvent>(OnPartyMemberRevived);
            _eventBus?.Subscribe<PlayerDamagedEvent>(OnHealthEvent);
            _eventBus?.Subscribe<PlayerHealedEvent>(OnHealthEvent);
            _slotsDirty = true;
        }

        private void OnDestroy()
        {
            _eventBus?.Unsubscribe<LeaderSwitchedEvent>(OnLeaderSwitched);
            _eventBus?.Unsubscribe<TagInSkillExecutedEvent>(OnTagInExecuted);
            _eventBus?.Unsubscribe<PartyMemberRevivedEvent>(OnPartyMemberRevived);
            _eventBus?.Unsubscribe<PlayerDamagedEvent>(OnHealthEvent);
            _eventBus?.Unsubscribe<PlayerHealedEvent>(OnHealthEvent);
        }

        private void BuildUi()
        {
            var canvasMgr = UiCanvasManager.EnsureInitialized();

            var rowGo = new GameObject("PartyPortraitBar", typeof(RectTransform));
            var rowRt = rowGo.GetComponent<RectTransform>();
            rowRt.anchorMin = new Vector2(0f, 1f);
            rowRt.anchorMax = new Vector2(0f, 1f);
            rowRt.pivot = new Vector2(0f, 1f);
            rowRt.anchoredPosition = new Vector2(18f, -64f);
            rowRt.sizeDelta = new Vector2(308f, 76f);
            canvasMgr.Mount(UiLayer.Hud, rowRt, subPriority: 20, insideSafeArea: true);

            CharacterClassType[] classes = { CharacterClassType.Wizard, CharacterClassType.Warrior, CharacterClassType.Ranger };
            string[] labels = { "1", "2", "3" };

            for (int i = 0; i < 3; i++)
            {
                _slots[i] = CreateSlot(rowGo.transform, classes[i], labels[i], new Vector2(i * 102f, 0f));
            }

            var bannerGo = new GameObject("TagInBannerText", typeof(RectTransform));
            var bRt = bannerGo.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0.5f, 0f);
            bRt.anchorMax = new Vector2(0.5f, 0f);
            bRt.pivot = new Vector2(0.5f, 0f);
            bRt.anchoredPosition = new Vector2(0f, 166f);
            bRt.sizeDelta = new Vector2(520f, 36f);
            canvasMgr.Mount(UiLayer.Hud, bRt, subPriority: 25, insideSafeArea: true);

            _tagBannerText = UiTextFactory.Configure(
                bannerGo.AddComponent<TextMeshProUGUI>(), "", 20f, TextAlignmentOptions.Center,
                new Color(1.0f, 0.90f, 0.35f, 1.0f), FontStyles.Bold, withOutline: true);
            bannerGo.SetActive(false);
        }

        private HeroSlotUi CreateSlot(Transform parent, CharacterClassType classType, string keyNum, Vector2 pos)
        {
            var go = new GameObject($"HeroSlot_{classType}", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(96f, 74f); // Mobile thumb-friendly 48dp+ target

            var bg = go.AddComponent<Image>();
            bg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            bg.color = new Color(0.08f, 0.10f, 0.16f, 0.92f);

            var border = go.AddComponent<Outline>();
            border.effectColor = UnlockedBorderColor;
            border.effectDistance = new Vector2(2f, -2f);

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = bg;
            var target = classType;
            btn.onClick.AddListener(() => _switchController?.RequestSwitch(target));

            var iconGo = new GameObject("Portrait", typeof(RectTransform));
            iconGo.transform.SetParent(go.transform, false);
            var iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0.5f, 0.56f);
            iconRt.anchorMax = new Vector2(0.5f, 0.56f);
            iconRt.pivot = new Vector2(0.5f, 0.5f);
            iconRt.sizeDelta = new Vector2(46f, 46f);
            var portrait = iconGo.AddComponent<Image>();
            portrait.sprite = HeroSpriteHelper.GetHeroSprite(classType, HeroSpriteHelper.ViewDirection.Front, 32);
            portrait.preserveAspect = true;
            portrait.raycastTarget = false;

            UiTextFactory.Create(
                go.transform, "KeyBadge", $"[{keyNum}]", 12f, TextAlignmentOptions.TopLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(4f, -3f), new Vector2(26f, 18f),
                new Color(1.0f, 0.92f, 0.55f), FontStyles.Bold, withOutline: false);

            var hpBgGo = new GameObject("HpTrack", typeof(RectTransform));
            hpBgGo.transform.SetParent(go.transform, false);
            var hpBgRt = hpBgGo.GetComponent<RectTransform>();
            hpBgRt.anchorMin = new Vector2(0f, 0f);
            hpBgRt.anchorMax = new Vector2(1f, 0f);
            hpBgRt.pivot = new Vector2(0.5f, 0f);
            hpBgRt.anchoredPosition = new Vector2(0f, 5f);
            hpBgRt.sizeDelta = new Vector2(-10f, 8f);
            var hpBgImg = hpBgGo.AddComponent<Image>();
            hpBgImg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            hpBgImg.color = new Color(0.14f, 0.14f, 0.18f, 0.95f);
            hpBgImg.raycastTarget = false;

            var hpFillGo = new GameObject("HpFill", typeof(RectTransform));
            hpFillGo.transform.SetParent(hpBgGo.transform, false);
            var hpFillRt = hpFillGo.GetComponent<RectTransform>();
            hpFillRt.anchorMin = Vector2.zero;
            hpFillRt.anchorMax = Vector2.one;
            hpFillRt.sizeDelta = Vector2.zero;
            var hpFill = hpFillGo.AddComponent<Image>();
            hpFill.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            hpFill.type = Image.Type.Filled;
            hpFill.fillMethod = Image.FillMethod.Horizontal;
            hpFill.fillOrigin = 0;
            hpFill.fillAmount = 1f;
            hpFill.color = new Color(0.25f, 0.88f, 0.42f, 1f);
            hpFill.raycastTarget = false;

            var cdGo = new GameObject("CooldownMask", typeof(RectTransform));
            cdGo.transform.SetParent(go.transform, false);
            var cdRt = cdGo.GetComponent<RectTransform>();
            cdRt.anchorMin = Vector2.zero;
            cdRt.anchorMax = Vector2.one;
            cdRt.sizeDelta = Vector2.zero;
            var cdMask = cdGo.AddComponent<Image>();
            cdMask.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            cdMask.type = Image.Type.Filled;
            cdMask.fillMethod = Image.FillMethod.Vertical;
            cdMask.fillOrigin = 0;
            cdMask.fillAmount = 0f;
            cdMask.color = new Color(0f, 0f, 0f, 0.55f);
            cdMask.raycastTarget = false;

            var statusTxt = UiTextFactory.Create(
                go.transform, "StatusBadge", "", 11f, TextAlignmentOptions.TopRight,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-4f, -3f), new Vector2(56f, 18f),
                ActiveBorderColor, FontStyles.Bold, withOutline: false);

            (string roleLabel, Color roleColor) = classType switch
            {
                CharacterClassType.Warrior => ("탱커", new Color(1.0f, 0.76f, 0.30f)),
                CharacterClassType.Ranger => ("딜러", new Color(1.0f, 0.48f, 0.72f)),
                _ => ("서폿", new Color(0.45f, 0.92f, 1.0f))
            };
            UiTextFactory.Create(
                go.transform, "RoleBadge", roleLabel, 10f, TextAlignmentOptions.BottomLeft,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(5f, 14f), new Vector2(40f, 16f),
                roleColor, FontStyles.Bold, withOutline: false);

            return new HeroSlotUi
            {
                ClassType = classType,
                Root = go,
                Background = bg,
                BorderOutline = border,
                Portrait = portrait,
                HpFill = hpFill,
                CooldownMask = cdMask,
                StatusBadge = statusTxt,
                Button = btn,
                CachedStateKey = -1,
                CachedHpFill = -1f,
                CachedCdFill = -1f,
                CachedHpColorTier = -1
            };
        }

        private void OnLeaderSwitched(LeaderSwitchedEvent evt)
        {
            for (int i = 0; i < 3; i++) _slots[i].CachedStateKey = -1;
            _slotsDirty = true;
        }

        private void OnPartyMemberRevived(PartyMemberRevivedEvent evt)
        {
            for (int i = 0; i < 3; i++) _slots[i].CachedStateKey = -1;
            _slotsDirty = true;
        }

        private void OnHealthEvent(PlayerDamagedEvent evt) => _slotsDirty = true;
        private void OnHealthEvent(PlayerHealedEvent evt) => _slotsDirty = true;

        private void OnTagInExecuted(TagInSkillExecutedEvent evt)
        {
            if (_tagBannerText == null) return;
            string heroTitle = evt.ClassType switch
            {
                CharacterClassType.Wizard => UiIconRichText.WithIcon(UiIconRichText.Wizard, "마법사"),
                CharacterClassType.Warrior => UiIconRichText.WithIcon(UiIconRichText.Warrior, "전사"),
                CharacterClassType.Ranger => UiIconRichText.WithIcon(UiIconRichText.Ranger, "궁수"),
                _ => "영웅"
            };
            _tagBannerText.text = $"{UiIconRichText.Tag(UiIconRichText.Lightning)} TAG-IN! {heroTitle} — [{evt.SkillName}] 발동!";
            _tagBannerText.gameObject.SetActive(true);
            _tagBannerTimer = 1.6f;
        }

        private void Update()
        {
            if (_tagBannerTimer > 0f && _tagBannerText != null)
            {
                _tagBannerTimer -= Time.unscaledDeltaTime;
                if (_tagBannerTimer <= 0f)
                {
                    _tagBannerText.gameObject.SetActive(false);
                }
            }

            var party = _switchController?.Party;
            if (party == null) return;

            float cdRatio = ExpeditionParty.SwitchCooldownDuration > 0f
                ? Mathf.Clamp01(party.SwitchCooldownRemaining / ExpeditionParty.SwitchCooldownDuration)
                : 0f;

            bool anyTimerActive = cdRatio > 0f;
            if (!_slotsDirty && !anyTimerActive)
            {
                // Also refresh if any hero is downed (revive countdown) or unlocked state changed
                bool hasDownedOrChanged = false;
                for (int i = 0; i < 3; i++)
                {
                    var cls = _slots[i].ClassType;
                    var hero = party.GetHero(cls);
                    bool unlocked = party.IsUnlocked(cls);
                    bool isActive = party.ActiveLeaderClass == cls;
                    bool isDead = hero != null && hero.IsDead;
                    int key = (unlocked ? 1 : 0) | (isActive ? 2 : 0) | (isDead ? 4 : 0);
                    if (isDead || _slots[i].CachedStateKey != key)
                    {
                        hasDownedOrChanged = true;
                        break;
                    }
                }
                if (!hasDownedOrChanged) return;
            }

            _slotsDirty = false;

            for (int i = 0; i < 3; i++)
            {
                ref var slot = ref _slots[i];
                if (slot.Root == null) continue;

                var hero = party.GetHero(slot.ClassType);
                bool unlocked = party.IsUnlocked(slot.ClassType);
                bool isActive = party.ActiveLeaderClass == slot.ClassType;
                bool isDead = hero != null && hero.IsDead;

                float hpRatio = (hero != null && hero.Stats.MaxHealth > 0f)
                    ? Mathf.Clamp01(hero.CurrentHealth / hero.Stats.MaxHealth)
                    : 0f;

                float targetHpFill = unlocked ? hpRatio : 0f;
                int colorTier = hpRatio < 0.30f ? 0 : (isActive ? 1 : 2);
                if (slot.HpFill != null)
                {
                    if (Mathf.Abs(slot.CachedHpFill - targetHpFill) > 0.002f)
                    {
                        slot.CachedHpFill = targetHpFill;
                        slot.HpFill.fillAmount = targetHpFill;
                    }
                    if (slot.CachedHpColorTier != colorTier)
                    {
                        slot.CachedHpColorTier = colorTier;
                        slot.HpFill.color = colorTier == 0
                            ? new Color(0.95f, 0.25f, 0.25f, 1f)
                            : (colorTier == 1 ? new Color(0.30f, 0.95f, 0.45f, 1f) : new Color(0.28f, 0.72f, 0.88f, 1f));
                    }
                }

                if (slot.CooldownMask != null)
                {
                    float targetCdFill;
                    if (!unlocked) targetCdFill = 1f;
                    else if (isDead) targetCdFill = 1f - Mathf.Clamp01(party.GetReviveTimerRemaining(slot.ClassType) / ExpeditionParty.DownedReviveDuration);
                    else if (!isActive) targetCdFill = cdRatio;
                    else targetCdFill = 0f;

                    if (Mathf.Abs(slot.CachedCdFill - targetCdFill) > 0.002f)
                    {
                        slot.CachedCdFill = targetCdFill;
                        slot.CooldownMask.fillAmount = targetCdFill;
                    }
                }

                int stateKey = (unlocked ? 1 : 0) | (isActive ? 2 : 0) | (isDead ? 4 : 0);
                if (slot.CachedStateKey != stateKey)
                {
                    slot.CachedStateKey = stateKey;
                    if (!unlocked)
                    {
                        slot.BorderOutline.effectColor = LockedBorderColor;
                        slot.Portrait.color = new Color(0.25f, 0.25f, 0.30f, 0.7f);
                        slot.StatusBadge.text = UiIconRichText.Tag(UiIconRichText.Lock);
                        slot.StatusBadge.color = Color.gray;
                        slot.Button.interactable = false;
                    }
                    else if (isDead)
                    {
                        slot.BorderOutline.effectColor = DownedBorderColor;
                        slot.Portrait.color = new Color(0.45f, 0.25f, 0.25f, 0.85f);
                        slot.StatusBadge.text = "KO";
                        slot.StatusBadge.color = new Color(1f, 0.4f, 0.4f);
                        slot.Button.interactable = false;
                    }
                    else if (isActive)
                    {
                        slot.BorderOutline.effectColor = ActiveBorderColor;
                        slot.Portrait.color = Color.white;
                        slot.StatusBadge.text = $"{UiIconRichText.Tag(UiIconRichText.Crown)} 리더";
                        slot.StatusBadge.color = ActiveBorderColor;
                        slot.Button.interactable = false;
                    }
                    else
                    {
                        slot.BorderOutline.effectColor = UnlockedBorderColor;
                        slot.Portrait.color = new Color(0.88f, 0.92f, 1f, 0.95f);
                        slot.StatusBadge.text = "대기";
                        slot.StatusBadge.color = new Color(0.65f, 0.85f, 1f);
                        slot.Button.interactable = true;
                    }
                }
            }
        }
    }
}

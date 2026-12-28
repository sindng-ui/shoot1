using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Events;
using HappyShoot.View.UI.Core;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// Master Boss Health Bar mounted inside UiLayer.Hud SafeAreaRoot using TextMeshProUGUI + sprite icons.
    /// Phase 17 upgrade: 65%/30% 3-Phase diamond ticks + slim Golden Break/Stagger Gauge tucked cleanly
    /// inside a 60px non-overlapping HUD footprint (bossBottom = -166 vs BattleBanner -169.5 in 810p).
    /// Strictly Zero-Blur and 0-GC in steady-state updates.
    /// </summary>
    public class BossHealthBarView : MonoBehaviour
    {
        private static readonly string[] PhaseBadges = { " [I]", " [II]", " [III]" };
        private static readonly Color BreakBarNormalColor = new Color(1.0f, 0.80f, 0.18f, 1f);
        private static readonly Color BreakBarGroggyColor = new Color(1.0f, 0.98f, 0.72f, 1f);
        private static readonly Color FrameNormalColor = new Color(0.26f, 0.10f, 0.14f, 0.94f);
        private static readonly Color FramePhaseCColor = new Color(0.38f, 0.08f, 0.12f, 0.96f);

        [Header("UI References")]
        [SerializeField] private GameObject _panelRoot;
        [SerializeField] private Slider _healthSlider;
        [SerializeField] private TMP_Text _bossNameText;
        [SerializeField] private TMP_Text _healthText;

        private Image _rootFrameImg;
        private RectTransform _breakFillRt;
        private Image _breakFillImg;
        private TMP_Text _breakLabelText;

        private float _targetFill;
        private float _currentFill;
        private float _breakFill;
        private bool _isShowingGroggy;
        private float _groggyFlashTimer;
        private string _activeBossTitle = "BOSS";
        private BossCombatPhase _activePhase = BossCombatPhase.PhaseA;

        private int _cachedHpCur = -1;
        private int _cachedHpMax = -1;
        private EventBus _eventBus;
        private HpBarDamageTrailView _damageTrail;

        public RectTransform RootRect => _panelRoot != null ? _panelRoot.GetComponent<RectTransform>() : null;
        public HpBarDamageTrailView DamageTrail => _damageTrail;
        public float BreakFill => _breakFill;
        public bool IsShowingGroggy => _isShowingGroggy;
        public int PhaseTickCount => 2;

        public void Initialize(EventBus eventBus)
        {
            _eventBus = eventBus;
            EnsureUiElements();

            if (_eventBus != null)
            {
                _eventBus.Subscribe<BossSpawnedEvent>(OnBossSpawned);
                _eventBus.Subscribe<BossHealthUpdatedEvent>(OnBossHealthUpdated);
                _eventBus.Subscribe<BossDiedEvent>(OnBossDied);
                _eventBus.Subscribe<BossBreakUpdatedEvent>(OnBossBreakUpdated);
                _eventBus.Subscribe<BossGroggyStateChangedEvent>(OnBossGroggyChanged);
                _eventBus.Subscribe<BossPhaseTransitionedEvent>(OnBossPhaseTransitioned);
            }

            if (_panelRoot != null) _panelRoot.SetActive(false);
        }

        private void OnDestroy()
        {
            if (_eventBus != null)
            {
                _eventBus.Unsubscribe<BossSpawnedEvent>(OnBossSpawned);
                _eventBus.Unsubscribe<BossHealthUpdatedEvent>(OnBossHealthUpdated);
                _eventBus.Unsubscribe<BossDiedEvent>(OnBossDied);
                _eventBus.Unsubscribe<BossBreakUpdatedEvent>(OnBossBreakUpdated);
                _eventBus.Unsubscribe<BossGroggyStateChangedEvent>(OnBossGroggyChanged);
                _eventBus.Unsubscribe<BossPhaseTransitionedEvent>(OnBossPhaseTransitioned);
            }
        }

        private void Update()
        {
            if (_healthSlider != null && Mathf.Abs(_currentFill - _targetFill) > 0.001f)
            {
                _currentFill = Mathf.Lerp(_currentFill, _targetFill, Time.unscaledDeltaTime * 8f);
                _healthSlider.value = _currentFill;
            }

            if (_isShowingGroggy && _breakFillImg != null)
            {
                _groggyFlashTimer += Time.unscaledDeltaTime * 9f;
                float ping = Mathf.PingPong(_groggyFlashTimer, 1f);
                _breakFillImg.color = Color.Lerp(BreakBarNormalColor, BreakBarGroggyColor, ping);
            }
        }

        private void OnBossSpawned(BossSpawnedEvent evt)
        {
            CancelInvoke(nameof(HideBossBar));
            if (_panelRoot != null) _panelRoot.SetActive(true);
            _activeBossTitle = string.IsNullOrEmpty(evt.BossName) ? "BOSS" : evt.BossName.ToUpper();
            _activePhase = BossCombatPhase.PhaseA;
            RefreshBossTitleText();
            if (_rootFrameImg != null) _rootFrameImg.color = FrameNormalColor;

            _targetFill = 1f;
            _currentFill = 1f;
            if (_healthSlider != null) _healthSlider.value = 1f;
            _damageTrail?.ResetFill(1f);
            UpdateHpText(evt.MaxHealth, evt.MaxHealth);
            ApplyBreakBarState(0f, isGroggy: false);

            if (_panelRoot != null)
            {
                UiMotionHelper.TriggerSpringPopIn(_panelRoot.GetComponent<RectTransform>(), 0f, 0.22f);
            }
        }

        private void OnBossHealthUpdated(BossHealthUpdatedEvent evt)
        {
            float fill = evt.MaxHealth > 0f ? Mathf.Clamp01(evt.CurrentHealth / evt.MaxHealth) : 0f;
            _targetFill = fill;
            UpdateHpText(evt.CurrentHealth, evt.MaxHealth);
        }

        private void OnBossPhaseTransitioned(BossPhaseTransitionedEvent evt)
        {
            _activePhase = evt.NewPhase;
            RefreshBossTitleText();
            if (_rootFrameImg != null)
            {
                _rootFrameImg.color = evt.NewPhase >= BossCombatPhase.PhaseC ? FramePhaseCColor : FrameNormalColor;
            }
        }

        private void OnBossBreakUpdated(BossBreakUpdatedEvent evt)
        {
            float ratio = evt.IsGroggy ? 1f : (evt.MaxBreak > 0f ? Mathf.Clamp01(evt.CurrentBreak / evt.MaxBreak) : 0f);
            ApplyBreakBarState(ratio, evt.IsGroggy);
        }

        private void OnBossGroggyChanged(BossGroggyStateChangedEvent evt)
        {
            ApplyBreakBarState(evt.IsGroggy ? 1f : 0f, evt.IsGroggy);
        }

        private void OnBossDied(BossDiedEvent evt)
        {
            _targetFill = 0f;
            ApplyBreakBarState(0f, isGroggy: false);
            Invoke(nameof(HideBossBar), 1.5f);
        }

        private void HideBossBar()
        {
            if (_panelRoot != null) _panelRoot.SetActive(false);
        }

        private void RefreshBossTitleText()
        {
            if (_bossNameText == null) return;
            string skull = UiIconRichText.Tag(UiIconRichText.Skull);
            int pIdx = Mathf.Clamp((int)_activePhase, 0, PhaseBadges.Length - 1);
            _bossNameText.text = $"{skull} {_activeBossTitle}{PhaseBadges[pIdx]} {skull}";
        }

        private void ApplyBreakBarState(float fill, bool isGroggy)
        {
            _breakFill = Mathf.Clamp01(fill);
            _isShowingGroggy = isGroggy;
            if (_breakFillRt != null)
            {
                _breakFillRt.anchorMax = new Vector2(_breakFill, 1f);
            }
            if (_breakFillImg != null)
            {
                _breakFillImg.color = isGroggy ? BreakBarGroggyColor : BreakBarNormalColor;
            }
            if (_breakLabelText != null)
            {
                _breakLabelText.text = isGroggy ? "BREAK! +40% DMG" : "BREAK";
                _breakLabelText.color = isGroggy ? Color.white : new Color(1.0f, 0.90f, 0.56f, 0.85f);
            }
        }

        private void UpdateHpText(float current, float max)
        {
            int curInt = (int)current;
            int maxInt = (int)max;
            if (_healthText != null && (_cachedHpCur != curInt || _cachedHpMax != maxInt))
            {
                _cachedHpCur = curInt;
                _cachedHpMax = maxInt;
                UiZeroGcFormatHelper.SetRatioText(_healthText, curInt, maxInt);
            }
        }

        private void EnsureUiElements()
        {
            if (_panelRoot != null) return;

            var canvasMgr = UiCanvasManager.EnsureInitialized();

            _panelRoot = new GameObject("BossBarRoot", typeof(RectTransform));
            var rootRt = _panelRoot.GetComponent<RectTransform>();
            rootRt.anchorMin = new Vector2(0.5f, 1f);
            rootRt.anchorMax = new Vector2(0.5f, 1f);
            rootRt.pivot = new Vector2(0.5f, 1f);
            rootRt.anchoredPosition = new Vector2(0f, -106f);
            rootRt.sizeDelta = new Vector2(580f, 60f);
            canvasMgr.Mount(UiLayer.Hud, rootRt, subPriority: 40, insideSafeArea: true);

            _rootFrameImg = _panelRoot.AddComponent<Image>();
            FantasyUiSkinHelper.ApplySlicedFrame(_rootFrameImg, FantasyUiSkinHelper.PanelOrnateGold, FrameNormalColor);
            _rootFrameImg.raycastTarget = false;

            string skull = UiIconRichText.Tag(UiIconRichText.Skull);
            _bossNameText = UiTextFactory.Create(
                _panelRoot.transform, "BossName", $"{skull} BOSS NAME [I] {skull}", 16f, TextAlignmentOptions.Center,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -2f), new Vector2(490f, 20f),
                new Color(1f, 0.84f, 0.45f, 1f), FontStyles.Bold, withOutline: true);

            // HP Bar Track (middle row, 540x20)
            var bgGo = CreateUiPanel(_panelRoot.transform, "BossHpBg", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(540f, 20f), new Color(0.24f, 0.14f, 0.18f, 0.96f));
            FantasyUiSkinHelper.ApplySlicedFrame(bgGo.GetComponent<Image>(), FantasyUiSkinHelper.BarTrackFrame, new Color(0.24f, 0.14f, 0.18f, 0.96f));

            var fillAreaGo = new GameObject("BossHpFillArea", typeof(RectTransform));
            fillAreaGo.transform.SetParent(bgGo.transform, false);
            var fillAreaRt = fillAreaGo.GetComponent<RectTransform>();
            fillAreaRt.anchorMin = Vector2.zero;
            fillAreaRt.anchorMax = Vector2.one;
            fillAreaRt.offsetMin = new Vector2(3f, 2f);
            fillAreaRt.offsetMax = new Vector2(-3f, -2f);

            var fillGo = CreateUiPanel(fillAreaGo.transform, "BossHpFill", new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero, new Color(0.92f, 0.16f, 0.24f, 1f));

            _healthSlider = bgGo.AddComponent<Slider>();
            _healthSlider.interactable = false;
            _healthSlider.transition = Selectable.Transition.None;
            _healthSlider.targetGraphic = bgGo.GetComponent<Image>();
            _healthSlider.fillRect = fillGo.GetComponent<RectTransform>();
            _healthSlider.minValue = 0f;
            _healthSlider.maxValue = 1f;
            _healthSlider.value = 1f;

            _damageTrail = HpBarDamageTrailView.AttachToSlider(_healthSlider, fillAreaGo.transform, new Color(1.0f, 0.84f, 0.36f, 0.92f));

            // 3-Phase Tick Markers: 65% (Phase B) & 30% (Phase C Enrage)
            CreatePhaseTick(bgGo.transform, "PhaseTick65", 0.65f, new Color(1.0f, 0.86f, 0.34f, 0.94f));
            CreatePhaseTick(bgGo.transform, "PhaseTick30", 0.30f, new Color(1.0f, 0.42f, 0.26f, 0.96f));

            _healthText = UiTextFactory.Create(
                bgGo.transform, "HpText", "1000 / 1000", 13f, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(220f, 18f), Color.white, FontStyles.Bold, withOutline: true);

            // Golden Break / Stagger Gauge Track (bottom slim row, 540x9)
            var breakBg = CreateUiPanel(_panelRoot.transform, "BossBreakBg", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 4f), new Vector2(540f, 9f), new Color(0.14f, 0.11f, 0.06f, 0.96f));
            var breakFillGo = CreateUiPanel(breakBg.transform, "BossBreakFill", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero, BreakBarNormalColor);
            _breakFillRt = breakFillGo.GetComponent<RectTransform>();
            _breakFillRt.offsetMin = new Vector2(1f, 1f);
            _breakFillRt.offsetMax = new Vector2(-1f, -1f);
            _breakFillImg = breakFillGo.GetComponent<Image>();

            _breakLabelText = UiTextFactory.Create(
                breakBg.transform, "BreakLabel", "BREAK", 9f, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(220f, 10f), new Color(1.0f, 0.90f, 0.56f, 0.85f), FontStyles.Bold, withOutline: true);
        }

        private void CreatePhaseTick(Transform parent, string name, float anchorX, Color color)
        {
            var tickGo = CreateUiPanel(parent, name, new Vector2(anchorX, 0.5f), new Vector2(anchorX, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(3f, 20f), color);
            var diamondGo = CreateUiPanel(tickGo.transform, name + "Diamond", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, 1f), new Vector2(7f, 7f), color);
            diamondGo.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        }

        private GameObject CreateUiPanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 sizeDelta, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            var img = go.AddComponent<Image>();
            img.sprite = Utils.SpriteHelper.GetOrCreateWhiteSprite();
            img.color = color;
            img.raycastTarget = false;
            return go;
        }
    }
}

using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.LevelDesign;
using HappyShoot.Domain.Session;
using HappyShoot.View.Player;
using HappyShoot.View.UI.Core;
using HappyShoot.View.Utils;

namespace HappyShoot.View.LevelDesign
{
    /// <summary>
    /// Zero-Blur HUD overlay mounted on UiLayer.Hud (SafeArea) displaying:
    /// - Fever Gauge progress bar (glows gold during Awakening Fever)
    /// - Active Rule-Breaker / Weather Buff pill timer
    /// - 3-slot Ancient Relic strip
    /// - Compact 3-line Run Bounty Mission tracker
    /// Refreshes text at 5Hz with dirty checks to guarantee near-zero Canvas rebuilds.
    /// </summary>
    public sealed class Phase10HudOverlayView : MonoBehaviour
    {
        private GameObject _rootGo;
        private RectTransform _feverBarRt;
        private Image _feverFillImg;
        private TMP_Text _feverLabel;
        private GameObject _buffPillGo;
        private RectTransform _buffPillRt;
        private TMP_Text _buffPillText;
        private TMP_Text _relicStripText;
        private TMP_Text _bountyText;
        private readonly Image[] _relicSlotFrames = new Image[RelicManager.MaxEquippedSlots];
        private readonly Image[] _relicSlotIcons = new Image[RelicManager.MaxEquippedSlots];
        private int _litRelicSlotCount;

        private PlayerView _playerView;
        private BattleEventManagerView _eventView;
        private GameSessionEntity _session;

        private float _refreshTimer;
        private readonly StringBuilder _sb = new StringBuilder(192);
        private string _lastBuffText = string.Empty;
        private string _lastRelicText = string.Empty;
        private string _lastBountyText = string.Empty;

        public GameObject RootObject => _rootGo;
        public RectTransform FeverBarRect => _feverBarRt;
        public RectTransform BuffPillRect => _buffPillRt;
        public int VisualRelicSlotCount => _relicSlotFrames.Length;
        public int LitRelicSlotCount => _litRelicSlotCount;

        public void ForceRefreshNow()
        {
            RefreshFeverBar();
            RefreshBuffPill();
            RefreshRelicsAndBounties();
        }

        public void Initialize(PlayerView playerView, BattleEventManagerView eventView, GameSessionEntity session)
        {
            _playerView = playerView;
            _eventView = eventView;
            _session = session;
            BuildUi();
        }

        private void BuildUi()
        {
            if (_rootGo != null) return;
            var canvasMgr = UiCanvasManager.EnsureInitialized();
            Transform safeRoot = canvasMgr.GetLayerSafeAreaRoot(UiLayer.Hud);

            _rootGo = new GameObject("Phase10HudOverlay", typeof(RectTransform));
            _rootGo.transform.SetParent(safeRoot, false);
            var rootRt = _rootGo.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            // 1. Compact Fever Bar (Top-Center below Timer Capsule: y=-52..-70)
            var feverBg = new GameObject("FeverBarBg", typeof(RectTransform));
            feverBg.transform.SetParent(_rootGo.transform, false);
            var fRt = feverBg.GetComponent<RectTransform>();
            fRt.anchorMin = fRt.anchorMax = fRt.pivot = new Vector2(0.5f, 1f);
            fRt.anchoredPosition = new Vector2(0f, -52f);
            fRt.sizeDelta = new Vector2(360f, 18f);
            _feverBarRt = fRt;
            var fBgImg = feverBg.AddComponent<Image>();
            FantasyUiSkinHelper.ApplySlicedFrame(fBgImg, FantasyUiSkinHelper.BarTrackFrame, new Color(0.18f, 0.20f, 0.28f, 0.92f));
            fBgImg.raycastTarget = false;

            var fillGo = new GameObject("Fill", typeof(RectTransform));
            fillGo.transform.SetParent(feverBg.transform, false);
            var fillRt = fillGo.GetComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = new Vector2(3f, 2f);
            fillRt.offsetMax = new Vector2(-3f, -2f);
            _feverFillImg = fillGo.AddComponent<Image>();
            _feverFillImg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            _feverFillImg.type = Image.Type.Filled;
            _feverFillImg.fillMethod = Image.FillMethod.Horizontal;
            _feverFillImg.fillAmount = 0f;
            _feverFillImg.color = new Color(1.0f, 0.56f, 0.16f, 0.95f);
            _feverFillImg.raycastTarget = false;

            _feverLabel = UiTextFactory.CreateStretch(feverBg.transform, "FeverLbl", "FEVER 0%", 11.5f, Color.white);
            _feverLabel.raycastTarget = false;

            // 2. Active Rule-Breaker / Weather Buff Pill (below Fever Bar: y=-74..-100)
            _buffPillGo = new GameObject("ActiveRuleBreakerPill", typeof(RectTransform));
            _buffPillGo.transform.SetParent(_rootGo.transform, false);
            var pRt = _buffPillGo.GetComponent<RectTransform>();
            pRt.anchorMin = pRt.anchorMax = pRt.pivot = new Vector2(0.5f, 1f);
            pRt.anchoredPosition = new Vector2(0f, -74f);
            pRt.sizeDelta = new Vector2(460f, 26f);
            _buffPillRt = pRt;
            var pImg = _buffPillGo.AddComponent<Image>();
            FantasyUiSkinHelper.ApplySlicedFrame(pImg, FantasyUiSkinHelper.PanelSlate, new Color(0.10f, 0.18f, 0.30f, 0.94f));
            pImg.raycastTarget = false;
            _buffPillText = UiTextFactory.CreateStretch(_buffPillGo.transform, "PillLbl", string.Empty, 13.5f, new Color(0.45f, 0.96f, 1.0f, 1f));
            _buffPillText.raycastTarget = false;
            _buffPillGo.SetActive(false);

            // 3. Top-Right Compact Bounty & 3-Slot Visual Relic Panel
            var sideGo = new GameObject("BountyRelicPanel", typeof(RectTransform));
            sideGo.transform.SetParent(_rootGo.transform, false);
            var sRt = sideGo.GetComponent<RectTransform>();
            sRt.anchorMin = sRt.anchorMax = sRt.pivot = new Vector2(1f, 1f);
            sRt.anchoredPosition = new Vector2(-18f, -120f);
            sRt.sizeDelta = new Vector2(316f, 136f);
            var sImg = sideGo.AddComponent<Image>();
            FantasyUiSkinHelper.ApplySlicedFrame(sImg, FantasyUiSkinHelper.PanelSlate, new Color(0.12f, 0.15f, 0.22f, 0.88f));
            sImg.raycastTarget = false;

            _relicStripText = UiTextFactory.Create(
                sideGo.transform, "RelicsTxt", "성물 (0/3)", 12.5f, TextAlignmentOptions.MidlineLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(12f, -10f), new Vector2(-128f, 28f),
                new Color(1.0f, 0.88f, 0.42f, 1f), FontStyles.Bold, withOutline: false);
            _relicStripText.raycastTarget = false;

            for (int i = 0; i < RelicManager.MaxEquippedSlots; i++)
            {
                var slotGo = new GameObject($"RelicSlot_{i}", typeof(RectTransform));
                slotGo.transform.SetParent(sideGo.transform, false);
                var slotRt = slotGo.GetComponent<RectTransform>();
                slotRt.anchorMin = slotRt.anchorMax = slotRt.pivot = new Vector2(1f, 1f);
                slotRt.anchoredPosition = new Vector2(-12f - (RelicManager.MaxEquippedSlots - 1 - i) * 34f, -8f);
                slotRt.sizeDelta = new Vector2(30f, 30f);

                var frameImg = slotGo.AddComponent<Image>();
                FantasyUiSkinHelper.ApplySlicedFrame(frameImg, FantasyUiSkinHelper.PanelSlate, new Color(0.22f, 0.24f, 0.30f, 0.72f));
                frameImg.raycastTarget = false;
                _relicSlotFrames[i] = frameImg;

                var iconGo = new GameObject("Icon", typeof(RectTransform));
                iconGo.transform.SetParent(slotGo.transform, false);
                var iconRt = iconGo.GetComponent<RectTransform>();
                iconRt.anchorMin = Vector2.zero;
                iconRt.anchorMax = Vector2.one;
                iconRt.offsetMin = new Vector2(4f, 4f);
                iconRt.offsetMax = new Vector2(-4f, -4f);

                var iconImg = iconGo.AddComponent<Image>();
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;
                iconImg.enabled = false;
                _relicSlotIcons[i] = iconImg;
            }

            _bountyText = UiTextFactory.Create(
                sideGo.transform, "BountyTxt", string.Empty, 12f, TextAlignmentOptions.TopLeft,
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(12f, -44f), new Vector2(-24f, -50f),
                new Color(0.88f, 0.94f, 1.0f, 1f), FontStyles.Normal, withOutline: false);
            _bountyText.raycastTarget = false;
        }

        private void Update()
        {
            if (_rootGo == null) return;
            bool visible = _session != null && _session.IsPlaying && _session.AllowFieldObjects;
            if (_rootGo.activeSelf != visible) _rootGo.SetActive(visible);
            if (!visible) return;

            _refreshTimer += Time.unscaledDeltaTime;
            if (_refreshTimer < 0.20f) return;
            _refreshTimer = 0f;

            RefreshFeverBar();
            RefreshBuffPill();
            RefreshRelicsAndBounties();
        }

        private void RefreshFeverBar()
        {
            var fever = _eventView?.FeverSystem;
            if (fever == null || _feverFillImg == null || _feverLabel == null) return;

            if (fever.IsFeverActive)
            {
                _feverFillImg.fillAmount = fever.NormalizedCharge;
                _feverFillImg.color = new Color(1.0f, 0.88f, 0.22f, 1f);
                _feverLabel.text = $"{UiIconRichText.Tag(UiIconRichText.Star)} 각성 피버! {fever.FeverRemaining:0.0}s";
            }
            else if (fever.IsOnCooldown)
            {
                _feverFillImg.fillAmount = fever.NormalizedCooldown;
                _feverFillImg.color = new Color(0.38f, 0.56f, 0.78f, 0.85f);
                _feverLabel.text = $"피버 냉각 중 {fever.CooldownRemaining:0.0}s";
            }
            else
            {
                _feverFillImg.fillAmount = fever.NormalizedCharge;
                _feverFillImg.color = new Color(1.0f, 0.52f, 0.16f, 0.92f);
                _feverLabel.text = $"FEVER {(int)(fever.NormalizedCharge * 100f)}%";
            }
        }

        private void RefreshBuffPill()
        {
            var leader = _playerView?.Entity;
            var dir = _eventView?.EventDirector;
            _sb.Clear();

            if (leader != null && leader.HasMirrorReflector)
            {
                _sb.Append(UiIconRichText.Tag(UiIconRichText.Shield)).Append(" 거울 반사 ").Append(leader.MirrorReflectorRemaining.ToString("0.0")).Append("s  ");
            }
            if (leader != null && leader.HasOverdriveFrenzy)
            {
                _sb.Append(UiIconRichText.Tag(UiIconRichText.Lightning)).Append(" 과충전 폭주 ").Append(leader.OverdriveFrenzyRemaining.ToString("0.0")).Append("s  ");
            }
            if (dir != null && dir.IsChronoStasisActive)
            {
                _sb.Append(UiIconRichText.Tag(UiIconRichText.Portal)).Append(" 시간 정지 ").Append(dir.ChronoStasisRemaining.ToString("0.0")).Append("s  ");
            }
            if (dir != null && dir.ActiveWeather != BattleWeatherType.Clear)
            {
                string wName = dir.ActiveWeather == BattleWeatherType.BloodMoon ? "혈월의 밤" : "유성우 폭격";
                _sb.Append(UiIconRichText.Tag(UiIconRichText.Fire)).Append(' ').Append(wName).Append(' ').Append(dir.WeatherRemaining.ToString("0")).Append('s');
            }

            string text = _sb.ToString();
            bool hasAny = text.Length > 0;
            if (_buffPillGo.activeSelf != hasAny) _buffPillGo.SetActive(hasAny);
            if (hasAny && text != _lastBuffText)
            {
                _lastBuffText = text;
                _buffPillText.text = text;
            }
        }

        private void RefreshRelicsAndBounties()
        {
            var relics = _eventView?.RelicManager;
            if (relics != null)
            {
                _sb.Clear();
                _sb.Append(UiIconRichText.Tag(UiIconRichText.Star)).Append(" 성물 (").Append(relics.EquippedCount).Append('/').Append(RelicManager.MaxEquippedSlots).Append(')');
                string rTxt = _sb.ToString();
                if (rTxt != _lastRelicText)
                {
                    _lastRelicText = rTxt;
                    _relicStripText.text = rTxt;

                    var eq = relics.EquippedRelics;
                    int lit = 0;
                    for (int i = 0; i < _relicSlotFrames.Length; i++)
                    {
                        bool equipped = eq != null && i < eq.Count;
                        if (_relicSlotFrames[i] != null)
                        {
                            FantasyUiSkinHelper.ApplySlicedFrame(
                                _relicSlotFrames[i],
                                equipped ? FantasyUiSkinHelper.PanelOrnateGold : FantasyUiSkinHelper.PanelSlate,
                                equipped ? new Color(1.0f, 0.84f, 0.32f, 1f) : new Color(0.22f, 0.24f, 0.30f, 0.72f));
                        }
                        if (_relicSlotIcons[i] != null)
                        {
                            if (equipped)
                            {
                                Sprite icon = RewardIconHelper.GetOrCreateRewardIcon(eq[i].Id, 48);
                                if (icon == null) icon = UiIconProvider.GetIcon(UiIconRichText.Star);
                                _relicSlotIcons[i].sprite = icon;
                                _relicSlotIcons[i].color = Color.white;
                                _relicSlotIcons[i].enabled = true;
                                lit++;
                            }
                            else
                            {
                                _relicSlotIcons[i].enabled = false;
                            }
                        }
                    }
                    _litRelicSlotCount = lit;
                }
            }

            var bounties = _eventView?.BountyManager?.ActiveBounties;
            if (bounties != null)
            {
                _sb.Clear();
                for (int i = 0; i < bounties.Count; i++)
                {
                    var b = bounties[i];
                    if (i > 0) _sb.Append('\n');
                    _sb.Append(b.IsCompleted ? "[완료] " : "• ").Append(b.Title).Append(" (").Append(b.CurrentCount).Append('/').Append(b.TargetCount).Append(')');
                }
                string bTxt = _sb.ToString();
                if (bTxt != _lastBountyText)
                {
                    _lastBountyText = bTxt;
                    _bountyText.text = bTxt;
                }
            }
        }
    }
}

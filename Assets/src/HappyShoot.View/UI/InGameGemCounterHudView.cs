using TMPro;
using UnityEngine;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Progression;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// Manages real-time run progression gem stone counters (Ruby, Emerald, Amethyst)
    /// within the unified Top-Left Resource HUD, driving sparkling loot punch animations.
    /// </summary>
    public class InGameGemCounterHudView : MonoBehaviour
    {
        private EventBus _eventBus;

        private RectTransform _rubyIconRt;
        private RectTransform _emeraldIconRt;
        private RectTransform _amethystIconRt;

        private TMP_Text _rubyText;
        private TMP_Text _emeraldText;
        private TMP_Text _amethystText;

        private float _rubyPunchScale = 1.0f;
        private float _emeraldPunchScale = 1.0f;
        private float _amethystPunchScale = 1.0f;

        public int RunGoldCount { get; private set; }
        public int RunRubyCount { get; private set; }
        public int RunEmeraldCount { get; private set; }
        public int RunAmethystCount { get; private set; }

        public void Initialize(EventBus eventBus, InGameHudBuilder.HudComponents hud)
        {
            _eventBus = eventBus;
            if (_eventBus != null)
            {
                _eventBus.Subscribe<GemStoneCollectedEvent>(OnGemCollected);
                _eventBus.Subscribe<GoldGainedEvent>(OnGoldGained);
            }

            _rubyIconRt = hud.RubyIconRt;
            _emeraldIconRt = hud.EmeraldIconRt;
            _amethystIconRt = hud.AmethystIconRt;

            _rubyText = hud.RubyText;
            _emeraldText = hud.EmeraldText;
            _amethystText = hud.AmethystText;

            UpdateCounters();
        }

        public void Initialize(EventBus eventBus, Transform parent)
        {
            _eventBus = eventBus;
            if (_eventBus != null)
            {
                _eventBus.Subscribe<GemStoneCollectedEvent>(OnGemCollected);
                _eventBus.Subscribe<GoldGainedEvent>(OnGoldGained);
            }

            if (parent != null)
            {
                var capsule = parent.Find("TopLeftUnifiedResourceCapsule");
                if (capsule != null)
                {
                    var rubySlot = capsule.Find("RubyBadge");
                    if (rubySlot != null)
                    {
                        _rubyIconRt = rubySlot.Find("Icon") as RectTransform;
                        _rubyText = rubySlot.Find("ValueText")?.GetComponent<TMP_Text>();
                    }
                    var emeraldSlot = capsule.Find("EmeraldBadge");
                    if (emeraldSlot != null)
                    {
                        _emeraldIconRt = emeraldSlot.Find("Icon") as RectTransform;
                        _emeraldText = emeraldSlot.Find("ValueText")?.GetComponent<TMP_Text>();
                    }
                    var amethystSlot = capsule.Find("AmethystBadge");
                    if (amethystSlot != null)
                    {
                        _amethystIconRt = amethystSlot.Find("Icon") as RectTransform;
                        _amethystText = amethystSlot.Find("ValueText")?.GetComponent<TMP_Text>();
                    }
                }
            }

            UpdateCounters();
        }

        private void OnDestroy()
        {
            if (_eventBus != null)
            {
                _eventBus.Unsubscribe<GemStoneCollectedEvent>(OnGemCollected);
                _eventBus.Unsubscribe<GoldGainedEvent>(OnGoldGained);
            }
        }

        private void Update()
        {
            if (_rubyPunchScale > 1.001f && _rubyIconRt != null)
            {
                _rubyPunchScale = Mathf.MoveTowards(_rubyPunchScale, 1.0f, Time.unscaledDeltaTime * 2.5f);
                _rubyIconRt.localScale = Vector3.one * _rubyPunchScale;
            }

            if (_emeraldPunchScale > 1.001f && _emeraldIconRt != null)
            {
                _emeraldPunchScale = Mathf.MoveTowards(_emeraldPunchScale, 1.0f, Time.unscaledDeltaTime * 2.5f);
                _emeraldIconRt.localScale = Vector3.one * _emeraldPunchScale;
            }

            if (_amethystPunchScale > 1.001f && _amethystIconRt != null)
            {
                _amethystPunchScale = Mathf.MoveTowards(_amethystPunchScale, 1.0f, Time.unscaledDeltaTime * 2.5f);
                _amethystIconRt.localScale = Vector3.one * _amethystPunchScale;
            }
        }

        private void OnGemCollected(GemStoneCollectedEvent evt)
        {
            switch (evt.GemType)
            {
                case GemType.Ruby:
                    RunRubyCount++;
                    _rubyPunchScale = 1.40f;
                    break;
                case GemType.Emerald:
                    RunEmeraldCount++;
                    _emeraldPunchScale = 1.40f;
                    break;
                case GemType.Amethyst:
                    RunAmethystCount++;
                    _amethystPunchScale = 1.40f;
                    break;
            }

            UpdateCounters();
        }

        private void OnGoldGained(GoldGainedEvent evt) => RunGoldCount = evt.TotalGold;

        private int _cachedRuby = -1;
        private int _cachedEmerald = -1;
        private int _cachedAmethyst = -1;

        private void UpdateCounters()
        {
            if (_cachedRuby != RunRubyCount)
            {
                _cachedRuby = RunRubyCount;
                Core.UiZeroGcFormatHelper.SetIntegerText(_rubyText, RunRubyCount);
            }
            if (_cachedEmerald != RunEmeraldCount)
            {
                _cachedEmerald = RunEmeraldCount;
                Core.UiZeroGcFormatHelper.SetIntegerText(_emeraldText, RunEmeraldCount);
            }
            if (_cachedAmethyst != RunAmethystCount)
            {
                _cachedAmethyst = RunAmethystCount;
                Core.UiZeroGcFormatHelper.SetIntegerText(_amethystText, RunAmethystCount);
            }
        }

        public void ResetRun()
        {
            RunGoldCount = 0;
            RunRubyCount = 0;
            RunEmeraldCount = 0;
            RunAmethystCount = 0;
            _rubyPunchScale = 1f;
            _emeraldPunchScale = 1f;
            _amethystPunchScale = 1f;
            UpdateCounters();
        }
    }
}

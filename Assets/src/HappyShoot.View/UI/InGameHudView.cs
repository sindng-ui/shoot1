using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Leveling;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Skills.Triggers;
using HappyShoot.View.Player;
using HappyShoot.View.UI.Core;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// Master in-game persistent HUD mounted on UiLayer.Hud SafeAreaRoot using TextMeshProUGUI.
    /// Strictly event-driven with 0-GC Update() hot path (cached triggers, quantized dash tenths, TMP SetText).
    /// </summary>
    public class InGameHudView : MonoBehaviour
    {
        public Canvas HudCanvas => Components.Canvas != null ? Components.Canvas : UiCanvasManager.Instance.GetCanvas(UiLayer.Hud);

        private Slider _expSlider;
        private TMP_Text _levelText;
        private TMP_Text _expText;
        private Slider _healthSlider;
        private TMP_Text _healthText;
        private TMP_Text _timerText;
        private TMP_Text _killCountText;
        private TMP_Text _goldText;

        public InGameHudBuilder.HudComponents Components { get; private set; }

        private PlayerView _playerView;
        private LevelSystem _levelSystem;
        private GameSessionEntity _gameSession;
        private EventBus _eventBus;

        private float _targetExpFill;
        private float _currentExpFill;
        private float _targetHpFill;
        private float _currentHpFill;

        private int _cachedKills = -1;
        private int _cachedGold = -1;
        private int _cachedLevel = -1;
        private int _cachedHpCur = -1;
        private int _cachedHpMax = -1;
        private int _cachedExpCur = -1;
        private int _cachedExpReq = -1;
        private int _cachedDashTenths = -2;
        private string _cachedTimerString;

        private readonly CooldownTrigger[] _slotCooldownTriggers = new CooldownTrigger[InGameHudBuilder.MaxSkillSlots];
        private int _activeSkillSlotCount;

        private Image[] _skillSlotIcons;
        private Image[] _skillSlotCooldownMasks;
        private TMP_Text[] _skillSlotLevelTexts;
        private TMP_Text[] _skillSlotCountTexts;
        private GameObject[] _skillSlotRoots;
        private Image[] _passiveSlotIcons;
        private TMP_Text[] _passiveSlotLevelTexts;
        private TMP_Text[] _passiveSlotValueTexts;
        private GameObject[] _passiveSlotRoots;
        private Image _dashIcon;
        private Image _dashCooldownMask;
        private TMP_Text _dashCooldownText;
        private TMP_Text _dashKeyBadgeText;
        private Player.PlayerDashController _dashController;
        private SettingsDialogUiView _settingsDialog;

        public void SetSettingsDialog(SettingsDialogUiView dialog)
        {
            _settingsDialog = dialog;
        }

        public void Initialize(PlayerView playerView, LevelSystem levelSystem, GameSessionEntity gameSession)
        {
            _playerView = playerView;
            _levelSystem = levelSystem;
            _gameSession = gameSession;

            if (_playerView != null)
            {
                _eventBus = _playerView.EventBus;
            }

            EnsureUiElements();
            SubscribeEvents();
            ApplyUiScale();
            UpdateAllUi(immediate: true);

            Domain.Settings.GameSettings.OnSettingsChanged += ApplyUiScale;
            InputDevicePromptHelper.OnTouchModeChanged += RefreshInputPrompts;
            RefreshInputPrompts(InputDevicePromptHelper.IsTouchMode);
        }

        private void OnDestroy()
        {
            UnsubscribeEvents();
            Domain.Settings.GameSettings.OnSettingsChanged -= ApplyUiScale;
            InputDevicePromptHelper.OnTouchModeChanged -= RefreshInputPrompts;
        }

        private void RefreshInputPrompts(bool _)
        {
            if (_dashKeyBadgeText != null)
            {
                _dashKeyBadgeText.text = InputDevicePromptHelper.DashSlotShortLabel;
            }
        }

        private void ApplyUiScale()
        {
            var uiCfg = Config.SkillConfigRepository.Instance.GetConfig()?.UiScale;
            float masterScale = (uiCfg != null && uiCfg.HudMasterScale > 0.01f)
                ? uiCfg.HudMasterScale
                : Domain.Settings.GameSettings.UiScale;

            UiCanvasManager.Instance.SetHudMasterScale(masterScale);

            float curScale = (uiCfg != null && uiCfg.CurrencyScale > 0.01f) ? uiCfg.CurrencyScale : 1.0f;
            if (Components.ResourceCapsuleRt != null) Components.ResourceCapsuleRt.localScale = Vector3.one * curScale;

            float expScale = (uiCfg != null && uiCfg.ExpBarScale > 0.01f) ? uiCfg.ExpBarScale : 1.0f;
            if (Components.ExpBarRt != null) Components.ExpBarRt.localScale = Vector3.one * expScale;

            float hpScale = (uiCfg != null && uiCfg.HudHpBarScale > 0.01f) ? uiCfg.HudHpBarScale : 1.0f;
            if (Components.HealthBarRt != null) Components.HealthBarRt.localScale = Vector3.one * hpScale;

            if (_playerView != null)
            {
                var pBar = _playerView.GetComponentInChildren<PlayerHealthBarView>();
                if (pBar != null && uiCfg != null) pBar.ApplyScale(uiCfg.PlayerHealthBarScale);
            }
        }

        private void SubscribeEvents()
        {
            if (_eventBus == null) return;

            _eventBus.Subscribe<PlayerDamagedEvent>(OnPlayerDamaged);
            _eventBus.Subscribe<PlayerHealedEvent>(OnPlayerHealed);
            _eventBus.Subscribe<PlayerLevelUpEvent>(OnLevelUp);
            _eventBus.Subscribe<ExpGainedEvent>(OnExpGained);
            _eventBus.Subscribe<KillCountUpdatedEvent>(OnKillCountUpdated);
            _eventBus.Subscribe<GoldGainedEvent>(OnGoldGained);
            _eventBus.Subscribe<SurvivalTimeUpdatedEvent>(OnSurvivalTimeUpdated);
            _eventBus.Subscribe<PlayerLoadoutChangedEvent>(OnLoadoutChanged);
            _eventBus.Subscribe<LeaderSwitchedEvent>(OnLeaderSwitched);
            _eventBus.Subscribe<SkillEvolvedEvent>(OnSkillEvolved);
        }

        private void UnsubscribeEvents()
        {
            if (_eventBus == null) return;

            _eventBus.Unsubscribe<PlayerDamagedEvent>(OnPlayerDamaged);
            _eventBus.Unsubscribe<PlayerHealedEvent>(OnPlayerHealed);
            _eventBus.Unsubscribe<PlayerLevelUpEvent>(OnLevelUp);
            _eventBus.Unsubscribe<ExpGainedEvent>(OnExpGained);
            _eventBus.Unsubscribe<KillCountUpdatedEvent>(OnKillCountUpdated);
            _eventBus.Unsubscribe<GoldGainedEvent>(OnGoldGained);
            _eventBus.Unsubscribe<SurvivalTimeUpdatedEvent>(OnSurvivalTimeUpdated);
            _eventBus.Unsubscribe<PlayerLoadoutChangedEvent>(OnLoadoutChanged);
            _eventBus.Unsubscribe<LeaderSwitchedEvent>(OnLeaderSwitched);
            _eventBus.Unsubscribe<SkillEvolvedEvent>(OnSkillEvolved);
        }

        private void Update()
        {
            if (_expSlider != null && Mathf.Abs(_currentExpFill - _targetExpFill) > 0.001f)
            {
                _currentExpFill = Mathf.Lerp(_currentExpFill, _targetExpFill, Time.unscaledDeltaTime * 10f);
                _expSlider.value = _currentExpFill;
            }

            if (_healthSlider != null && Mathf.Abs(_currentHpFill - _targetHpFill) > 0.001f)
            {
                _currentHpFill = Mathf.Lerp(_currentHpFill, _targetHpFill, Time.unscaledDeltaTime * 12f);
                _healthSlider.value = _currentHpFill;
            }

            // 0-GC cooldown mask sweep using cached trigger references only
            for (int i = 0; i < _activeSkillSlotCount; i++)
            {
                var cd = _slotCooldownTriggers[i];
                if (cd != null && _skillSlotCooldownMasks[i] != null)
                {
                    _skillSlotCooldownMasks[i].fillAmount = Mathf.Clamp01(1.0f - cd.NormalizedProgress);
                }
            }

            UpdateDashCooldownDisplay();
        }

        private void OnPlayerDamaged(PlayerDamagedEvent evt) => UpdateHpDisplay(evt.RemainingHealth, evt.MaxHealth);
        private void OnPlayerHealed(PlayerHealedEvent evt) => UpdateHpDisplay(evt.CurrentHealth, evt.MaxHealth);

        private void OnLevelUp(PlayerLevelUpEvent evt)
        {
            UpdateLevelDisplay(evt.NewLevel);
            if (_levelSystem != null)
            {
                _targetExpFill = _levelSystem.RequiredExp > 0 ? (float)_levelSystem.CurrentExp / _levelSystem.RequiredExp : 0f;
                UpdateExpTextDisplay(_levelSystem.CurrentExp, _levelSystem.RequiredExp);
            }
            UpdateSkillsDisplay();
        }

        private void OnExpGained(ExpGainedEvent evt)
        {
            _targetExpFill = evt.RequiredExp > 0 ? (float)evt.CurrentExp / evt.RequiredExp : 0f;
            UpdateExpTextDisplay(evt.CurrentExp, evt.RequiredExp);
        }

        private void OnKillCountUpdated(KillCountUpdatedEvent evt) => UpdateKillCountDisplay(evt.TotalKills);
        private void OnGoldGained(GoldGainedEvent evt) => UpdateGoldDisplay(evt.TotalGold);
        private void OnSurvivalTimeUpdated(SurvivalTimeUpdatedEvent evt) => UpdateTimerDisplay();
        private void OnLoadoutChanged(PlayerLoadoutChangedEvent evt) => UpdateSkillsDisplay();
        private void OnLeaderSwitched(LeaderSwitchedEvent evt) => UpdateAllUi(immediate: true);
        private void OnSkillEvolved(SkillEvolvedEvent evt) => UpdateSkillsDisplay();

        private void UpdateTimerDisplay()
        {
            if (_timerText == null || _gameSession == null) return;
            string formatted = _gameSession.GetFormattedTime();
            if (!ReferenceEquals(_cachedTimerString, formatted))
            {
                _cachedTimerString = formatted;
                _timerText.text = formatted;
            }
        }

        public void UpdateAllUi(bool immediate = false)
        {
            if (_playerView != null && _playerView.Entity != null)
            {
                var entity = _playerView.Entity;
                UpdateHpDisplay(entity.CurrentHealth, entity.Stats.MaxHealth, immediate);
            }

            if (_levelSystem != null)
            {
                UpdateLevelDisplay(_levelSystem.Level);
                _targetExpFill = _levelSystem.RequiredExp > 0 ? (float)_levelSystem.CurrentExp / _levelSystem.RequiredExp : 0f;
                UpdateExpTextDisplay(_levelSystem.CurrentExp, _levelSystem.RequiredExp);
                if (immediate)
                {
                    _currentExpFill = _targetExpFill;
                    if (_expSlider != null) _expSlider.value = _currentExpFill;
                }
            }

            if (_gameSession != null)
            {
                UpdateKillCountDisplay(_gameSession.KillCount);
                UpdateGoldDisplay(_gameSession.GoldEarned);
                UpdateTimerDisplay();
            }

            UpdateSkillsDisplay();
        }

        public void UpdateSkillsDisplay()
        {
            if (_playerView == null || _playerView.Entity == null || _skillSlotRoots == null) return;

            var allSkills = _playerView.Entity.Skills;
            int total = allSkills != null ? allSkills.Count : 0;

            int slotIdx = 0;
            for (int s = 0; s < total && slotIdx < InGameHudBuilder.MaxSkillSlots; s++)
            {
                var skill = allSkills[s];
                if (skill == null) continue;
                if (skill.Id == "orbital" || skill.Id.StartsWith("passive_")) continue;

                if (skill is CompositeSkill comp && comp.Trigger is CooldownTrigger cd)
                {
                    _slotCooldownTriggers[slotIdx] = cd;

                    if (_skillSlotRoots[slotIdx] != null) _skillSlotRoots[slotIdx].SetActive(true);
                    if (_skillSlotIcons[slotIdx] != null)
                    {
                        _skillSlotIcons[slotIdx].sprite = Utils.RewardIconHelper.GetOrCreateRewardIcon(skill.Id);
                    }
                    if (_skillSlotLevelTexts[slotIdx] != null)
                    {
                        _skillSlotLevelTexts[slotIdx].text = UiZeroGcFormatHelper.GetLevelLabel(skill.Level);
                    }
                    if (_skillSlotCountTexts != null && slotIdx < _skillSlotCountTexts.Length && _skillSlotCountTexts[slotIdx] != null)
                    {
                        int projCount = GetSkillProjectileCount(skill);
                        _skillSlotCountTexts[slotIdx].text = projCount > 1 ? UiZeroGcFormatHelper.GetIntegerString(projCount) : "";
                    }
                    if (_skillSlotCooldownMasks[slotIdx] != null)
                    {
                        _skillSlotCooldownMasks[slotIdx].fillAmount = Mathf.Clamp01(1.0f - cd.NormalizedProgress);
                    }

                    slotIdx++;
                }
            }

            _activeSkillSlotCount = slotIdx;

            for (int i = slotIdx; i < InGameHudBuilder.MaxSkillSlots; i++)
            {
                _slotCooldownTriggers[i] = null;
                if (_skillSlotRoots[i] != null) _skillSlotRoots[i].SetActive(false);
            }

            UpdatePassivesDisplay();
        }

        public void UpdatePassivesDisplay()
        {
            if (_playerView == null || _playerView.Entity == null || _passiveSlotRoots == null) return;

            var passives = _playerView.Entity.PassiveLevels;
            int slotIdx = 0;

            if (passives != null)
            {
                foreach (var kvp in passives)
                {
                    if (slotIdx >= InGameHudBuilder.MaxPassiveSlots) break;

                    string id = kvp.Key;
                    int level = kvp.Value;
                    if (level <= 0) continue;

                    if (_passiveSlotRoots[slotIdx] != null) _passiveSlotRoots[slotIdx].SetActive(true);
                    if (_passiveSlotIcons[slotIdx] != null)
                    {
                        _passiveSlotIcons[slotIdx].sprite = Utils.RewardIconHelper.GetOrCreateRewardIcon(id, 80);
                    }
                    if (_passiveSlotLevelTexts[slotIdx] != null)
                    {
                        _passiveSlotLevelTexts[slotIdx].text = UiZeroGcFormatHelper.GetIntegerString(level);
                    }
                    if (_passiveSlotValueTexts[slotIdx] != null)
                    {
                        _passiveSlotValueTexts[slotIdx].text = GetPassiveValueText(id, level);
                    }

                    slotIdx++;
                }
            }

            for (int i = slotIdx; i < InGameHudBuilder.MaxPassiveSlots; i++)
            {
                if (_passiveSlotRoots[i] != null) _passiveSlotRoots[i].SetActive(false);
            }
        }

        private string GetPassiveValueText(string passiveId, int level)
        {
            var cfg = Config.SkillConfigRepository.Instance?.GetConfig()?.Passives;
            switch (passiveId)
            {
                case "passive_fang": return $"+{level * (cfg != null ? cfg.FangAttackPowerPercent : 15f):0}% ATK";
                case "passive_feather": return $"+{level * (cfg != null ? cfg.FeatherProjSpeedPercent : 12f):0}% SPD";
                case "passive_rune": return $"+{level * (cfg != null ? cfg.RuneAreaMultiplierPercent : 15f):0}% RNG";
                case "passive_armor": return $"+{level * (cfg != null ? cfg.ArmorAmount : 5f):0} ARM";
                case "passive_ring": return $"+{level * (cfg != null ? cfg.RingPickupRadius : 0.5f):0.0}m 자석";
                case "passive_heart": return $"+{level * (cfg != null ? cfg.HeartMaxHp : 20f):0} HP";
                case "passive_crit": return $"+{level * (cfg != null ? cfg.CritEyeChancePercent : 8f):0}% CRT";
                case "passive_ignition": return $"+{level * 15}% {UiIconRichText.Tag(UiIconRichText.Fire)}";
                case "passive_overcharge": return $"+{level * 15}% {UiIconRichText.Tag(UiIconRichText.Lightning)}";
                default: return UiZeroGcFormatHelper.GetLevelLabel(level);
            }
        }

        private int GetSkillProjectileCount(ISkill skill)
        {
            if (skill == null) return 0;
            int extraProj = _playerView != null && _playerView.Entity != null ? _playerView.Entity.Stats.ExtraProjectiles : 0;

            if (skill is CompositeSkill comp)
            {
                if (comp.Effect is Domain.Skills.Effects.FireballEffect fb) return fb.FireballCount + extraProj;
                if (comp.Effect is Domain.Skills.Effects.MeteorStrikeEffect ms) return ms.FireballCount + extraProj;
                if (comp.Effect is Domain.Skills.Effects.PiercingArrowEffect pa) return pa.ArrowCount + extraProj;
                if (comp.Effect is Domain.Skills.Effects.StormArrowEffect sb) return sb.BaseArrowCount + extraProj;
                if (comp.Effect is Domain.Skills.Effects.WindGlaiveEffect wg) return wg.GlaiveCount + extraProj;
                if (comp.Effect is Domain.Skills.Effects.PhantomGlaiveEffect pg) return pg.PhantomCount + extraProj;
                if (comp.Effect is Domain.Skills.Effects.ChainLightningEffect cl) return cl.ChainCount;
                if (comp.Effect is Domain.Skills.Effects.GigastormLightningEffect gsl) return gsl.ChainCount;
                if (comp.Effect is Domain.Skills.Effects.BlizzardNovaEffect bn) return bn.ShardCount;
                if (comp.Effect is Domain.Skills.Effects.GlacialCataclysmEffect gc) return 8;
                if (comp.Effect is Domain.Skills.Effects.TempestWhirlwindEffect tw) return tw.SlashWaveCount;
            }
            return 0;
        }

        private void UpdateHpDisplay(float currentHp, float maxHp, bool immediate = false)
        {
            float fill = maxHp > 0f ? Mathf.Clamp01(currentHp / maxHp) : 0f;
            _targetHpFill = fill;
            if (immediate)
            {
                _currentHpFill = fill;
                if (_healthSlider != null) _healthSlider.value = fill;
            }

            int curInt = (int)currentHp;
            int maxInt = (int)maxHp;
            if (_healthText != null && (_cachedHpCur != curInt || _cachedHpMax != maxInt))
            {
                _cachedHpCur = curInt;
                _cachedHpMax = maxInt;
                UiZeroGcFormatHelper.SetRatioText(_healthText, curInt, maxInt);
            }
        }

        private void UpdateLevelDisplay(int level)
        {
            if (_cachedLevel == level) return;
            _cachedLevel = level;
            UiZeroGcFormatHelper.SetIntegerText(_levelText, level);
        }

        private void UpdateExpTextDisplay(int currentExp, int requiredExp)
        {
            if (_expText == null || (_cachedExpCur == currentExp && _cachedExpReq == requiredExp)) return;
            _cachedExpCur = currentExp;
            _cachedExpReq = requiredExp;
            int percent = requiredExp > 0 ? (int)((float)currentExp / requiredExp * 100f) : 100;
            UiZeroGcFormatHelper.SetExpText(_expText, currentExp, requiredExp, percent);
        }

        private void UpdateKillCountDisplay(int kills)
        {
            if (_cachedKills == kills) return;
            _cachedKills = kills;
            UiZeroGcFormatHelper.SetIntegerText(_killCountText, kills);
        }

        private void UpdateGoldDisplay(int gold)
        {
            if (_cachedGold == gold) return;
            _cachedGold = gold;
            UiZeroGcFormatHelper.SetGoldText(_goldText, gold);
        }

        private void EnsureUiElements()
        {
            if (_expSlider != null && _healthSlider != null) return;

            var hud = InGameHudBuilder.BuildHud(this.transform);
            Components = hud;

            _expSlider = hud.ExpSlider; _levelText = hud.LevelText; _expText = hud.ExpText;
            _healthSlider = hud.HealthSlider; _healthText = hud.HealthText; _timerText = hud.TimerText;
            _killCountText = hud.KillCountText; _goldText = hud.GoldText;
            _skillSlotIcons = hud.SkillSlotIcons; _skillSlotCooldownMasks = hud.SkillSlotCooldownMasks;
            _skillSlotLevelTexts = hud.SkillSlotLevelTexts; _skillSlotCountTexts = hud.SkillSlotCountTexts; _skillSlotRoots = hud.SkillSlotRoots;
            _passiveSlotIcons = hud.PassiveSlotIcons; _passiveSlotLevelTexts = hud.PassiveSlotLevelTexts;
            _passiveSlotValueTexts = hud.PassiveSlotValueTexts; _passiveSlotRoots = hud.PassiveSlotRoots;
            _dashIcon = hud.DashIcon; _dashCooldownMask = hud.DashCooldownMask;
            _dashCooldownText = hud.DashCooldownText; _dashKeyBadgeText = hud.DashKeyBadgeText;
            if (_dashIcon != null) _dashIcon.sprite = Utils.HudSpriteHelper.GetOrCreateDashSkillIcon();
        }

        private void UpdateDashCooldownDisplay()
        {
            if (_dashController == null && _playerView != null)
            {
                _dashController = _playerView.GetComponent<Player.PlayerDashController>();
            }

            if (_dashController != null)
            {
                bool onCooldown = _dashController.CurrentCharges == 0;
                float rem = _dashController.CooldownRemaining;

                if (_dashCooldownMask != null)
                {
                    _dashCooldownMask.fillAmount = onCooldown ? _dashController.CooldownRatio : 0f;
                }

                if (_dashCooldownText != null)
                {
                    int tenths = (onCooldown && rem > 0.05f) ? Mathf.RoundToInt(rem * 10f) : -1;
                    if (_cachedDashTenths != tenths)
                    {
                        _cachedDashTenths = tenths;
                        _dashCooldownText.text = tenths >= 0 ? UiZeroGcFormatHelper.GetTenthsString(rem) : "";
                    }
                }
            }
        }
    }
}

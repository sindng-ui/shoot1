using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Forge;
using HappyShoot.Domain.Meta;
using HappyShoot.Domain.Progression;
using HappyShoot.Domain.Session;
using HappyShoot.View.Bootstrap;
using HappyShoot.View.Companion;
using HappyShoot.View.Forge;
using HappyShoot.View.Player;
using HappyShoot.View.UI.Core;
using HappyShoot.View.Utils;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// Context data bundle for configuring the Sandbox Progress Reset feature.
    /// </summary>
    public class SandboxResetContext
    {
        public PlayerView PlayerView;
        public SkillTreeManager SkillTreeManager;
        public CompanionManagerView CompanionManager;
        public RuneManager RuneManager;
        public JsonForgeStorage ForgeStorage;
        public GameSessionEntity GameSession;
        public MetaShopManager MetaShopManager;
        public HappyShoot.Domain.Save.UnifiedSaveManager UnifiedSaveManager;
    }

    /// <summary>
    /// Controls the Sandbox Progress Reset button and its orchestration.
    /// Safely resets:
    ///   1) All currencies (Gold, Ruby, Emerald, Amethyst) to 0
    ///   2) Obtained companions (Warrior, Ranger) removed
    ///   3) Permanent progression skill tree and meta upgrades to 0
    ///   4) Magic Forge runes, crystals, and reforges cleared
    /// strictly isolated to keep SkillTuningUiView under 500 lines.
    /// </summary>
    public class SkillTuningResetController : MonoBehaviour
    {
        private SandboxResetContext _ctx;
        private TMP_Text _statusNoticeText;

        private Button _resetButton;
        private Image _resetButtonImg;
        private TMP_Text _resetButtonText;

        private bool _isConfirming = false;
        private Coroutine _confirmTimeoutCoroutine;

        private const string DefaultButtonLabel = "🗑️ 진행도 RESET (재화·동료·성장·대장간)";
        private const string ConfirmButtonLabel = "⚠️ 정말 초기화할까요? (한 번 더 클릭)";
        private static readonly Color NormalColor = new Color(0.68f, 0.16f, 0.18f, 1.0f); // Dark Crimson
        private static readonly Color ConfirmColor = new Color(0.92f, 0.28f, 0.12f, 1.0f); // Fiery Orange-Red

        public void Initialize(SandboxResetContext ctx, TMP_Text statusNoticeText)
        {
            _ctx = ctx;
            _statusNoticeText = statusNoticeText;
        }

        public void BuildResetButton(Transform parent, float yPosition)
        {
            var btnGo = new GameObject("Btn_ResetProgress");
            btnGo.transform.SetParent(parent, false);
            var rt = btnGo.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, yPosition);
            rt.sizeDelta = new Vector2(460f, 32f);

            _resetButtonImg = btnGo.AddComponent<Image>();
            _resetButtonImg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            _resetButtonImg.color = NormalColor;

            _resetButton = btnGo.AddComponent<Button>();
            _resetButton.targetGraphic = _resetButtonImg;
            _resetButton.onClick.AddListener(OnResetButtonClicked);

            _resetButtonText = SkillTuningSliderFactory.CreateText(
                btnGo.transform,
                "Txt",
                DefaultButtonLabel,
                12,
                TextAnchor.MiddleCenter,
                Vector2.zero,
                Vector2.one,
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                Vector2.zero,
                Color.white);
            _resetButtonText.fontStyle = FontStyles.Bold;
        }

        private void OnResetButtonClicked()
        {
            if (!_isConfirming)
            {
                // First click: Request confirmation
                _isConfirming = true;
                if (_resetButtonText != null) _resetButtonText.text = ConfirmButtonLabel;
                if (_resetButtonImg != null) _resetButtonImg.color = ConfirmColor;

                if (_statusNoticeText != null)
                {
                    _statusNoticeText.text = "⚠️ 3.5초 내에 버튼을 한 번 더 클릭하면 영구 진행도가 초기화됩니다!";
                    _statusNoticeText.color = new Color(1.0f, 0.75f, 0.2f);
                }

                if (_confirmTimeoutCoroutine != null) StopCoroutine(_confirmTimeoutCoroutine);
                _confirmTimeoutCoroutine = StartCoroutine(CancelConfirmAfterDelay(3.5f));
            }
            else
            {
                // Second click: Execute Reset
                if (_confirmTimeoutCoroutine != null)
                {
                    StopCoroutine(_confirmTimeoutCoroutine);
                    _confirmTimeoutCoroutine = null;
                }
                _isConfirming = false;
                ResetButtonUiState();

                ExecuteReset();
            }
        }

        private IEnumerator CancelConfirmAfterDelay(float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            _isConfirming = false;
            ResetButtonUiState();
            if (_statusNoticeText != null)
            {
                _statusNoticeText.text = "💡 초기화가 취소되었습니다.";
                _statusNoticeText.color = new Color(0.6f, 0.85f, 1f, 0.9f);
            }
        }

        private void ResetButtonUiState()
        {
            if (_resetButtonText != null) _resetButtonText.text = DefaultButtonLabel;
            if (_resetButtonImg != null) _resetButtonImg.color = NormalColor;
        }

        /// <summary>
        /// Orchestrates the 4 reset specifications:
        /// 1) All currencies to 0
        /// 2) Obtained companions removed
        /// 3) Permanent progression skills reset
        /// 4) Magic Forge cleared
        /// </summary>
        public void ExecuteReset()
        {
            // ── 1) All Currencies (Gold, Ruby, Emerald, Amethyst) to 0 & 3) Permanent Skill Tree Reset ──
            if (_ctx?.UnifiedSaveManager != null)
            {
                _ctx.UnifiedSaveManager.ResetAllProgression();
            }
            if (_ctx?.SkillTreeManager != null)
            {
                _ctx.SkillTreeManager.ResetProgression();
            }

            if (_ctx?.MetaShopManager != null)
            {
                _ctx.MetaShopManager.ResetProgression();
            }
            else if (PlayerPrefs.HasKey("HappyShoot_MetaSave"))
            {
                PlayerPrefs.DeleteKey("HappyShoot_MetaSave");
                PlayerPrefs.Save();
            }

            if (_ctx?.GameSession != null)
            {
                _ctx.GameSession.ResetGold();
            }

            var gemCounter = FindFirstObjectByType<InGameGemCounterHudView>();
            if (gemCounter != null)
            {
                gemCounter.ResetRun();
            }

            // ── 2) Obtained Companions (Warrior, Ranger) Removed ──
            if (_ctx?.CompanionManager != null)
            {
                _ctx.CompanionManager.ResetCompanions();
            }

            var charSelectView = FindFirstObjectByType<CharacterSelectUiView>();
            if (charSelectView != null && _ctx?.SkillTreeManager != null)
            {
                charSelectView.SetSkillTreeManager(_ctx.SkillTreeManager);
            }
            Hub.HubSanctuaryController.Instance?.RefreshProgressVisuals();

            // ── 3) Re-calculate Player Stats without Permanent Progression ──
            if (_ctx?.PlayerView?.Entity != null && _ctx?.SkillTreeManager != null)
            {
                var baseWizardStats = new CharacterStats(
                    maxHealth: 85f,
                    healthRegen: 0f,
                    moveSpeed: 5.0f,
                    attackPowerMultiplier: 1.25f,
                    armor: 0f,
                    critChance: 0.10f,
                    critDamageMultiplier: 1.5f,
                    cooldownReduction: 0.15f,
                    areaMultiplier: 1.2f,
                    projectileSpeedMultiplier: 1.0f,
                    extraProjectiles: 0,
                    pickupRadius: 3.0f
                );

                _ctx.PlayerView.Entity.Stats = SkillTreeApplier.ApplyStats(
                    baseWizardStats,
                    _ctx.SkillTreeManager,
                    CharacterClassType.Wizard);
                _ctx.PlayerView.Entity.ProgressionFlags = SkillTreeApplier.BuildFlags(
                    _ctx.SkillTreeManager,
                    CharacterClassType.Wizard);
            }

            // ── 4) Magic Forge Cleared (preserve UnifiedSaveManager binding when present) ──
            if (_ctx?.UnifiedSaveManager != null)
            {
                var unifiedForge = _ctx.UnifiedSaveManager.Data.Forge;
                if (_ctx.RuneManager != null)
                {
                    _ctx.RuneManager.SetSaveData(unifiedForge, _ctx.UnifiedSaveManager.CreateForgeSaveCallback());
                }
                if (_ctx.ForgeStorage != null)
                {
                    _ctx.ForgeStorage.Save(unifiedForge);
                }
            }
            else
            {
                var freshForgeData = new ForgeSaveData();
                if (_ctx?.ForgeStorage != null)
                {
                    _ctx.ForgeStorage.Save(freshForgeData);
                }
                if (_ctx?.RuneManager != null)
                {
                    _ctx.RuneManager.SetSaveData(freshForgeData, () => _ctx.ForgeStorage?.Save(_ctx.RuneManager.SaveData));
                }
            }

            if (_ctx?.PlayerView?.Entity?.Skills != null && _ctx?.RuneManager != null)
            {
                foreach (var skill in _ctx.PlayerView.Entity.Skills)
                {
                    SkillRegistryHelper.ApplyRuneToSkill(skill, _ctx.RuneManager);
                }
            }

            // ── Feedback Notice ──
            if (_statusNoticeText != null)
            {
                _statusNoticeText.text = "🗑️ [초기화 완료] 재화(골드/보석 0), 동료 제거, 영구 성장 스킬 및 마법 대장간이 리셋되었습니다!";
                _statusNoticeText.color = new Color(0.3f, 1.0f, 0.5f);
            }

            Debug.Log("[SkillTuningResetController] All 4 categories (Currencies, Companions, SkillTree, Magic Forge) successfully reset to 0!");
        }
    }
}

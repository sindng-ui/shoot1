using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Gems;
using HappyShoot.Domain.Leveling;
using HappyShoot.Domain.Skills;
using HappyShoot.View.Config;
using HappyShoot.View.Monsters;
using HappyShoot.View.Player;
using HappyShoot.View.UI.Core;
using HappyShoot.View.Utils;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// Combat & Balance Sandbox UI for real-time live parameter adjustments of Skills, EXP system, and Monster Stats.
    /// Strictly modular and under 500 lines.
    /// </summary>
    public class SkillTuningUiView : MonoBehaviour
    {
        private PlayerView _playerView;
        private SkillRewardManager _rewardManager;
        private MonsterSpawnerView _spawnerView;
        private LevelSystem _levelSystem;
        private GemManager _gemManager;
        private SkillConfigData _config;

        private GameObject _panelRoot;
        private GameObject _contentBox;
        private TMP_Text _collapseBtnText;
        private bool _isCollapsed = false;

        private Transform _slidersContainer;
        private TMP_Text _statusNoticeText;
        private TMP_Text _spamBtnText;
        private Image _spamBtnImg;
        private bool _isInfiniteSpam = false;

        private bool _isAddMode = false;
        private Image _btnSwitchModeImg;
        private Image _btnAddModeImg;

        private string _selectedCategory = "warrior";
        private string _selectedSkillId = "slash";
        private int _selectedMonsterIdx = 0;
        private List<GameObject> _utilityToolbarGos;
        private readonly List<GameObject> _activeSliderRows = new List<GameObject>();
        private readonly Dictionary<string, Image> _categoryTabImgs = new Dictionary<string, Image>();
        private readonly Dictionary<string, (GameObject go, Image img)> _skillTabButtons = new Dictionary<string, (GameObject, Image)>();
        private List<Image> _levelButtonImgs = new List<Image>();
        private List<Image> _monsterSubTabImgs = new List<Image>();
        private SkillTuningResetController _resetController;

        public void Initialize(
            PlayerView playerView,
            SkillRewardManager rewardManager,
            MonsterSpawnerView spawnerView = null,
            LevelSystem levelSystem = null,
            GemManager gemManager = null)
        {
            _playerView = playerView;
            _rewardManager = rewardManager;
            _spawnerView = spawnerView;
            _levelSystem = levelSystem;
            _gemManager = gemManager;
            _config = SkillConfigRepository.Instance.GetConfig();
            SkillTuningMemoryCache.ImportFromConfig(_config);

            BuildUi();
            SelectCategory("warrior");
        }

        public void Show() => _panelRoot?.SetActive(true);
        public void Hide()
        {
            SkillTuningMotionLabConfigurator.ResetPreviewState(_playerView, _config?.CharacterMotion);
            _panelRoot?.SetActive(false);
        }

        private static bool IsNonSkillTab(string skillId) =>
            skillId == "monster_tuning" || skillId == "exp_tuning" || skillId == "crit_tuning" ||
            skillId == "companion_tuning" || skillId == "char_scale_tuning" || skillId == "ui_scale_tuning" ||
            skillId == "wizard_staff_tuning" || skillId == "game_juice_tuning" || skillId == "motion_lab_tuning";

        private void BuildUi()
        {
            var canvasMgr = UiCanvasManager.EnsureInitialized();

            // 1. Root Container (Mounted on UiLayer.Overlay SafeAreaRoot)
            _panelRoot = new GameObject("CombatSandboxRoot", typeof(RectTransform));
            var rootRt = _panelRoot.GetComponent<RectTransform>();
            rootRt.anchorMin = new Vector2(0f, 0.5f);
            rootRt.anchorMax = new Vector2(0f, 0.5f);
            rootRt.pivot = new Vector2(0f, 0.5f);
            rootRt.anchoredPosition = new Vector2(16f, -22f);
            rootRt.sizeDelta = new Vector2(500f, 720f);
            canvasMgr.Mount(UiLayer.Overlay, rootRt, subPriority: 90, insideSafeArea: true);

            // 2. Collapse Tab
            var tabGo = new GameObject("TuningCollapseTab");
            tabGo.transform.SetParent(_panelRoot.transform, false);
            var tabRt = tabGo.AddComponent<RectTransform>();
            tabRt.anchorMin = new Vector2(1f, 0.5f);
            tabRt.anchorMax = new Vector2(1f, 0.5f);
            tabRt.pivot = new Vector2(0f, 0.5f);
            tabRt.anchoredPosition = Vector2.zero;
            tabRt.sizeDelta = new Vector2(40f, 110f);

            var tabImg = tabGo.AddComponent<Image>();
            tabImg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            tabImg.color = new Color(0.10f, 0.15f, 0.22f, 0.95f);

            var tabBtn = tabGo.AddComponent<Button>();
            tabBtn.onClick.AddListener(ToggleCollapse);

            _collapseBtnText = SkillTuningSliderFactory.CreateText(tabGo.transform, "Label", "◀\n접\n기", 13, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, Color.cyan);

            // 3. Content Box
            _contentBox = new GameObject("TuningContentBox");
            _contentBox.transform.SetParent(_panelRoot.transform, false);
            var contentRt = _contentBox.AddComponent<RectTransform>();
            contentRt.anchorMin = Vector2.zero;
            contentRt.anchorMax = Vector2.one;
            contentRt.offsetMin = Vector2.zero;
            contentRt.offsetMax = Vector2.zero;

            var bgImg = _contentBox.AddComponent<Image>();
            bgImg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            bgImg.color = new Color(0.08f, 0.11f, 0.16f, 0.94f);

            SkillTuningSliderFactory.CreateText(_contentBox.transform, "Header", "🧪 [전투 & 밸런스 샌드박스]", 16, TextAnchor.MiddleCenter, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(480f, 32f), new Color(0.3f, 1.0f, 0.5f));

            var modes = SkillTuningUiBuilder.CreateSelectionModeButtons(_contentBox.transform, SetSelectionMode);
            _btnSwitchModeImg = modes.switchImg;
            _btnAddModeImg = modes.addImg;

            SkillTuningUiBuilder.CreateCategoryTabs(_contentBox.transform, _categoryTabImgs, SelectCategory);
            SkillTuningUiBuilder.CreateSkillSelectButtons(_contentBox.transform, _skillTabButtons, SelectSkill, UnequipSkill);
            var utils = SkillTuningUiBuilder.CreateUtilityToolbar(_contentBox.transform, ToggleInfiniteSpam, ResetDummies, AddBatDummies);
            _spamBtnImg = utils.spamImg;
            _spamBtnText = utils.spamTxt;
            _utilityToolbarGos = utils.toolbarGos;

            _levelButtonImgs = SkillTuningUiBuilder.CreateLevelSelectors(_contentBox.transform, SetSkillLevel);
            _monsterSubTabImgs = SkillTuningUiBuilder.CreateMonsterSubTabs(_contentBox.transform, SelectMonsterSubTab);
            SetMonsterSubTabsVisible(false);

            _slidersContainer = SkillTuningUiBuilder.CreateSlidersScrollView(_contentBox.transform);
            CreateBottomActionButtons();
        }

        public void SetupResetController(SandboxResetContext ctx)
        {
            if (_resetController == null)
                _resetController = gameObject.AddComponent<SkillTuningResetController>();
            _resetController.Initialize(ctx, _statusNoticeText);
        }

        private void SetMonsterSubTabsVisible(bool visible)
        {
            for (int i = 0; i < _monsterSubTabImgs.Count; i++)
                if (_monsterSubTabImgs[i] != null) _monsterSubTabImgs[i].gameObject.SetActive(visible);
            for (int i = 0; i < _levelButtonImgs.Count; i++)
                if (_levelButtonImgs[i] != null) _levelButtonImgs[i].gameObject.SetActive(!visible);
            if (_utilityToolbarGos != null)
            {
                for (int i = 0; i < _utilityToolbarGos.Count; i++)
                    if (_utilityToolbarGos[i] != null) _utilityToolbarGos[i].SetActive(!visible);
            }
        }

        private void SelectMonsterSubTab(int idx)
        {
            _selectedMonsterIdx = idx;
            for (int i = 0; i < _monsterSubTabImgs.Count; i++)
            {
                if (i == idx)
                {
                    // Selected: Bosses get fiery vermilion, normal monsters get red-orange
                    _monsterSubTabImgs[i].color = (i >= 7) ? new Color(0.95f, 0.40f, 0.15f, 1f) : new Color(0.8f, 0.3f, 0.2f, 1f);
                }
                else
                {
                    // Unselected: Bosses get deep burgundy/wine, normal monsters get slate blue
                    _monsterSubTabImgs[i].color = (i >= 7) ? new Color(0.30f, 0.15f, 0.22f, 0.95f) : new Color(0.18f, 0.24f, 0.35f, 1f);
                }
            }
            RebuildSlidersForSelectedSkill();
        }

        private void SetSelectionMode(bool isAddMode)
        {
            _isAddMode = isAddMode;
            if (_btnSwitchModeImg != null) _btnSwitchModeImg.color = !_isAddMode ? new Color(0.15f, 0.60f, 0.85f, 1f) : new Color(0.18f, 0.24f, 0.32f, 0.95f);
            if (_btnAddModeImg != null) _btnAddModeImg.color = _isAddMode ? new Color(0.20f, 0.75f, 0.35f, 1f) : new Color(0.18f, 0.24f, 0.32f, 0.95f);

            if (_statusNoticeText != null)
            {
                _statusNoticeText.text = _isAddMode ? "➕ [누적 추가 모드] 스킬 탭 클릭 시 추가 장착합니다." : "🔁 [단독 교체 모드] 스킬 탭 클릭 시 1개만 장착합니다.";
                _statusNoticeText.color = _isAddMode ? Color.green : Color.cyan;
            }
        }

        private void CreateBottomActionButtons()
        {
            _statusNoticeText = SkillTuningToolbarHelper.CreateBottomActionBar(_contentBox.transform, OnSaveClicked, OnResetClicked);

            if (_resetController == null)
                _resetController = gameObject.AddComponent<SkillTuningResetController>();
            _resetController.Initialize(new SandboxResetContext { PlayerView = _playerView }, _statusNoticeText);
            _resetController.BuildResetButton(_contentBox.transform, 10f);
        }

        private void SelectCategory(string catId)
        {
            _selectedCategory = catId;
            foreach (var kvp in _categoryTabImgs)
                kvp.Value.color = (kvp.Key == catId) ? new Color(0.18f, 0.55f, 0.85f, 1f) : new Color(0.12f, 0.16f, 0.22f, 0.95f);

            string firstSkillId = null;
            bool currentInCat = false;
            foreach (var def in SkillTuningUiBuilder.AllSkillDefinitions)
            {
                if (_skillTabButtons.TryGetValue(def.id, out var tuple))
                {
                    bool isMatch = (def.cat == catId);
                    tuple.go.SetActive(isMatch);
                    if (isMatch && firstSkillId == null) firstSkillId = def.id;
                    if (def.id == _selectedSkillId && isMatch) currentInCat = true;
                }
            }

            SelectSkill((!currentInCat && firstSkillId != null) ? firstSkillId : _selectedSkillId);
        }

        private void SelectSkill(string skillId)
        {
            _selectedSkillId = skillId;

            foreach (var kvp in _skillTabButtons)
            {
                bool isSelected = (kvp.Key == skillId);
                bool isUlt = false;
                foreach (var def in SkillTuningUiBuilder.AllSkillDefinitions)
                {
                    if (def.id == kvp.Key) { isUlt = def.isUltimate; break; }
                }

                if (isSelected)
                    kvp.Value.img.color = new Color(0.2f, 0.6f, 0.95f, 1f);
                else
                    kvp.Value.img.color = isUlt ? new Color(0.24f, 0.18f, 0.32f, 0.95f) : new Color(0.14f, 0.18f, 0.26f, 0.95f);
            }

            if (skillId == "monster_tuning")
            {
                SetMonsterSubTabsVisible(true);
                RebuildSlidersForSelectedSkill();
                return;
            }

            SetMonsterSubTabsVisible(false);

            if (skillId != "wizard_staff_tuning" && skillId != "motion_lab_tuning")
            {
                SkillTuningMotionLabConfigurator.ResetPreviewState(_playerView, _config?.CharacterMotion);
            }

            if (IsNonSkillTab(skillId))
            {
                for (int i = 0; i < _levelButtonImgs.Count; i++)
                {
                    if (_levelButtonImgs[i] != null) _levelButtonImgs[i].gameObject.SetActive(false);
                }
                RebuildSlidersForSelectedSkill();
                return;
            }

            for (int i = 0; i < _levelButtonImgs.Count; i++)
            {
                if (_levelButtonImgs[i] != null) _levelButtonImgs[i].gameObject.SetActive(true);
            }

            if (_playerView?.Entity != null && _rewardManager != null)
            {
                var p = _playerView.Entity;

                if (!_isAddMode)
                {
                    var skillsToRemove = new List<string>();
                    foreach (var s in p.Skills)
                    {
                        if (s.Id != skillId) skillsToRemove.Add(s.Id);
                    }
                    for (int i = 0; i < skillsToRemove.Count; i++)
                    {
                        p.RemoveSkill(skillsToRemove[i]);
                    }
                }

                if (!p.HasSkill(skillId))
                {
                    _rewardManager.GrantOrLevelUpSkillDirectly(p, skillId);
                }

                var activeSkill = p.GetSkill(skillId) as CompositeSkill;
                int curLv = activeSkill != null ? activeSkill.Level : 1;
                SkillTuningMemoryCache.RestoreToInstance(skillId, curLv, activeSkill);

                for (int i = 0; i < _levelButtonImgs.Count; i++)
                {
                    _levelButtonImgs[i].color = (i + 1 == curLv) ? new Color(0.2f, 0.8f, 0.4f, 1f) : new Color(0.18f, 0.24f, 0.35f, 1f);
                }
            }

            RebuildSlidersForSelectedSkill();
        }

        private void UnequipSkill(string skillId)
        {
            if (_playerView?.Entity == null || IsNonSkillTab(_selectedSkillId)) return;
            var p = _playerView.Entity;
            if (p.HasSkill(skillId))
            {
                p.RemoveSkill(skillId);
                if (_statusNoticeText != null)
                {
                    _statusNoticeText.text = $"🗑️ {skillId} 스킬이 장착 해제되었습니다!";
                    _statusNoticeText.color = Color.red;
                }
                RebuildSlidersForSelectedSkill();
            }
        }

        private void SetSkillLevel(int targetLevel)
        {
            if (IsNonSkillTab(_selectedSkillId)) return;
            if (_playerView?.Entity == null || _rewardManager == null) return;
            var p = _playerView.Entity;
            p.RemoveSkill(_selectedSkillId);

            for (int i = 0; i < targetLevel; i++)
            {
                _rewardManager.GrantOrLevelUpSkillDirectly(p, _selectedSkillId);
            }

            var activeSkill = p.GetSkill(_selectedSkillId) as CompositeSkill;
            bool hadMemory = SkillTuningMemoryCache.HasMemory(_selectedSkillId, targetLevel);
            SkillTuningMemoryCache.RestoreToInstance(_selectedSkillId, targetLevel, activeSkill);

            for (int i = 0; i < _levelButtonImgs.Count; i++)
            {
                _levelButtonImgs[i].color = (i + 1 == targetLevel) ? new Color(0.2f, 0.8f, 0.4f, 1f) : new Color(0.18f, 0.24f, 0.35f, 1f);
            }

            RebuildSlidersForSelectedSkill();

            if (_statusNoticeText != null)
            {
                _statusNoticeText.text = hadMemory 
                    ? $"🌟 {_selectedSkillId} Lv.{targetLevel} (튜닝된 메모리 수치 복원됨!)"
                    : $"🌟 {_selectedSkillId} Lv.{targetLevel} 순수 공식 스펙으로 설정되었습니다!";
                _statusNoticeText.color = hadMemory ? Color.yellow : Color.green;
            }
        }

        private void ToggleInfiniteSpam()
        {
            _isInfiniteSpam = !_isInfiniteSpam;
            _spamBtnText.text = _isInfiniteSpam ? "⚡ 난사 모드: ON" : "⚡ 난사 모드: OFF";
            _spamBtnImg.color = _isInfiniteSpam ? new Color(0.95f, 0.55f, 0.1f, 1f) : new Color(0.25f, 0.28f, 0.35f, 1f);
            RebuildSlidersForSelectedSkill();
        }

        private void ResetDummies()
        {
            if (_spawnerView != null && _playerView?.Entity != null)
            {
                _spawnerView.SpawnTrainingDummies(_playerView.Entity.Position, 5);
                if (_statusNoticeText != null)
                {
                    _statusNoticeText.text = "🎯 허수아비 5마리가 재소환되었습니다!";
                    _statusNoticeText.color = Color.cyan;
                }
            }
        }

        private void AddBatDummies()
        {
            if (_spawnerView != null && _playerView?.Entity != null)
            {
                _spawnerView.SpawnBatDummies(_playerView.Entity.Position, 20);
                if (_statusNoticeText != null)
                {
                    _statusNoticeText.text = "🦇 움직이는 비행 박쥐 20마리가 추가 소환되었습니다!";
                    _statusNoticeText.color = new Color(0.85f, 0.45f, 1f);
                }
            }
        }

        private void RebuildSlidersForSelectedSkill()
        {
            for (int i = 0; i < _activeSliderRows.Count; i++)
            {
                Destroy(_activeSliderRows[i]);
            }
            _activeSliderRows.Clear();

            if (_selectedSkillId == "game_juice_tuning")
            {
                SkillTuningGameJuiceConfigurator.ConfigureRows(
                    _config, _slidersContainer, row => _activeSliderRows.Add(row), RebuildSlidersForSelectedSkill);
                return;
            }

            if (_selectedSkillId == "monster_tuning")
            {
                SkillTuningRowConfigurator.ConfigureMonsterRows(
                    _selectedMonsterIdx,
                    _slidersContainer,
                    _config?.Monsters,
                    row => _activeSliderRows.Add(row));
                return;
            }

            SkillTuningRowConfigurator.ConfigureRows(
                _playerView?.Entity,
                _selectedSkillId,
                _slidersContainer,
                _isInfiniteSpam,
                _config,
                _levelSystem,
                _gemManager,
                row => _activeSliderRows.Add(row));
        }

        private void OnSaveClicked()
        {
            // Restore temporary quick slow-mo preview before persisting JSON so 0.1x preview never contaminates saved config
            SkillTuningMotionLabConfigurator.ResetPreviewState(_playerView, _config?.CharacterMotion);
            bool success = SkillTuningPersistenceHelper.SaveConfig(_playerView?.Entity, _selectedSkillId, _config, _gemManager);

            if (_statusNoticeText != null)
            {
                _statusNoticeText.text = success ? "✅ 모든 스킬/치명타/경험치/몬스터 스탯이 파일에 저장되었습니다!" : "❌ 저장 실패!";
                _statusNoticeText.color = success ? Color.green : Color.red;
            }
        }

        private void OnResetClicked()
        {
            bool hasFile = SkillConfigRepository.Instance.HasSavedConfigFile();
            _config = SkillTuningPersistenceHelper.ResetConfig(_playerView?.Entity, _levelSystem, _gemManager);

            if (IsNonSkillTab(_selectedSkillId))
                RebuildSlidersForSelectedSkill();
            else
                SetSkillLevel(1);

            if (_statusNoticeText != null)
            {
                _statusNoticeText.text = hasFile 
                    ? "🔄 파일에 저장된 설정 값으로 복원되었습니다!" 
                    : "🔄 저장 파일이 없어 기본(Pre-defined) 설정으로 복원되었습니다!";
                _statusNoticeText.color = Color.cyan;
            }
        }

        private void ToggleCollapse()
        {
            _isCollapsed = !_isCollapsed;
            _contentBox.SetActive(!_isCollapsed);
            _collapseBtnText.text = _isCollapsed ? "▶\n펼\n치\n기" : "◀\n접\n기";
            _collapseBtnText.color = _isCollapsed ? Color.green : Color.cyan;

            if (_isCollapsed)
            {
                SkillTuningMotionLabConfigurator.ResetPreviewState(_playerView, _config?.CharacterMotion);
            }
        }

        private void OnDestroy()
        {
            SkillTuningMotionLabConfigurator.ResetPreviewState(_playerView, _config?.CharacterMotion);
        }
    }
}

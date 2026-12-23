using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Progression;
using HappyShoot.View.UI.Core;
using HappyShoot.View.Utils;

namespace HappyShoot.View.SkillTree
{
    /// <summary>
    /// Master Arcane Constellation Skill Tree Progression Screen (Wizard-Only).
    /// Features an expansive 360° celestial map with 18 Wizard nodes (6 Core + 3 Elemental Branches),
    /// persistent Gold currency wallet, and elemental branch awakening/50% refund reset.
    /// Strictly modular and under 500 lines.
    /// </summary>
    public class SkillTreeUiView : MonoBehaviour
    {
        private SkillTreeManager _manager;
        private CharacterClassType _selectedClass = CharacterClassType.Wizard;

        private GameObject _panelRoot;
        private RectTransform _safeContentRoot;
        private Transform _treeContainer;
        private TMP_Text _goldText;
        private TMP_Text _awakeningStatusText;
        private Button _resetAwakeningBtn;
        private SkillTreeExchangePopupView _exchangePopup;
        private readonly Dictionary<CharacterClassType, Image> _classTabImages = new Dictionary<CharacterClassType, Image>(3);
        private readonly Dictionary<CharacterClassType, TMP_Text> _classTabTexts = new Dictionary<CharacterClassType, TMP_Text>(3);

        // Detail panel
        private GameObject _detailPanel;
        private TMP_Text _detailTitleText;
        private TMP_Text _detailDescText;
        private TMP_Text _detailCostText;
        private Button _unlockBtn;
        private SkillTreeNodeDef _selectedNode;

        private readonly List<SkillTreeNodeView> _activeNodeViews = new List<SkillTreeNodeView>(32);
        private readonly List<GameObject> _activeLines = new List<GameObject>(32);

        public SkillTreeManager Manager => _manager;
        public bool IsOpen => _panelRoot != null && _panelRoot.activeSelf;
        public event Action OnSkillTreeClosed;

        public void Initialize(SkillTreeManager manager)
        {
            _manager = manager;
            if (_manager != null)
            {
                _manager.OnTreeStateChanged += RefreshAll;
            }

            EnsureUiElements();
            RefreshAll();
            Hide();
        }

        private void OnDestroy()
        {
            if (_manager != null)
            {
                _manager.OnTreeStateChanged -= RefreshAll;
            }
        }

        private void Update()
        {
            if (_panelRoot == null || !_panelRoot.activeSelf) return;

            bool escPressed = false;
            #if ENABLE_INPUT_SYSTEM
            if (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                escPressed = true;
            }
            #endif
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                escPressed = true;
            }

            if (escPressed)
            {
                Hide();
            }
        }

        public void Show(CharacterClassType defaultClass = CharacterClassType.Wizard)
        {
            _selectedClass = defaultClass;
            _selectedNode = null;
            EnsureUiElements();
            _panelRoot.SetActive(true);
            RefreshAll();
        }

        public void Hide()
        {
            if (_panelRoot != null)
            {
                _panelRoot.SetActive(false);
            }
            OnSkillTreeClosed?.Invoke();
        }

        public void RefreshAll()
        {
            if (_panelRoot == null || !_panelRoot.activeSelf) return;

            // 1. Update Gold Wallet & Class Tab Highlights
            if (_goldText != null && _manager != null)
            {
                _goldText.text = $"{UiIconRichText.Tag(UiIconRichText.Gold)} {_manager.GetGoldCount():N0} G  |  " +
                    $"{UiIconRichText.Tag(UiIconRichText.Ruby)}{_manager.GetGemCount(GemType.Ruby)} " +
                    $"{UiIconRichText.Tag(UiIconRichText.Emerald)}{_manager.GetGemCount(GemType.Emerald)} " +
                    $"{UiIconRichText.Tag(UiIconRichText.Amethyst)}{_manager.GetGemCount(GemType.Amethyst)}";
            }
            RefreshClassTabs();

            // 2. Update Awakening Status
            UpdateAwakeningStatus();

            // 3. Rebuild 360° Master Arcane Constellation
            RebuildTreeView();

            // 4. Update Detail Panel
            RefreshDetailPanel();
        }

        private void UpdateAwakeningStatus()
        {
            if (_awakeningStatusText == null || _manager == null) return;

            var awakened = _manager.GetAwakenedBranch(_selectedClass);

            if (awakened == BranchType.None)
            {
                _awakeningStatusText.text = "속성 각성: [미각성] (분기 첫 노드 해금 시 선택)";
                _awakeningStatusText.color = new Color(0.8f, 0.8f, 0.8f);
                if (_resetAwakeningBtn != null) _resetAwakeningBtn.gameObject.SetActive(false);
            }
            else
            {
                _awakeningStatusText.text = $"속성 각성: [{awakened.GetBranchDisplayName()} 각성 중]";
                _awakeningStatusText.color = new Color(1.0f, 0.85f, 0.2f);
                if (_resetAwakeningBtn != null) _resetAwakeningBtn.gameObject.SetActive(true);
            }
        }

        private void RebuildTreeView()
        {
            for (int i = 0; i < _activeLines.Count; i++) Destroy(_activeLines[i]);
            _activeLines.Clear();
            for (int i = 0; i < _activeNodeViews.Count; i++) Destroy(_activeNodeViews[i].gameObject);
            _activeNodeViews.Clear();

            if (_manager == null) return;

            // 1. Sector Divider Rays (120° intervals)
            SkillTreeLayoutHelper.CreateSectorDividers(_treeContainer);

            // 2. Central Arcane Core Emblem (Origin)
            CreateCentralHub();

            // 3. Spawn 3 Elemental Spire Labels
            CreateSectorLabels();

            // 4. Spawn all Nodes for the currently selected hero class
            foreach (var kvp in _manager.NodeDefs)
            {
                var def = kvp.Value;
                if (def.ClassType != _selectedClass) continue;

                var nodeGo = new GameObject($"Node_{def.Id}");
                nodeGo.transform.SetParent(_treeContainer, false);
                var view = nodeGo.AddComponent<SkillTreeNodeView>();
                view.Initialize(def, OnNodeClicked);
                view.RectTransform.anchoredPosition = SkillTreeLayoutHelper.GetNodePosition(def);

                int level = _manager.GetNodeLevel(def.Id);
                bool canUnlock = _manager.CanUnlockNode(def.Id);
                bool isBlocked = _manager.IsBranchLocked(def.Id);
                view.RefreshState(level, canUnlock, isBlocked);

                _activeNodeViews.Add(view);
            }

            // 5. Connect Prerequisite Lines
            for (int i = 0; i < _activeNodeViews.Count; i++)
            {
                var view = _activeNodeViews[i];
                var def = view.Def;

                if (def.PrerequisiteIds == null || def.PrerequisiteIds.Length == 0)
                {
                    // Connect tier-1 core nodes to Central Hub (0,0)
                    bool isUnlocked = _manager.GetNodeLevel(def.Id) > 0;
                    var centerLine = SkillTreeLayoutHelper.CreateConnectionLine(
                        _treeContainer,
                        Vector2.zero,
                        view.RectTransform.anchoredPosition,
                        isUnlocked,
                        false);
                    _activeLines.Add(centerLine);
                    continue;
                }

                for (int p = 0; p < def.PrerequisiteIds.Length; p++)
                {
                    var prereqView = _activeNodeViews.Find(v => v.Def.Id == def.PrerequisiteIds[p]);
                    if (prereqView != null)
                    {
                        bool isUnlocked = _manager.GetNodeLevel(def.Id) > 0;
                        bool isBlocked = _manager.IsBranchLocked(def.Id);
                        var line = SkillTreeLayoutHelper.CreateConnectionLine(
                            _treeContainer,
                            prereqView.RectTransform.anchoredPosition,
                            view.RectTransform.anchoredPosition,
                            isUnlocked,
                            isBlocked);
                        _activeLines.Add(line);
                    }
                }
            }
        }

        private void CreateCentralHub()
        {
            var hubGo = new GameObject("CentralHub");
            hubGo.transform.SetParent(_treeContainer, false);
            var rt = hubGo.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(76, 76);
            rt.anchoredPosition = Vector2.zero;

            var img = hubGo.AddComponent<Image>();
            img.sprite = SkillTreeSpriteHelper.GetOrCreateCentralHubSprite(76);

            var txt = CreateText(hubGo.transform, SkillTreeLayoutHelper.GetCentralHubLabel(_selectedClass), Vector2.zero, 12, new Color(0.20f, 0.15f, 0.05f));
            txt.fontStyle = FontStyles.Bold;
            _activeLines.Add(hubGo);
        }

        private void CreateSectorLabels()
        {
            var labels = SkillTreeLayoutHelper.GetSectorLabels(_selectedClass);
            CreateSectorLabel(labels.fire, new Vector2(0, 485), new Color(1.0f, 0.50f, 0.40f));
            CreateSectorLabel(labels.ice, new Vector2(-420, -250), new Color(0.50f, 0.85f, 1.0f));
            CreateSectorLabel(labels.lightning, new Vector2(420, -250), new Color(0.92f, 0.65f, 1.0f));
        }

        private void CreateSectorLabel(string title, Vector2 pos, Color color)
        {
            var txt = UiTextFactory.CreateCentered(_treeContainer, "SectorLabel", title, 17f, pos, new Vector2(280f, 36f), color);
            _activeLines.Add(txt.gameObject);
        }

        private void OnNodeClicked(SkillTreeNodeDef def)
        {
            _selectedNode = def;
            RefreshDetailPanel();
            UpdateAwakeningStatus();
        }

        private void RefreshDetailPanel()
        {
            if (_detailPanel == null) return;

            if (_selectedNode == null)
            {
                _detailTitleText.text = UiIconRichText.WithIcon(UiIconRichText.Info, "노드를 선택하세요");
                _detailDescText.text = "360° 비전 성좌의 노드를 클릭하면\n상세 효과와 해금 버튼이 표시됩니다.\n\n중앙 6개는 영구 기본 스탯 노드이며,\n바깥 3대 원소 분기(화염/빙결/전기)는\n첫 해금 시 해당 속성으로 각성됩니다.";
                _detailCostText.text = "선택된 노드 없음";
                _detailCostText.color = Color.gray;
                _unlockBtn.interactable = false;
                return;
            }

            _detailTitleText.text = $"{_selectedNode.Title}";
            _detailDescText.text = _selectedNode.Description;

            int level = _manager.GetNodeLevel(_selectedNode.Id);
            bool isMax = level >= _selectedNode.MaxLevel;
            bool isBlocked = _manager.IsBranchLocked(_selectedNode.Id);
            bool canUnlock = _manager.CanUnlockNode(_selectedNode.Id);

            if (isMax)
            {
                _detailCostText.text = "상태: 해금 완료 (MAX)";
                _detailCostText.color = new Color(0.4f, 1.0f, 0.5f);
                _unlockBtn.interactable = false;
            }
            else if (isBlocked)
            {
                _detailCostText.text = "상태: 다른 속성 각성으로 잠김 (리셋 필요)";
                _detailCostText.color = new Color(1.0f, 0.4f, 0.4f);
                _unlockBtn.interactable = false;
            }
            else
            {
                _detailCostText.text = $"필요 금화: {_selectedNode.GoldCost:N0} G";
                _detailCostText.color = canUnlock ? new Color(1.0f, 0.9f, 0.3f) : new Color(0.7f, 0.7f, 0.7f);
                _unlockBtn.interactable = canUnlock;
            }
        }

        private void OnUnlockClicked()
        {
            if (_selectedNode != null && _manager != null)
            {
                _manager.TryUnlockNode(_selectedNode.Id);
            }
        }

        private void OnResetAwakeningClicked()
        {
            if (_manager != null)
            {
                int refunded = _manager.ResetAwakening(_selectedClass);
                Debug.Log($"[SkillTreeUiView] ResetAwakening refunded {refunded} Gold!");
                RefreshAll();
            }
        }

        // ── UI Construction ──

        private void EnsureUiElements()
        {
            if (_panelRoot != null) return;

            var canvasMgr = UiCanvasManager.EnsureInitialized();
            _panelRoot = canvasMgr.CreateModalRoot(
                UiLayer.Popup, "SkillTreePanel", subPriority: 100,
                backdropColor: new Color(0.04f, 0.05f, 0.09f, 1.0f),
                out _safeContentRoot);

            BuildHeader();
            BuildTreeArea();
            BuildDetailPanel();

            var exGo = new GameObject("ExchangePopup");
            _exchangePopup = exGo.AddComponent<SkillTreeExchangePopupView>();
            _exchangePopup.Initialize(_manager, _safeContentRoot, RefreshAll);
        }

        private void SelectClassTab(CharacterClassType classType)
        {
            if (_selectedClass == classType) return;
            _selectedClass = classType;
            _selectedNode = null;
            RefreshAll();
        }

        private void RefreshClassTabs()
        {
            bool wUnlocked = _manager != null && _manager.IsWarriorUnlocked;
            bool rUnlocked = _manager != null && _manager.IsRangerUnlocked;

            foreach (var kvp in _classTabImages)
            {
                bool active = kvp.Key == _selectedClass;
                kvp.Value.color = active
                    ? new Color(0.42f, 0.26f, 0.72f, 1f)
                    : new Color(0.16f, 0.19f, 0.28f, 1f);
            }

            if (_classTabTexts.TryGetValue(CharacterClassType.Warrior, out var wt))
                wt.text = UiIconRichText.WithIcon(UiIconRichText.Warrior, wUnlocked ? "전사 성좌" : "전사 (1회차 합류)");
            if (_classTabTexts.TryGetValue(CharacterClassType.Ranger, out var rt))
                rt.text = UiIconRichText.WithIcon(UiIconRichText.Ranger, rUnlocked ? "궁수 성좌" : "궁수 (2회차 합류)");
        }

        private void BuildHeader()
        {
            var backBtn = CreateButton(_safeContentRoot, "◀ 뒤로 (ESC)", new Vector2(-815, 470), new Vector2(170, 52), Hide);
            backBtn.image.color = new Color(0.22f, 0.28f, 0.40f, 1.0f);

            AddClassTab(CharacterClassType.Wizard, UiIconRichText.WithIcon(UiIconRichText.Wizard, "마법사 성좌"), new Vector2(-565, 470));
            AddClassTab(CharacterClassType.Warrior, UiIconRichText.WithIcon(UiIconRichText.Warrior, "전사 성좌"), new Vector2(-365, 470));
            AddClassTab(CharacterClassType.Ranger, UiIconRichText.WithIcon(UiIconRichText.Ranger, "궁수 성좌"), new Vector2(-165, 470));

            var walletGo = CreateUiObject("GoldBar", _safeContentRoot, new Vector2(215, 470), new Vector2(460, 52));
            var walletBg = walletGo.AddComponent<Image>();
            walletBg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            walletBg.color = new Color(0.12f, 0.14f, 0.22f, 0.95f);

            _goldText = CreateText(walletGo.transform, UiIconRichText.WithIcon(UiIconRichText.Gold, "0 G"), Vector2.zero, 17, new Color(1.0f, 0.88f, 0.35f));
            _goldText.rectTransform.sizeDelta = new Vector2(450, 42);
            _goldText.alignment = TextAlignmentOptions.Center;

            var exBtn = CreateButton(_safeContentRoot, UiIconRichText.WithIcon(UiIconRichText.Exchange, "보석 교환소"), new Vector2(565, 470), new Vector2(180, 52), () => _exchangePopup?.Show());
            exBtn.image.color = new Color(0.68f, 0.48f, 0.12f, 1.0f);

            var closeBtn = CreateButton(_safeContentRoot, UiIconRichText.WithIcon(UiIconRichText.Cross, "닫기"), new Vector2(785, 470), new Vector2(140, 52), Hide);
            closeBtn.image.color = new Color(0.70f, 0.20f, 0.25f, 1.0f);
        }

        private void AddClassTab(CharacterClassType classType, string label, Vector2 pos)
        {
            var btn = CreateButton(_safeContentRoot, label, pos, new Vector2(188, 52), () => SelectClassTab(classType));
            _classTabImages[classType] = btn.image;
            _classTabTexts[classType] = btn.GetComponentInChildren<TMP_Text>();
        }

        private void BuildTreeArea()
        {
            var treeAreaGo = CreateUiObject("TreeArea", _safeContentRoot, new Vector2(-160, -25), new Vector2(1000, 1000));
            var dialImg = treeAreaGo.AddComponent<Image>();
            dialImg.sprite = SkillTreeBackgroundHelper.GetOrCreateDialSprite(512);
            dialImg.color = Color.white;
            dialImg.raycastTarget = false;
            _treeContainer = treeAreaGo.transform;
        }

        private void BuildDetailPanel()
        {
            _detailPanel = CreateUiObject("DetailPanel", _safeContentRoot, new Vector2(670, -20), new Vector2(400, 720));
            var bg = _detailPanel.AddComponent<Image>();
            bg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            bg.color = new Color(0.09f, 0.11f, 0.17f, 1.0f);

            _detailTitleText = CreateText(_detailPanel.transform, UiIconRichText.WithIcon(UiIconRichText.Info, "노드를 선택하세요"), new Vector2(0, 310), 22, new Color(1.0f, 0.9f, 0.35f));
            _detailDescText = CreateText(_detailPanel.transform, "원형 성좌 노드를 클릭하면\n상세 효과와 해금 버튼이 표시됩니다.", new Vector2(0, 140), 16, new Color(0.85f, 0.90f, 0.95f));
            _detailDescText.rectTransform.sizeDelta = new Vector2(360, 240);

            _awakeningStatusText = CreateText(_detailPanel.transform, "속성 상태: [미각성]", new Vector2(0, -60), 15, Color.yellow);
            _awakeningStatusText.rectTransform.sizeDelta = new Vector2(360, 40);
            _resetAwakeningBtn = CreateButton(_detailPanel.transform, UiIconRichText.WithIcon(UiIconRichText.Restart, "각성 리셋 (50% 골드 환불)"), new Vector2(0, -115), new Vector2(280, 46), OnResetAwakeningClicked);

            _detailCostText = CreateText(_detailPanel.transform, "선택된 노드 없음", new Vector2(0, -180), 18, Color.gray);
            _unlockBtn = CreateButton(_detailPanel.transform, UiIconRichText.WithIcon(UiIconRichText.Gold, "노드 해금"), new Vector2(0, -260), new Vector2(320, 60), OnUnlockClicked);
        }

        private GameObject CreateUiObject(string name, Transform parent, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return go;
        }

        private TMP_Text CreateText(Transform parent, string text, Vector2 pos, int fontSize, Color color)
        {
            return UiTextFactory.CreateCentered(parent, "Text", text, fontSize, pos, new Vector2(400f, 40f), color);
        }

        private Button CreateButton(Transform parent, string label, Vector2 pos, Vector2 size, Action onClick)
        {
            var go = CreateUiObject("Btn_Action", parent, pos, size);
            var img = go.AddComponent<Image>();
            img.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            img.color = new Color(0.20f, 0.45f, 0.85f, 1.0f);

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            if (onClick != null) btn.onClick.AddListener(() => onClick());

            var txt = CreateText(go.transform, label, Vector2.zero, 15, Color.white);
            txt.rectTransform.sizeDelta = size;
            return btn;
        }
    }
}

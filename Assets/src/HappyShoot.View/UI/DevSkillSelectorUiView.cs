using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Leveling;
using HappyShoot.Domain.Progression;
using HappyShoot.Domain.Session;
using HappyShoot.View.Monsters;
using HappyShoot.View.Player;
using HappyShoot.View.UI.Core;
using HappyShoot.View.Utils;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// Developer Mode In-Game Skill Selector and Cheat Console UI.
    /// Allows real-time toggling, equipping, and leveling of all active skills (Warrior, Ranger, Wizard),
    /// evolutions, passives, and debug cheats. Supports Right-Click to immediately reset to Lv.0.
    /// Strictly modular and under 500 lines.
    /// </summary>
    public class DevSkillSelectorUiView : MonoBehaviour
    {
        private PlayerView _playerView;
        private SkillRewardManager _rewardManager;
        private LevelSystem _levelSystem;
        private GameSessionEntity _gameSession;
        private MonsterSpawnerView _spawnerView;
        private Companion.CompanionManagerView _companionManager;
        private SkillTreeManager _skillTreeManager;
        private Flow.GameRuntimeContext _runtimeContext;
        private DevCheatContext _cheatContext;

        private GameObject _panelRoot;
        private GameObject _contentBox;
        private GameObject _scrollContainer;
        private RectTransform _scrollContentRt;
        private bool _isCollapsed;
        private TMP_Text _collapseBtnText;

        private readonly Dictionary<string, (Button btn, TMP_Text text, Image bg)> _skillButtons
            = new Dictionary<string, (Button, TMP_Text, Image)>();
        private readonly Dictionary<string, (Button btn, TMP_Text text, Image bg)> _passiveButtons
            = new Dictionary<string, (Button, TMP_Text, Image)>();

        public void Initialize(
            PlayerView playerView,
            SkillRewardManager rewardManager,
            LevelSystem levelSystem,
            GameSessionEntity gameSession,
            MonsterSpawnerView spawnerView,
            Companion.CompanionManagerView companionManager = null,
            SkillTreeManager skillTreeManager = null)
        {
            _playerView = playerView;
            _rewardManager = rewardManager;
            _levelSystem = levelSystem;
            _gameSession = gameSession;
            _spawnerView = spawnerView;
            _companionManager = companionManager;
            _skillTreeManager = skillTreeManager;

            BuildUi();
            RefreshAllButtons();
        }

        public void SetSkillTreeManager(SkillTreeManager skillTreeManager)
        {
            _skillTreeManager = skillTreeManager;
        }

        public void SetCompanionManager(Companion.CompanionManagerView companionManager)
        {
            _companionManager = companionManager;
            DevCheatButtonHelper.UpdateCompanionButtons(_companionManager);
        }

        public void SetRuntimeContext(Flow.GameRuntimeContext runtimeContext)
        {
            _runtimeContext = runtimeContext;
            if (_cheatContext != null) _cheatContext.Runtime = runtimeContext;
        }

        public void Show() => _panelRoot?.SetActive(true);
        public void Hide() => _panelRoot?.SetActive(false);

        private void BuildUi()
        {
            var canvasMgr = UiCanvasManager.EnsureInitialized();

            // 1. Root Container (Mounted on UiLayer.Overlay SafeAreaRoot)
            _panelRoot = new GameObject("DevSkillSelectorRoot", typeof(RectTransform));
            var rootRt = _panelRoot.GetComponent<RectTransform>();
            rootRt.anchorMin = new Vector2(1f, 0.5f);
            rootRt.anchorMax = new Vector2(1f, 0.5f);
            rootRt.pivot = new Vector2(1f, 0.5f);
            rootRt.anchoredPosition = new Vector2(-10f, 0f);
            rootRt.sizeDelta = new Vector2(380f, 850f);
            canvasMgr.Mount(UiLayer.Overlay, rootRt, subPriority: 80, insideSafeArea: true);

            // 2. Collapse Toggle Tab (Left border tab, enlarged)
            var tabGo = new GameObject("CollapseTab");
            tabGo.transform.SetParent(_panelRoot.transform, false);
            var tabRt = tabGo.AddComponent<RectTransform>();
            tabRt.anchorMin = new Vector2(0f, 0.5f);
            tabRt.anchorMax = new Vector2(0f, 0.5f);
            tabRt.pivot = new Vector2(1f, 0.5f);
            tabRt.anchoredPosition = new Vector2(0f, 0f);
            tabRt.sizeDelta = new Vector2(42f, 120f);

            var tabImg = tabGo.AddComponent<Image>();
            tabImg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            tabImg.color = new Color(0.12f, 0.16f, 0.22f, 0.95f);

            var tabBtn = tabGo.AddComponent<Button>();
            tabBtn.onClick.AddListener(ToggleCollapse);

            _collapseBtnText = CreateText(tabGo.transform, "Label", "▶\n접\n기", 14, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, Color.yellow);

            // 3. Main Content Box (Scroll View Viewport)
            _contentBox = new GameObject("ContentBox");
            _contentBox.transform.SetParent(_panelRoot.transform, false);
            var contentBoxRt = _contentBox.AddComponent<RectTransform>();
            contentBoxRt.anchorMin = Vector2.zero;
            contentBoxRt.anchorMax = Vector2.one;
            contentBoxRt.pivot = new Vector2(1f, 0.5f);
            contentBoxRt.anchoredPosition = Vector2.zero;
            contentBoxRt.sizeDelta = Vector2.zero;

            var bg = _contentBox.AddComponent<Image>();
            bg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            bg.color = new Color(0.08f, 0.10f, 0.15f, 0.96f);

            var outline = _contentBox.AddComponent<Outline>();
            outline.effectColor = new Color(0.2f, 0.8f, 0.4f, 0.8f);
            outline.effectDistance = new Vector2(2f, -2f);

            _contentBox.AddComponent<RectMask2D>();
            var scrollRect = _contentBox.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.scrollSensitivity = 25f;

            // 4. Scrollable Container
            _scrollContainer = new GameObject("ScrollContainer");
            _scrollContainer.transform.SetParent(_contentBox.transform, false);
            _scrollContentRt = _scrollContainer.AddComponent<RectTransform>();
            _scrollContentRt.anchorMin = new Vector2(0f, 1f);
            _scrollContentRt.anchorMax = new Vector2(1f, 1f);
            _scrollContentRt.pivot = new Vector2(0.5f, 1f);
            _scrollContentRt.anchoredPosition = Vector2.zero;
            _scrollContentRt.sizeDelta = new Vector2(0f, 1200f);

            scrollRect.content = _scrollContentRt;
            scrollRect.viewport = contentBoxRt;

            float currentY = -16f;

            _cheatContext = new DevCheatContext
            {
                PlayerView = _playerView,
                LevelSystem = _levelSystem,
                GameSession = _gameSession,
                SpawnerView = _spawnerView,
                CompanionManager = _companionManager,
                SkillTreeManager = _skillTreeManager,
                Runtime = _runtimeContext
            };
            DevCheatButtonHelper.BuildCheatSection(_scrollContainer, ref currentY, _cheatContext, CreateText);

            // 1. ACTIVE SKILLS (좌클릭: +1 Lv / 우클릭: Lv.0 해제)
            CreateText(_scrollContainer.transform, "Sec_Active", "🗡️ 액티브 무기 (좌: +1Lv / 우: Lv.0 해제)", 15, TextAnchor.MiddleLeft, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, currentY), new Vector2(360f, 26f), new Color(1f, 0.65f, 0.65f, 1f));
            currentY -= 32f;

            // Warrior
            AddSkillButton("slash", "🗡️ 대검 베기 [전사]", ref currentY);
            AddSkillButton("ground_stomp", "💥 지면 강타 [전사]", ref currentY);
            AddSkillButton("whirlwind", "🌀 휠윈드 [전사]", ref currentY);
            // Ranger
            AddSkillButton("bow", "🏹 관통 화살 [궁수]", ref currentY);
            AddSkillButton("glaive", "🪓 칼바람 글레이브 [궁수]", ref currentY);
            AddSkillButton("arrow_rain", "🌧️ 화살 비 [궁수]", ref currentY);
            // Wizard
            AddSkillButton("fireball", "🔥 화염구 [마법사]", ref currentY);
            AddSkillButton("blizzard", "🌨️ 블리자드 [마법사]", ref currentY);
            AddSkillButton("frost_nova", "❄️ 프로스트 노바 [마법사(비활성)]", ref currentY);
            AddSkillButton("chain_lightning", "⚡ 체인 라이트닝 [마법사]", ref currentY);
            // Shared
            AddSkillButton("orbital", "⚔️ 오비탈 블레이드 [공용]", ref currentY);
            currentY -= 10f;

            // 2. EVOLVED SKILLS (Wizard Only for space & clarity)
            CreateText(_scrollContainer.transform, "Sec_Evo", "✨ 진화 궁극기 (좌: 장착 / 우: 해제)", 15, TextAnchor.MiddleLeft, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, currentY), new Vector2(360f, 26f), new Color(1f, 0.85f, 0.2f, 1f));
            currentY -= 32f;

            AddSkillButton("meteor_strike", "☄️ 인페르노 화염구 [마법사]", ref currentY);
            AddSkillButton("glacial_cataclysm", "❄️ 글레이셜 카타클리즘 [마법사]", ref currentY);
            AddSkillButton("blizzard_nova", "❄️ 블리자드 노바 [마법사]", ref currentY);
            AddSkillButton("gigastorm_lightning", "⚡ 기가스톰 체인 [마법사]", ref currentY);
            currentY -= 10f;

            // 3. PASSIVES
            CreateText(_scrollContainer.transform, "Sec_Passive", "💎 패시브 아이템 (좌: +1Lv / 우: Lv.0 해제)", 15, TextAnchor.MiddleLeft, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, currentY), new Vector2(360f, 26f), new Color(0.4f, 0.85f, 1f, 1f));
            currentY -= 32f;

            AddPassiveButton("passive_fang", "흡혈귀의 이빨 (공격력 +15%)", ref currentY);
            AddPassiveButton("passive_feather", "바람의 깃털 (이속+12%, 투속+15%)", ref currentY);
            AddPassiveButton("passive_rune", "마나 룬 (범위+15%, 쿨감-6%)", ref currentY);
            AddPassiveButton("passive_armor", "강철 갑옷 (방어력 +5)", ref currentY);
            AddPassiveButton("passive_ring", "황금 반지 (골드 획득량 +25%)", ref currentY);
            AddPassiveButton("passive_heart", "생명의 펜던트 (최대 체력 +20)", ref currentY);
            AddPassiveButton("passive_crit", "치명타의 눈 (크리확률+8%, 대미지+5%)", ref currentY);

            // Fit total content height for ScrollRect
            _scrollContentRt.sizeDelta = new Vector2(0f, Mathf.Abs(currentY) + 40f);
        }

        private void ToggleCollapse()
        {
            _isCollapsed = !_isCollapsed;
            _contentBox.SetActive(!_isCollapsed);
            _collapseBtnText.text = _isCollapsed ? "◀\n펼\n치\n기" : "▶\n접\n기";
            _collapseBtnText.color = _isCollapsed ? Color.green : Color.yellow;
        }

        private void AddSkillButton(string skillId, string label, ref float currentY)
        {
            var btnGo = new GameObject($"BtnSkill_{skillId}");
            btnGo.transform.SetParent(_scrollContainer.transform, false);
            var rt = btnGo.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, currentY);
            rt.sizeDelta = new Vector2(356f, 34f);

            var img = btnGo.AddComponent<Image>();
            img.color = new Color(0.18f, 0.22f, 0.28f, 0.9f);

            var btn = btnGo.AddComponent<Button>();
            btn.targetGraphic = img;

            AttachClickHandlers(btnGo, () => OnSkillClicked(skillId), () => OnSkillRightClicked(skillId));

            var txt = CreateText(btnGo.transform, "Label", label, 14, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, Color.white);

            _skillButtons[skillId] = (btn, txt, img);
            currentY -= 38f;
        }

        private void AddPassiveButton(string passiveId, string label, ref float currentY)
        {
            var btnGo = new GameObject($"BtnPassive_{passiveId}");
            btnGo.transform.SetParent(_scrollContainer.transform, false);
            var rt = btnGo.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, currentY);
            rt.sizeDelta = new Vector2(356f, 32f);

            var img = btnGo.AddComponent<Image>();
            img.color = new Color(0.16f, 0.24f, 0.20f, 1f);

            var btn = btnGo.AddComponent<Button>();
            btn.targetGraphic = img;

            AttachClickHandlers(btnGo, () => OnPassiveClicked(passiveId), () => OnPassiveRightClicked(passiveId));

            var txt = CreateText(btnGo.transform, "Label", label, 13, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, Color.white);

            _passiveButtons[passiveId] = (btn, txt, img);
            currentY -= 36f;
        }

        private void AttachClickHandlers(GameObject go, Action onLeftClick, Action onRightClick)
        {
            var trigger = go.AddComponent<EventTrigger>();
            var entry = new EventTrigger.Entry { eventID = EventTriggerType.PointerClick };
            entry.callback.AddListener((data) =>
            {
                var pointerData = (PointerEventData)data;
                if (pointerData.button == PointerEventData.InputButton.Right)
                {
                    onRightClick?.Invoke();
                }
                else if (pointerData.button == PointerEventData.InputButton.Left)
                {
                    onLeftClick?.Invoke();
                }
            });
            trigger.triggers.Add(entry);
        }

        private void OnSkillClicked(string skillId)
        {
            if (_playerView?.Entity == null || _rewardManager == null) return;
            var player = _playerView.Entity;
            var existing = player.GetSkill(skillId);

            if (existing == null)
            {
                _rewardManager.GrantOrLevelUpSkillDirectly(player, skillId);
                _playerView?.EventBus?.Publish(new HappyShoot.Domain.Events.CompanionRewardSyncEvent(HappyShoot.Domain.Leveling.RewardCategory.NewActiveSkill, skillId));
            }
            else if (!existing.IsMaxLevel)
            {
                existing.LevelUp();
                _playerView?.EventBus?.Publish(new HappyShoot.Domain.Events.CompanionRewardSyncEvent(HappyShoot.Domain.Leveling.RewardCategory.UpgradeActiveSkill, skillId));
            }
            else { player.RemoveSkill(skillId); }

            RefreshAllButtons();
        }

        private void OnSkillRightClicked(string skillId)
        {
            if (_playerView?.Entity == null) return;
            _playerView.Entity.RemoveSkill(skillId);
            RefreshAllButtons();
        }

        private void OnPassiveClicked(string passiveId)
        {
            if (_playerView?.Entity == null || _rewardManager == null) return;
            _rewardManager.GrantOrUpgradePassiveDirectly(_playerView.Entity, passiveId);
            RefreshAllButtons();
        }

        private void OnPassiveRightClicked(string passiveId)
        {
            if (_playerView?.Entity == null) return;
            _playerView.Entity.RemovePassive(passiveId);
            RefreshAllButtons();
        }

        private void RefreshAllButtons()
        {
            if (_playerView?.Entity == null) return;
            var player = _playerView.Entity;

            foreach (var kvp in _skillButtons)
            {
                string id = kvp.Key;
                var (_, txt, img) = kvp.Value;
                var existing = player.GetSkill(id);

                if (existing != null)
                {
                    img.color = new Color(0.15f, 0.55f, 0.30f, 1f);
                    txt.text = $"✅ [Lv.{existing.Level}] {existing.Name}" + (existing.IsMaxLevel ? " (MAX)" : " (+1)");
                }
                else
                {
                    img.color = new Color(0.18f, 0.22f, 0.28f, 0.9f);
                    txt.text = $"➕ [장착] {GetSkillNameById(id)}";
                }
            }

            foreach (var kvp in _passiveButtons)
            {
                string id = kvp.Key;
                var (_, txt, img) = kvp.Value;
                int level = player.GetPassiveLevel(id);

                if (level > 0)
                {
                    img.color = new Color(0.18f, 0.45f, 0.50f, 1f);
                    txt.text = $"✅ [Lv.{level}/5] {GetPassiveNameById(id)} (+1)";
                }
                else
                {
                    img.color = new Color(0.16f, 0.20f, 0.22f, 0.9f);
                    txt.text = $"➕ [Lv.1] {GetPassiveNameById(id)}";
                }
            }

            DevCheatButtonHelper.UpdateCompanionButtons(_companionManager);
        }

        private string GetSkillNameById(string id) => id switch
        {
            "slash" => "🗡️ 대검 베기 [전사]",
            "ground_stomp" => "💥 지면 강타 [전사]",
            "whirlwind" => "🌀 휠윈드 [전사]",
            "bow" => "🏹 관통 화살 [궁수]",
            "glaive" => "🪓 칼바람 글레이브 [궁수]",
            "arrow_rain" => "🌧️ 화살 비 [궁수]",
            "fireball" => "🔥 화염구 [마법사]",
            "blizzard" => "🌨️ 블리자드 [마법사]",
            "frost_nova" => "❄️ 프로스트 노바 [마법사]",
            "chain_lightning" => "⚡ 체인 라이트닝 [마법사]",
            "orbital" => "⚔️ 오비탈 블레이드 [공용]",
            "blood_eater" => "🩸 블러드 이터",
            "tempest_whirlwind" => "🌪️ 템페스트 휠윈드",
            "earthshaker" => "🌋 어스셰이커",
            "storm_bow" => "⚡ 폭풍의 활",
            "phantom_glaive" => "🪃 팬텀 글레이브",
            "stellar_rain" => "🌟 스텔라 레인",
            "meteor_strike" => "☄️ 인페르노 화염구",
            "glacial_cataclysm" => "❄️ 글레이셜 카타클리즘",
            "blizzard_nova" => "❄️ 블리자드 노바",
            "gigastorm_lightning" => "⚡ 기가스톰 체인",
            _ => id
        };

        private string GetPassiveNameById(string id) => id switch
        {
            "passive_fang" => "흡혈귀의 이빨",
            "passive_feather" => "바람의 깃털",
            "passive_rune" => "마나 룬",
            "passive_armor" => "강철 갑옷",
            "passive_ring" => "황금 반지",
            "passive_heart" => "생명의 펜던트",
            "passive_crit" => "치명타의 눈",
            _ => id
        };

        private TMP_Text CreateText(Transform parent, string name, string text, int fontSize, TextAnchor alignment, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size, Color color)
        {
            return UiTextFactory.Create(
                parent, name, text, fontSize, UiTextFactory.ToTmpAlignment(alignment),
                anchorMin, anchorMax, pivot, pos, size, color, FontStyles.Bold, withOutline: false);
        }
    }
}

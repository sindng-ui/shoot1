using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.LevelDesign;
using HappyShoot.Domain.Save;
using HappyShoot.View.UI.Core;
using HappyShoot.View.Utils;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// Non-singleton Zero-Blur Daily / Weekly / Custom Seeded Challenge modal ("오늘의 차원 균열").
    /// Uses deterministic FNV-1a seeds and 2 fixed EndlessMutators with Bonus B custom seed input.
    /// </summary>
    public sealed class SeededChallengeUiView : MonoBehaviour
    {
        private UnifiedSaveManager _saveManager;
        private Action<SeededChallengeDescriptor> _onLaunchChallenge;

        private GameObject _modalRoot;
        private RectTransform _frameRt;
        private readonly Image[] _tabBgs = new Image[3];
        private TMP_Text _seedHeaderText;
        private TMP_Text _targetActText;
        private TMP_Text _mutatorsText;
        private TMP_Text _recordText;
        private TMP_Text _rewardText;
        private GameObject _customSeedRow;
        private TMP_InputField _customSeedInput;

        private ChallengeCadence _selectedCadence = ChallengeCadence.Daily;
        private int _customSeedValue = 20261228;
        private SeededChallengeDescriptor _currentDescriptor;

        public bool IsOpen => _modalRoot != null && _modalRoot.activeSelf;
        public ChallengeCadence SelectedCadence => _selectedCadence;
        public SeededChallengeDescriptor CurrentDescriptor => _currentDescriptor;
        public event Action OnClosed;

        public void Initialize(UnifiedSaveManager saveManager, Action<SeededChallengeDescriptor> onLaunchChallenge)
        {
            _saveManager = saveManager;
            _onLaunchChallenge = onLaunchChallenge;
            BuildUi();
            Hide();
        }

        public void Show(ChallengeCadence initialCadence = ChallengeCadence.Daily)
        {
            if (_modalRoot == null) return;
            _selectedCadence = initialCadence;
            _modalRoot.SetActive(true);
            RefreshDescriptor();
            UiMotionHelper.TriggerSpringPopIn(_frameRt, 0f, 0.16f);
        }

        public void Hide()
        {
            if (_modalRoot != null && _modalRoot.activeSelf)
            {
                _modalRoot.SetActive(false);
                OnClosed?.Invoke();
            }
        }

        public void SelectCadence(ChallengeCadence cadence)
        {
            _selectedCadence = cadence;
            RefreshDescriptor();
        }

        public void SetCustomSeed(int seed)
        {
            _customSeedValue = seed == 0 ? 1337 : Math.Abs(seed);
            if (_customSeedInput != null) _customSeedInput.text = _customSeedValue.ToString();
            if (_selectedCadence == ChallengeCadence.Custom) RefreshDescriptor();
        }

        public void TriggerLaunchNow()
        {
            var desc = _currentDescriptor;
            Hide();
            _onLaunchChallenge?.Invoke(desc);
        }

        private void RefreshDescriptor()
        {
            for (int i = 0; i < 3; i++)
            {
                if (_tabBgs[i] != null)
                {
                    _tabBgs[i].color = (int)_selectedCadence == i
                        ? new Color(0.24f, 0.56f, 0.44f, 1f)
                        : new Color(0.16f, 0.18f, 0.26f, 0.95f);
                }
            }

            if (_customSeedRow != null) _customSeedRow.SetActive(_selectedCadence == ChallengeCadence.Custom);

            DateTime nowUtc = DateTime.UtcNow;
            _currentDescriptor = _selectedCadence switch
            {
                ChallengeCadence.Weekly => SeededChallengeDirector.CreateWeeklyChallenge(nowUtc),
                ChallengeCadence.Custom => SeededChallengeDirector.CreateCustomChallenge(_customSeedValue),
                _ => SeededChallengeDirector.CreateDailyChallenge(nowUtc)
            };

            if (_seedHeaderText != null)
            {
                string modeLabel = _selectedCadence switch
                {
                    ChallengeCadence.Weekly => "주간 차원 균열",
                    ChallengeCadence.Custom => "커스텀 시드 균열",
                    _ => "오늘의 일일 차원 균열"
                };
                _seedHeaderText.text = $"{modeLabel}   <color=#FFE066>{_currentDescriptor.SeedCodeDisplay}</color>";
            }

            if (_targetActText != null)
            {
                string actName = _currentDescriptor.TargetAct switch
                {
                    GameAct.Act2 => "Act 2 아케인 요새",
                    GameAct.Act3 => "Act 3 화산 심연",
                    GameAct.Act4 => "Act 4 공허 성채",
                    _ => "Act 1 침식된 변경"
                };
                string recHero = _currentDescriptor.RecommendedClass switch
                {
                    CharacterClassType.Warrior => "전사",
                    CharacterClassType.Ranger => "궁수",
                    _ => "마법사"
                };
                _targetActText.text = $"전장: <b>{actName}</b>  |  추천 영웅: <b>{recHero}</b>  |  목표 5분 스코어 어택";
            }

            if (_mutatorsText != null)
            {
                ref readonly var m1 = ref EndlessMutatorSystem.GetDefinition(_currentDescriptor.Mutator1);
                ref readonly var m2 = ref EndlessMutatorSystem.GetDefinition(_currentDescriptor.Mutator2);
                _mutatorsText.text =
                    $"<color=#FF9966>고정 변이 ① {m1.TitleKo}</color>: {m1.ChallengeKo} / <color=#88FF99>{m1.RewardKo}</color>\n" +
                    $"<color=#FF9966>고정 변이 ② {m2.TitleKo}</color>: {m2.ChallengeKo} / <color=#88FF99>{m2.RewardKo}</color>";
            }

            var save = _saveManager?.Data;
            int best = SeededChallengeDirector.GetSavedBestScore(save, in _currentDescriptor);
            bool claimed = SeededChallengeDirector.IsFirstClearRewardClaimed(save, in _currentDescriptor);

            if (_recordText != null)
            {
                _recordText.text = best > 0
                    ? $"최고 기록: <color=#FFD700>{best:N0} pts</color>"
                    : "최고 기록: 아직 도전 기록이 없습니다.";
            }

            if (_rewardText != null)
            {
                if (_currentDescriptor.Cadence == ChallengeCadence.Custom)
                {
                    _rewardText.text = "커스텀 시드 연습 모드 (동일 시드 재현 · 보너스 보상 없음)";
                }
                else
                {
                    string status = claimed ? "<color=#88FF88>[수령 완료]</color>" : "<color=#FFE066>[미수령]</color>";
                    _rewardText.text = $"첫 도전 완료 보상 {status}: 골드 +{_currentDescriptor.FirstClearBonusGold:N0}G · 보석 +{_currentDescriptor.FirstClearBonusGems}개";
                }
            }
        }

        private void BuildUi()
        {
            if (_modalRoot != null) return;
            var canvasMgr = UiCanvasManager.EnsureInitialized();
            _modalRoot = canvasMgr.CreateModalRoot(
                UiLayer.Popup, "SeededChallengeModal", subPriority: 56,
                backdropColor: new Color(0.02f, 0.04f, 0.07f, 0.78f),
                out var safeRoot,
                clickableBackdrop: true,
                onBackdropClick: Hide);

            var frameGo = new GameObject("ChallengeFrame", typeof(RectTransform), typeof(Image), typeof(Button));
            frameGo.transform.SetParent(safeRoot, false);
            _frameRt = frameGo.GetComponent<RectTransform>();
            _frameRt.anchorMin = _frameRt.anchorMax = _frameRt.pivot = new Vector2(0.5f, 0.5f);
            _frameRt.sizeDelta = new Vector2(780f, 520f);
            var bg = frameGo.GetComponent<Image>();
            FantasyUiSkinHelper.ApplySlicedFrame(bg, FantasyUiSkinHelper.PanelSlate, new Color(0.08f, 0.12f, 0.18f, 0.98f));
            frameGo.GetComponent<Button>().transition = Selectable.Transition.None;

            UiTextFactory.Create(
                frameGo.transform, "Title", UiIconRichText.WithIcon(UiIconRichText.Portal, "오늘의 차원 균열 (시드 챌린지)"),
                24f, TextAlignmentOptions.Left,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(28f, -20f), new Vector2(600f, 36f),
                new Color(0.68f, 0.98f, 0.82f, 1f), FontStyles.Bold, withOutline: true).raycastTarget = false;

            var closeBtn = CreateBtn(frameGo.transform, "BtnClose",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-20f, -18f), new Vector2(46f, 38f),
                new Color(0.60f, 0.18f, 0.22f, 0.98f), Hide);
            UiTextFactory.CreateStretch(closeBtn.transform, "Lbl", UiIconRichText.Tag(UiIconRichText.Cross), 18f, Color.white).raycastTarget = false;

            string[] tabLabels = { "일일 균열", "주간 균열", "커스텀 시드" };
            for (int i = 0; i < 3; i++)
            {
                var cadence = (ChallengeCadence)i;
                float x = -220f + i * 220f;
                var tabGo = CreateBtn(frameGo.transform, $"Tab_{cadence}",
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(x, -74f), new Vector2(204f, 40f),
                    new Color(0.16f, 0.20f, 0.28f, 0.95f), () => SelectCadence(cadence));
                _tabBgs[i] = tabGo.GetComponent<Image>();
                UiTextFactory.CreateStretch(tabGo.transform, "Lbl", tabLabels[i], 15.5f, Color.white,
                    TextAlignmentOptions.Center, FontStyles.Bold, withOutline: false).raycastTarget = false;
            }

            _seedHeaderText = UiTextFactory.Create(frameGo.transform, "SeedHeader", "", 20f, TextAlignmentOptions.Center,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -130f), new Vector2(720f, 32f), Color.white, FontStyles.Bold, withOutline: false);
            _seedHeaderText.raycastTarget = false;

            _targetActText = UiTextFactory.Create(frameGo.transform, "TargetAct", "", 15.5f, TextAlignmentOptions.Center,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -168f), new Vector2(720f, 28f), new Color(0.84f, 0.92f, 1f, 1f), FontStyles.Normal, withOutline: false);
            _targetActText.raycastTarget = false;

            _mutatorsText = UiTextFactory.Create(frameGo.transform, "Mutators", "", 14.5f, TextAlignmentOptions.Center,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -212f), new Vector2(720f, 64f), Color.white, FontStyles.Normal, withOutline: false);
            _mutatorsText.raycastTarget = false;

            BuildCustomSeedRow(frameGo.transform);

            _recordText = UiTextFactory.Create(frameGo.transform, "Record", "", 15f, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 128f), new Vector2(700f, 26f), Color.white, FontStyles.Bold, withOutline: false);
            _recordText.raycastTarget = false;

            _rewardText = UiTextFactory.Create(frameGo.transform, "Reward", "", 14f, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 96f), new Vector2(700f, 26f), new Color(0.86f, 0.90f, 0.96f, 1f), FontStyles.Normal, withOutline: false);
            _rewardText.raycastTarget = false;

            var launchBtn = CreateBtn(frameGo.transform, "BtnLaunchChallenge",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 24f), new Vector2(360f, 54f),
                new Color(0.18f, 0.62f, 0.46f, 1f), TriggerLaunchNow);
            UiTextFactory.CreateStretch(launchBtn.transform, "Lbl",
                UiIconRichText.WithIcon(UiIconRichText.Portal, "차원 균열 출격!"), 18f, Color.white,
                TextAlignmentOptions.Center, FontStyles.Bold, withOutline: true).raycastTarget = false;
        }

        private void BuildCustomSeedRow(Transform parent)
        {
            _customSeedRow = new GameObject("CustomSeedRow", typeof(RectTransform));
            _customSeedRow.transform.SetParent(parent, false);
            var rt = _customSeedRow.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 166f);
            rt.sizeDelta = new Vector2(460f, 40f);

            var inputGo = new GameObject("SeedInput", typeof(RectTransform), typeof(Image), typeof(TMP_InputField));
            inputGo.transform.SetParent(_customSeedRow.transform, false);
            var inRt = inputGo.GetComponent<RectTransform>();
            inRt.anchorMin = inRt.anchorMax = inRt.pivot = new Vector2(0.5f, 0.5f);
            inRt.anchoredPosition = new Vector2(-60f, 0f);
            inRt.sizeDelta = new Vector2(240f, 36f);
            inputGo.GetComponent<Image>().color = new Color(0.14f, 0.18f, 0.26f, 1f);

            var txt = UiTextFactory.CreateStretch(inputGo.transform, "Text", _customSeedValue.ToString(), 16f, Color.white);
            _customSeedInput = inputGo.GetComponent<TMP_InputField>();
            _customSeedInput.textComponent = txt;
            _customSeedInput.contentType = TMP_InputField.ContentType.IntegerNumber;
            _customSeedInput.text = _customSeedValue.ToString();
            _customSeedInput.onEndEdit.AddListener(raw =>
            {
                if (int.TryParse(raw, out int parsed)) SetCustomSeed(parsed);
            });

            var randBtn = CreateBtn(_customSeedRow.transform, "BtnRandomSeed",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(126f, 0f), new Vector2(110f, 36f),
                new Color(0.28f, 0.34f, 0.54f, 1f), () => SetCustomSeed(UnityEngine.Random.Range(100000, 999999)));
            UiTextFactory.CreateStretch(randBtn.transform, "Lbl", "랜덤 시드", 14f, Color.white).raycastTarget = false;
            _customSeedRow.SetActive(false);
        }

        private static GameObject CreateBtn(Transform parent, string name,
            Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size, Color bg, Action onClick)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.GetComponent<Image>();
            FantasyUiSkinHelper.ApplySlicedFrame(img, FantasyUiSkinHelper.ButtonBevel, bg);
            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => onClick?.Invoke());
            return go;
        }
    }
}

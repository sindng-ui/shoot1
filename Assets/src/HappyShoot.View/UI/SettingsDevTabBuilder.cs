#if UNITY_EDITOR || DEVELOPMENT_BUILD
using TMPro;
using UnityEngine;
using HappyShoot.Domain.Session;
using HappyShoot.View.Hub;
using HappyShoot.View.UI.Core;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// Modular Editor/Dev-only 4th tab builder for SettingsDialogUiView.
    /// Relocates Dev Mode, Act 1 Start Phase Jump, and Balance Sandbox controls out of the Hub Battle Portal
    /// so normal portal entry remains clutter-free and instant. Zero Blur, 9-Slice frames.
    /// </summary>
    internal sealed class SettingsDevTabBuilder
    {
        private GameObject _panelDev;
        private TMP_Text _txtDevModeStatus;
        private TMP_Text _txtStartPhaseStatus;
        private TMP_Text _txtSandboxStatus;

        public GameObject PanelObject => _panelDev;

        public void Build(Transform parent)
        {
            _panelDev = new GameObject("PanelDev", typeof(RectTransform));
            _panelDev.transform.SetParent(parent, false);
            var rect = _panelDev.GetComponent<RectTransform>();
            rect.anchoredPosition = new Vector2(0f, -14f);
            rect.sizeDelta = new Vector2(680f, 430f);

            SettingsDialogUiBuilder.CreateOptionRow(
                _panelDev.transform,
                UiIconRichText.WithIcon(UiIconRichText.Settings, "개발자 모드 (Dev Mode)"),
                140f,
                "전체 전장·재앙 해금 및 전투 중 개발자 콘솔 활성화",
                out _txtDevModeStatus,
                () =>
                {
                    HubExpeditionPreferences.IsDevMode = !HubExpeditionPreferences.IsDevMode;
                    RefreshValues();
                },
                rowHeight: 68f);

            SettingsDialogUiBuilder.CreateOptionRow(
                _panelDev.transform,
                UiIconRichText.WithIcon(UiIconRichText.Play, "Act 1 시작 Phase 점프"),
                54f,
                "개발자 모드 ON 상태에서 Act 1 출격 시 시작 페이즈 지정",
                out _txtStartPhaseStatus,
                () =>
                {
                    Act1StartPhase next = HubExpeditionPreferences.Act1StartPhase switch
                    {
                        Act1StartPhase.Phase1 => Act1StartPhase.Phase2,
                        Act1StartPhase.Phase2 => Act1StartPhase.Phase3,
                        _ => Act1StartPhase.Phase1
                    };
                    HubExpeditionPreferences.Act1StartPhase = next;
                    RefreshValues();
                },
                rowHeight: 68f);

            SettingsDialogUiBuilder.CreateOptionRow(
                _panelDev.transform,
                UiIconRichText.WithIcon(UiIconRichText.Crit, "밸런스 샌드박스 모드"),
                -32f,
                "ON 시 다음 출격에서 훈련 허수아비 + 스킬 튜닝 랩으로 즉시 진입",
                out _txtSandboxStatus,
                () =>
                {
                    HubExpeditionPreferences.IsSkillTestMode = !HubExpeditionPreferences.IsSkillTestMode;
                    RefreshValues();
                },
                rowHeight: 68f);

            RefreshValues();
            _panelDev.SetActive(false);
        }

        public void RefreshValues()
        {
            string onTag = UiIconRichText.Tag(UiIconRichText.Check);
            string offTag = UiIconRichText.Tag(UiIconRichText.Cross);

            if (_txtDevModeStatus != null)
            {
                bool on = HubExpeditionPreferences.IsDevMode;
                _txtDevModeStatus.text = on ? $"{onTag} 켜짐 (ON)" : $"{offTag} 꺼짐 (OFF)";
                _txtDevModeStatus.color = on ? new Color(1.0f, 0.72f, 0.28f) : new Color(0.75f, 0.80f, 0.88f);
            }

            if (_txtStartPhaseStatus != null)
            {
                _txtStartPhaseStatus.text = HubExpeditionPreferences.Act1StartPhase switch
                {
                    Act1StartPhase.Phase2 => "Phase 2 (독거미)",
                    Act1StartPhase.Phase3 => "Phase 3 (3보스)",
                    _ => "Phase 1 (슬라임)"
                };
                _txtStartPhaseStatus.color = HubExpeditionPreferences.IsDevMode
                    ? new Color(0.75f, 0.65f, 1.0f)
                    : new Color(0.55f, 0.58f, 0.66f);
            }

            if (_txtSandboxStatus != null)
            {
                bool sb = HubExpeditionPreferences.IsSkillTestMode;
                _txtSandboxStatus.text = sb ? $"{onTag} 켜짐 (ON)" : $"{offTag} 꺼짐 (OFF)";
                _txtSandboxStatus.color = sb ? new Color(0.35f, 1.0f, 0.60f) : new Color(0.75f, 0.80f, 0.88f);
            }
        }
    }
}
#endif

using System;
using TMPro;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Settings;
using HappyShoot.View.Effects;
using HappyShoot.View.Gems;
using HappyShoot.View.Monsters;
using HappyShoot.View.Projectiles;
using HappyShoot.View.UI.Core;
using HappyShoot.View.Utils;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// Lightweight Development/Editor-only F3 Performance Diagnostics HUD (Zero Blur, 0-GC TMP SetText).
    /// Displays FPS/avg/peak frame time, Render Draw/Batch/SetPass calls (via ProfilerRecorder while visible),
    /// TimeScale/Shockwave/GC Heap, entity counts, and active mode/performance preset.
    /// Completely compiled out in Release builds.
    /// </summary>
    public class PerformanceDiagnosticsHudView : MonoBehaviour
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private GameSessionEntity _gameSession;
        private MonsterSpawnerView _monsterSpawner;
        private GemManagerView _gemManager;
        private ProjectileManagerView _projectileManager;
        private Flow.GameFlowDirector _flowDirector;
        private SkillFieldSimulation _skillFieldSim;

        private GameObject _panelRoot;
        private TMP_Text _fpsText;
        private TMP_Text _renderText;
        private TMP_Text _gcText;
        private TMP_Text _entitiesText;
        private TMP_Text _modeText;
        private TMP_Text _flowText;
        private TMP_Text _fieldsText;

        private ProfilerRecorder _drawCallsRecorder;
        private ProfilerRecorder _batchesRecorder;
        private ProfilerRecorder _setPassRecorder;

        private bool _isVisible;
        private float _sampleTimer;
        private int _frameCount;
        private float _accumulatedDelta;
        private float _maxFrameDt;

        private GameAct _cachedAct = (GameAct)(-1);
        private GamePlayMode _cachedMode = (GamePlayMode)(-1);
        private int _cachedPerfPreset = -1;
        private int _cachedTransitionCount = -1;
        private GamePlayMode _cachedFlowMode = (GamePlayMode)(-1);
        private int _cachedComets = -1;
        private int _cachedZones = -1;
        private int _cachedRains = -1;
        private int _cachedGlaives = -1;

        private static readonly string[] ActNames = { "Act?", "Act1", "Act2", "Act3", "Act4" };
        private static readonly string[] ModeNames = { "None", "Survival", "SideScroll", "Bastion", "Carriage", "Sandbox", "Act3Volcano", "Act4Void", "Endless", "HubSanctuary" };
        private static readonly string[] PresetNames = { "Perf", "Balanced", "FullJuice" };

        public string CurrentFlowTelemetryText => _flowText != null ? _flowText.text : string.Empty;
        public string CurrentFieldsTelemetryText => _fieldsText != null ? _fieldsText.text : string.Empty;

        public void SetFlowDirector(Flow.GameFlowDirector flowDirector)
        {
            _flowDirector = flowDirector;
            _cachedTransitionCount = -1;
            _cachedFlowMode = (GamePlayMode)(-1);
            RefreshFlowTelemetry();
        }

        public void SetSkillFieldSimulation(SkillFieldSimulation simulation)
        {
            _skillFieldSim = simulation;
            _cachedComets = -1;
            _cachedZones = -1;
            _cachedRains = -1;
            _cachedGlaives = -1;
            RefreshSkillFieldTelemetry();
        }

        public void Initialize(
            GameSessionEntity gameSession,
            MonsterSpawnerView monsterSpawner,
            GemManagerView gemManager,
            ProjectileManagerView projectileManager)
        {
            _gameSession = gameSession;
            _monsterSpawner = monsterSpawner;
            _gemManager = gemManager;
            _projectileManager = projectileManager;

            BuildUi();
            SetVisible(false);
        }

        private void OnDestroy()
        {
            StopRecorders();
        }

        private void StartRecorders()
        {
            if (!_drawCallsRecorder.Valid) _drawCallsRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            if (!_batchesRecorder.Valid) _batchesRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
            if (!_setPassRecorder.Valid) _setPassRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
        }

        private void StopRecorders()
        {
            if (_drawCallsRecorder.Valid) _drawCallsRecorder.Dispose();
            if (_batchesRecorder.Valid) _batchesRecorder.Dispose();
            if (_setPassRecorder.Valid) _setPassRecorder.Dispose();
        }

        private void BuildUi()
        {
            if (_panelRoot != null) return;

            var canvasMgr = UiCanvasManager.EnsureInitialized();

            _panelRoot = new GameObject("PerfDiagnosticsHud", typeof(RectTransform));
            var rt = _panelRoot.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-14f, -14f);
            rt.sizeDelta = new Vector2(360f, 188f);
            canvasMgr.Mount(UiLayer.System, rt, subPriority: 95, insideSafeArea: true);

            // Flat opaque-dark backdrop (strictly zero blur)
            var bg = _panelRoot.AddComponent<Image>();
            bg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            bg.color = new Color(0.05f, 0.07f, 0.11f, 0.86f);
            bg.raycastTarget = false;

            var border = _panelRoot.AddComponent<Outline>();
            border.effectColor = new Color(0.28f, 0.82f, 1.0f, 0.70f);
            border.effectDistance = new Vector2(1.5f, -1.5f);

            UiTextFactory.Create(
                _panelRoot.transform, "Title", "PERF DIAGNOSTICS [F3]", 12f, TextAlignmentOptions.TopLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(10f, -6f), new Vector2(-20f, 18f),
                new Color(0.45f, 0.90f, 1.0f, 1f), FontStyles.Bold, withOutline: false);

            _fpsText = UiTextFactory.Create(
                _panelRoot.transform, "FpsLine", "FPS: 60 (16.7ms | Peak 16.7ms)", 13f, TextAlignmentOptions.TopLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(10f, -26f), new Vector2(-20f, 18f),
                new Color(0.35f, 1.0f, 0.55f, 1f), FontStyles.Bold, withOutline: false);

            _renderText = UiTextFactory.Create(
                _panelRoot.transform, "RenderLine", "Draw:0 | Batch:0 | SetPass:0", 12f, TextAlignmentOptions.TopLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(10f, -48f), new Vector2(-20f, 18f),
                new Color(0.60f, 0.95f, 1.0f, 1f), FontStyles.Normal, withOutline: false);

            _gcText = UiTextFactory.Create(
                _panelRoot.transform, "GcLine", "Time:1.00x | Shock:0 | GC:0.0MB", 12f, TextAlignmentOptions.TopLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(10f, -68f), new Vector2(-20f, 18f),
                new Color(1.0f, 0.90f, 0.45f, 1f), FontStyles.Normal, withOutline: false);

            _entitiesText = UiTextFactory.Create(
                _panelRoot.transform, "EntitiesLine", "Mob:0 Cell:0 Gem:0 Prj:0", 12f, TextAlignmentOptions.TopLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(10f, -88f), new Vector2(-20f, 18f),
                new Color(0.88f, 0.92f, 1.0f, 1f), FontStyles.Normal, withOutline: false);

            _modeText = UiTextFactory.Create(
                _panelRoot.transform, "ModeLine", "Mode: Act1 / Survival | Perf: Balanced", 12f, TextAlignmentOptions.TopLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(10f, -108f), new Vector2(-20f, 18f),
                new Color(0.75f, 0.85f, 1.0f, 1f), FontStyles.Normal, withOutline: false);

            _flowText = UiTextFactory.Create(
                _panelRoot.transform, "FlowLine", "Flow: None | Tx:0", 12f, TextAlignmentOptions.TopLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(10f, -128f), new Vector2(-20f, 18f),
                new Color(0.86f, 0.72f, 1.0f, 1f), FontStyles.Normal, withOutline: false);

            _fieldsText = UiTextFactory.Create(
                _panelRoot.transform, "FieldsLine", "Fields: C:0 Z:0 R:0 G:0", 12f, TextAlignmentOptions.TopLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(10f, -148f), new Vector2(-20f, 18f),
                new Color(0.55f, 1.0f, 0.86f, 1f), FontStyles.Normal, withOutline: false);
        }

        public void SetVisible(bool visible)
        {
            _isVisible = visible;
            if (_panelRoot != null) _panelRoot.SetActive(visible);
            if (visible)
            {
                StartRecorders();
                _maxFrameDt = 0f;
                RefreshMetrics(0.0167f, 0.0167f, 60f);
            }
            else
            {
                StopRecorders();
            }
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.f3Key.wasPressedThisFrame)
            {
                SetVisible(!_isVisible);
            }

            if (!_isVisible) return;

            float dt = Time.unscaledDeltaTime;
            _accumulatedDelta += dt;
            if (dt > _maxFrameDt) _maxFrameDt = dt;
            _frameCount++;
            _sampleTimer += dt;

            if (_sampleTimer >= 0.25f)
            {
                float avgDt = _frameCount > 0 ? (_accumulatedDelta / _frameCount) : 0.0167f;
                float fps = avgDt > 0.0001f ? (1f / avgDt) : 0f;
                RefreshMetrics(avgDt, _maxFrameDt, fps);

                _sampleTimer = 0f;
                _accumulatedDelta = 0f;
                _maxFrameDt = 0f;
                _frameCount = 0;
            }
        }

        private void RefreshMetrics(float avgDt, float peakDt, float fps)
        {
            if (_fpsText != null)
            {
                float ms = avgDt * 1000f;
                float peakMs = peakDt * 1000f;
                _fpsText.SetText("FPS:{0:0} ({1:1}ms | Peak {2:1}ms)", fps, ms, peakMs);
                _fpsText.color = fps >= 55f
                    ? new Color(0.35f, 1.0f, 0.55f, 1f)
                    : (fps >= 40f ? new Color(1.0f, 0.85f, 0.30f, 1f) : new Color(1.0f, 0.35f, 0.35f, 1f));
            }

            if (_renderText != null)
            {
                long draws = _drawCallsRecorder.Valid ? _drawCallsRecorder.LastValue : 0;
                long batches = _batchesRecorder.Valid ? _batchesRecorder.LastValue : 0;
                long setPass = _setPassRecorder.Valid ? _setPassRecorder.LastValue : 0;
                _renderText.SetText("Draw:{0} | Batch:{1} | SetPass:{2}", draws, batches, setPass);
            }

            if (_gcText != null)
            {
                float heapMb = GC.GetTotalMemory(false) / (1024f * 1024f);
                _gcText.SetText("Time:{0:2}x | Shock:{1} | GC:{2:1}MB", Time.timeScale, ShockwaveDistortionState.ActiveCount, heapMb);
            }

            if (_entitiesText != null)
            {
                int monsters = _monsterSpawner != null ? _monsterSpawner.ActiveViewCount : 0;
                int cells = (_monsterSpawner != null && _monsterSpawner.MonsterGrid != null)
                    ? _monsterSpawner.MonsterGrid.OccupiedCellCount
                    : 0;
                int gems = _gemManager != null ? _gemManager.ActiveGemViewCount : 0;
                int projs = _projectileManager != null ? _projectileManager.ActiveViewCount : 0;
                _entitiesText.SetText("Mob:{0} Cell:{1} Gem:{2} Prj:{3}", monsters, cells, gems, projs);
            }

            if (_modeText != null && _gameSession != null)
            {
                int perfPreset = Mathf.Clamp(GameSettings.PerformancePreset, 0, PresetNames.Length - 1);
                if (_cachedAct != _gameSession.CurrentAct || _cachedMode != _gameSession.CurrentMode || _cachedPerfPreset != perfPreset)
                {
                    _cachedAct = _gameSession.CurrentAct;
                    _cachedMode = _gameSession.CurrentMode;
                    _cachedPerfPreset = perfPreset;
                    int actIdx = Mathf.Clamp((int)_cachedAct, 0, ActNames.Length - 1);
                    int modeIdx = Mathf.Clamp((int)_cachedMode, 0, ModeNames.Length - 1);
                    _modeText.SetText("Mode: " + ActNames[actIdx] + "/" + ModeNames[modeIdx] + " | " + PresetNames[perfPreset]);
                }
            }

            RefreshFlowTelemetry();
            RefreshSkillFieldTelemetry();
        }

        private void RefreshSkillFieldTelemetry()
        {
            if (_fieldsText == null) return;
            int c = _skillFieldSim != null ? _skillFieldSim.ActiveCometCount : 0;
            int z = _skillFieldSim != null ? _skillFieldSim.ActiveStormZoneCount : 0;
            int r = _skillFieldSim != null ? _skillFieldSim.ActiveArrowRainCount : 0;
            int g = _skillFieldSim != null ? _skillFieldSim.ActiveBoomerangCount : 0;
            if (_cachedComets == c && _cachedZones == z && _cachedRains == r && _cachedGlaives == g) return;

            _cachedComets = c;
            _cachedZones = z;
            _cachedRains = r;
            _cachedGlaives = g;
            _fieldsText.SetText("Fields: C:{0} Z:{1} R:{2} G:{3}", c, z, r, g);
        }

        private void RefreshFlowTelemetry()
        {
            if (_flowText == null || _flowDirector == null) return;
            int tx = _flowDirector.TransitionCount;
            GamePlayMode flowMode = _flowDirector.CurrentModeId;
            if (_cachedTransitionCount == tx && _cachedFlowMode == flowMode) return;

            _cachedTransitionCount = tx;
            _cachedFlowMode = flowMode;
            int modeIdx = Mathf.Clamp((int)flowMode, 0, ModeNames.Length - 1);
            int actIdx = Mathf.Clamp((int)_flowDirector.CurrentAct, 0, ActNames.Length - 1);
            _flowText.SetText("Flow: " + ActNames[actIdx] + "/" + ModeNames[modeIdx] + " | Tx:{0}", tx);
        }
#endif
    }
}

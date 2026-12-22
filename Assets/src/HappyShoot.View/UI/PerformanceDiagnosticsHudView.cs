using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Gems;
using HappyShoot.View.Monsters;
using HappyShoot.View.Projectiles;
using HappyShoot.View.UI.Core;
using HappyShoot.View.Utils;

namespace HappyShoot.View.UI
{
    /// <summary>
    /// Lightweight Development/Editor-only F3 Performance Diagnostics HUD (Zero Blur, 0-GC TMP SetText).
    /// Completely compiled out in Release builds.
    /// </summary>
    public class PerformanceDiagnosticsHudView : MonoBehaviour
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private GameSessionEntity _gameSession;
        private MonsterSpawnerView _monsterSpawner;
        private GemManagerView _gemManager;
        private ProjectileManagerView _projectileManager;

        private GameObject _panelRoot;
        private TMP_Text _fpsText;
        private TMP_Text _gcText;
        private TMP_Text _entitiesText;
        private TMP_Text _modeText;

        private bool _isVisible;
        private float _sampleTimer;
        private int _frameCount;
        private float _accumulatedDelta;

        private GameAct _cachedAct = (GameAct)(-1);
        private GamePlayMode _cachedMode = (GamePlayMode)(-1);

        private static readonly string[] ActNames = { "Act?", "Act1", "Act2", "Act3", "Act4" };
        private static readonly string[] ModeNames = { "None", "Survival", "SideScroll", "Bastion", "Carriage", "Sandbox" };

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
            rt.sizeDelta = new Vector2(320f, 114f);
            canvasMgr.Mount(UiLayer.System, rt, subPriority: 95, insideSafeArea: true);

            // Flat opaque-dark backdrop (strictly zero blur)
            var bg = _panelRoot.AddComponent<Image>();
            bg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            bg.color = new Color(0.05f, 0.07f, 0.11f, 0.84f);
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
                _panelRoot.transform, "FpsLine", "FPS: 60 (16.7 ms)", 13f, TextAlignmentOptions.TopLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(10f, -26f), new Vector2(-20f, 18f),
                new Color(0.35f, 1.0f, 0.55f, 1f), FontStyles.Bold, withOutline: false);

            _gcText = UiTextFactory.Create(
                _panelRoot.transform, "GcLine", "GC Heap: 0.0 MB", 12f, TextAlignmentOptions.TopLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(10f, -46f), new Vector2(-20f, 18f),
                new Color(1.0f, 0.90f, 0.45f, 1f), FontStyles.Normal, withOutline: false);

            _entitiesText = UiTextFactory.Create(
                _panelRoot.transform, "EntitiesLine", "Mob: 0 | Cell: 0 | Gem: 0 | Proj: 0", 12f, TextAlignmentOptions.TopLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(10f, -66f), new Vector2(-20f, 18f),
                new Color(0.88f, 0.92f, 1.0f, 1f), FontStyles.Normal, withOutline: false);

            _modeText = UiTextFactory.Create(
                _panelRoot.transform, "ModeLine", "Mode: Act1 / Survival", 12f, TextAlignmentOptions.TopLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(10f, -86f), new Vector2(-20f, 18f),
                new Color(0.75f, 0.85f, 1.0f, 1f), FontStyles.Normal, withOutline: false);
        }

        public void SetVisible(bool visible)
        {
            _isVisible = visible;
            if (_panelRoot != null) _panelRoot.SetActive(visible);
            if (visible) RefreshMetrics(0.0167f, 60f);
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
            _frameCount++;
            _sampleTimer += dt;

            if (_sampleTimer >= 0.25f)
            {
                float avgDt = _frameCount > 0 ? (_accumulatedDelta / _frameCount) : 0.0167f;
                float fps = avgDt > 0.0001f ? (1f / avgDt) : 0f;
                RefreshMetrics(avgDt, fps);

                _sampleTimer = 0f;
                _accumulatedDelta = 0f;
                _frameCount = 0;
            }
        }

        private void RefreshMetrics(float avgDt, float fps)
        {
            if (_fpsText != null)
            {
                float ms = avgDt * 1000f;
                _fpsText.SetText("FPS: {0:0} ({1:1} ms)", fps, ms);
                _fpsText.color = fps >= 55f
                    ? new Color(0.35f, 1.0f, 0.55f, 1f)
                    : (fps >= 40f ? new Color(1.0f, 0.85f, 0.30f, 1f) : new Color(1.0f, 0.35f, 0.35f, 1f));
            }

            if (_gcText != null)
            {
                float heapMb = GC.GetTotalMemory(false) / (1024f * 1024f);
                _gcText.SetText("GC Heap: {0:1} MB", heapMb);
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
                if (_cachedAct != _gameSession.CurrentAct || _cachedMode != _gameSession.CurrentMode)
                {
                    _cachedAct = _gameSession.CurrentAct;
                    _cachedMode = _gameSession.CurrentMode;
                    int actIdx = Mathf.Clamp((int)_cachedAct, 0, ActNames.Length - 1);
                    int modeIdx = Mathf.Clamp((int)_cachedMode, 0, ModeNames.Length - 1);
                    _modeText.SetText("Mode: " + ActNames[actIdx] + " / " + ModeNames[modeIdx]);
                }
            }
        }
#endif
    }
}

using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.LevelDesign;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Settings;
using HappyShoot.View.Cameras;
using HappyShoot.View.Player;
using HappyShoot.View.UI.Core;

namespace HappyShoot.View.LevelDesign
{
    public enum BattleMoodKind
    {
        None = 0,
        BloodMoon = 1,
        MeteorShower = 2,
        Overdrive = 3,
        Fever = 4,
        ChronoStasis = 5
    }

    /// <summary>
    /// Zero-Blur, 0-GC, Nested Sub-Canvas full-screen battlefield mood vignette &amp; corner speedlines.
    /// Reflects BloodMoon, MeteorShower, OverdriveFrenzy, Awakening Fever, and ChronoStasis with
    /// 0% overdraw when idle (Image.enabled = false).
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class BattleMoodVignetteView : MonoBehaviour
    {
        private static Sprite _vignetteSprite;
        private static Sprite _speedLinesSprite;

        private Image _vignetteImg;
        private Image _speedLinesImg;
        private PlayerView _playerView;
        private BattleEventManagerView _eventView;
        private GameSessionEntity _session;

        private BattleMoodKind _activeMood = BattleMoodKind.None;
        private BattleMoodKind _prevMood = BattleMoodKind.None;
        private Color _currentColor = Color.clear;
        private float _currentAlpha;
        private float _lastAppliedAlpha = -1f;
        private float _lastSpeedAlpha = -1f;
        private float _animClock;

        public BattleMoodKind ActiveMood => _activeMood;
        public bool IsVignetteEnabled => _vignetteImg != null && _vignetteImg.enabled;
        public bool AreSpeedLinesEnabled => _speedLinesImg != null && _speedLinesImg.enabled;

        public void Initialize(PlayerView playerView, BattleEventManagerView eventView, GameSessionEntity session, Transform hudCanvasTransform = null)
        {
            _playerView = playerView;
            _eventView = eventView;
            _session = session;

            Transform parent = hudCanvasTransform;
            if (parent == null)
            {
                parent = UiCanvasManager.EnsureInitialized().GetCanvas(UiLayer.Hud).transform;
            }
            transform.SetParent(parent, false);
            BuildUi();
        }

        private void BuildUi()
        {
            var rt = GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var subCanvas = gameObject.GetComponent<Canvas>();
            if (subCanvas == null) subCanvas = gameObject.AddComponent<Canvas>();
            subCanvas.overrideSorting = false;

            _vignetteImg = gameObject.GetComponent<Image>();
            if (_vignetteImg == null) _vignetteImg = gameObject.AddComponent<Image>();
            _vignetteImg.sprite = GetOrCreateVignetteSprite();
            _vignetteImg.type = Image.Type.Simple;
            _vignetteImg.raycastTarget = false;
            _vignetteImg.color = Color.clear;
            _vignetteImg.enabled = false;

            var linesGo = new GameObject("MoodSpeedLines", typeof(RectTransform));
            linesGo.transform.SetParent(transform, false);
            var lrt = linesGo.GetComponent<RectTransform>();
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = Vector2.zero;
            lrt.offsetMax = Vector2.zero;

            _speedLinesImg = linesGo.AddComponent<Image>();
            _speedLinesImg.sprite = GetOrCreateSpeedLinesSprite();
            _speedLinesImg.type = Image.Type.Simple;
            _speedLinesImg.raycastTarget = false;
            _speedLinesImg.color = Color.clear;
            _speedLinesImg.enabled = false;

            transform.SetAsFirstSibling();
        }

        private void Update()
        {
            if (_vignetteImg == null) return;
            bool playing = _session != null && _session.IsPlaying && _session.AllowFieldObjects;
            if (!playing)
            {
                EvaluateMood(null, null, null, Time.unscaledDeltaTime);
                return;
            }

            EvaluateMood(_playerView?.Entity, _eventView?.EventDirector, _eventView?.FeverSystem, Time.unscaledDeltaTime);
        }

        public void EvaluateMood(PlayerEntity leader, BattleEventDirector director, FeverGaugeSystem fever, float dt)
        {
            if (_vignetteImg == null) return;
            if (dt > 0f) _animClock += dt;

            BattleMoodKind next = ResolvePriorityMood(leader, director, fever);
            if (next == BattleMoodKind.Fever && _prevMood != BattleMoodKind.Fever)
            {
                CameraFollowView.Instance?.TriggerZoomPunch(0.32f, 0.28f);
            }
            _prevMood = next;
            _activeMood = next;

            ResolveMoodStyle(next, out Color targetCol, out float targetAlpha, out bool wantSpeedLines);

            float lerpRate = dt > 0f ? Mathf.Clamp01(dt * 6.0f) : 1f;
            _currentAlpha = Mathf.Lerp(_currentAlpha, targetAlpha, lerpRate);
            if (targetAlpha > 0.001f)
            {
                _currentColor = Color.Lerp(_currentColor, targetCol, lerpRate);
            }

            if (_currentAlpha <= 0.002f)
            {
                if (_vignetteImg.enabled) _vignetteImg.enabled = false;
                if (_speedLinesImg != null && _speedLinesImg.enabled) _speedLinesImg.enabled = false;
                _lastAppliedAlpha = 0f;
                _lastSpeedAlpha = 0f;
                return;
            }

            if (!_vignetteImg.enabled) _vignetteImg.enabled = true;
            if (Mathf.Abs(_lastAppliedAlpha - _currentAlpha) > 0.004f || next != BattleMoodKind.None)
            {
                _lastAppliedAlpha = _currentAlpha;
                _vignetteImg.color = new Color(_currentColor.r, _currentColor.g, _currentColor.b, _currentAlpha);
            }

            bool showLines = wantSpeedLines && GameSettings.PerformancePreset > 0;
            if (_speedLinesImg != null)
            {
                if (!showLines)
                {
                    if (_speedLinesImg.enabled) _speedLinesImg.enabled = false;
                    _lastSpeedAlpha = 0f;
                }
                else
                {
                    if (!_speedLinesImg.enabled) _speedLinesImg.enabled = true;
                    float lineAlpha = _currentAlpha * (0.60f + 0.35f * Mathf.Sin(_animClock * 11f));
                    if (Mathf.Abs(_lastSpeedAlpha - lineAlpha) > 0.005f)
                    {
                        _lastSpeedAlpha = lineAlpha;
                        _speedLinesImg.color = new Color(_currentColor.r, _currentColor.g, _currentColor.b, lineAlpha);
                    }
                }
            }
        }

        private static BattleMoodKind ResolvePriorityMood(PlayerEntity leader, BattleEventDirector director, FeverGaugeSystem fever)
        {
            if (director != null && director.IsChronoStasisActive) return BattleMoodKind.ChronoStasis;
            if (fever != null && fever.IsFeverActive) return BattleMoodKind.Fever;
            if (leader != null && leader.HasOverdriveFrenzy) return BattleMoodKind.Overdrive;
            if (director != null && director.ActiveWeather == BattleWeatherType.BloodMoon) return BattleMoodKind.BloodMoon;
            if (director != null && director.ActiveWeather == BattleWeatherType.MeteorShower) return BattleMoodKind.MeteorShower;
            return BattleMoodKind.None;
        }

        private void ResolveMoodStyle(BattleMoodKind mood, out Color color, out float alpha, out bool wantSpeedLines)
        {
            wantSpeedLines = false;
            switch (mood)
            {
                case BattleMoodKind.ChronoStasis:
                    color = new Color(0.54f, 0.72f, 1.00f, 1f);
                    alpha = 0.30f + 0.06f * Mathf.Sin(_animClock * 4.5f);
                    break;
                case BattleMoodKind.Fever:
                    color = new Color(1.00f, 0.80f, 0.22f, 1f);
                    alpha = 0.28f + 0.08f * Mathf.Sin(_animClock * 7.5f);
                    wantSpeedLines = true;
                    break;
                case BattleMoodKind.Overdrive:
                    color = new Color(1.00f, 0.74f, 0.18f, 1f);
                    alpha = 0.24f + 0.06f * Mathf.Sin(_animClock * 8.5f);
                    wantSpeedLines = true;
                    break;
                case BattleMoodKind.BloodMoon:
                    color = new Color(0.86f, 0.08f, 0.18f, 1f);
                    alpha = 0.26f + 0.07f * Mathf.Sin(_animClock * 2.8f);
                    break;
                case BattleMoodKind.MeteorShower:
                    color = new Color(0.98f, 0.36f, 0.10f, 1f);
                    alpha = 0.20f + 0.06f * Mathf.Sin(_animClock * 4.2f);
                    break;
                default:
                    color = Color.clear;
                    alpha = 0f;
                    break;
            }
        }

        private static Sprite GetOrCreateVignetteSprite()
        {
            if (_vignetteSprite != null) return _vignetteSprite;
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var px = new Color[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                float ny = (y - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - half) / half;
                    float dist = Mathf.Sqrt(nx * nx + ny * ny);
                    float t = Mathf.Clamp01((dist - 0.58f) / 0.52f);
                    float a = t * t * (3f - 2f * t);
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            _vignetteSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
            return _vignetteSprite;
        }

        private static Sprite GetOrCreateSpeedLinesSprite()
        {
            if (_speedLinesSprite != null) return _speedLinesSprite;
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var px = new Color[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                float ny = (y - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - half) / half;
                    float dist = Mathf.Sqrt(nx * nx + ny * ny);
                    if (dist < 0.72f)
                    {
                        px[y * size + x] = Color.clear;
                        continue;
                    }
                    float ang = Mathf.Atan2(ny, nx);
                    float rays = Mathf.Pow(Mathf.Abs(Mathf.Sin(ang * 24f)), 8f);
                    float edge = Mathf.Clamp01((dist - 0.72f) / 0.35f);
                    px[y * size + x] = new Color(1f, 1f, 1f, rays * edge * 0.75f);
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            _speedLinesSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
            return _speedLinesSprite;
        }
    }
}

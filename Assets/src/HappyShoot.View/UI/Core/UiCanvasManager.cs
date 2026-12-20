using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using HappyShoot.Domain.UI;
using HappyShoot.View.Utils;

namespace HappyShoot.View.UI.Core
{
    public enum UiLayer
    {
        Hud = 0,
        Popup = 1,
        Overlay = 2,
        System = 3
    }

    internal sealed class UiMountPriority : MonoBehaviour
    {
        public int Priority;
    }

    /// <summary>
    /// Unified 4-Tier ScreenSpaceOverlay Canvas Manager:
    /// - Layer 0 Hud     (sortingOrder=10,  1440x810, FullBleed + SafeAreaRoot)
    /// - Layer 1 Popup   (sortingOrder=100, 1920x1080, FullBleed + SafeAreaRoot)
    /// - Layer 2 Overlay (sortingOrder=200, 1920x1080, FullBleed + SafeAreaRoot)
    /// - Layer 3 System  (sortingOrder=300, 1920x1080, Raycast-free AimReticle & Notch Guide)
    /// Eliminates 16+ fragmented canvases, sortingOrder collisions, and redundant GraphicRaycasters.
    /// Zero Blur, 0-GC Update.
    /// </summary>
    public class UiCanvasManager : MonoBehaviour
    {
        private static UiCanvasManager _instance;

        public static UiCanvasManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindFirstObjectByType<UiCanvasManager>();
                    if (_instance == null)
                    {
                        var go = new GameObject("___UI_CANVAS_MANAGER___");
                        _instance = go.AddComponent<UiCanvasManager>();
                        _instance.Initialize();
                    }
                }
                return _instance;
            }
        }

        private sealed class LayerEntry
        {
            public Canvas Canvas;
            public CanvasScaler Scaler;
            public RectTransform FullBleedRoot;
            public RectTransform SafeAreaRoot;
            public Vector2 BaseReferenceResolution;
        }

        private readonly LayerEntry[] _layers = new LayerEntry[4];
        private bool _initialized;
        private GameObject _notchGuideRoot;

        public static UiCanvasManager EnsureInitialized()
        {
            var inst = Instance;
            inst.Initialize();
            return inst;
        }

        public void Initialize()
        {
            if (_initialized) return;
            _initialized = true;
            _instance = this;

            EnsureEventSystem();

            _layers[(int)UiLayer.Hud] = BuildLayer("UI_Layer0_Hud", 10, new Vector2(1440f, 810f), 0.5f, withRaycaster: true);
            _layers[(int)UiLayer.Popup] = BuildLayer("UI_Layer1_Popup", 100, new Vector2(1920f, 1080f), 0.5f, withRaycaster: true);
            _layers[(int)UiLayer.Overlay] = BuildLayer("UI_Layer2_Overlay", 200, new Vector2(1920f, 1080f), 0.5f, withRaycaster: true);
            _layers[(int)UiLayer.System] = BuildLayer("UI_Layer3_System", 300, new Vector2(1920f, 1080f), 0.5f, withRaycaster: false);

            BuildNotchGuideOverlay();
            SafeAreaFitter.OnSimulatedPresetChanged += RefreshNotchGuideVisibility;
            RefreshNotchGuideVisibility();
        }

        private void OnDestroy()
        {
            SafeAreaFitter.OnSimulatedPresetChanged -= RefreshNotchGuideVisibility;
            if (_instance == this) _instance = null;
        }

        private void Update()
        {
            InputDevicePromptHelper.Poll();
        }

        public Canvas GetCanvas(UiLayer layer)
        {
            Initialize();
            return _layers[(int)layer].Canvas;
        }

        public CanvasScaler GetScaler(UiLayer layer)
        {
            Initialize();
            return _layers[(int)layer].Scaler;
        }

        public RectTransform GetLayerFullBleedRoot(UiLayer layer)
        {
            Initialize();
            return _layers[(int)layer].FullBleedRoot;
        }

        public RectTransform GetLayerSafeAreaRoot(UiLayer layer)
        {
            Initialize();
            return _layers[(int)layer].SafeAreaRoot;
        }

        public void SetHudMasterScale(float masterScale)
        {
            Initialize();
            var hud = _layers[(int)UiLayer.Hud];
            if (hud?.Scaler == null) return;
            float clamped = Mathf.Clamp(masterScale, 0.70f, 2.20f);
            hud.Scaler.referenceResolution = new Vector2(
                hud.BaseReferenceResolution.x / clamped,
                hud.BaseReferenceResolution.y / clamped);
        }

        /// <summary>
        /// Mounts a UI element deterministically under the specified layer (SafeArea or FullBleed)
        /// sorted by subPriority so higher priorities always draw in front.
        /// </summary>
        public void Mount(UiLayer layer, RectTransform element, int subPriority, bool insideSafeArea = true)
        {
            if (element == null) return;
            Initialize();

            Transform container = insideSafeArea
                ? (Transform)_layers[(int)layer].SafeAreaRoot
                : _layers[(int)layer].FullBleedRoot;

            element.SetParent(container, false);

            var tag = element.GetComponent<UiMountPriority>() ?? element.gameObject.AddComponent<UiMountPriority>();
            tag.Priority = subPriority;

            SortChildrenByPriority(container);
        }

        /// <summary>
        /// Creates a full-bleed modal backdrop (covering notched edges with zero black bars)
        /// and an inner SafeArea-protected content root mounted at a deterministic subPriority.
        /// </summary>
        public GameObject CreateModalRoot(
            UiLayer layer,
            string name,
            int subPriority,
            Color backdropColor,
            out RectTransform safeContentRoot,
            bool clickableBackdrop = false,
            Action onBackdropClick = null)
        {
            Initialize();

            var rootGo = new GameObject(name, typeof(RectTransform));
            var rootRt = rootGo.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            var bgImg = rootGo.AddComponent<Image>();
            bgImg.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            bgImg.color = backdropColor;
            bgImg.raycastTarget = true;

            if (clickableBackdrop)
            {
                var btn = rootGo.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.targetGraphic = bgImg;
                if (onBackdropClick != null)
                {
                    btn.onClick.AddListener(() => onBackdropClick());
                }
            }

            Mount(layer, rootRt, subPriority, insideSafeArea: false);

            safeContentRoot = SafeAreaFitter.CreateSafeAreaChild(rootGo.transform, "SafeContent");
            return rootGo;
        }

        private LayerEntry BuildLayer(string name, int sortingOrder, Vector2 refRes, float match, bool withRaycaster)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(transform, false);

            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = refRes;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = match;

            if (withRaycaster)
            {
                go.AddComponent<GraphicRaycaster>();
            }

            var fullBleedGo = new GameObject("FullBleedRoot", typeof(RectTransform));
            fullBleedGo.transform.SetParent(go.transform, false);
            var fbRt = fullBleedGo.GetComponent<RectTransform>();
            fbRt.anchorMin = Vector2.zero;
            fbRt.anchorMax = Vector2.one;
            fbRt.offsetMin = Vector2.zero;
            fbRt.offsetMax = Vector2.zero;

            var safeRt = SafeAreaFitter.CreateSafeAreaChild(go.transform, "SafeAreaRoot");

            return new LayerEntry
            {
                Canvas = canvas,
                Scaler = scaler,
                FullBleedRoot = fbRt,
                SafeAreaRoot = safeRt,
                BaseReferenceResolution = refRes
            };
        }

        private void BuildNotchGuideOverlay()
        {
            var sysSafe = _layers[(int)UiLayer.System].SafeAreaRoot;
            _notchGuideRoot = new GameObject("NotchSimulatorGuide", typeof(RectTransform));
            _notchGuideRoot.transform.SetParent(sysSafe, false);

            var rt = _notchGuideRoot.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            // Thin cyan 2px frame showing exact SafeArea boundary during Editor/Dev notch simulation (No Blur!)
            Color lineColor = new Color(0.15f, 0.92f, 1.0f, 0.72f);
            CreateGuideEdge(_notchGuideRoot.transform, "TopEdge", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -2f), Vector2.zero, lineColor);
            CreateGuideEdge(_notchGuideRoot.transform, "BottomEdge", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 2f), lineColor);
            CreateGuideEdge(_notchGuideRoot.transform, "LeftEdge", new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(2f, 0f), lineColor);
            CreateGuideEdge(_notchGuideRoot.transform, "RightEdge", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-2f, 0f), Vector2.zero, lineColor);
        }

        private static void CreateGuideEdge(Transform parent, string name, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax, Color color)
        {
            var edgeGo = new GameObject(name, typeof(RectTransform), typeof(Image));
            edgeGo.transform.SetParent(parent, false);
            var rt = edgeGo.GetComponent<RectTransform>();
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            var img = edgeGo.GetComponent<Image>();
            img.sprite = SpriteHelper.GetOrCreateWhiteSprite();
            img.color = color;
            img.raycastTarget = false;
        }

        private void RefreshNotchGuideVisibility()
        {
            if (_notchGuideRoot != null)
            {
                _notchGuideRoot.SetActive(SafeAreaFitter.SimulatedPreset != SafeAreaSimPreset.None);
            }
        }

        private static void SortChildrenByPriority(Transform container)
        {
            int count = container.childCount;
            if (count <= 1) return;

            for (int i = 1; i < count; i++)
            {
                Transform current = container.GetChild(i);
                int curPri = GetPriority(current);
                int targetIdx = i;
                for (int j = i - 1; j >= 0; j--)
                {
                    if (GetPriority(container.GetChild(j)) > curPri)
                    {
                        targetIdx = j;
                    }
                    else
                    {
                        break;
                    }
                }
                if (targetIdx != i)
                {
                    current.SetSiblingIndex(targetIdx);
                }
            }
        }

        private static int GetPriority(Transform tf)
        {
            var tag = tf.GetComponent<UiMountPriority>();
            return tag != null ? tag.Priority : 0;
        }

        private static void EnsureEventSystem()
        {
            var eventSystem = FindFirstObjectByType<EventSystem>();
            if (eventSystem == null)
            {
                var esGo = new GameObject("EventSystem");
                esGo.AddComponent<EventSystem>();
                var inputModule = esGo.AddComponent<InputSystemUIInputModule>();
                inputModule.AssignDefaultActions();
            }
            else
            {
                var legacy = eventSystem.GetComponent<StandaloneInputModule>();
                if (legacy != null) DestroyImmediate(legacy);
                if (eventSystem.GetComponent<InputSystemUIInputModule>() == null)
                {
                    var inputModule = eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
                    inputModule.AssignDefaultActions();
                }
            }
        }
    }
}

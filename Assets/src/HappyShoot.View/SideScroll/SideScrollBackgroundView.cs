using UnityEngine;
using HappyShoot.View.Assets;
using HappyShoot.View.Background;
using HappyShoot.View.Utils;

namespace HappyShoot.View.SideScroll
{
    /// <summary>
    /// Four-layer parallax background dedicated to the side-scrolling dimension corridor:
    /// 0. HubCosmicVoid URP 2D HLSL deep-space starfield & nebula backdrop (1 DrawCall, Zero-Blur)
    /// 1. Far: Distant floating citadel silhouettes & crystal islands (0.18x parallax)
    /// 2. Mid: Floating ancient arcane arches & monolith pillars (0.45x parallax)
    /// 3. Near: Floating crystal accents with gentle vertical bob (0.68x parallax)
    /// Gracefully falls back to procedural sprites if custom PNGs are missing.
    /// </summary>
    public class SideScrollBackgroundView : MonoBehaviour
    {
        private static readonly int CamParallaxId = Shader.PropertyToID("_CamParallax");

        private Transform _cameraTransform;
        private Transform _farLayer;
        private Transform _midLayer;
        private Transform _nearLayer;
        private GameObject _backdropGo;
        private Material _cosmicMat;
        private Transform[] _nearChildren;
        private float[] _nearBaseY;

        private Vector3 _lastCamPos;
        private float _animTime;
        private static Sprite _backdropSprite;
        private static Sprite _monolithSprite;

        public bool HasCosmicBackdrop { get; private set; }
        public int ParallaxLayerCount { get; private set; }

        public void Initialize(Transform cameraTransform)
        {
            _cameraTransform = cameraTransform;
            _lastCamPos = cameraTransform != null ? cameraTransform.position : Vector3.zero;

            BuildLayers();
        }

        private void BuildLayers()
        {
            // 0. Fullscreen Cosmic Void Backdrop (HubCosmicVoid URP shader preferred, procedural fallback)
            if (_cameraTransform != null)
            {
                var shader = Shader.Find("HappyShoot/HubCosmicVoid");
                if (shader != null && shader.isSupported)
                {
                    _backdropGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    _backdropGo.name = "SideScroll_CosmicVoid_Backdrop";
                    _backdropGo.transform.SetParent(_cameraTransform, false);
                    _backdropGo.transform.localPosition = new Vector3(0f, 0f, 15f);
                    _backdropGo.transform.localScale = new Vector3(46f, 28f, 1f);

                    var col = _backdropGo.GetComponent<Collider>();
                    if (col != null)
                    {
                        if (Application.isPlaying) Destroy(col);
                        else DestroyImmediate(col);
                    }

                    var mr = _backdropGo.GetComponent<MeshRenderer>();
                    _cosmicMat = new Material(shader);
                    mr.sharedMaterial = _cosmicMat;
                    SortingLayerHelper.ApplyLayer(mr, SortingLayerHelper.BackgroundId, -60);
                    HasCosmicBackdrop = true;
                }
                else
                {
                    _backdropGo = new GameObject("Solid_Cosmic_Backdrop");
                    _backdropGo.transform.SetParent(_cameraTransform, false);
                    _backdropGo.transform.localPosition = new Vector3(0f, 0f, 15f);
                    _backdropGo.transform.localScale = new Vector3(45f, 28f, 1f);

                    var sr = _backdropGo.AddComponent<SpriteRenderer>();
                    sr.sprite = GetOrCreateBackdropSprite();
                    SortingLayerHelper.ApplyLayer(sr, SortingLayerHelper.BackgroundId, -60);
                }
            }

            Sprite archSprite = BiomeVisualRegistry.TryGetSideScrollLandmark(0);
            Sprite monolithSprite = BiomeVisualRegistry.TryGetSideScrollLandmark(1) ?? GetOrCreateMonolithSprite();
            Sprite crystalIsleSprite = BiomeVisualRegistry.TryGetSideScrollLandmark(2) ?? monolithSprite;
            Sprite citadelSprite = BiomeVisualRegistry.TryGetSideScrollLandmark(3) ?? archSprite ?? monolithSprite;

            // 1. Far Layer (Distant Floating Citadel Silhouettes & Crystal Isles)
            var farGo = new GameObject("Parallax_Far_Citadel");
            farGo.transform.SetParent(transform, false);
            _farLayer = farGo.transform;
            CreateAlternatingRow(
                _farLayer, citadelSprite, crystalIsleSprite,
                count: 8, spacing: 15f, yPos: 2.4f, sortingOrder: -40,
                scaleA: new Vector3(2.2f, 2.2f, 1f), scaleB: new Vector3(1.5f, 1.5f, 1f),
                tint: new Color(0.56f, 0.50f, 0.82f, 0.72f));

            // 2. Mid Layer (Floating Ancient Arches & Arcane Monoliths)
            var midGo = new GameObject("Parallax_Mid_Monoliths");
            midGo.transform.SetParent(transform, false);
            _midLayer = midGo.transform;
            CreateAlternatingRow(
                _midLayer, archSprite ?? monolithSprite, monolithSprite,
                count: 10, spacing: 11f, yPos: 0.9f, sortingOrder: -25,
                scaleA: new Vector3(1.75f, 1.75f, 1f), scaleB: new Vector3(1.55f, 1.85f, 1f),
                tint: new Color(0.84f, 0.82f, 0.98f, 0.90f));

            // 3. Near Layer (Drifting Crystal Accents with Gentle Float Bob)
            var nearGo = new GameObject("Parallax_Near_Crystals");
            nearGo.transform.SetParent(transform, false);
            _nearLayer = nearGo.transform;
            CreateAlternatingRow(
                _nearLayer, crystalIsleSprite, monolithSprite,
                count: 8, spacing: 13f, yPos: -0.6f, sortingOrder: -15,
                scaleA: new Vector3(1.15f, 1.15f, 1f), scaleB: new Vector3(0.95f, 1.10f, 1f),
                tint: new Color(0.94f, 0.92f, 1.0f, 0.85f));

            int nearCount = _nearLayer.childCount;
            _nearChildren = new Transform[nearCount];
            _nearBaseY = new float[nearCount];
            for (int i = 0; i < nearCount; i++)
            {
                _nearChildren[i] = _nearLayer.GetChild(i);
                _nearBaseY[i] = _nearChildren[i].localPosition.y;
            }

            ParallaxLayerCount = 3;
        }

        private void CreateAlternatingRow(
            Transform parent,
            Sprite spriteA,
            Sprite spriteB,
            int count,
            float spacing,
            float yPos,
            int sortingOrder,
            Vector3 scaleA,
            Vector3 scaleB,
            Color tint)
        {
            float halfSpan = (count - 1) * spacing * 0.5f;
            for (int i = 0; i < count; i++)
            {
                bool useA = (i & 1) == 0;
                var tileGo = new GameObject($"Tile_{i}");
                tileGo.transform.SetParent(parent, false);
                float yJitter = ((i % 3) - 1) * 0.65f;
                tileGo.transform.localPosition = new Vector3(-halfSpan + i * spacing, yPos + yJitter, 0f);
                tileGo.transform.localScale = useA ? scaleA : scaleB;

                var sr = tileGo.AddComponent<SpriteRenderer>();
                sr.sprite = useA ? spriteA : spriteB;
                sr.color = tint;
                sr.flipX = (i % 4) == 2;
                SortingLayerHelper.ApplyLayer(sr, SortingLayerHelper.BackgroundId, sortingOrder);
            }
        }

        private void LateUpdate()
        {
            if (_cameraTransform == null) return;

            float dt = Time.deltaTime;
            if (dt > 0f) _animTime += dt;

            Vector3 camPos = _cameraTransform.position;
            Vector3 deltaCam = camPos - _lastCamPos;
            _lastCamPos = camPos;

            if (_cosmicMat != null)
            {
                _cosmicMat.SetVector(CamParallaxId, new Vector4(camPos.x * 0.08f, camPos.y * 0.04f, 0f, 0f));
            }

            float dx = deltaCam.x;

            if (_farLayer != null)
            {
                _farLayer.position += new Vector3(dx * 0.82f, 0f, 0f);
                RepositionChildren(_farLayer, camPos.x, spacing: 15f);
            }

            if (_midLayer != null)
            {
                _midLayer.position += new Vector3(dx * 0.55f, 0f, 0f);
                RepositionChildren(_midLayer, camPos.x, spacing: 11f);
            }

            if (_nearLayer != null)
            {
                _nearLayer.position += new Vector3(dx * 0.32f, 0f, 0f);
                RepositionChildren(_nearLayer, camPos.x, spacing: 13f);
                if (_nearChildren != null)
                {
                    for (int i = 0; i < _nearChildren.Length; i++)
                    {
                        var child = _nearChildren[i];
                        if (child == null) continue;
                        Vector3 lp = child.localPosition;
                        lp.y = _nearBaseY[i] + Mathf.Sin(_animTime * 1.8f + i * 1.15f) * 0.22f;
                        child.localPosition = lp;
                    }
                }
            }
        }

        private void RepositionChildren(Transform layer, float camX, float spacing)
        {
            int childCount = layer.childCount;
            float totalSpan = childCount * spacing;
            float halfSpan = totalSpan * 0.5f;

            for (int i = 0; i < childCount; i++)
            {
                var child = layer.GetChild(i);
                float diff = child.position.x - camX;
                if (diff < -halfSpan)
                {
                    child.position += new Vector3(totalSpan, 0f, 0f);
                }
                else if (diff > halfSpan)
                {
                    child.position -= new Vector3(totalSpan, 0f, 0f);
                }
            }
        }

        private void OnDestroy()
        {
            if (_backdropGo != null)
            {
                if (Application.isPlaying) Destroy(_backdropGo);
                else DestroyImmediate(_backdropGo);
            }
            if (_cosmicMat != null)
            {
                if (Application.isPlaying) Destroy(_cosmicMat);
                else DestroyImmediate(_cosmicMat);
                _cosmicMat = null;
            }
        }

        private static Sprite GetOrCreateBackdropSprite(int size = 64)
        {
            if (_backdropSprite != null) return _backdropSprite;
            var tex = new Texture2D(size, size, TextureFormat.RGB24, false) { filterMode = FilterMode.Bilinear };
            var pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                float t = (float)y / size;
                Color rowColor = Color.Lerp(new Color(0.04f, 0.02f, 0.10f, 1f), new Color(0.12f, 0.04f, 0.22f, 1f), t);
                for (int x = 0; x < size; x++)
                {
                    pixels[y * size + x] = rowColor;
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            _backdropSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            return _backdropSprite;
        }

        private static Sprite GetOrCreateMonolithSprite(int size = 32)
        {
            if (_monolithSprite != null) return _monolithSprite;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool isPillar = x >= 10 && x <= 22 && y >= 2 && y <= 30;
                    bool isRuneCore = x >= 13 && x <= 19 && y >= 13 && y <= 19;

                    if (isRuneCore)
                        pixels[y * size + x] = new Color(0.25f, 0.95f, 1.0f, 0.95f);
                    else if (isPillar)
                        pixels[y * size + x] = new Color(0.24f, 0.18f, 0.40f, 0.85f);
                    else
                        pixels[y * size + x] = Color.clear;
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            _monolithSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            return _monolithSprite;
        }
    }
}

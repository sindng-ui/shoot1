using UnityEngine;
using HappyShoot.Domain.Background;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Settings;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Background
{
    /// <summary>
    /// 1-DrawCall Zero-Blur URP 2D atmospheric floor overlay (sunbeams, arcane sheen, lava heat, void aurora).
    /// Renders on Background layer (order -2) strictly above ground tiles and below decals/drops/actors/projectiles
    /// so combat readability remains 100% crisp.
    /// </summary>
    public sealed class BiomeAtmosphereOverlayView : MonoBehaviour
    {
        private static readonly int PrimaryColorId = Shader.PropertyToID("_PrimaryColor");
        private static readonly int SecondaryColorId = Shader.PropertyToID("_SecondaryColor");
        private static readonly int EdgeColorId = Shader.PropertyToID("_EdgeColor");
        private static readonly int ParallaxXyId = Shader.PropertyToID("_ParallaxXY");
        private static readonly int BiomeModeId = Shader.PropertyToID("_BiomeMode");
        private static readonly int IntensityId = Shader.PropertyToID("_Intensity");

        private Camera _mainCamera;
        private Transform _cameraTransform;
        private Transform _quadTransform;
        private MeshRenderer _meshRenderer;
        private Material _atmosphereMat;

        private Vector2 _scrollVelocity;
        private Vector2 _scrollOffset;
        private int _performancePreset = 1;

        public bool HasValidShader => _atmosphereMat != null && _atmosphereMat.shader != null && _atmosphereMat.shader.isSupported;
        public int CurrentBiomeMode { get; private set; }

        public void Initialize(Camera mainCam)
        {
            _mainCamera = mainCam != null ? mainCam : Camera.main;
            if (_mainCamera != null) _cameraTransform = _mainCamera.transform;

            BuildQuad();
            ApplyPerformancePreset(GameSettings.PerformancePreset);
            SetBiome(GameAct.Act1);
        }

        private void BuildQuad()
        {
            if (_quadTransform != null) return;

            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "AtmosphereQuad";
            quad.transform.SetParent(transform, false);

            var col = quad.GetComponent<Collider>();
            if (col != null)
            {
                if (Application.isPlaying) Destroy(col);
                else DestroyImmediate(col);
            }

            _quadTransform = quad.transform;
            _meshRenderer = quad.GetComponent<MeshRenderer>();

            var shader = Shader.Find("HappyShoot/BattleBiomeAtmosphere");
            if (shader != null)
            {
                _atmosphereMat = new Material(shader);
                _meshRenderer.sharedMaterial = _atmosphereMat;
            }
            else
            {
                _meshRenderer.enabled = false;
            }

            SortingLayerHelper.ApplyLayer(_meshRenderer, SortingLayerHelper.BackgroundId, -2);
            UpdateQuadCoverage();
        }

        public void SetBiome(GameAct act)
        {
            var profile = BiomeThemeCatalog.GetProfile(act);
            CurrentBiomeMode = profile.AtmosphereShaderMode;

            if (_atmosphereMat == null) return;
            _atmosphereMat.SetColor(PrimaryColorId, ToUnityColor(profile.AtmospherePrimary));
            _atmosphereMat.SetColor(SecondaryColorId, ToUnityColor(profile.AtmosphereSecondary));
            _atmosphereMat.SetColor(EdgeColorId, ToUnityColor(profile.AtmosphereEdge));
            _atmosphereMat.SetFloat(BiomeModeId, profile.AtmosphereShaderMode);
            _atmosphereMat.SetFloat(IntensityId, profile.AtmosphereIntensity * (_performancePreset >= 2 ? 1.15f : 1.0f));
        }

        public void SetScrollVelocity(Vector2 worldUnitsPerSec)
        {
            _scrollVelocity = worldUnitsPerSec;
        }

        public void ApplyPerformancePreset(int preset)
        {
            _performancePreset = Mathf.Clamp(preset, 0, 2);
            if (_meshRenderer != null)
            {
                _meshRenderer.enabled = HasValidShader && _performancePreset > 0;
            }
        }

        private void LateUpdate()
        {
            if (_meshRenderer == null || !_meshRenderer.enabled) return;

            if (_cameraTransform == null)
            {
                if (_mainCamera == null) _mainCamera = Camera.main;
                if (_mainCamera != null) _cameraTransform = _mainCamera.transform;
                if (_cameraTransform == null) return;
            }

            if (_scrollVelocity.sqrMagnitude > 0.0001f)
            {
                _scrollOffset -= _scrollVelocity * Time.deltaTime;
            }

            Vector3 camPos = _cameraTransform.position;
            _quadTransform.position = new Vector3(camPos.x, camPos.y, 0f);
            UpdateQuadCoverage();

            if (_atmosphereMat != null)
            {
                _atmosphereMat.SetVector(ParallaxXyId, new Vector4(camPos.x + _scrollOffset.x, camPos.y + _scrollOffset.y, 0f, 0f));
            }
        }

        private void UpdateQuadCoverage()
        {
            if (_quadTransform == null) return;
            float ortho = _mainCamera != null && _mainCamera.orthographic ? _mainCamera.orthographicSize : 9.6f;
            float aspect = _mainCamera != null && _mainCamera.aspect > 0.1f ? _mainCamera.aspect : 1.78f;
            float h = ortho * 2.25f;
            float w = h * aspect;
            _quadTransform.localScale = new Vector3(w, h, 1f);
        }

        private void OnDestroy()
        {
            if (_atmosphereMat != null)
            {
                if (Application.isPlaying) Destroy(_atmosphereMat);
                else DestroyImmediate(_atmosphereMat);
                _atmosphereMat = null;
            }
        }

        private static Color ToUnityColor(RgbaColor c) => new Color(c.R, c.G, c.B, c.A);
    }
}

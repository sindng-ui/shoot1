using UnityEngine;
using HappyShoot.View.Utils;

namespace HappyShoot.View.CharacterMotion
{
    /// <summary>
    /// Zero-GC procedural curved sword slash ribbon mesh driven by real blade swing angles.
    /// Preallocates fixed vertex/UV/color/triangle arrays once and renders using shared URP Sprites/Default (Zero-Blur).
    /// </summary>
    [RequireComponent(typeof(MeshFilter))]
    [RequireComponent(typeof(MeshRenderer))]
    public sealed class ProceduralSlashRibbonMesh : MonoBehaviour
    {
        private const int MaxSamples = 22;
        private const int MaxVertices = MaxSamples * 2;
        private const int MaxIndices = (MaxSamples - 1) * 6;

        private static Material _sharedMaterial;

        private MeshFilter _meshFilter;
        private MeshRenderer _meshRenderer;
        private Mesh _mesh;

        private readonly float[] _angleSamples = new float[MaxSamples];
        private readonly Vector3[] _vertices = new Vector3[MaxVertices];
        private readonly Vector2[] _uvs = new Vector2[MaxVertices];
        private readonly Color32[] _colors = new Color32[MaxVertices];
        private readonly int[] _triangles = new int[MaxIndices];

        private int _sampleCount;
        private int _activeIndexCount;
        private float _innerRadius = 0.55f;
        private float _outerRadius = 2.4f;
        private Color _innerColor = new Color(1.0f, 0.72f, 0.18f, 0.85f);
        private Color _outerColor = new Color(1.0f, 0.99f, 0.94f, 1.0f);

        private bool _isActive;
        private bool _isFading;
        private float _fadeTimer;
        private float _fadeDuration = 0.10f;

        private void Awake()
        {
            EnsureInitialized();
        }

        public void EnsureInitialized()
        {
            if (_mesh != null) return;

            _meshFilter = GetComponent<MeshFilter>();
            _meshRenderer = GetComponent<MeshRenderer>();

            _mesh = new Mesh { name = "ProceduralSlashRibbon_0GC" };
            _mesh.MarkDynamic();
            _mesh.bounds = new Bounds(Vector3.zero, new Vector3(16f, 16f, 2f));
            _meshFilter.sharedMesh = _mesh;

            if (_sharedMaterial == null)
            {
                Shader shader = Shader.Find("Sprites/Default");
                if (shader == null) shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                if (shader != null) _sharedMaterial = new Material(shader) { name = "SlashRibbon_SharedUnlit" };
            }

            if (_sharedMaterial != null) _meshRenderer.sharedMaterial = _sharedMaterial;
            _meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _meshRenderer.receiveShadows = false;
            _meshRenderer.sortingLayerID = SortingLayerHelper.VfxProjectilesId;
            _meshRenderer.sortingOrder = 16;

            for (int i = 0; i < MaxSamples - 1; i++)
            {
                int v = i * 2;
                int t = i * 6;
                _triangles[t] = v;
                _triangles[t + 1] = v + 1;
                _triangles[t + 2] = v + 2;
                _triangles[t + 3] = v + 2;
                _triangles[t + 4] = v + 1;
                _triangles[t + 5] = v + 3;
            }

            // Allocate fixed-size vertex/UV/color buffers once to avoid native reallocations and index-shrink mismatches
            _mesh.SetVertices(_vertices, 0, MaxVertices);
            _mesh.SetUVs(0, _uvs, 0, MaxVertices);
            _mesh.SetColors(_colors, 0, MaxVertices);
            _mesh.SetTriangles(_triangles, 0, 0, 0, calculateBounds: false);
            _activeIndexCount = 0;
            _meshRenderer.enabled = false;
        }

        public void BeginSlash(float innerRadius, float outerRadius, Color innerColor, Color outerTipColor)
        {
            EnsureInitialized();
            _innerRadius = Mathf.Max(0.18f, innerRadius);
            _outerRadius = Mathf.Max(_innerRadius + 0.35f, outerRadius);
            _innerColor = innerColor;
            _outerColor = outerTipColor;
            _sampleCount = 0;
            _isActive = true;
            _isFading = false;
            _fadeTimer = 0f;
            ClearMeshIndicesIfNeeded();
            if (_meshRenderer != null) _meshRenderer.enabled = false;
        }

        public void PushAngleSample(float angleDeg, bool rebuildNow = true)
        {
            if (!_isActive) return;

            if (_sampleCount > 0 && Mathf.Abs(Mathf.DeltaAngle(_angleSamples[_sampleCount - 1], angleDeg)) < 1.5f)
            {
                if (rebuildNow) RebuildMesh(1f);
                return;
            }

            if (_sampleCount < MaxSamples)
            {
                _angleSamples[_sampleCount++] = angleDeg;
            }
            else
            {
                for (int i = 0; i < MaxSamples - 1; i++)
                {
                    _angleSamples[i] = _angleSamples[i + 1];
                }
                _angleSamples[MaxSamples - 1] = angleDeg;
            }

            if (rebuildNow) RebuildMesh(1f);
        }

        public void EndSlash(float fadeDuration = 0.10f)
        {
            if (!_isActive) return;
            _isFading = true;
            _fadeDuration = Mathf.Max(0.03f, fadeDuration);
            _fadeTimer = _fadeDuration;
        }

        public void ClearImmediate()
        {
            _isActive = false;
            _isFading = false;
            _sampleCount = 0;
            ClearMeshIndicesIfNeeded();
            if (_meshRenderer != null) _meshRenderer.enabled = false;
        }

        private void ClearMeshIndicesIfNeeded()
        {
            if (_mesh != null && _activeIndexCount != 0)
            {
                _mesh.SetTriangles(_triangles, 0, 0, 0, calculateBounds: false);
                _activeIndexCount = 0;
            }
        }

        public void TickFade(float dt)
        {
            if (!_isActive || !_isFading) return;

            _fadeTimer -= dt;
            if (_fadeTimer <= 0f)
            {
                ClearImmediate();
                return;
            }

            float alphaScale = Mathf.Clamp01(_fadeTimer / _fadeDuration);
            RebuildMesh(alphaScale * alphaScale);
        }

        private void RebuildMesh(float globalAlpha)
        {
            if (_sampleCount < 2 || _mesh == null) return;

            int activeIndices = (_sampleCount - 1) * 6;
            float invSpan = 1f / (_sampleCount - 1);

            for (int i = 0; i < _sampleCount; i++)
            {
                float u = i * invSpan; // 0 = tail, 1 = leading blade edge
                float rad = _angleSamples[i] * Mathf.Deg2Rad;
                float cos = Mathf.Cos(rad);
                float sin = Mathf.Sin(rad);

                // Taper ribbon cleanly at the tail and thicken smoothly toward the leading blade
                float widthTaper = Mathf.Lerp(0.32f, 1.0f, Mathf.Sqrt(u));
                float rOuter = _outerRadius * Mathf.Lerp(0.86f, 1.0f, u);
                float rInner = Mathf.Lerp(rOuter * 0.72f, _innerRadius, widthTaper);

                int vi = i * 2;
                _vertices[vi] = new Vector3(cos * rInner, sin * rInner, 0f);
                _vertices[vi + 1] = new Vector3(cos * rOuter, sin * rOuter, 0f);
                _uvs[vi] = new Vector2(u, 0f);
                _uvs[vi + 1] = new Vector2(u, 1f);

                float trailAlpha = Mathf.Pow(u, 1.35f) * globalAlpha;
                Color cIn = _innerColor;
                cIn.a *= trailAlpha * 0.72f;
                Color cOut = _outerColor;
                cOut.a *= Mathf.Clamp01(trailAlpha * 1.15f);

                _colors[vi] = (Color32)cIn;
                _colors[vi + 1] = (Color32)cOut;
            }

            // Update fixed MaxVertices buffer in-place; activeIndices always references vertices < MaxVertices
            _mesh.SetVertices(_vertices, 0, MaxVertices);
            _mesh.SetUVs(0, _uvs, 0, MaxVertices);
            _mesh.SetColors(_colors, 0, MaxVertices);
            if (_activeIndexCount != activeIndices)
            {
                _mesh.SetTriangles(_triangles, 0, activeIndices, 0, calculateBounds: false);
                _activeIndexCount = activeIndices;
            }

            if (_meshRenderer != null && !_meshRenderer.enabled)
            {
                _meshRenderer.enabled = true;
            }
        }

        private void OnDestroy()
        {
            if (_mesh != null)
            {
                if (Application.isPlaying) Destroy(_mesh);
                else DestroyImmediate(_mesh);
                _mesh = null;
            }
        }
    }
}

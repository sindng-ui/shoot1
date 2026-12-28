using UnityEngine;
using HappyShoot.View.Assets;
using HappyShoot.Domain.Background;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Settings;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Background
{
    /// <summary>
    /// 48-slot 0-GC pooled infinite biome scenery & landmark prop manager.
    /// Deterministically populates non-collidable 2.5D props strictly on GroundDecal layer (behind all
    /// actors, drops, and projectiles) with Bastion Core clearance and Carriage Escape canyon corridors.
    /// </summary>
    public sealed class BiomePropSystemView : MonoBehaviour
    {
        private const int PoolCapacity = 48;
        private const int CellRadiusX = 3;
        private const int CellRadiusY = 2;

        private sealed class PropSlot
        {
            public GameObject Root;
            public Transform Tf;
            public SpriteRenderer BodySr;
            public GameObject ShadowGo;
            public SpriteRenderer ShadowSr;
            public GameObject GlowGo;
            public Transform GlowTf;
            public SpriteRenderer GlowSr;
            public float BaseWorldX;
            public float BaseWorldY;
            public float PhaseOffset;
            public float GlowBaseAlpha;
            public bool HasGlowPulse;
            public bool HasFloatBob;
            public bool IsActive;
        }

        private readonly PropSlot[] _slots = new PropSlot[PoolCapacity];
        private readonly BiomePropPlacement[] _cellScratch = new BiomePropPlacement[InfiniteBiomePropLayout.MaxPropsPerCell];

        private Transform _cameraTransform;
        private GameAct _currentAct = GameAct.Act1;
        private int _performancePreset = 1;
        private bool _isBastionCoreSafeZone;
        private bool _isCarriageLaneMode;

        private Vector2 _autoScrollVelocity;
        private Vector2 _scrollOffset;
        private int _lastCenterCellX = int.MinValue;
        private int _lastCenterCellY = int.MinValue;
        private bool _layoutDirty = true;
        private float _animTime;

        public GameAct CurrentAct => _currentAct;
        public bool IsCarriageLaneMode => _isCarriageLaneMode;
        public int ActivePropCount { get; private set; }

        public void Initialize(Transform cameraTransform)
        {
            _cameraTransform = cameraTransform;
            _performancePreset = GameSettings.PerformancePreset;
            PrewarmPool();
            _layoutDirty = true;
            RefreshLayoutIfNeeded(force: true);
        }

        private void PrewarmPool()
        {
            Sprite shadowSprite = BackgroundSpriteHelper.GetOrCreatePropShadowSprite();
            Sprite glowSprite = BackgroundSpriteHelper.GetOrCreateSoftGlowSprite();

            for (int i = 0; i < PoolCapacity; i++)
            {
                var root = new GameObject($"BiomeProp_{i:D2}");
                root.transform.SetParent(transform, false);

                var bodySr = root.AddComponent<SpriteRenderer>();
                SortingLayerHelper.ApplyLayer(bodySr, SortingLayerHelper.GroundDecalId, -5);

                var shadowGo = new GameObject("Shadow");
                shadowGo.transform.SetParent(root.transform, false);
                shadowGo.transform.localPosition = new Vector3(0f, -0.08f, 0f);
                shadowGo.transform.localScale = new Vector3(1.55f, 0.85f, 1f);
                var shadowSr = shadowGo.AddComponent<SpriteRenderer>();
                shadowSr.sprite = shadowSprite;
                shadowSr.color = new Color(0f, 0f, 0f, 0.42f);
                SortingLayerHelper.ApplyLayer(shadowSr, SortingLayerHelper.GroundDecalId, -6);

                var glowGo = new GameObject("Glow");
                glowGo.transform.SetParent(root.transform, false);
                glowGo.transform.localPosition = new Vector3(0f, 0.35f, 0f);
                glowGo.transform.localScale = Vector3.one * 2.1f;
                var glowSr = glowGo.AddComponent<SpriteRenderer>();
                glowSr.sprite = glowSprite;
                SortingLayerHelper.ApplyLayer(glowSr, SortingLayerHelper.GroundDecalId, -4);
                glowGo.SetActive(false);

                root.SetActive(false);
                _slots[i] = new PropSlot
                {
                    Root = root,
                    Tf = root.transform,
                    BodySr = bodySr,
                    ShadowGo = shadowGo,
                    ShadowSr = shadowSr,
                    GlowGo = glowGo,
                    GlowTf = glowGo.transform,
                    GlowSr = glowSr
                };
            }
        }

        public void SetBiome(GameAct act, bool isBastionCoreSafeZone)
        {
            if (_currentAct == act && _isBastionCoreSafeZone == isBastionCoreSafeZone && !_layoutDirty)
            {
                return;
            }
            _currentAct = act;
            _isBastionCoreSafeZone = isBastionCoreSafeZone;
            _layoutDirty = true;
            RefreshLayoutIfNeeded(force: true);
        }

        public void SetAutoScrollVelocity(Vector2 worldUnitsPerSec)
        {
            _autoScrollVelocity = worldUnitsPerSec;
            bool nextCarriage = worldUnitsPerSec.sqrMagnitude > 1.0f;
            if (nextCarriage != _isCarriageLaneMode)
            {
                _isCarriageLaneMode = nextCarriage;
                if (!_isCarriageLaneMode)
                {
                    _scrollOffset = Vector2.zero;
                }
                _layoutDirty = true;
                RefreshLayoutIfNeeded(force: true);
            }
        }

        public void ApplyPerformancePreset(int preset)
        {
            int clamped = Mathf.Clamp(preset, 0, 2);
            if (_performancePreset == clamped) return;
            _performancePreset = clamped;
            _layoutDirty = true;
            RefreshLayoutIfNeeded(force: true);
        }

        private void LateUpdate()
        {
            if (_cameraTransform == null)
            {
                if (Camera.main != null) _cameraTransform = Camera.main.transform;
                else return;
            }

            float dt = Time.deltaTime;
            if (dt > 0f)
            {
                _animTime += dt;
                if (_autoScrollVelocity.sqrMagnitude > 0.0001f)
                {
                    _scrollOffset += _autoScrollVelocity * dt;
                }
            }

            RefreshLayoutIfNeeded(force: false);
            UpdateActivePropPositionsAndEffects();
        }

        private void RefreshLayoutIfNeeded(bool force)
        {
            Vector3 camPos = _cameraTransform != null ? _cameraTransform.position : Vector3.zero;
            float sampleX = camPos.x - _scrollOffset.x;
            float sampleY = camPos.y - _scrollOffset.y;

            int centerCellX = Mathf.RoundToInt(sampleX / InfiniteBiomePropLayout.CellSize);
            int centerCellY = Mathf.RoundToInt(sampleY / InfiniteBiomePropLayout.CellSize);

            if (!force && !_layoutDirty && centerCellX == _lastCenterCellX && centerCellY == _lastCenterCellY)
            {
                return;
            }

            _lastCenterCellX = centerCellX;
            _lastCenterCellY = centerCellY;
            _layoutDirty = false;

            var profile = BiomeThemeCatalog.GetProfile(_currentAct);
            Color glowTint = new Color(profile.AtmospherePrimary.R, profile.AtmospherePrimary.G, profile.AtmospherePrimary.B, 0.34f);
            bool allowGlow = _performancePreset > 0;
            int slotCursor = 0;

            for (int dy = -CellRadiusY; dy <= CellRadiusY && slotCursor < PoolCapacity; dy++)
            {
                int cy = centerCellY + dy;
                for (int dx = -CellRadiusX; dx <= CellRadiusX && slotCursor < PoolCapacity; dx++)
                {
                    int cx = centerCellX + dx;
                    int count = InfiniteBiomePropLayout.EvaluateCell(
                        cx, cy, _currentAct, _performancePreset,
                        _isBastionCoreSafeZone, _isCarriageLaneMode,
                        _cellScratch, InfiniteBiomePropLayout.MaxPropsPerCell);

                    for (int k = 0; k < count && slotCursor < PoolCapacity; k++)
                    {
                        var p = _cellScratch[k];
                        Sprite sprite = BiomeVisualRegistry.TryGetBiomeProp(_currentAct, p.PropVariantIndex);
                        if (sprite == null) continue;

                        BindSlot(_slots[slotCursor++], in p, sprite, glowTint, allowGlow);
                    }
                }
            }

            ActivePropCount = slotCursor;
            for (int i = slotCursor; i < PoolCapacity; i++)
            {
                var slot = _slots[i];
                if (slot != null && slot.IsActive)
                {
                    slot.IsActive = false;
                    slot.Root.SetActive(false);
                }
            }
        }

        private void BindSlot(PropSlot slot, in BiomePropPlacement p, Sprite sprite, Color glowTint, bool allowGlow)
        {
            slot.IsActive = true;
            slot.BaseWorldX = p.WorldX;
            slot.BaseWorldY = p.WorldY;
            slot.PhaseOffset = p.PhaseOffset;
            slot.HasGlowPulse = allowGlow && p.HasGlowPulse;
            slot.HasFloatBob = p.HasFloatBob;
            slot.GlowBaseAlpha = p.IsGroundDecal ? 0.24f : 0.36f;

            slot.BodySr.sprite = sprite;
            slot.BodySr.flipX = p.FlipX;
            slot.BodySr.color = p.IsGroundDecal
                ? new Color(0.92f, 0.94f, 0.96f, 0.86f)
                : new Color(0.94f, 0.95f, 0.98f, 0.95f);

            int bodyOrder = p.IsGroundDecal ? -10 : -5;
            SortingLayerHelper.ApplyLayer(slot.BodySr, SortingLayerHelper.GroundDecalId, bodyOrder);

            slot.Tf.localScale = Vector3.one * p.Scale;
            slot.Tf.position = new Vector3(p.WorldX + _scrollOffset.x, p.WorldY + _scrollOffset.y, 0f);

            bool showShadow = !p.IsGroundDecal;
            if (slot.ShadowGo.activeSelf != showShadow) slot.ShadowGo.SetActive(showShadow);

            if (slot.GlowGo.activeSelf != slot.HasGlowPulse) slot.GlowGo.SetActive(slot.HasGlowPulse);
            if (slot.HasGlowPulse)
            {
                slot.GlowSr.color = new Color(glowTint.r, glowTint.g, glowTint.b, slot.GlowBaseAlpha);
                SortingLayerHelper.ApplyLayer(slot.GlowSr, SortingLayerHelper.GroundDecalId, p.IsGroundDecal ? -9 : -4);
                slot.GlowTf.localPosition = p.IsGroundDecal ? Vector3.zero : new Vector3(0f, 0.38f, 0f);
            }

            if (!slot.Root.activeSelf) slot.Root.SetActive(true);
        }

        private void UpdateActivePropPositionsAndEffects()
        {
            bool hasScroll = _scrollOffset.sqrMagnitude > 0.00001f;
            for (int i = 0; i < ActivePropCount; i++)
            {
                var slot = _slots[i];
                if (slot == null || !slot.IsActive) continue;

                float bobY = slot.HasFloatBob ? Mathf.Sin(_animTime * 2.1f + slot.PhaseOffset) * 0.14f : 0f;
                if (hasScroll || slot.HasFloatBob)
                {
                    slot.Tf.position = new Vector3(
                        slot.BaseWorldX + _scrollOffset.x,
                        slot.BaseWorldY + _scrollOffset.y + bobY,
                        0f);
                }

                if (slot.HasGlowPulse)
                {
                    float pulse = 0.72f + 0.28f * Mathf.Sin(_animTime * 3.1f + slot.PhaseOffset);
                    Color c = slot.GlowSr.color;
                    c.a = slot.GlowBaseAlpha * pulse;
                    slot.GlowSr.color = c;
                }
            }
        }
    }
}

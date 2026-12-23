using UnityEngine;

namespace HappyShoot.View.Utils
{
    /// <summary>
    /// Zero-GC LDR Hit-Flash material & MaterialPropertyBlock helper.
    /// Ensures crisp white/gold impact flashes with URP HDR OFF and zero per-instance Material allocation.
    /// </summary>
    public static class HitFlashMaterialHelper
    {
        private static readonly int FlashAmountId = Shader.PropertyToID("_FlashAmount");
        private static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");

        private static Material _sharedFlashMaterial;
        private static bool _shaderLookedUp;
        private static MaterialPropertyBlock _sharedBlock;

        public static Material GetSharedFlashMaterial()
        {
            if (_sharedFlashMaterial != null) return _sharedFlashMaterial;
            if (_shaderLookedUp) return null;
            _shaderLookedUp = true;

            var shader = Shader.Find("HappyShoot/SpriteUnlitHitFlash");
            if (shader != null)
            {
                _sharedFlashMaterial = new Material(shader)
                {
                    name = "Shared_SpriteUnlitHitFlash"
                };
            }
            return _sharedFlashMaterial;
        }

        public static void ApplyHitFlashMaterial(SpriteRenderer sr)
        {
            if (sr == null) return;
            var mat = GetSharedFlashMaterial();
            if (mat != null)
            {
                sr.sharedMaterial = mat;
            }
        }

        public static void SetFlash(SpriteRenderer sr, Color flashColor, float amount)
        {
            if (sr == null) return;
            if (_sharedBlock == null) _sharedBlock = new MaterialPropertyBlock();

            sr.GetPropertyBlock(_sharedBlock);
            _sharedBlock.SetColor(FlashColorId, flashColor);
            _sharedBlock.SetFloat(FlashAmountId, Mathf.Clamp01(amount));
            sr.SetPropertyBlock(_sharedBlock);
        }

        /// <summary>
        /// Detaches the MaterialPropertyBlock completely so non-flashing SpriteRenderers (monsters, corpses, etc.)
        /// immediately rejoin Unity's 2D Sprite Batcher instead of breaking batching permanently.
        /// </summary>
        public static void ClearFlash(SpriteRenderer sr)
        {
            if (sr == null) return;
            if (sr.HasPropertyBlock())
            {
                sr.SetPropertyBlock(null);
            }
        }

        /// <summary>
        /// Clears only _FlashAmount while preserving other per-renderer shader properties (e.g. HeroChibiUnlit rim/glint).
        /// </summary>
        public static void ClearFlashPreservingBlock(SpriteRenderer sr)
        {
            if (sr == null || !sr.HasPropertyBlock()) return;
            if (_sharedBlock == null) _sharedBlock = new MaterialPropertyBlock();

            sr.GetPropertyBlock(_sharedBlock);
            _sharedBlock.SetFloat(FlashAmountId, 0f);
            sr.SetPropertyBlock(_sharedBlock);
        }
    }
}

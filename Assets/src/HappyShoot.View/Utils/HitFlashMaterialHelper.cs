using UnityEngine;

namespace HappyShoot.View.Utils
{
    public enum HitFlashPreset
    {
        None = 0,
        White = 1,
        CritGold = 2,
        PoiseBreak = 3,
        ShieldBlock = 4
    }

    /// <summary>
    /// Zero-GC LDR Hit-Flash material &amp; MaterialPropertyBlock helper.
    /// Provides SRP-Batcher-compatible shared preset materials (zero MPB overhead for monster swarms)
    /// while preserving per-renderer MPB APIs for HeroChibiUnlit compatibility.
    /// </summary>
    public static class HitFlashMaterialHelper
    {
        private static readonly int FlashAmountId = Shader.PropertyToID("_FlashAmount");
        private static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");

        private static Material _sharedFlashMaterial;
        private static readonly Material[] _presetMaterials = new Material[5];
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
                _presetMaterials[(int)HitFlashPreset.None] = _sharedFlashMaterial;
            }
            return _sharedFlashMaterial;
        }

        public static Material GetSharedPresetMaterial(HitFlashPreset preset)
        {
            int idx = (int)preset;
            if (idx < 0 || idx >= _presetMaterials.Length) idx = 0;

            Material baseMat = GetSharedFlashMaterial();
            if (baseMat == null) return null;
            if (idx == 0) return baseMat;

            Material cached = _presetMaterials[idx];
            if (cached != null) return cached;

            Color col;
            float amount;
            string matName;
            switch (preset)
            {
                case HitFlashPreset.CritGold:
                    col = new Color(1.0f, 0.90f, 0.25f, 1f);
                    amount = 0.90f;
                    matName = "Shared_SpriteUnlitHitFlash_CritGold";
                    break;
                case HitFlashPreset.PoiseBreak:
                    col = new Color(1.0f, 0.98f, 0.72f, 1f);
                    amount = 1.0f;
                    matName = "Shared_SpriteUnlitHitFlash_PoiseBreak";
                    break;
                case HitFlashPreset.ShieldBlock:
                    col = new Color(0.65f, 0.90f, 1.0f, 1f);
                    amount = 0.78f;
                    matName = "Shared_SpriteUnlitHitFlash_ShieldBlock";
                    break;
                case HitFlashPreset.White:
                default:
                    col = Color.white;
                    amount = 1.0f;
                    matName = "Shared_SpriteUnlitHitFlash_White";
                    break;
            }

            var mat = new Material(baseMat.shader) { name = matName };
            mat.SetColor(FlashColorId, col);
            mat.SetFloat(FlashAmountId, amount);
            _presetMaterials[idx] = mat;
            return mat;
        }

        public static void ApplyHitFlashMaterial(SpriteRenderer sr)
        {
            if (sr == null) return;
            var mat = GetSharedFlashMaterial();
            if (mat != null && sr.sharedMaterial != mat)
            {
                sr.sharedMaterial = mat;
            }
        }

        /// <summary>
        /// Applies a zero-MPB SRP-Batcher-compatible shared preset material for monster/corpse hit flashes.
        /// Detaches any leftover MaterialPropertyBlock so URP SRP Batcher stays 100% intact.
        /// </summary>
        public static void ApplyPresetFlash(SpriteRenderer sr, HitFlashPreset preset)
        {
            if (sr == null) return;
            var mat = GetSharedPresetMaterial(preset);
            if (mat != null && sr.sharedMaterial != mat)
            {
                sr.sharedMaterial = mat;
            }
            if (sr.HasPropertyBlock())
            {
                sr.SetPropertyBlock(null);
            }
        }

        public static void ClearPresetFlash(SpriteRenderer sr)
        {
            ApplyPresetFlash(sr, HitFlashPreset.None);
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

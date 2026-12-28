using UnityEngine;
using HappyShoot.Domain.Entities;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Monsters
{
    /// <summary>
    /// Zero-GC lazy ranged-attack firing telegraph glint for ranged monsters.
    /// Flashes a crisp crimson-gold 4-point star above the monster during the final 0.35s before shooting,
    /// giving players clear visual timing for evasion or Dash Bullet-Clear counterplay. GPU-only sprite.
    /// </summary>
    public sealed class MonsterRangedTelegraphVisual
    {
        private static Sprite _glintSprite;
        private Transform _parent;
        private GameObject _glintGo;
        private Transform _glintTf;
        private SpriteRenderer _glintSr;

        public bool IsVisible => _glintGo != null && _glintGo.activeSelf;
        public static Sprite GlintSprite => _glintSprite != null ? _glintSprite : (_glintSprite = BuildGlintSprite());

        public void Initialize(Transform parent)
        {
            _parent = parent;
        }

        public void OnBind(MonsterEntity entity)
        {
            Hide();
        }

        public void Hide()
        {
            if (_glintGo != null && _glintGo.activeSelf)
            {
                _glintGo.SetActive(false);
            }
        }

        public void Tick(MonsterEntity entity, float animTimer)
        {
            bool isRangedWindup = entity != null && entity.IsRangedWindupActive;
            bool isTacticalWindup = entity != null && entity.IsTacticalWindupActive;
            if (!isRangedWindup && !isTacticalWindup)
            {
                Hide();
                return;
            }

            EnsureCreated();
            if (!_glintGo.activeSelf) _glintGo.SetActive(true);

            float u;
            if (isTacticalWindup)
            {
                u = Mathf.Clamp01(entity.TacticalWindupProgress);
            }
            else
            {
                float remaining = Mathf.Max(0f, entity.AttackInterval - entity.AttackTimer);
                u = Mathf.Clamp01(1f - (remaining / MonsterEntity.RangedWindupTelegraphDuration));
            }
            float ping = Mathf.PingPong(animTimer * 4.5f, 1f);

            float scale = Mathf.Lerp(0.45f, 1.22f, u);
            _glintTf.localScale = new Vector3(scale, scale, 1f);
            _glintTf.localRotation = Quaternion.Euler(0f, 0f, u * 90f);

            Color startCol = (isTacticalWindup && entity.IsSummoningWindupActive)
                ? new Color(0.76f, 0.28f, 1.00f, 0.96f)
                : new Color(1.00f, 0.20f, 0.16f, 0.95f);
            Color endCol = (isTacticalWindup && entity.IsSummoningWindupActive)
                ? new Color(1.00f, 0.80f, 1.00f, 1.00f)
                : new Color(1.00f, 0.88f, 0.42f, 1.00f);
            _glintSr.color = Color.Lerp(startCol, endCol, ping * 0.65f + u * 0.35f);
        }

        private void EnsureCreated()
        {
            if (_glintGo != null || _parent == null) return;
            _glintGo = new GameObject("RangedTelegraphGlint");
            _glintGo.transform.SetParent(_parent, false);
            _glintTf = _glintGo.transform;
            _glintTf.localPosition = new Vector3(0f, 0.35f, 0f);
            _glintSr = _glintGo.AddComponent<SpriteRenderer>();
            _glintSr.sprite = GlintSprite;
            SortingLayerHelper.ApplyLayer(_glintSr, SortingLayerHelper.VfxProjectilesId, 22);
            _glintGo.SetActive(false);
        }

        private static Sprite BuildGlintSprite()
        {
            const int s = 32;
            var pixels = new Color32[s * s];
            float half = (s - 1) * 0.5f;

            for (int y = 0; y < s; y++)
            {
                float ny = (y - half) / half;
                float ay = Mathf.Abs(ny);
                for (int x = 0; x < s; x++)
                {
                    float nx = (x - half) / half;
                    float ax = Mathf.Abs(nx);
                    float r = Mathf.Sqrt(nx * nx + ny * ny);

                    // Crisp 4-point star flare + bright core
                    float cross = Mathf.Max(
                        Mathf.Clamp01(1f - (ay * 4.8f + ax * 0.95f)),
                        Mathf.Clamp01(1f - (ax * 4.8f + ay * 0.95f)));
                    float core = Mathf.Clamp01(1f - r * 2.4f);
                    float intensity = Mathf.Clamp01(Mathf.Max(cross, core * 1.15f));

                    if (intensity <= 0.02f)
                    {
                        pixels[y * s + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    byte g = (byte)Mathf.Clamp(Mathf.RoundToInt((0.45f + core * 0.55f) * 255f), 0, 255);
                    byte b = (byte)Mathf.Clamp(Mathf.RoundToInt((0.35f + core * 0.65f) * 255f), 0, 255);
                    byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(intensity * 255f), 0, 255);
                    pixels[y * s + x] = new Color32(255, g, b, a);
                }
            }

            var tex = new Texture2D(s, s, TextureFormat.RGBA32, mipChain: false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.SetPixels32(pixels);
            tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);
            return Sprite.Create(tex, new Rect(0f, 0f, s, s), new Vector2(0.5f, 0.5f), 32f);
        }
    }
}

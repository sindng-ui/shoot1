using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.View.Utils;

namespace HappyShoot.View.CharacterMotion
{
    /// <summary>
    /// Phase 7 Stage D cooperative Elemental Weapon Infusion view (0-GC, Zero-Blur).
    /// When Elemental Reactions (Melt/Overload/Superconduct) or 3-Hero Tag-In Synergy fire,
    /// swirls 2 crisp pixel elemental motes around the active weapon and supplies vibrant
    /// ribbon/arrow infusion colors to WarriorCombatChoreographer and RangerCombatChoreographer.
    /// </summary>
    public sealed class ElementalWeaponInfusionView
    {
        private const int MoteCount = 2;
        private static Sprite _moteSprite;

        private readonly GameObject[] _moteGos = new GameObject[MoteCount];
        private readonly SpriteRenderer[] _moteSrs = new SpriteRenderer[MoteCount];

        private WeaponInfusionElement _element = WeaponInfusionElement.None;
        private float _timer;
        private float _orbitPhase;

        public bool IsInfused => _timer > 0f && _element != WeaponInfusionElement.None;
        public WeaponInfusionElement ActiveElement => IsInfused ? _element : WeaponInfusionElement.None;
        public float RemainingSeconds => Mathf.Max(0f, _timer);

        public void Initialize(Transform weaponPivotTf)
        {
            EnsureMoteSprite();
            if (weaponPivotTf == null) return;

            for (int i = 0; i < MoteCount; i++)
            {
                var go = new GameObject($"ElementalInfusionMote_{i}");
                go.transform.SetParent(weaponPivotTf, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = _moteSprite;
                go.SetActive(false);
                _moteGos[i] = go;
                _moteSrs[i] = sr;
            }
        }

        public void Reset()
        {
            _element = WeaponInfusionElement.None;
            _timer = 0f;
            _orbitPhase = 0f;
            SetMotesVisible(false);
        }

        public void TriggerInfusion(WeaponInfusionElement element, float duration = 4.0f)
        {
            if (!CharacterMotionRuntime.ActiveConfig.EnableElementalWeaponInfusion) return;
            if (element == WeaponInfusionElement.None || duration <= 0f) return;

            _element = element;
            _timer = Mathf.Max(_timer, Mathf.Clamp(duration, 0.5f, 8.0f));
        }

        public bool TryGetRibbonColors(out Color innerColor, out Color outerColor)
        {
            if (!IsInfused)
            {
                innerColor = Color.white;
                outerColor = Color.white;
                return false;
            }

            switch (_element)
            {
                case WeaponInfusionElement.Fire:
                    innerColor = new Color(1.00f, 0.36f, 0.12f, 0.94f);
                    outerColor = new Color(1.00f, 0.92f, 0.45f, 1.00f);
                    return true;
                case WeaponInfusionElement.Frost:
                    innerColor = new Color(0.22f, 0.78f, 1.00f, 0.92f);
                    outerColor = new Color(0.90f, 0.99f, 1.00f, 1.00f);
                    return true;
                case WeaponInfusionElement.Lightning:
                    innerColor = new Color(0.84f, 0.70f, 1.00f, 0.92f);
                    outerColor = new Color(1.00f, 0.98f, 0.48f, 1.00f);
                    return true;
                default:
                    innerColor = new Color(0.74f, 0.34f, 1.00f, 0.92f);
                    outerColor = new Color(0.96f, 0.86f, 1.00f, 1.00f);
                    return true;
            }
        }

        public bool TryGetWeaponAccentColor(out Color accentColor)
        {
            if (!IsInfused)
            {
                accentColor = Color.white;
                return false;
            }

            accentColor = _element switch
            {
                WeaponInfusionElement.Fire => new Color(1.00f, 0.60f, 0.24f, 1.00f),
                WeaponInfusionElement.Frost => new Color(0.50f, 0.94f, 1.00f, 1.00f),
                WeaponInfusionElement.Lightning => new Color(1.00f, 0.96f, 0.46f, 1.00f),
                _ => new Color(0.84f, 0.56f, 1.00f, 1.00f)
            };
            return true;
        }

        public void Update(float dt, float charScale, float worldY)
        {
            if (!CharacterMotionRuntime.ActiveConfig.EnableElementalWeaponInfusion || !IsInfused)
            {
                if (_timer > 0f) _timer = 0f;
                SetMotesVisible(false);
                return;
            }

            _timer = Mathf.Max(0f, _timer - dt);
            if (_timer <= 0f)
            {
                _element = WeaponInfusionElement.None;
                SetMotesVisible(false);
                return;
            }

            _orbitPhase += dt * 7.2f;
            TryGetWeaponAccentColor(out Color accent);
            float fade = Mathf.Clamp01(_timer * 2.0f);
            accent.a = 0.92f * fade;

            for (int i = 0; i < MoteCount; i++)
            {
                var go = _moteGos[i];
                var sr = _moteSrs[i];
                if (go == null || sr == null) continue;

                if (!go.activeSelf) go.SetActive(true);
                float ang = _orbitPhase + (i * Mathf.PI);
                float rx = 0.26f * charScale;
                float ry = 0.14f * charScale;
                go.transform.localPosition = new Vector3(
                    Mathf.Cos(ang) * rx,
                    (0.16f * charScale) + (Mathf.Sin(ang) * ry),
                    0f);
                float pulse = (0.78f + (Mathf.Sin(_orbitPhase * 2f + i) * 0.22f)) * charScale;
                go.transform.localScale = Vector3.one * pulse;
                sr.color = accent;
                SortingLayerHelper.ApplyActorYSort(sr, worldY, 4);
            }
        }

        private void SetMotesVisible(bool visible)
        {
            for (int i = 0; i < MoteCount; i++)
            {
                if (_moteGos[i] != null && _moteGos[i].activeSelf != visible)
                {
                    _moteGos[i].SetActive(visible);
                }
            }
        }

        private static void EnsureMoteSprite()
        {
            if (_moteSprite != null) return;
            const int s = 8;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false)
            {
                name = "ElementalInfusionMotePixel",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            var px = new Color[s * s];
            float c = 3.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float d = Mathf.Abs(x - c) + Mathf.Abs(y - c);
                    if (d <= 1.6f) px[y * s + x] = Color.white;
                    else if (d <= 3.1f) px[y * s + x] = new Color(1f, 1f, 1f, 0.72f);
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            _moteSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 28f);
        }
    }
}

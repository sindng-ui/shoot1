using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.View.Effects;
using HappyShoot.View.Utils;

namespace HappyShoot.View.CharacterMotion
{
    /// <summary>
    /// Phase 7 Stage D "Stronger = Cooler" visual evolution controller (0-GC, Zero-Blur).
    /// Renders an evolution ground aura halo (Tier 2/3), 0..3 cute orbiting pixel runes,
    /// and a Magic Forge inscribed rune glint near the weapon pivot.
    /// </summary>
    public sealed class HeroVisualEvolutionController
    {
        private const int MaxFloatingRunes = 3;
        private static Sprite _auraRingSprite;
        private static Sprite _runeCrystalSprite;
        private static Sprite _glintStarSprite;

        private GameObject _auraGo;
        private SpriteRenderer _auraSr;
        private readonly GameObject[] _runeGos = new GameObject[MaxFloatingRunes];
        private readonly SpriteRenderer[] _runeSrs = new SpriteRenderer[MaxFloatingRunes];
        private GameObject _weaponGlintGo;
        private SpriteRenderer _weaponGlintSr;

        private HeroEvolutionVisualSnapshot _snapshot = HeroEvolutionVisualSnapshot.Default;
        private CharacterClassType _classType = CharacterClassType.Warrior;
        private float _phase;
        private bool _hasInitialSnapshot;

        public HeroEvolutionVisualSnapshot CurrentSnapshot => _snapshot;
        public bool IsAuraVisible => _auraGo != null && _auraGo.activeSelf;
        public int ActiveFloatingRuneCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < MaxFloatingRunes; i++)
                    if (_runeGos[i] != null && _runeGos[i].activeSelf) count++;
                return count;
            }
        }

        public void Initialize(Transform rootTf, Transform weaponPivotTf)
        {
            EnsureSprites();
            if (rootTf != null)
            {
                _auraGo = new GameObject("EvolutionAuraRing");
                _auraGo.transform.SetParent(rootTf, false);
                _auraGo.transform.localPosition = new Vector3(0f, -0.34f, 0f);
                _auraSr = _auraGo.AddComponent<SpriteRenderer>();
                _auraSr.sprite = _auraRingSprite;
                SortingLayerHelper.ApplyLayer(_auraSr, SortingLayerHelper.GroundDecalId, 2);
                _auraGo.SetActive(false);

                for (int i = 0; i < MaxFloatingRunes; i++)
                {
                    var go = new GameObject($"FloatingRune_{i}");
                    go.transform.SetParent(rootTf, false);
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = _runeCrystalSprite;
                    go.SetActive(false);
                    _runeGos[i] = go;
                    _runeSrs[i] = sr;
                }
            }

            if (weaponPivotTf != null)
            {
                _weaponGlintGo = new GameObject("WeaponRuneGlint");
                _weaponGlintGo.transform.SetParent(weaponPivotTf, false);
                _weaponGlintGo.transform.localPosition = new Vector3(0f, 0.14f, 0f);
                _weaponGlintSr = _weaponGlintGo.AddComponent<SpriteRenderer>();
                _weaponGlintSr.sprite = _glintStarSprite;
                _weaponGlintGo.SetActive(false);
            }
        }

        public void Reset()
        {
            _snapshot = HeroEvolutionVisualSnapshot.Default;
            _hasInitialSnapshot = false;
            _phase = 0f;
            SetAllHidden();
        }

        public void SetSnapshot(in HeroEvolutionVisualSnapshot snapshot, CharacterClassType classType, Vector3 worldPos)
        {
            _classType = classType;
            bool upgradedTier = _hasInitialSnapshot && snapshot.Tier > _snapshot.Tier;
            _hasInitialSnapshot = true;

            if (_snapshot.Equals(snapshot)) return;
            _snapshot = snapshot;

            if (upgradedTier && CharacterMotionRuntime.ActiveConfig.EnableVisualEvolutionAura)
            {
                Color burstCol = ResolveThemeColor();
                FootstepDustPoolView.Instance?.SpawnRingPulse(worldPos, burstCol, 0.45f, 1.95f, 0.34f);
                FootstepDustPoolView.Instance?.SpawnBurstDust(worldPos, Vector2.up, burstCol, count: 6, speed: 2.2f, scale: 1.0f, useSpark: true);
            }
        }

        public void Update(float dt, float charScale, float worldY, float alphaMultiplier)
        {
            if (!CharacterMotionRuntime.ActiveConfig.EnableVisualEvolutionAura)
            {
                SetAllHidden();
                return;
            }

            _phase += dt;
            Color themeCol = ResolveThemeColor();
            float clampedAlpha = Mathf.Clamp01(alphaMultiplier);

            // 1. Evolution Ground Aura Halo (Tier 2 / Tier 3 / Rune Lv5+)
            if (_auraGo != null && _auraSr != null)
            {
                bool showAura = _snapshot.HasEvolutionAura;
                if (_auraGo.activeSelf != showAura) _auraGo.SetActive(showAura);
                if (showAura)
                {
                    float tierBoost = _snapshot.Tier >= HeroWeaponTier.Tier3Evolved ? 1.18f : 0.96f;
                    float pulse = 1.0f + Mathf.Sin(_phase * 4.2f) * 0.06f;
                    _auraGo.transform.localScale = new Vector3(1.55f * tierBoost * charScale * pulse, 0.78f * tierBoost * charScale * pulse, 1f);
                    _auraGo.transform.localRotation = Quaternion.Euler(0f, 0f, _phase * 28f);
                    Color c = themeCol;
                    c.a = (_snapshot.Tier >= HeroWeaponTier.Tier3Evolved ? 0.62f : 0.40f) * clampedAlpha;
                    _auraSr.color = c;
                }
            }

            // 2. Orbiting Cute Floating Pixel Runes (0..3)
            int targetRunes = Mathf.Clamp(_snapshot.FloatingRuneCount, 0, MaxFloatingRunes);
            for (int i = 0; i < MaxFloatingRunes; i++)
            {
                var go = _runeGos[i];
                var sr = _runeSrs[i];
                if (go == null || sr == null) continue;

                bool active = i < targetRunes;
                if (go.activeSelf != active) go.SetActive(active);
                if (!active) continue;

                float angle = (_phase * 2.15f) + (i * ((Mathf.PI * 2f) / targetRunes));
                float rx = 0.62f * charScale;
                float ry = 0.24f * charScale;
                float bobY = Mathf.Sin((_phase * 4.6f) + i) * 0.05f;
                go.transform.localPosition = new Vector3(
                    Mathf.Cos(angle) * rx,
                    (0.10f * charScale) + (Mathf.Sin(angle) * ry) + bobY,
                    0f);
                go.transform.localScale = Vector3.one * (0.85f * charScale);

                Color rc = Color.Lerp(themeCol, Color.white, 0.28f);
                rc.a = 0.88f * clampedAlpha;
                sr.color = rc;
                bool inFront = Mathf.Sin(angle) < 0f;
                SortingLayerHelper.ApplyActorYSort(sr, worldY, inFront ? 4 : -3);
            }

            // 3. Magic Forge Inscribed Weapon Rune Glint
            if (_weaponGlintGo != null && _weaponGlintSr != null)
            {
                bool showGlint = _snapshot.MaxRuneLevel >= 1 && _snapshot.RuneGlow != ForgeRuneGlowTheme.None;
                if (_weaponGlintGo.activeSelf != showGlint) _weaponGlintGo.SetActive(showGlint);
                if (showGlint)
                {
                    float lvRatio = Mathf.Clamp01(_snapshot.MaxRuneLevel / 10f);
                    float shimmer = 0.65f + (Mathf.Abs(Mathf.Sin(_phase * 6.5f)) * 0.45f);
                    float glintScale = Mathf.Lerp(0.55f, 1.05f, lvRatio) * shimmer * charScale;
                    _weaponGlintGo.transform.localScale = Vector3.one * glintScale;
                    Color gc = ResolveRuneGlowColor(_snapshot.RuneGlow);
                    gc.a = Mathf.Lerp(0.55f, 0.95f, lvRatio) * clampedAlpha;
                    _weaponGlintSr.color = gc;
                    SortingLayerHelper.ApplyActorYSort(_weaponGlintSr, worldY, 4);
                }
            }
        }

        private Color ResolveThemeColor()
        {
            if (_snapshot.RuneGlow != ForgeRuneGlowTheme.None)
            {
                return ResolveRuneGlowColor(_snapshot.RuneGlow);
            }

            if (_classType == CharacterClassType.Wizard)
            {
                return _snapshot.StaffElement switch
                {
                    WizardStaffElement.Inferno => new Color(1.00f, 0.46f, 0.16f, 1f),
                    WizardStaffElement.Glacial => new Color(0.42f, 0.92f, 1.00f, 1f),
                    WizardStaffElement.Gigastorm => new Color(0.95f, 0.92f, 0.36f, 1f),
                    _ => new Color(0.76f, 0.46f, 1.00f, 1f)
                };
            }

            return _classType == CharacterClassType.Warrior
                ? (_snapshot.Tier >= HeroWeaponTier.Tier3Evolved ? new Color(1.00f, 0.32f, 0.44f, 1f) : new Color(1.00f, 0.80f, 0.28f, 1f))
                : (_snapshot.Tier >= HeroWeaponTier.Tier3Evolved ? new Color(0.38f, 0.98f, 0.92f, 1f) : new Color(0.42f, 0.96f, 0.56f, 1f));
        }

        public static Color ResolveRuneGlowColor(ForgeRuneGlowTheme glow) => glow switch
        {
            ForgeRuneGlowTheme.RubyCrimson => new Color(1.00f, 0.34f, 0.42f, 1f),
            ForgeRuneGlowTheme.EmeraldVerdant => new Color(0.34f, 0.96f, 0.58f, 1f),
            ForgeRuneGlowTheme.AmethystArcane => new Color(0.78f, 0.46f, 1.00f, 1f),
            ForgeRuneGlowTheme.LegendaryGold => new Color(1.00f, 0.88f, 0.30f, 1f),
            _ => Color.white
        };

        private void SetAllHidden()
        {
            if (_auraGo != null && _auraGo.activeSelf) _auraGo.SetActive(false);
            if (_weaponGlintGo != null && _weaponGlintGo.activeSelf) _weaponGlintGo.SetActive(false);
            for (int i = 0; i < MaxFloatingRunes; i++)
                if (_runeGos[i] != null && _runeGos[i].activeSelf) _runeGos[i].SetActive(false);
        }

        private static void EnsureSprites()
        {
            if (_auraRingSprite != null) return;

            _auraRingSprite = BuildSprite("EvolutionAuraPixel", 24, (x, y, c) =>
            {
                float r = Vector2.Distance(new Vector2(x, y), new Vector2(c, c));
                if (r >= 8.6f && r <= 10.6f) return Color.white;
                if (r >= 6.4f && r <= 7.2f && ((x + y) & 1) == 0) return new Color(1f, 1f, 1f, 0.65f);
                return Color.clear;
            }, ppu: 24f);

            _runeCrystalSprite = BuildSprite("FloatingRunePixel", 10, (x, y, c) =>
            {
                float md = Mathf.Abs(x - c) * 1.25f + Mathf.Abs(y - c) * 0.85f;
                if (md <= 1.8f) return Color.white;
                if (md <= 3.6f) return new Color(0.95f, 0.95f, 1f, 0.88f);
                return Color.clear;
            }, ppu: 26f);

            _glintStarSprite = BuildSprite("WeaponGlintPixel", 10, (x, y, c) =>
            {
                float dx = Mathf.Abs(x - c);
                float dy = Mathf.Abs(y - c);
                if (dx <= 0.7f && dy <= 4.1f) return Color.white;
                if (dy <= 0.7f && dx <= 4.1f) return Color.white;
                if (dx <= 1.6f && dy <= 1.6f) return new Color(1f, 1f, 1f, 0.75f);
                return Color.clear;
            }, ppu: 28f);
        }

        private static Sprite BuildSprite(string name, int size, System.Func<int, int, float, Color> fn, float ppu)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            float c = (size - 1) * 0.5f;
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    px[y * size + x] = fn(x, y, c);
            tex.SetPixels(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), ppu);
        }
    }
}

using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.LevelDesign;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Monsters
{
    /// <summary>
    /// Lazy-allocated 0-GC visual signifier coordinator for Phase 10 Elite Affixes (Molten/Splitter/Barrage/Gilded)
    /// and Fleeing Treasure Goblins. Creates ZERO child GameObjects for standard non-elite monsters.
    /// </summary>
    public sealed class MonsterEliteAffixVisual
    {
        private static Sprite _auraRingSprite;
        private static Sprite _crownSprite;
        private static Sprite _orbSprite;

        private Transform _rootTf;
        private GameObject _auraGo;
        private Transform _auraTf;
        private SpriteRenderer _auraSr;

        private GameObject _crownGo;
        private Transform _crownTf;
        private SpriteRenderer _crownSr;

        private readonly GameObject[] _orbitGos = new GameObject[3];
        private readonly Transform[] _orbitTfs = new Transform[3];
        private readonly SpriteRenderer[] _orbitSrs = new SpriteRenderer[3];

        private bool _isActive;
        private int _activeOrbitCount;
        private bool _hasCrown;
        private bool _isAegisShieldAura;
        private float _orbitRadius = 0.46f;
        private float _orbitSpeed = 2.6f;
        private Color _accentColor = Color.white;

        public bool IsActive => _isActive;
        public bool HasAuraVisible => _auraGo != null && _auraGo.activeSelf;
        public bool HasCrownVisible => _crownGo != null && _crownGo.activeSelf;
        public int ActiveOrbitCount => _activeOrbitCount;

        public static Color ResolveBaseTintColor(MonsterEntity entity)
        {
            if (entity == null) return Color.white;
            if (entity.BossVariant != BossVariantId.None)
            {
                ref readonly var v = ref BossEncounterCatalog.GetVariant(entity.BossVariant);
                return new Color(v.TintR, v.TintG, v.TintB, 1f);
            }
            if (entity.IsFleeingGoblin) return new Color(1.0f, 0.88f, 0.22f, 1f);
            return entity.Affix switch
            {
                EliteAffixType.Molten => new Color(1.0f, 0.52f, 0.28f, 1f),
                EliteAffixType.Splitter => new Color(0.55f, 1.0f, 0.45f, 1f),
                EliteAffixType.Barrage => new Color(0.85f, 0.45f, 1.0f, 1f),
                EliteAffixType.Gilded => new Color(1.0f, 0.92f, 0.35f, 1f),
                EliteAffixType.Aegis => new Color(0.46f, 0.92f, 1.0f, 1f),
                EliteAffixType.PhaseBlink => new Color(0.84f, 0.56f, 1.0f, 1f),
                _ => Color.white
            };
        }

        public void Initialize(Transform rootTf)
        {
            _rootTf = rootTf;
        }

        public void Hide()
        {
            _isActive = false;
            _activeOrbitCount = 0;
            _hasCrown = false;
            _isAegisShieldAura = false;
            SetActiveSafe(_auraGo, false);
            SetActiveSafe(_crownGo, false);
            for (int i = 0; i < _orbitGos.Length; i++) SetActiveSafe(_orbitGos[i], false);
        }

        public void OnBind(MonsterEntity entity)
        {
            if (entity == null || (!entity.IsFleeingGoblin && !entity.HasEliteAffix))
            {
                Hide();
                return;
            }

            EnsureSprites();
            EnsureAuraChild();
            _isActive = true;
            _activeOrbitCount = 0;
            _hasCrown = false;
            _isAegisShieldAura = entity.HasAffix(EliteAffixType.Aegis);

            if (entity.IsFleeingGoblin || entity.Affix == EliteAffixType.Gilded)
            {
                _accentColor = new Color(1.00f, 0.88f, 0.22f, 0.95f);
                _hasCrown = true;
            }
            else if (entity.Affix == EliteAffixType.Molten)
            {
                _accentColor = new Color(1.00f, 0.40f, 0.14f, 0.92f);
                _hasCrown = true;
            }
            else if (entity.Affix == EliteAffixType.Splitter)
            {
                _accentColor = new Color(0.32f, 0.96f, 0.45f, 0.92f);
                _activeOrbitCount = 2;
                _orbitRadius = 0.44f;
                _orbitSpeed = 2.5f;
            }
            else if (entity.Affix == EliteAffixType.Barrage)
            {
                _accentColor = new Color(0.76f, 0.36f, 1.00f, 0.94f);
                _activeOrbitCount = 3;
                _orbitRadius = 0.48f;
                _orbitSpeed = 3.2f;
            }
            else if (entity.Affix == EliteAffixType.Aegis)
            {
                _accentColor = new Color(0.28f, 0.92f, 1.00f, 0.96f);
                _hasCrown = true;
                _activeOrbitCount = 2;
                _orbitRadius = 0.50f;
                _orbitSpeed = 2.2f;
            }
            else if (entity.Affix == EliteAffixType.PhaseBlink)
            {
                _accentColor = new Color(0.84f, 0.34f, 1.00f, 0.95f);
                _hasCrown = true;
                _activeOrbitCount = 2;
                _orbitRadius = 0.46f;
                _orbitSpeed = 3.8f;
            }

            if (_auraSr != null)
            {
                _auraSr.color = new Color(_accentColor.r, _accentColor.g, _accentColor.b, 0.78f);
                SetActiveSafe(_auraGo, true);
            }

            if (_hasCrown)
            {
                EnsureCrownChild();
                _crownSr.color = _accentColor;
                SetActiveSafe(_crownGo, true);
            }
            else
            {
                SetActiveSafe(_crownGo, false);
            }

            if (_activeOrbitCount > 0)
            {
                EnsureOrbitChildren(_activeOrbitCount);
            }
            for (int i = 0; i < _orbitGos.Length; i++)
            {
                bool show = i < _activeOrbitCount;
                SetActiveSafe(_orbitGos[i], show);
                if (show && _orbitSrs[i] != null)
                {
                    _orbitSrs[i].color = _accentColor;
                }
            }
        }

        public void Tick(float dt, float animTime, MonsterEntity entity)
        {
            if (!_isActive || entity == null) return;

            float worldY = entity.Position.Y;
            if (_auraTf != null && _auraGo != null)
            {
                if (_isAegisShieldAura)
                {
                    bool hasShield = entity.HasActiveAegisShield;
                    SetActiveSafe(_auraGo, hasShield);
                    if (hasShield)
                    {
                        float ratio = entity.MaxAegisShield > 0.01f ? Mathf.Clamp01(entity.CurrentAegisShield / entity.MaxAegisShield) : 0f;
                        _auraTf.Rotate(0f, 0f, -75f * dt);
                        float scaleMul = Mathf.Lerp(0.95f, 1.30f, ratio);
                        _auraTf.localScale = new Vector3(scaleMul, scaleMul * 0.72f, 1f);
                        _auraSr.color = new Color(_accentColor.r, _accentColor.g, _accentColor.b, Mathf.Lerp(0.35f, 0.92f, ratio));
                    }
                }
                else if (_auraGo.activeSelf)
                {
                    _auraTf.Rotate(0f, 0f, -55f * dt);
                    float pulse = 1.0f + Mathf.Sin(animTime * 0.75f) * 0.06f;
                    _auraTf.localScale = new Vector3(1.18f * pulse, 0.72f * pulse, 1f);
                }
            }

            if (_hasCrown && _crownTf != null && _crownGo.activeSelf)
            {
                float bob = Mathf.Sin(animTime * 0.85f) * 0.05f;
                _crownTf.localPosition = new Vector3(0f, 0.56f + bob, 0f);
                SortingLayerHelper.ApplyActorYSort(_crownSr, worldY, 4);
            }

            if (_activeOrbitCount > 0)
            {
                float baseAngle = animTime * 0.35f * _orbitSpeed;
                float step = (Mathf.PI * 2f) / _activeOrbitCount;
                for (int i = 0; i < _activeOrbitCount; i++)
                {
                    var tf = _orbitTfs[i];
                    if (tf == null) continue;
                    float a = baseAngle + step * i;
                    tf.localPosition = new Vector3(Mathf.Cos(a) * _orbitRadius, Mathf.Sin(a) * (_orbitRadius * 0.62f) + 0.04f, 0f);
                    SortingLayerHelper.ApplyActorYSort(_orbitSrs[i], worldY, Mathf.Sin(a) < 0f ? 2 : -2);
                }
            }
        }

        private void EnsureAuraChild()
        {
            if (_auraGo != null || _rootTf == null) return;
            _auraGo = new GameObject("EliteAuraRing");
            _auraGo.transform.SetParent(_rootTf, false);
            _auraTf = _auraGo.transform;
            _auraTf.localPosition = new Vector3(0f, -0.32f, 0f);
            _auraTf.localScale = new Vector3(1.18f, 0.72f, 1f);
            _auraSr = _auraGo.AddComponent<SpriteRenderer>();
            _auraSr.sprite = _auraRingSprite;
            SortingLayerHelper.ApplyLayer(_auraSr, SortingLayerHelper.GroundDecalId, 3);
            _auraGo.SetActive(false);
        }

        private void EnsureCrownChild()
        {
            if (_crownGo != null || _rootTf == null) return;
            _crownGo = new GameObject("EliteCrown");
            _crownGo.transform.SetParent(_rootTf, false);
            _crownTf = _crownGo.transform;
            _crownTf.localPosition = new Vector3(0f, 0.56f, 0f);
            _crownTf.localScale = Vector3.one * 0.52f;
            _crownSr = _crownGo.AddComponent<SpriteRenderer>();
            _crownSr.sprite = _crownSprite;
            SortingLayerHelper.ApplyLayer(_crownSr, SortingLayerHelper.ActorsId, 4);
            _crownGo.SetActive(false);
        }

        private void EnsureOrbitChildren(int count)
        {
            if (_rootTf == null) return;
            for (int i = 0; i < count && i < _orbitGos.Length; i++)
            {
                if (_orbitGos[i] != null) continue;
                var go = new GameObject($"EliteOrbitOrb_{i}");
                go.transform.SetParent(_rootTf, false);
                go.transform.localScale = Vector3.one * 0.34f;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = _orbSprite;
                SortingLayerHelper.ApplyLayer(sr, SortingLayerHelper.ActorsId, 2);
                go.SetActive(false);
                _orbitGos[i] = go;
                _orbitTfs[i] = go.transform;
                _orbitSrs[i] = sr;
            }
        }

        private static void SetActiveSafe(GameObject go, bool active)
        {
            if (go != null && go.activeSelf != active) go.SetActive(active);
        }

        private static void EnsureSprites()
        {
            if (_auraRingSprite != null) return;

            _auraRingSprite = BuildSprite("EliteRuneAura", 32, 32, (x, y, cx, cy) =>
            {
                float dx = x - cx;
                float dy = y - cy;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                if (r >= 11.5f && r <= 14.5f)
                {
                    float ang = Mathf.Atan2(dy, dx);
                    bool notch = Mathf.Sin(ang * 8f) > -0.35f;
                    return notch ? Color.white : new Color(1f, 1f, 1f, 0.35f);
                }
                if (r >= 8.5f && r <= 9.8f) return new Color(1f, 1f, 1f, 0.45f);
                return Color.clear;
            }, 32f);

            _crownSprite = BuildSprite("EliteCrownIcon", 16, 12, (x, y, cx, cy) =>
            {
                bool baseBand = y >= 1 && y <= 4 && x >= 2 && x <= 13;
                bool leftTip = y >= 5 && y <= 9 && x >= 2 && x <= 4 && (y - 4 <= (5 - x) + 2);
                bool midTip = y >= 5 && y <= 10 && x >= 6 && x <= 9 && (Mathf.Abs(x - 7.5f) <= (10.5f - y) * 0.45f);
                bool rightTip = y >= 5 && y <= 9 && x >= 11 && x <= 13 && (y - 4 <= (x - 10) + 2);
                if (baseBand || leftTip || midTip || rightTip)
                {
                    bool outline = y == 1 || x == 2 || x == 13 || y == 10;
                    return outline ? new Color(0.28f, 0.16f, 0.04f, 1f) : Color.white;
                }
                return Color.clear;
            }, 18f);

            _orbSprite = BuildSprite("EliteOrbitOrb", 12, 12, (x, y, cx, cy) =>
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy));
                if (d > 5.2f) return Color.clear;
                if (d > 4.0f) return new Color(0.18f, 0.14f, 0.24f, 1f);
                return d < 2.2f ? Color.white : new Color(0.92f, 0.92f, 0.96f, 0.95f);
            }, 16f);
        }

        private static Sprite BuildSprite(string name, int w, int h, System.Func<int, int, float, float, Color> fn, float ppu)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            float cx = (w - 1) * 0.5f;
            float cy = (h - 1) * 0.5f;
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = fn(x, y, cx, cy);
            tex.SetPixels(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), ppu);
        }
    }
}

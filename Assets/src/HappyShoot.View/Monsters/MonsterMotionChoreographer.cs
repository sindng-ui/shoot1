using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Monsters
{
    /// <summary>
    /// Phase 7 Stage F zero-GC responsive monster & boss parts motion choreographer (Zero-Blur).
    /// Lazily allocates and reuses crisp FilterMode.Point pixel parts across pooled MonsterView binds:
    /// - Slime parabolic hops with grounded 2.5D shadow separation
    /// - Bat/Gargoyle/Wyvern/Wraith energetic flapping wings
    /// - Armed melee & boss danger eye-glint telegraph star
    /// - 4+ Major Bosses articulated shoulder/weapon/turret accents with <50% HP enrage roar pulse
    /// </summary>
    public sealed class MonsterMotionChoreographer
    {
        private static Sprite _wingSprite;
        private static Sprite _glintSprite;
        private static Sprite _bossPartSprite;

        /// <summary>
        /// Driven by MonsterSpawnerView when visible monster count exceeds crowd threshold (120+).
        /// Hides non-boss winged child renderers to eliminate interleaved Actor batch breaks during swarms.
        /// Defaults to false so normal play and unit tests run at full fidelity.
        /// </summary>
        public static bool IsCrowdLodActive { get; set; }

        private Transform _rootTf;
        private SpriteRenderer _bodySr;
        private GameObject _shadowGo;
        private Transform _shadowTf;
        private SpriteRenderer _shadowSr;
        private float _baseShadowAlpha = 0.42f;
        private bool _shadowModified;

        private GameObject _wingLeftGo, _wingRightGo;
        private Transform _wingLeftTf, _wingRightTf;
        private SpriteRenderer _wingLeftSr, _wingRightSr;
        private GameObject _glintGo;
        private Transform _glintTf;
        private SpriteRenderer _glintSr;
        private GameObject _bossPartLeftGo, _bossPartRightGo;
        private Transform _bossPartLeftTf, _bossPartRightTf;
        private SpriteRenderer _bossPartLeftSr, _bossPartRightSr;

        private MonsterMotionArchetype _archetype = MonsterMotionArchetype.Standard;
        private Vector3 _baseShadowLocalPos = new Vector3(0f, -0.32f, 0f);
        private Vector3 _baseShadowLocalScale = new Vector3(1.2f, 0.6f, 1f);
        private float _telegraphTimer;
        private float _telegraphDuration;
        private MonsterMotionSample _lastSample;

        public MonsterMotionArchetype Archetype => _archetype;
        public MonsterMotionSample LastSample => _lastSample;
        public bool AreWingsActive => _wingLeftGo != null && _wingLeftGo.activeSelf;
        public bool AreBossPartsActive => _bossPartLeftGo != null && _bossPartLeftGo.activeSelf;
        public bool IsDangerGlintVisible => _glintGo != null && _glintGo.activeSelf;

        public void Initialize(Transform rootTf, SpriteRenderer bodySr, GameObject shadowGo, SpriteRenderer shadowSr)
        {
            _rootTf = rootTf;
            _bodySr = bodySr;
            _shadowGo = shadowGo;
            _shadowTf = shadowGo != null ? shadowGo.transform : null;
            _shadowSr = shadowSr;
            if (_shadowSr != null) _baseShadowAlpha = _shadowSr.color.a;
            EnsureSprites();
        }

        public void OnBind(MonsterType type, GameObject shadowGo)
        {
            _archetype = MonsterStageFMotionMath.ClassifyArchetype(type);
            _telegraphTimer = 0f;
            _telegraphDuration = 0f;
            _lastSample = default;
            _shadowModified = false;

            if (shadowGo != null)
            {
                _shadowGo = shadowGo;
                _shadowTf = shadowGo.transform;
                _baseShadowLocalPos = _shadowTf.localPosition;
                _baseShadowLocalScale = _shadowTf.localScale;
                if (_shadowSr != null)
                {
                    Color sc = _shadowSr.color;
                    if (Mathf.Abs(sc.a - _baseShadowAlpha) > 0.001f)
                    {
                        sc.a = _baseShadowAlpha;
                        _shadowSr.color = sc;
                    }
                }
            }

            bool wantWings = _archetype == MonsterMotionArchetype.WingedFlap
                && CharacterMotionRuntime.ActiveConfig.EnableMonsterPartMotion
                && !IsCrowdLodActive;
            bool wantBossParts = _archetype == MonsterMotionArchetype.BossOverlord && CharacterMotionRuntime.ActiveConfig.EnableMonsterPartMotion;

            if (wantWings) EnsureWings();
            if (wantBossParts) EnsureBossParts();

            SetActiveSafe(_wingLeftGo, wantWings);
            SetActiveSafe(_wingRightGo, wantWings);
            SetActiveSafe(_bossPartLeftGo, wantBossParts);
            SetActiveSafe(_bossPartRightGo, wantBossParts);
            SetActiveSafe(_glintGo, false);

            if (wantWings)
            {
                Color wingCol = ResolveWingColor(type);
                _wingLeftSr.color = wingCol;
                _wingRightSr.color = wingCol;
            }
            if (wantBossParts)
            {
                Color bossCol = ResolveBossPartColor(type);
                _bossPartLeftSr.color = bossCol;
                _bossPartRightSr.color = bossCol;
            }
        }

        public void TriggerAttackTelegraph(float duration = 0.28f)
        {
            _telegraphDuration = Mathf.Max(0.10f, duration);
            _telegraphTimer = _telegraphDuration;
        }

        public void UpdateMotion(
            MonsterEntity entity,
            float dt,
            float animTimer,
            bool locallyFrozen,
            bool isHurtJolt,
            float baseScale,
            out float jumpOffsetY,
            out float addSquashX,
            out float addSquashY,
            out float addTiltZ)
        {
            jumpOffsetY = 0f;
            addSquashX = 0f;
            addSquashY = 0f;
            addTiltZ = 0f;

            var cfg = CharacterMotionRuntime.ActiveConfig;
            if (!cfg.EnableMonsterPartMotion || entity == null)
            {
                SetActiveSafe(_wingLeftGo, false);
                SetActiveSafe(_wingRightGo, false);
                SetActiveSafe(_bossPartLeftGo, false);
                SetActiveSafe(_bossPartRightGo, false);
                SetActiveSafe(_glintGo, false);
                RestoreBaseShadowIfModified();
                return;
            }

            if (_telegraphTimer > 0f && !locallyFrozen)
            {
                _telegraphTimer = Mathf.Max(0f, _telegraphTimer - dt);
            }

            float hpRatio = entity.MaxHealth > 0f ? (entity.CurrentHealth / entity.MaxHealth) : 1f;
            bool telegraphing = _telegraphTimer > 0f || entity.IsPrimingExplosion;
            float teleProg = _telegraphDuration > 0.001f ? 1f - (_telegraphTimer / _telegraphDuration) : (entity.IsPrimingExplosion ? 1f - Mathf.Clamp01(entity.ExplosionCountdown / 1.5f) : 0f);

            var sample = MonsterStageFMotionMath.EvaluateMotion(entity.Type, animTimer, hpRatio, telegraphing, teleProg);
            _lastSample = sample;

            if (!isHurtJolt)
            {
                jumpOffsetY = sample.JumpHeight;
                addSquashX = sample.SquashX;
                addSquashY = sample.SquashY;
                addTiltZ = sample.TiltZ;
            }

            // Grounded 2.5D shadow separation only when Slimes hop or Winged enemies hover (0-cost for grounded mobs!)
            if (jumpOffsetY > 0.001f)
            {
                UpdateGroundedShadow(jumpOffsetY, baseScale);
            }
            else if (_shadowModified)
            {
                RestoreBaseShadowIfModified();
            }

            float worldY = entity.Position.Y;
            if (_archetype == MonsterMotionArchetype.WingedFlap)
            {
                if (IsCrowdLodActive)
                {
                    SetActiveSafe(_wingLeftGo, false);
                    SetActiveSafe(_wingRightGo, false);
                }
                else
                {
                    EnsureWings();
                    SetActiveSafe(_wingLeftGo, true);
                    SetActiveSafe(_wingRightGo, true);
                    float angle = sample.WingAngleDeg;
                    _wingLeftTf.localRotation = Quaternion.Euler(0f, 0f, angle);
                    _wingRightTf.localRotation = Quaternion.Euler(0f, 0f, -angle);
                    SortingLayerHelper.ApplyActorYSort(_wingLeftSr, worldY, -1);
                    SortingLayerHelper.ApplyActorYSort(_wingRightSr, worldY, -1);
                }
            }
            else if (_archetype == MonsterMotionArchetype.BossOverlord)
            {
                EnsureBossParts();
                SetActiveSafe(_bossPartLeftGo, true);
                SetActiveSafe(_bossPartRightGo, true);
                float lift = 0.04f + (sample.BossEnragePulse * 0.08f);
                float swing = sample.WeaponWindupDeg;
                float pulseScale = 1.0f + (sample.BossEnragePulse * 0.16f);
                _bossPartLeftTf.localPosition = new Vector3(-0.34f, lift, 0f);
                _bossPartLeftTf.localRotation = Quaternion.Euler(0f, 0f, swing);
                _bossPartLeftTf.localScale = Vector3.one * pulseScale;

                _bossPartRightTf.localPosition = new Vector3(0.34f, lift, 0f);
                _bossPartRightTf.localRotation = Quaternion.Euler(0f, 0f, -swing);
                _bossPartRightTf.localScale = Vector3.one * pulseScale;

                SortingLayerHelper.ApplyActorYSort(_bossPartLeftSr, worldY, 1);
                SortingLayerHelper.ApplyActorYSort(_bossPartRightSr, worldY, 1);
            }

            // Danger Eye Glint Star on telegraphs / explosive priming / boss <50% HP enrage
            bool showGlint = cfg.EnableMonsterDangerGlint && sample.DangerGlintActive;
            if (showGlint)
            {
                EnsureDangerGlint();
                SetActiveSafe(_glintGo, true);
                float glintPulse = 0.72f + Mathf.Abs(Mathf.Sin(animTimer * 3.8f)) * 0.55f;
                float facingSign = (_bodySr != null && _bodySr.flipX) ? -1f : 1f;
                _glintTf.localPosition = new Vector3(facingSign * 0.08f, 0.16f, 0f);
                _glintTf.localScale = Vector3.one * glintPulse;
                _glintSr.color = sample.BossEnragePulse > 0.01f
                    ? new Color(1.00f, 0.32f, 0.22f, 0.96f)
                    : new Color(1.00f, 0.88f, 0.26f, 0.96f);
                SortingLayerHelper.ApplyActorYSort(_glintSr, worldY, 3);
            }
            else
            {
                SetActiveSafe(_glintGo, false);
            }
        }

        private void RestoreBaseShadowIfModified()
        {
            if (!_shadowModified || _shadowTf == null) return;
            _shadowModified = false;
            _shadowTf.localPosition = _baseShadowLocalPos;
            _shadowTf.localScale = _baseShadowLocalScale;
            if (_shadowSr != null)
            {
                Color c = _shadowSr.color;
                c.a = _baseShadowAlpha;
                _shadowSr.color = c;
            }
        }

        private void UpdateGroundedShadow(float jumpHeight, float baseScale)
        {
            if (_shadowTf == null) return;
            _shadowModified = true;
            float invScale = baseScale > 0.1f ? (1f / baseScale) : 1f;
            _shadowTf.localPosition = new Vector3(
                _baseShadowLocalPos.x,
                _baseShadowLocalPos.y - (jumpHeight * invScale),
                0f);

            MonsterStageFMotionMath.ComputeMonsterShadowScale(
                _baseShadowLocalScale.x,
                _baseShadowLocalScale.y,
                jumpHeight,
                out float sx,
                out float sy,
                out float alpha);
            _shadowTf.localScale = new Vector3(sx, sy, 1f);
            if (_shadowSr != null)
            {
                Color c = _shadowSr.color;
                c.a = alpha;
                _shadowSr.color = c;
            }
        }

        private void EnsureWings()
        {
            if (_wingLeftGo != null || _rootTf == null) return;
            _wingLeftGo = CreateChild("MonsterWingLeft", _wingSprite, out _wingLeftSr);
            _wingRightGo = CreateChild("MonsterWingRight", _wingSprite, out _wingRightSr);
            _wingLeftTf = _wingLeftGo.transform;
            _wingRightTf = _wingRightGo.transform;
            _wingLeftTf.localPosition = new Vector3(-0.24f, 0.06f, 0f);
            _wingRightTf.localPosition = new Vector3(0.24f, 0.06f, 0f);
            _wingRightSr.flipX = true;
        }

        private void EnsureBossParts()
        {
            if (_bossPartLeftGo != null || _rootTf == null) return;
            _bossPartLeftGo = CreateChild("BossArticulatedLeft", _bossPartSprite, out _bossPartLeftSr);
            _bossPartRightGo = CreateChild("BossArticulatedRight", _bossPartSprite, out _bossPartRightSr);
            _bossPartLeftTf = _bossPartLeftGo.transform;
            _bossPartRightTf = _bossPartRightGo.transform;
            _bossPartRightSr.flipX = true;
        }

        private void EnsureDangerGlint()
        {
            if (_glintGo != null || _rootTf == null) return;
            _glintGo = CreateChild("MonsterDangerGlint", _glintSprite, out _glintSr);
            _glintTf = _glintGo.transform;
        }

        private GameObject CreateChild(string name, Sprite sprite, out SpriteRenderer sr)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_rootTf, false);
            sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            HitFlashMaterialHelper.ApplyHitFlashMaterial(sr);
            go.SetActive(false);
            return go;
        }

        private static void SetActiveSafe(GameObject go, bool active)
        {
            if (go != null && go.activeSelf != active) go.SetActive(active);
        }

        private static Color ResolveWingColor(MonsterType type) => type switch
        {
            MonsterType.CinderWyvern => new Color(0.95f, 0.36f, 0.18f, 0.92f),
            MonsterType.PursuitGargoyle => new Color(0.56f, 0.48f, 0.72f, 0.90f),
            MonsterType.Wraith => new Color(0.46f, 0.88f, 1.00f, 0.78f),
            _ => new Color(0.42f, 0.26f, 0.56f, 0.92f)
        };

        private static Color ResolveBossPartColor(MonsterType type) => type switch
        {
            MonsterType.Boss3 => new Color(0.68f, 0.38f, 1.00f, 0.92f),
            MonsterType.BossDreadJuggernaut or MonsterType.BossBerserkBalthazar => new Color(1.00f, 0.48f, 0.20f, 0.94f),
            MonsterType.BossIgnisLord => new Color(1.00f, 0.62f, 0.16f, 0.95f),
            MonsterType.BossOblivionEmperor => new Color(0.84f, 0.38f, 1.00f, 0.95f),
            _ => new Color(0.96f, 0.78f, 0.28f, 0.92f)
        };

        private static void EnsureSprites()
        {
            if (_wingSprite != null) return;
            _wingSprite = BuildSprite("MonsterWingPixel", 12, 8, (x, y) =>
            {
                bool wingShape = x >= 1 && x <= 10 && y >= 1 && y <= 6 && (y >= (10 - x) / 3);
                if (!wingShape) return Color.clear;
                bool edge = x == 1 || x == 10 || y == 6;
                return edge ? new Color(0.18f, 0.14f, 0.22f, 1f) : Color.white;
            }, new Vector2(0.85f, 0.5f), 28f);

            _glintSprite = BuildSprite("MonsterDangerGlintPixel", 10, 10, (x, y) =>
            {
                int dx = Mathf.Abs(x - 4);
                int dy = Mathf.Abs(y - 4);
                if ((dx == 0 && dy <= 4) || (dy == 0 && dx <= 4)) return Color.white;
                if (dx <= 1 && dy <= 1) return Color.white;
                return Color.clear;
            }, new Vector2(0.5f, 0.5f), 28f);

            _bossPartSprite = BuildSprite("BossArticulatedPartPixel", 12, 12, (x, y) =>
            {
                float d = Mathf.Abs(x - 5.5f) * 1.1f + Mathf.Abs(y - 5.5f) * 0.9f;
                if (d > 4.6f) return Color.clear;
                return d > 3.5f ? new Color(0.16f, 0.12f, 0.20f, 1f) : Color.white;
            }, new Vector2(0.5f, 0.5f), 28f);
        }

        private static Sprite BuildSprite(string name, int w, int h, System.Func<int, int, Color> fn, Vector2 pivot, float ppu)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = fn(x, y);
            tex.SetPixels(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), pivot, ppu);
        }
    }
}

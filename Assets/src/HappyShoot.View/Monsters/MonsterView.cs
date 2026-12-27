using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.View.Effects;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Monsters
{
    /// <summary>
    /// Unity MonoBehaviour representing a single monster in the scene.
    /// Features directional hit reaction, unscaled local hit-stop jitter, 2-stage crit flash,
    /// poise-break / shield-guard feedback, and delegates sprite/jelly presets to MonsterVisualPresetHelper.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class MonsterView : MonoBehaviour
    {
        [Header("Visual Feedback")]
        [SerializeField] private Color _flashColor = new Color(2.0f, 2.0f, 2.0f, 1.0f);
        [SerializeField] private float _flashDuration = 0.075f;

        private static readonly Color CritGoldColor = new Color(1.0f, 0.90f, 0.25f, 1f);
        private static readonly Color ShieldBlockColor = new Color(0.65f, 0.90f, 1.0f, 1f);
        private static readonly Color PoiseBreakColor = new Color(1.0f, 0.98f, 0.72f, 1f);

        private MonsterEntity _entity;
        private SpriteRenderer _spriteRenderer;
        private Transform _transform;
        private Color _originalColor;

        private float _flashTimer;
        private float _flashTotalDuration;
        private float _hurtJoltTimer;
        private float _hurtJoltDuration;
        private float _localFreezeTimer;
        private Vector2 _hitDir = Vector2.right;
        private bool _isCritHit;
        private bool _isBlockedHit;
        private bool _isPoiseBreakHit;
        private bool _twoStageCritFlash;
        private bool _critStage2Applied;
        private Color _lastAppliedColor = Color.white;
        private HitFlashPreset _activeFlashPreset = HitFlashPreset.None;
        private bool _lastFlipX;
        private float _lastTiltZ = float.NaN;
        private float _lastScaleX = float.NaN;
        private float _lastScaleY = float.NaN;

        private GameObject _shadowGo;
        private SpriteRenderer _shadowSr;
        private readonly MonsterMotionChoreographer _motionChoreo = new MonsterMotionChoreographer();
        private readonly MonsterEliteAffixVisual _eliteAffixVisual = new MonsterEliteAffixVisual();
        private readonly MonsterRangedTelegraphVisual _rangedTelegraphVisual = new MonsterRangedTelegraphVisual();

        private float _animTimer;
        private float _baseScale = 1.4f;
        private float _lastX;
        private bool _bombTelegraphSpawned;

        public MonsterEntity Entity => _entity;
        public MonsterMotionChoreographer MotionChoreographer => _motionChoreo;
        public MonsterEliteAffixVisual EliteAffixVisual => _eliteAffixVisual;
        public bool IsRangedTelegraphVisible => _rangedTelegraphVisual.IsVisible;
        public Color BaseOriginalColor => _originalColor;
        public void TriggerAttackTelegraph(float duration = 0.28f) => _motionChoreo.TriggerAttackTelegraph(duration);

        private void Awake()
        {
            _transform = transform;
            _spriteRenderer = GetComponent<SpriteRenderer>();
            _spriteRenderer.sprite = SpriteHelper.GetOrCreateSlimeSprite();
            _spriteRenderer.color = Color.white;
            HitFlashMaterialHelper.ApplyHitFlashMaterial(_spriteRenderer);
            SortingLayerHelper.ApplyActorYSort(_spriteRenderer, _transform.position.y, 0);
            _originalColor = Color.white;
            _transform.localScale = Vector3.one * 1.4f;
            _animTimer = Random.Range(0f, 10f);

            _shadowGo = new GameObject("BlobShadow");
            _shadowGo.transform.SetParent(_transform, false);
            _shadowGo.transform.localPosition = new Vector3(0f, -0.32f, 0f);
            _shadowGo.transform.localScale = new Vector3(1.2f, 0.6f, 1f);

            _shadowSr = _shadowGo.AddComponent<SpriteRenderer>();
            _shadowSr.sprite = SpriteHelper.GetOrCreateBlobShadowSprite();
            SortingLayerHelper.ApplyLayer(_shadowSr, SortingLayerHelper.GroundDecalId, 0);
            _motionChoreo.Initialize(_transform, _spriteRenderer, _shadowGo, _shadowSr);
            _eliteAffixVisual.Initialize(_transform);
            _rangedTelegraphVisual.Initialize(_transform);
        }

        public void Bind(MonsterEntity entity)
        {
            _entity = entity;
            _transform.position = new Vector3(entity.Position.X, entity.Position.Y, 0f);
            _hurtJoltTimer = 0f;
            _hurtJoltDuration = 0f;
            _flashTimer = 0f;
            _flashTotalDuration = 0f;
            _localFreezeTimer = 0f;
            _isCritHit = false;
            _isBlockedHit = false;
            _isPoiseBreakHit = false;
            _twoStageCritFlash = false;
            _critStage2Applied = false;
            _bombTelegraphSpawned = false;
            _lastX = entity.Position.X;
            _lastFlipX = false;
            _lastTiltZ = 0f;

            if (_spriteRenderer != null)
            {
                _spriteRenderer.flipX = false;
                _activeFlashPreset = HitFlashPreset.None;
                HitFlashMaterialHelper.ClearPresetFlash(_spriteRenderer);
                SortingLayerHelper.ApplyActorYSort(_spriteRenderer, entity.Position.Y, 0);
                _baseScale = MonsterVisualPresetHelper.ApplyMonsterSpriteAndShadow(entity.Type, _spriteRenderer, _shadowGo);
                if (entity.EliteVisualScaleMultiplier > 1.01f)
                {
                    _baseScale *= entity.EliteVisualScaleMultiplier;
                }
                if (entity.IsFleeingGoblin)
                {
                    _spriteRenderer.color = new Color(1.0f, 0.88f, 0.22f, 1f);
                }
                else if (entity.Affix == Domain.LevelDesign.EliteAffixType.Molten)
                {
                    _spriteRenderer.color = new Color(1.0f, 0.52f, 0.28f, 1f);
                }
                else if (entity.Affix == Domain.LevelDesign.EliteAffixType.Splitter)
                {
                    _spriteRenderer.color = new Color(0.55f, 1.0f, 0.45f, 1f);
                }
                else if (entity.Affix == Domain.LevelDesign.EliteAffixType.Barrage)
                {
                    _spriteRenderer.color = new Color(0.85f, 0.45f, 1.0f, 1f);
                }
                else if (entity.Affix == Domain.LevelDesign.EliteAffixType.Gilded)
                {
                    _spriteRenderer.color = new Color(1.0f, 0.92f, 0.35f, 1f);
                }
                _originalColor = _spriteRenderer.color;
                _lastAppliedColor = _originalColor;
                _motionChoreo.OnBind(entity.Type, _shadowGo);
                _eliteAffixVisual.OnBind(entity);
                _rangedTelegraphVisual.OnBind(entity);
            }

            _lastScaleX = _baseScale;
            _lastScaleY = _baseScale;
            _transform.localScale = Vector3.one * _baseScale;
            _transform.localRotation = Quaternion.identity;
            gameObject.SetActive(true);
        }

        /// <summary>
        /// Overrides the monster visual with a dedicated prop sprite (e.g. straw scarecrow training dummy in Hub Sanctuary).
        /// Automatically reset on the next Bind() call when recycled for battle.
        /// </summary>
        public void SetCustomSpriteOverride(Sprite customSprite, float customBaseScale = 1.0f)
        {
            if (customSprite == null || _spriteRenderer == null) return;
            _spriteRenderer.sprite = customSprite;
            _spriteRenderer.color = Color.white;
            _originalColor = Color.white;
            _lastAppliedColor = Color.white;
            _eliteAffixVisual.Hide();
            _rangedTelegraphVisual.Hide();
            _baseScale = customBaseScale;
            _transform.localScale = Vector3.one * _baseScale;
            if (_shadowGo != null) _shadowGo.transform.localScale = new Vector3(0.95f, 0.45f, 1f);
        }

        public void UpdateView()
        {
            var cfg = Config.SkillConfigRepository.Instance?.GetConfig()?.Monsters;
            float visualScale = (cfg != null && _entity != null) ? cfg.GetVisualScale(_entity.Type) : 1.0f;
            UpdateView(isVisibleOnScreen: true, Time.deltaTime, Time.unscaledDeltaTime, visualScale);
        }

        public void UpdateView(bool isVisibleOnScreen, float dt, float udt, float visualScale)
        {
            UpdateView(isVisibleOnScreen, dt, udt, visualScale, simplifyAnim: false);
        }

        public void UpdateView(bool isVisibleOnScreen, float dt, float udt, float visualScale, bool simplifyAnim)
        {
            if (_entity == null || !_entity.IsActive || _entity.IsDead)
            {
                _rangedTelegraphVisual.Hide();
                gameObject.SetActive(false);
                return;
            }

            if (!isVisibleOnScreen)
            {
                _rangedTelegraphVisual.Hide();
                _transform.position = new Vector3(_entity.Position.X, _entity.Position.Y, 0f);
                _lastX = _entity.Position.X;
                if (_localFreezeTimer > 0f) _localFreezeTimer = Mathf.Max(0f, _localFreezeTimer - udt);
                if (_hurtJoltTimer > 0f) _hurtJoltTimer = Mathf.Max(0f, _hurtJoltTimer - udt);
                if (_flashTimer > 0f)
                {
                    _flashTimer -= udt;
                    if (_flashTimer <= 0f)
                    {
                        _twoStageCritFlash = false;
                        _critStage2Applied = false;
                        SetFlashPreset(HitFlashPreset.None);
                    }
                }
                return;
            }

            Vector3 basePos = new Vector3(_entity.Position.X, _entity.Position.Y, 0f);
            bool locallyFrozen = _localFreezeTimer > 0f;
            bool isMotionFrozen = locallyFrozen || _entity.IsFrozen;
            if (locallyFrozen)
            {
                _localFreezeTimer -= udt;
                Vector2 perp = new Vector2(-_hitDir.y, _hitDir.x);
                float jitterSign = ((Time.frameCount & 1) == 0) ? 1f : -1f;
                float jitterAmp = _isPoiseBreakHit ? 0.07f : (_isCritHit ? 0.055f : 0.042f);
                basePos.x += perp.x * jitterSign * jitterAmp;
                basePos.y += perp.y * jitterSign * jitterAmp;
            }
            else if (!isMotionFrozen)
            {
                _animTimer += dt * 8f;
            }

            float deltaX = _entity.Position.X - _lastX;
            _lastX = _entity.Position.X;
            bool origRight = MonsterVisualPresetHelper.IsOriginalArtFacingRight(_entity.Type);

            if (deltaX > 0.005f)
            {
                SetFlipXIfChanged(!origRight);
            }
            else if (deltaX < -0.005f)
            {
                SetFlipXIfChanged(origRight);
            }

            // Crowd LOD alternate-frame fast path: keeps 60/120Hz smooth position + Y-sort + hit-flash
            // while halving trig/jelly/transform-scale/rotation writes when 120+ visible mobs swarm the screen.
            if (simplifyAnim && !locallyFrozen && _hurtJoltTimer <= 0f && !_entity.IsPrimingExplosion)
            {
                basePos.y += _motionChoreo.LastSample.JumpHeight;
                _transform.position = basePos;
                SortingLayerHelper.ApplyActorYSort(_spriteRenderer, _entity.Position.Y, 0);
                UpdateHitFlash(udt);
                return;
            }

            float jumpOffsetY = 0f;
            _motionChoreo.UpdateMotion(
                _entity, dt, _animTimer, isMotionFrozen, _hurtJoltTimer > 0f, _baseScale,
                out jumpOffsetY, out float partSqX, out float partSqY, out float partTiltZ);

            basePos.y += jumpOffsetY;
            _transform.position = basePos;
            SortingLayerHelper.ApplyActorYSort(_spriteRenderer, _entity.Position.Y, 0);

            float squashX, squashY, tiltZ;
            if (_hurtJoltTimer > 0f)
            {
                _hurtJoltTimer -= udt;
                float joltRatio = _hurtJoltDuration > 0.001f ? Mathf.Clamp01(_hurtJoltTimer / _hurtJoltDuration) : 0f;
                float leanSign = _hitDir.x >= 0f ? -1f : 1f;

                if (_isPoiseBreakHit)
                {
                    squashX = 0.52f * joltRatio;
                    squashY = -0.38f * joltRatio;
                    tiltZ = leanSign * 22f * joltRatio;
                }
                else if (_isCritHit)
                {
                    squashX = 0.44f * joltRatio;
                    squashY = -0.32f * joltRatio;
                    tiltZ = leanSign * 17f * joltRatio;
                }
                else if (_isBlockedHit)
                {
                    squashX = 0.14f * joltRatio;
                    squashY = -0.10f * joltRatio;
                    tiltZ = leanSign * 5f * joltRatio;
                }
                else
                {
                    squashX = 0.28f * joltRatio;
                    squashY = -0.22f * joltRatio;
                    tiltZ = leanSign * 12f * joltRatio;
                }
            }
            else
            {
                _isCritHit = false;
                _isBlockedHit = false;
                _isPoiseBreakHit = false;
                MonsterVisualPresetHelper.EvaluateIdleJellyMotion(_entity.Type, _animTimer, out squashX, out squashY, out tiltZ);
                squashX += partSqX * 0.55f;
                squashY += partSqY * 0.55f;
                tiltZ += partTiltZ * 0.55f;
            }

            if (_entity.IsPrimingExplosion)
            {
                if (!_bombTelegraphSpawned)
                {
                    _bombTelegraphSpawned = true;
                    float dur = Mathf.Max(0.25f, _entity.ExplosionCountdown);
                    AttackTelegraphManagerView.Instance?.SpawnCircleTelegraph(
                        new Vector2(_entity.Position.X, _entity.Position.Y), 2.5f, dur, new Color(1f, 0.22f, 0.12f, 0.85f));
                }
                float primeProgress = 1.0f - Mathf.Clamp01(_entity.ExplosionCountdown / 1.5f);
                float pulseSpeed = 12f + primeProgress * 16f;
                float ping = Mathf.PingPong(_animTimer * pulseSpeed, 1f);
                if (_spriteRenderer != null)
                {
                    ApplyColorIfChanged(Color.Lerp(new Color(1f, 0.2f, 0.2f, 1f), Color.white, ping));
                    SetFlashPreset(ping > 0.5f ? HitFlashPreset.White : HitFlashPreset.None);
                }
                squashX += primeProgress * 0.35f;
                squashY += primeProgress * 0.35f;
            }

            float finalScale = _baseScale * visualScale;
            float targetSx = finalScale * (1f + squashX);
            float targetSy = finalScale * (1f + squashY);
            if (Mathf.Abs(_lastScaleX - targetSx) > 0.002f || Mathf.Abs(_lastScaleY - targetSy) > 0.002f)
            {
                _lastScaleX = targetSx;
                _lastScaleY = targetSy;
                _transform.localScale = new Vector3(targetSx, targetSy, 1f);
            }
            if (Mathf.Abs(_lastTiltZ - tiltZ) > 0.25f)
            {
                _lastTiltZ = tiltZ;
                _transform.localRotation = Quaternion.Euler(0f, 0f, tiltZ);
            }

            if (_eliteAffixVisual.IsActive)
            {
                _eliteAffixVisual.Tick(dt, _animTimer, _entity);
            }
            if (_entity.IsRanged || _rangedTelegraphVisual.IsVisible)
            {
                _rangedTelegraphVisual.Tick(_entity, _animTimer);
            }
            UpdateHitFlash(udt);
        }

        private void SetFlipXIfChanged(bool flipX)
        {
            if (_spriteRenderer == null || _lastFlipX == flipX) return;
            _lastFlipX = flipX;
            _spriteRenderer.flipX = flipX;
        }

        private void SetFlashPreset(HitFlashPreset preset)
        {
            if (_spriteRenderer == null || _activeFlashPreset == preset) return;
            _activeFlashPreset = preset;
            HitFlashMaterialHelper.ApplyPresetFlash(_spriteRenderer, preset);
        }

        private void ApplyColorIfChanged(Color target)
        {
            if (_spriteRenderer == null || _lastAppliedColor == target) return;
            _lastAppliedColor = target;
            _spriteRenderer.color = target;
        }

        private void UpdateHitFlash(float udt)
        {
            if (_spriteRenderer == null) return;

            if (_flashTimer > 0f)
            {
                _flashTimer -= udt;
                if (_twoStageCritFlash && !_critStage2Applied && _flashTimer > 0f)
                {
                    float elapsed = _flashTotalDuration - _flashTimer;
                    if (elapsed > 0.045f)
                    {
                        _critStage2Applied = true;
                        ApplyColorIfChanged(CritGoldColor);
                        SetFlashPreset(HitFlashPreset.CritGold);
                    }
                }

                if (_flashTimer <= 0f && !_entity.IsPrimingExplosion)
                {
                    _twoStageCritFlash = false;
                    _critStage2Applied = false;
                    SetFlashPreset(HitFlashPreset.None);
                    ApplyColorIfChanged(MonsterVisualPresetHelper.ResolveStatusTint(_entity, _originalColor));
                }
            }
            else if (!_entity.IsPrimingExplosion)
            {
                ApplyColorIfChanged(MonsterVisualPresetHelper.ResolveStatusTint(_entity, _originalColor));
            }
        }

        public void OnHitFeedback(bool isCritical = false)
        {
            var evt = new MonsterDamagedEvent(
                _entity != null ? _entity.Id : 0, 1f, 1f, 1f,
                _entity != null ? _entity.Position : default,
                isCritical: isCritical);
            OnHitFeedback(evt);
        }

        public void OnHitFeedback(MonsterDamagedEvent evt)
        {
            if (_spriteRenderer == null) return;

            // Keep DoT ticks visually clean so direct strikes pop crisply
            if (evt.DamageType == DamageType.BurnDot || evt.DamageType == DamageType.ShockDot)
            {
                return;
            }

            var juice = GameJuiceRuntime.ActiveConfig;
            Vector2 dir = new Vector2(evt.HitDirection.X, evt.HitDirection.Y);
            _hitDir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.right;

            _isCritHit = evt.IsCritical;
            _isBlockedHit = evt.WasBlockedByShield;
            _isPoiseBreakHit = evt.IsPoiseBreak;
            _twoStageCritFlash = false;
            _critStage2Applied = false;

            if (juice.EnableLocalHitStop && !evt.WasBlockedByShield)
            {
                float baseFreeze = evt.IsPoiseBreak ? 0.075f : (evt.IsCritical ? 0.055f : 0.040f);
                _localFreezeTimer = baseFreeze * Mathf.Clamp(juice.HitStopScale, 0.3f, 2.0f);
            }

            if (juice.EnableHitReaction)
            {
                _hurtJoltDuration = evt.IsPoiseBreak ? 0.18f : (evt.IsCritical ? 0.14f : (evt.WasBlockedByShield ? 0.055f : 0.085f));
                _hurtJoltTimer = _hurtJoltDuration;
            }

            if (!juice.EnableHitFlash) return;

            float baseFlashDur = Mathf.Clamp(juice.HitFlashDuration > 0.01f ? juice.HitFlashDuration : _flashDuration, 0.03f, 0.25f);
            if (evt.WasBlockedByShield)
            {
                ApplyColorIfChanged(ShieldBlockColor);
                SetFlashPreset(HitFlashPreset.ShieldBlock);
                _flashTotalDuration = 0.06f;
                _flashTimer = _flashTotalDuration;
            }
            else if (evt.IsPoiseBreak)
            {
                ApplyColorIfChanged(PoiseBreakColor);
                SetFlashPreset(HitFlashPreset.PoiseBreak);
                _flashTotalDuration = Mathf.Max(0.15f, baseFlashDur * 1.8f);
                _flashTimer = _flashTotalDuration;
            }
            else if (evt.IsCritical)
            {
                // Stage 1: pure white impact flash -> Stage 2: bright crit gold
                _twoStageCritFlash = true;
                ApplyColorIfChanged(Color.white);
                SetFlashPreset(HitFlashPreset.White);
                _flashTotalDuration = Mathf.Max(0.13f, baseFlashDur * 1.7f);
                _flashTimer = _flashTotalDuration;
            }
            else
            {
                ApplyColorIfChanged(Color.white);
                SetFlashPreset(HitFlashPreset.White);
                _flashTotalDuration = baseFlashDur;
                _flashTimer = _flashTotalDuration;
            }
        }
    }
}

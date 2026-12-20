using UnityEngine;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Projectiles;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Cameras;
using HappyShoot.View.Config;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Player
{
    /// <summary>
    /// Unity MonoBehaviour View for Player characters.
    /// Intelligent hybrid aim/movement direction state machine, 9-dir high-res sprites,
    /// dynamic weapon poses & recoil animations. Strictly modular under 500 lines.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class PlayerView : MonoBehaviour
    {
        [Header("Character Configuration")]
        [SerializeField] private CharacterClassType _classType = CharacterClassType.Warrior;
        [SerializeField] private Color _flashDamageColor = Color.red;
        [SerializeField] private float _flashDuration = 0.1f;
        [SerializeField] private Monsters.MonsterSpawnerView _spawnerView;
        [SerializeField] private Projectiles.ProjectileManagerView _projectileManagerView;

        private PlayerEntity _entity;
        private EventBus _eventBus;
        private Color _originalColor = Color.white;
        private float _flashTimer;

        public PlayerEntity Entity => _entity;
        public SpriteRenderer BodyRenderer => _bodySr;
        public EventBus EventBus => _eventBus;
        public Vector2 CurrentMoveDirection { get; private set; } = Vector2.zero;
        public bool IsGameStarted { get; set; } = false;

        private GameObject _shadowGo, _bodyVisualGo, _weaponPivotGo, _weaponGo, _slashPivotGo, _slashVisualGo;
        private SpriteRenderer _bodySr, _shadowSr, _weaponSr, _slashVisualSr;

        private float _slashVisualTimer, _slashBaseAngle, _slashHalfArc = 75f;
        private const float SlashDuration = 0.18f;

        // Ranger bow recoil & snap
        private float _rangerRecoilTimer;
        private const float RangerRecoilDuration = 0.14f;
        private Vector2 _lastShootAimDir = Vector2.right;

        // Wizard raised staff casting pulse
        private float _wizardCastPulseTimer;
        private const float WizardCastPulseDuration = 0.18f;

        private Projectiles.OrbitingBladeView _orbitingBladeView;
        private int _cachedOrbitalLevel = -1;
        private float _cachedOrbitalArea = -1f;

        private Vector3 _lastPos;
        private float _walkBobTimer;
        private float _charScaleMultiplier = 1.0f;
        private HeroSpriteHelper.ViewDirection _currentViewDir = HeroSpriteHelper.ViewDirection.Front;

        public CharacterClassType ClassType => _classType;
        public Vector2 LastAimDirection => _entity != null ? new Vector2((float)_entity.AimDirection.X, (float)_entity.AimDirection.Y) : Vector2.right;

        public void SetExternalSystems(Monsters.MonsterSpawnerView spawnerView, Projectiles.ProjectileManagerView projectileManagerView)
        {
            _spawnerView = spawnerView;
            _projectileManagerView = projectileManagerView;
        }

        private void Awake()
        {
            _bodyVisualGo = CreateChild("BodyVisual", out _bodySr, 16);
            HitFlashMaterialHelper.ApplyHitFlashMaterial(_bodySr);
            SortingLayerHelper.ApplyActorYSort(_bodySr, transform.position.y, 0);
            _originalColor = _bodySr.color;
            _bodyVisualGo.transform.localScale = Vector3.one * 1.5f;

            _shadowGo = CreateChild("BlobShadow", out _shadowSr, 0);
            SortingLayerHelper.ApplyLayer(_shadowSr, SortingLayerHelper.GroundDecalId, 0);
            _shadowGo.transform.localPosition = new Vector3(0f, -0.36f, 0f);
            _shadowGo.transform.localScale = new Vector3(1.6f, 0.8f, 1f);
            _shadowSr.sprite = SpriteHelper.GetOrCreateBlobShadowSprite();

            _weaponPivotGo = new GameObject("WeaponPivot");
            _weaponPivotGo.transform.SetParent(transform, false);
            _weaponPivotGo.transform.localPosition = new Vector3(0.25f, -0.05f, 0f);
            _weaponGo = CreateChild("WeaponVisual", out _weaponSr, 17, _weaponPivotGo.transform);
            SortingLayerHelper.ApplyActorYSort(_weaponSr, transform.position.y, 1);
            _weaponGo.transform.localScale = Vector3.one * 1.3f;

            _slashPivotGo = new GameObject("SlashPivot");
            _slashPivotGo.transform.SetParent(transform, false);
            _slashVisualGo = CreateChild("SlashVisual", out _slashVisualSr, 15, _slashPivotGo.transform);
            SortingLayerHelper.ApplyLayer(_slashVisualSr, SortingLayerHelper.VfxProjectilesId, 15);
            _slashVisualSr.sprite = SpriteHelper.GetOrCreateSlashArcSprite();
            _slashPivotGo.SetActive(false);

            var orbitGo = new GameObject("OrbitingBladesVisual");
            orbitGo.transform.SetParent(transform, false);
            _orbitingBladeView = orbitGo.AddComponent<Projectiles.OrbitingBladeView>();
            _orbitingBladeView.Initialize(transform, bladeCount: 2, orbitRadius: 2.0f);
            orbitGo.SetActive(false);

            // 6. Domain Setup
            _eventBus = new EventBus();
            _entity = PlayerClassFactory.CreatePlayer(1, _classType, new Vector2D(transform.position.x, transform.position.y), _eventBus);
            ApplyClassVisuals();

            _eventBus.Subscribe<PlayerMovedEvent>(OnPlayerMoved);
            _eventBus.Subscribe<PlayerDamagedEvent>(OnPlayerDamaged);
            _eventBus.Subscribe<PlayerDiedEvent>(OnPlayerDied);
            _eventBus.Subscribe<PlayerSlashExecutedEvent>(OnPlayerSlashExecuted);
            _eventBus.Subscribe<BloodEaterExecutedEvent>(OnBloodEaterExecuted);
            _eventBus.Subscribe<PiercingArrowExecutedEvent>(OnRangerShoot);
            _eventBus.Subscribe<StormBowExecutedEvent>(e => TriggerRangerRecoil(new Vector2(e.TargetDirection.X, e.TargetDirection.Y)));
            _eventBus.Subscribe<WindGlaiveExecutedEvent>(e => TriggerRangerRecoil(new Vector2(e.TargetDirection.X, e.TargetDirection.Y)));
            _eventBus.Subscribe<PhantomGlaiveExecutedEvent>(e => TriggerRangerRecoil(new Vector2(e.TargetDirection.X, e.TargetDirection.Y)));
            _eventBus.Subscribe<StellarRainExecutedEvent>(_ => TriggerRangerRecoil(Vector2.down));
            _eventBus.Subscribe<ArrowRainExecutedEvent>(_ => TriggerRangerRecoil(Vector2.down));
            System.Action onCast = () => TriggerWizardCastPulse();
            _eventBus.Subscribe<FireballLaunchedEvent>(_ => onCast());
            _eventBus.Subscribe<MeteorStrikeLaunchedEvent>(_ => onCast());
            _eventBus.Subscribe<ChainLightningExecutedEvent>(_ => onCast());
            _eventBus.Subscribe<GigastormLightningExecutedEvent>(_ => onCast());
            _eventBus.Subscribe<FrostNovaExecutedEvent>(_ => onCast());
            _eventBus.Subscribe<BlizzardNovaExecutedEvent>(_ => onCast());
            _lastPos = transform.position;
        }

        public void SetClassType(CharacterClassType classType, string startSkillId = null)
        {
            _classType = classType;
            Vector2D currentPos = _entity != null ? _entity.Position : new Vector2D(transform.position.x, transform.position.y);
            _entity = PlayerClassFactory.CreatePlayer(1, _classType, currentPos, _eventBus, startSkillId);
            ResetVisualTimersAndRefresh();
            IsGameStarted = true;
        }

        /// <summary>
        /// Binds an existing persistent PlayerEntity from ExpeditionParty during real-time leader switching
        /// without destroying/recreating the entity or clearing EventBus subscriptions.
        /// </summary>
        public void BindPartyEntity(PlayerEntity entity, bool isGameStarted = true)
        {
            if (entity == null) return;
            _entity = entity;
            _classType = entity.ClassType;
            transform.position = new Vector3((float)entity.Position.X, (float)entity.Position.Y, transform.position.z);
            _lastPos = transform.position;
            ResetVisualTimersAndRefresh();
            IsGameStarted = isGameStarted;
        }

        private void ResetVisualTimersAndRefresh()
        {
            _slashVisualTimer = 0f;
            _rangerRecoilTimer = 0f;
            _wizardCastPulseTimer = 0f;
            _cachedOrbitalLevel = -1;
            _cachedOrbitalArea = -1f;
            if (_slashPivotGo != null) _slashPivotGo.SetActive(false);
            if (_weaponPivotGo != null) _weaponPivotGo.transform.rotation = Quaternion.identity;
            if (_bodySr != null) _bodySr.color = _originalColor;
            ApplyClassVisuals();
            UpdateOrbitalBladesVisual();
        }

        public void ApplyCharacterScale(float scaleMultiplier)
        {
            _charScaleMultiplier = Mathf.Max(0.5f, scaleMultiplier);
            if (_bodyVisualGo != null) _bodyVisualGo.transform.localScale = Vector3.one * (1.5f * _charScaleMultiplier);
            if (_weaponGo != null) _weaponGo.transform.localScale = Vector3.one * (1.3f * _charScaleMultiplier);
            if (_shadowGo != null) _shadowGo.transform.localScale = new Vector3(1.6f * _charScaleMultiplier, 0.8f * _charScaleMultiplier, 1f);
            if (_slashVisualGo != null) _slashVisualGo.transform.localScale = Vector3.one * (1.5f * _charScaleMultiplier);
        }

        public void RefreshCharacterScaleFromConfig()
        {
            var cfg = Config.SkillConfigRepository.Instance.GetConfig()?.CharacterScale;
            if (cfg == null) return;
            float mul = (_classType == CharacterClassType.Warrior) ? cfg.WarriorScale : ((_classType == CharacterClassType.Ranger) ? cfg.RangerScale : cfg.WizardScale);
            ApplyCharacterScale(mul);
        }

        private void ApplyClassVisuals()
        {
            if (_bodySr != null) _bodySr.sprite = HeroSpriteHelper.GetHeroSprite(_classType, _currentViewDir, 32);
            if (_weaponSr != null) _weaponSr.sprite = HeroSpriteHelper.GetWeaponSprite(_classType, 32);
            RefreshCharacterScaleFromConfig();
        }

        private void Update()
        {
            if (_entity == null || _entity.IsDead || !IsGameStarted) return;
            float dt = Time.deltaTime;

            // 1. Damage flash timer
            if (_flashTimer > 0f)
            {
                _flashTimer -= dt;
                if (_flashTimer <= 0f && _bodySr != null) _bodySr.color = _originalColor;
            }

            // 2. Movement & Direction
            Vector3 deltaMove = transform.position - _lastPos;
            _lastPos = transform.position;
            float moveDist = deltaMove.magnitude;
            Vector2 moveDir = moveDist > 0.0001f ? new Vector2(deltaMove.x, deltaMove.y).normalized : Vector2.zero;
            CurrentMoveDirection = moveDir;

            // 3. Mouse Aim Target Position
            Vector2 mouseAimDir = Vector2.right;
            if (Camera.main != null)
            {
                Vector3 mouseScreenPos = UnityEngine.InputSystem.Mouse.current != null ? (Vector3)UnityEngine.InputSystem.Mouse.current.position.ReadValue() : Input.mousePosition;
                mouseScreenPos.z = -Camera.main.transform.position.z;
                Vector3 mouseWorldPos = Camera.main.ScreenToWorldPoint(mouseScreenPos);
                _entity.AimTargetPosition = new Vector2D(mouseWorldPos.x, mouseWorldPos.y);
                Vector2 offset = new Vector2(mouseWorldPos.x - transform.position.x, mouseWorldPos.y - transform.position.y);
                if (offset.sqrMagnitude > 0.001f) mouseAimDir = offset.normalized;
            }

            // 4. Update Hero Look & Aim State Machine + Dynamic Y-Sorting on Actors layer
            SortingLayerHelper.ApplyActorYSort(_bodySr, transform.position.y, 0);
            UpdateHeroAimVisuals(mouseAimDir, moveDir, dt);

            // 5. Domain skills update
            _entity.Update(dt, _spawnerView?.MonsterGrid, _projectileManagerView?.DomainManager);

            // 6. Movement Jelly Bobbing & Shadow scaling (Respects _charScaleMultiplier)
            float baseScale = 1.5f * _charScaleMultiplier;
            if (moveDist > 0.0001f)
            {
                _walkBobTimer += dt * 16f;
                float hop = Mathf.Abs(Mathf.Sin(_walkBobTimer)) * 0.12f;
                float squashY = Mathf.Sin(_walkBobTimer * 2f) * 0.08f;
                float tiltZ = Mathf.Clamp(-deltaMove.x * 30f, -8f, 8f);
                if (_bodyVisualGo != null)
                {
                    _bodyVisualGo.transform.localPosition = new Vector3(0f, hop, 0f);
                    _bodyVisualGo.transform.localScale = new Vector3(baseScale * (1f - squashY * 0.5f), baseScale * (1f + squashY), 1f);
                    _bodyVisualGo.transform.localRotation = Quaternion.Euler(0f, 0f, tiltZ);
                }
                if (_shadowGo != null)
                {
                    float shadowScale = 1f - (hop * 0.6f);
                    _shadowGo.transform.localScale = new Vector3(1.6f * _charScaleMultiplier * shadowScale, 0.8f * _charScaleMultiplier * shadowScale, 1f);
                }
            }
            else
            {
                _walkBobTimer += dt * 3.5f;
                float breatheY = Mathf.Sin(_walkBobTimer) * 0.03f;
                if (_bodyVisualGo != null)
                {
                    _bodyVisualGo.transform.localPosition = Vector3.zero;
                    _bodyVisualGo.transform.localScale = new Vector3(baseScale * (1f - breatheY * 0.5f), baseScale * (1f + breatheY), 1f);
                    _bodyVisualGo.transform.localRotation = Quaternion.identity;
                }
                if (_shadowGo != null) _shadowGo.transform.localScale = new Vector3(1.6f * _charScaleMultiplier, 0.8f * _charScaleMultiplier, 1f);
            }

            // Apply recoil kickback to body visual if shooting
            if (_rangerRecoilTimer > 0f && _bodyVisualGo != null)
            {
                float p = Mathf.Clamp01(1.0f - (_rangerRecoilTimer / RangerRecoilDuration));
                float snap = Mathf.Sin(p * Mathf.PI);
                _bodyVisualGo.transform.localPosition += new Vector3(-_lastShootAimDir.x * snap * 0.06f, 0f, 0f);
            }

            // 7. Slash Arc animation
            UpdateSlashVisuals(dt);

            // 8. Projectiles & Orbital
            if (_projectileManagerView != null && _spawnerView != null)
            {
                _projectileManagerView.UpdateProjectiles(dt, _spawnerView.MonsterGrid);
            }
            UpdateOrbitalBladesVisual();
        }

        private void UpdateHeroAimVisuals(Vector2 mouseAimDir, Vector2 moveDir, float dt)
        {
            bool isMoving = moveDir.sqrMagnitude > 0.001f;
            bool isMouseActive = Cameras.AimReticleView.IsMouseAimActive;
            bool isMouseMoving = Cameras.AimReticleView.IsMouseActivelyMoving;

            HeroSpriteHelper.ViewDirection newDir;
            bool isFacingLeft = false;
            Vector2 finalSkillAimDir;

            // (1) If moving with Keyboard and mouse is NOT actively moving -> Look towards Movement direction IMMEDIATELY!
            if (isMoving && !isMouseMoving)
            {
                float moveAngleDeg = Mathf.Atan2(moveDir.y, moveDir.x) * Mathf.Rad2Deg;
                isFacingLeft = moveDir.x < -0.05f;
                newDir = EvaluateViewDirection(moveAngleDeg);
                finalSkillAimDir = isMouseActive ? mouseAimDir : moveDir;
            }
            // (2) If mouse is actively moving or aiming -> Look & Aim towards Mouse (9-way)
            else if (isMouseActive)
            {
                float angleDeg = Mathf.Atan2(mouseAimDir.y, mouseAimDir.x) * Mathf.Rad2Deg;
                isFacingLeft = mouseAimDir.x < -0.05f;
                newDir = EvaluateViewDirection(angleDeg);
                finalSkillAimDir = mouseAimDir;
            }
            // (3) Fallback keyboard movement
            else if (isMoving)
            {
                float moveAngleDeg = Mathf.Atan2(moveDir.y, moveDir.x) * Mathf.Rad2Deg;
                isFacingLeft = moveDir.x < -0.05f;
                newDir = EvaluateViewDirection(moveAngleDeg);
                finalSkillAimDir = moveDir;
            }
            // (4) Completely idle -> Look Front
            else
            {
                newDir = HeroSpriteHelper.ViewDirection.Front;
                isFacingLeft = false;
                finalSkillAimDir = Vector2.down;
            }

            // (5) Sandbox / Tuning direction preview override
            if (_previewDirection.HasValue)
            {
                newDir = _previewDirection.Value;
                if (_previewFacingLeft.HasValue)
                {
                    isFacingLeft = _previewFacingLeft.Value;
                }
            }

            _entity.AimDirection = new Vector2D(finalSkillAimDir.x, finalSkillAimDir.y);

            if (_currentViewDir != newDir || _bodySr.sprite == null)
            {
                _currentViewDir = newDir;
                _bodySr.sprite = HeroSpriteHelper.GetHeroSprite(_classType, _currentViewDir, 32);
            }

            _bodySr.flipX = isFacingLeft;

            // Weapon Posture & Class-Specific Animation
            UpdateWeaponAndClassVisuals(dt, finalSkillAimDir, isFacingLeft, newDir);
        }

        private HeroSpriteHelper.ViewDirection? _previewDirection = null;
        private bool? _previewFacingLeft = null;

        /// <summary>
        /// Allows developer sandbox / tuning tools to lock player's view direction for precision weapon positioning.
        /// Pass null to restore normal dynamic gameplay aiming.
        /// </summary>
        public void SetPreviewDirection(HeroSpriteHelper.ViewDirection? dir, bool? facingLeft)
        {
            _previewDirection = dir;
            _previewFacingLeft = facingLeft;
        }

        private HeroSpriteHelper.ViewDirection EvaluateViewDirection(float angleDeg)
        {
            if (angleDeg >= -112.5f && angleDeg <= -67.5f) return HeroSpriteHelper.ViewDirection.Front; // South
            if ((angleDeg > -157.5f && angleDeg < -112.5f) || (angleDeg > -67.5f && angleDeg < -22.5f)) return HeroSpriteHelper.ViewDirection.FrontDiagonal; // SE/SW
            if (angleDeg >= 67.5f && angleDeg <= 112.5f) return HeroSpriteHelper.ViewDirection.Back; // North
            if ((angleDeg > 22.5f && angleDeg < 67.5f) || (angleDeg > 112.5f && angleDeg < 157.5f)) return HeroSpriteHelper.ViewDirection.BackDiagonal; // NE/NW
            return HeroSpriteHelper.ViewDirection.Side; // East/West
        }

        private void UpdateWeaponAndClassVisuals(float dt, Vector2 aimDir, bool isFacingLeft, HeroSpriteHelper.ViewDirection newDir)
        {
            if (_slashVisualTimer > 0f || _weaponPivotGo == null) return;

            float hop = (_bodyVisualGo != null) ? _bodyVisualGo.transform.localPosition.y : 0f;
            float charScale = _charScaleMultiplier;

            if (_classType == CharacterClassType.Ranger)
            {
                // Ranger Recoil Spring Animation
                float recoilX = 0f, recoilY = 0f, bowScaleBonus = 0f;
                if (_rangerRecoilTimer > 0f)
                {
                    _rangerRecoilTimer -= dt;
                    float p = Mathf.Clamp01(1.0f - (_rangerRecoilTimer / RangerRecoilDuration));
                    float snap = Mathf.Sin(p * Mathf.PI);
                    recoilX = -_lastShootAimDir.x * snap * 0.12f;
                    recoilY = -_lastShootAimDir.y * snap * 0.08f;
                    bowScaleBonus = snap * 0.22f;
                }

                float sideOffset = (isFacingLeft ? -0.24f : 0.24f) * charScale;
                float handY = -0.16f * charScale;
                _weaponPivotGo.transform.localPosition = new Vector3(sideOffset + (recoilX * charScale), handY + (recoilY * charScale) + hop, 0f);
                _weaponPivotGo.transform.rotation = Quaternion.Euler(0f, 0f, isFacingLeft ? 25f : -25f);
                if (_weaponSr != null) _weaponSr.flipX = isFacingLeft;
                if (_weaponGo != null) _weaponGo.transform.localScale = Vector3.one * ((1.2f + bowScaleBonus) * charScale);
            }
            else if (_classType == CharacterClassType.Wizard)
            {
                float castProgress = (_wizardCastPulseTimer > 0f) ? Mathf.Clamp01(1.0f - (_wizardCastPulseTimer / WizardCastPulseDuration)) : 0f;
                if (_wizardCastPulseTimer > 0f) _wizardCastPulseTimer -= dt;

                var staffOffsets = SkillConfigRepository.Instance?.GetConfig()?.WizardStaffOffsets;
                var placement = WizardWeaponPlacementHelper.CalculatePlacement(newDir, isFacingLeft, castProgress, staffOffsets);
                _weaponPivotGo.transform.localPosition = new Vector3(
                    placement.LocalPosition.x * charScale,
                    (placement.LocalPosition.y * charScale) + hop,
                    0f);
                _weaponPivotGo.transform.rotation = Quaternion.Euler(0f, 0f, placement.RotationZ);
                if (_weaponSr != null)
                {
                    _weaponSr.flipX = placement.FlipX;
                    int weaponOffset = placement.SortingOrder - 16;
                    SortingLayerHelper.ApplyActorYSort(_weaponSr, transform.position.y, weaponOffset);
                }
                if (_weaponGo != null) _weaponGo.transform.localScale = placement.Scale * charScale;
            }
            else
            {
                // Warrior Classic Broadsword Pose
                float warriorHandX = (isFacingLeft ? -0.28f : 0.28f) * charScale;
                float warriorHandY = -0.10f * charScale;
                _weaponPivotGo.transform.localPosition = new Vector3(warriorHandX, warriorHandY + hop, 0f);
                _weaponPivotGo.transform.rotation = Quaternion.Euler(0f, 0f, isFacingLeft ? 135f : -45f);
                if (_weaponGo != null) _weaponGo.transform.localScale = Vector3.one * (1.3f * charScale);
            }

            if (_weaponSr != null)
            {
                _weaponSr.flipY = false;
                if (_classType != CharacterClassType.Wizard)
                {
                    if (_classType == CharacterClassType.Warrior) _weaponSr.flipX = false;
                    int offset = (newDir == HeroSpriteHelper.ViewDirection.Back || newDir == HeroSpriteHelper.ViewDirection.BackDiagonal) ? -1 : 1;
                    SortingLayerHelper.ApplyActorYSort(_weaponSr, transform.position.y, offset);
                }
            }
        }

        private void UpdateSlashVisuals(float dt)
        {
            if (_slashVisualTimer <= 0f) return;

            _slashVisualTimer -= dt;
            float progress = Mathf.Clamp01(1.0f - (_slashVisualTimer / SlashDuration));
            float currentAngle = _slashBaseAngle + Mathf.Lerp(-_slashHalfArc, _slashHalfArc, Mathf.SmoothStep(0f, 1f, progress));

            if (_slashPivotGo != null) _slashPivotGo.transform.rotation = Quaternion.Euler(0f, 0f, currentAngle);
            if (_weaponPivotGo != null) _weaponPivotGo.transform.rotation = Quaternion.Euler(0f, 0f, currentAngle);

            if (_slashVisualSr != null)
            {
                Color c = _slashVisualSr.color;
                c.a = Mathf.Sin(progress * Mathf.PI) * 0.95f;
                _slashVisualSr.color = c;
            }

            if (_slashVisualTimer <= 0f)
            {
                if (_slashPivotGo != null) _slashPivotGo.SetActive(false);
                if (_weaponSr != null) SortingLayerHelper.ApplyActorYSort(_weaponSr, transform.position.y, 1);
                if (_weaponPivotGo != null)
                {
                    bool isFlipped = _bodySr != null && _bodySr.flipX;
                    _weaponPivotGo.transform.rotation = Quaternion.Euler(0f, 0f, isFlipped ? 135f : -45f);
                }
            }
        }

        private void UpdateOrbitalBladesVisual()
        {
            if (_entity == null || _orbitingBladeView == null) return;

            HappyShoot.Domain.Skills.ISkill orbitalSkill = null;
            var skills = _entity.Skills;
            for (int i = 0; i < skills.Count; i++)
            {
                if (skills[i].Id == "orbital") { orbitalSkill = skills[i]; break; }
            }

            if (orbitalSkill != null)
            {
                if (!_orbitingBladeView.gameObject.activeSelf) _orbitingBladeView.gameObject.SetActive(true);
                var orbitalEffect = (orbitalSkill as HappyShoot.Domain.Skills.CompositeSkill)?.Effect as HappyShoot.Domain.Skills.Effects.OrbitingBladesEffect;
                int bladeCount = orbitalEffect != null ? orbitalEffect.BladeCount : (2 + (orbitalSkill.Level - 1));
                float radius = (orbitalEffect != null ? orbitalEffect.OrbitRadius : 2.0f) * _entity.Stats.AreaMultiplier;

                if (_cachedOrbitalLevel != bladeCount || Mathf.Abs(_cachedOrbitalArea - radius) > 0.01f)
                {
                    _cachedOrbitalLevel = bladeCount;
                    _cachedOrbitalArea = radius;
                    _orbitingBladeView.SetBlades(bladeCount, radius);
                }
            }
            else if (_orbitingBladeView.gameObject.activeSelf) _orbitingBladeView.gameObject.SetActive(false);
        }

        private void OnRangerShoot(PiercingArrowExecutedEvent evt) => TriggerRangerRecoil(new Vector2(evt.TargetDirection.X, evt.TargetDirection.Y));
        private void TriggerRangerRecoil(Vector2 dir) { _rangerRecoilTimer = RangerRecoilDuration; _lastShootAimDir = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.right; }
        private void TriggerWizardCastPulse() => _wizardCastPulseTimer = WizardCastPulseDuration;

        private void OnPlayerSlashExecuted(PlayerSlashExecutedEvent evt) =>
            ExecuteSlashVisual(evt.DirectionAngleDegrees, evt.ArcAngleDegrees, evt.Radius, SpriteHelper.GetOrCreateSlashArcSprite(), Color.white);

        private void OnBloodEaterExecuted(BloodEaterExecutedEvent evt) =>
            ExecuteSlashVisual(evt.DirectionAngleDegrees, evt.ArcAngleDegrees, evt.Radius, SpriteHelper.GetOrCreateBloodSlashArcSprite(), new Color(1.0f, 0.35f, 0.45f, 1f));

        private void ExecuteSlashVisual(float dirAngle, float arcAngle, float radius, Sprite sprite, Color weaponColor)
        {
            _slashBaseAngle = dirAngle;
            _slashHalfArc = Mathf.Max(15f, arcAngle * 0.5f);
            _slashVisualTimer = SlashDuration;
            CameraFollowView.Instance?.TriggerShake("slash", 0.12f, 0.18f);
            if (_slashVisualSr != null) _slashVisualSr.sprite = sprite;
            if (_weaponSr != null) { _weaponSr.color = weaponColor; SortingLayerHelper.ApplyActorYSort(_weaponSr, transform.position.y, 2); }
            TriggerSlashPivot(radius);
        }

        private void TriggerSlashPivot(float radius)
        {
            if (_slashPivotGo == null) return;
            _slashPivotGo.SetActive(true);
            float initialAngle = _slashBaseAngle - _slashHalfArc;
            _slashPivotGo.transform.rotation = Quaternion.Euler(0f, 0f, initialAngle);
            if (_weaponPivotGo != null) _weaponPivotGo.transform.rotation = Quaternion.Euler(0f, 0f, initialAngle);
            if (_slashVisualSr != null)
            {
                _slashVisualSr.transform.localScale = Vector3.one * Mathf.Max(0.5f, radius / 3.52f);
                _slashVisualSr.transform.localPosition = Vector3.zero;
                _slashVisualSr.color = Color.white;
            }
        }

        private void OnPlayerMoved(PlayerMovedEvent evt) => transform.position = new Vector3(evt.Position.X, evt.Position.Y, transform.position.z);
        private void OnPlayerDamaged(PlayerDamagedEvent evt) { if (_bodySr != null) _bodySr.color = _flashDamageColor; _flashTimer = _flashDuration; }
        private void OnPlayerDied(PlayerDiedEvent evt) { if (_bodySr != null) _bodySr.color = Color.gray; }
        private GameObject CreateChild(string name, out SpriteRenderer sr, int sortingOrder, Transform parent = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent ?? transform, false);
            sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = sortingOrder;
            return go;
        }

        private void OnDestroy() => _eventBus?.Clear();
    }
}

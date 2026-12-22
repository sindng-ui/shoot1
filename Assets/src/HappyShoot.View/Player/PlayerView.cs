using UnityEngine;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Player
{
    /// <summary>
    /// Unity MonoBehaviour View for Player characters.
    /// Delegates weapon poses, recoil, staff placement, and slash arc animation to PlayerWeaponAnimator.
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

        private GameObject _shadowGo, _bodyVisualGo;
        private SpriteRenderer _bodySr, _shadowSr;
        private readonly PlayerWeaponAnimator _weaponAnimator = new PlayerWeaponAnimator();

        private Projectiles.OrbitingBladeView _orbitingBladeView;
        private int _cachedOrbitalLevel = -1;
        private float _cachedOrbitalArea = -1f;

        private Vector3 _lastPos;
        private float _walkBobTimer;
        private float _charScaleMultiplier = 1.0f;
        private HeroSpriteHelper.ViewDirection _currentViewDir = HeroSpriteHelper.ViewDirection.Front;
        private HeroSpriteHelper.ViewDirection? _previewDirection;
        private bool? _previewFacingLeft;

        public PlayerEntity Entity => _entity;
        public SpriteRenderer BodyRenderer => _bodySr;
        public EventBus EventBus => _eventBus;
        public Vector2 CurrentMoveDirection { get; private set; } = Vector2.zero;
        public bool IsGameStarted { get; set; }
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

            var weaponPivotGo = new GameObject("WeaponPivot");
            weaponPivotGo.transform.SetParent(transform, false);
            weaponPivotGo.transform.localPosition = new Vector3(0.25f, -0.05f, 0f);
            var weaponGo = CreateChild("WeaponVisual", out var weaponSr, 17, weaponPivotGo.transform);
            SortingLayerHelper.ApplyActorYSort(weaponSr, transform.position.y, 1);
            weaponGo.transform.localScale = Vector3.one * 1.3f;

            var slashPivotGo = new GameObject("SlashPivot");
            slashPivotGo.transform.SetParent(transform, false);
            var slashVisualGo = CreateChild("SlashVisual", out var slashVisualSr, 15, slashPivotGo.transform);
            SortingLayerHelper.ApplyLayer(slashVisualSr, SortingLayerHelper.VfxProjectilesId, 15);
            slashVisualSr.sprite = SpriteHelper.GetOrCreateSlashArcSprite();
            slashPivotGo.SetActive(false);

            _weaponAnimator.Initialize(weaponPivotGo, weaponGo, weaponSr, slashPivotGo, slashVisualGo, slashVisualSr);

            var orbitGo = new GameObject("OrbitingBladesVisual");
            orbitGo.transform.SetParent(transform, false);
            _orbitingBladeView = orbitGo.AddComponent<Projectiles.OrbitingBladeView>();
            _orbitingBladeView.Initialize(transform, bladeCount: 2, orbitRadius: 2.0f);
            orbitGo.SetActive(false);

            _eventBus = new EventBus();
            _entity = PlayerClassFactory.CreatePlayer(1, _classType, new Vector2D(transform.position.x, transform.position.y), _eventBus);
            ApplyClassVisuals();
            SubscribeEvents();
            _lastPos = transform.position;
        }

        private void SubscribeEvents()
        {
            _eventBus.Subscribe<PlayerMovedEvent>(OnPlayerMoved);
            _eventBus.Subscribe<PlayerDamagedEvent>(OnPlayerDamaged);
            _eventBus.Subscribe<PlayerDiedEvent>(OnPlayerDied);
            _eventBus.Subscribe<PlayerSlashExecutedEvent>(OnPlayerSlashExecuted);
            _eventBus.Subscribe<BloodEaterExecutedEvent>(OnBloodEaterExecuted);
            _eventBus.Subscribe<PiercingArrowExecutedEvent>(e => _weaponAnimator.TriggerRangerRecoil(new Vector2(e.TargetDirection.X, e.TargetDirection.Y)));
            _eventBus.Subscribe<StormBowExecutedEvent>(e => _weaponAnimator.TriggerRangerRecoil(new Vector2(e.TargetDirection.X, e.TargetDirection.Y)));
            _eventBus.Subscribe<WindGlaiveExecutedEvent>(e => _weaponAnimator.TriggerRangerRecoil(new Vector2(e.TargetDirection.X, e.TargetDirection.Y)));
            _eventBus.Subscribe<PhantomGlaiveExecutedEvent>(e => _weaponAnimator.TriggerRangerRecoil(new Vector2(e.TargetDirection.X, e.TargetDirection.Y)));
            _eventBus.Subscribe<StellarRainExecutedEvent>(_ => _weaponAnimator.TriggerRangerRecoil(Vector2.down));
            _eventBus.Subscribe<ArrowRainExecutedEvent>(_ => _weaponAnimator.TriggerRangerRecoil(Vector2.down));
            _eventBus.Subscribe<FireballLaunchedEvent>(_ => _weaponAnimator.TriggerWizardCastPulse());
            _eventBus.Subscribe<MeteorStrikeLaunchedEvent>(_ => _weaponAnimator.TriggerWizardCastPulse());
            _eventBus.Subscribe<ChainLightningExecutedEvent>(_ => _weaponAnimator.TriggerWizardCastPulse());
            _eventBus.Subscribe<GigastormLightningExecutedEvent>(_ => _weaponAnimator.TriggerWizardCastPulse());
            _eventBus.Subscribe<FrostNovaExecutedEvent>(_ => _weaponAnimator.TriggerWizardCastPulse());
            _eventBus.Subscribe<BlizzardNovaExecutedEvent>(_ => _weaponAnimator.TriggerWizardCastPulse());
        }

        public void SetClassType(CharacterClassType classType, string startSkillId = null)
        {
            _classType = classType;
            Vector2D currentPos = _entity != null ? _entity.Position : new Vector2D(transform.position.x, transform.position.y);
            _entity = PlayerClassFactory.CreatePlayer(1, _classType, currentPos, _eventBus, startSkillId);
            ResetVisualTimersAndRefresh();
            IsGameStarted = true;
        }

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
            _weaponAnimator.Reset();
            _cachedOrbitalLevel = -1;
            _cachedOrbitalArea = -1f;
            if (_bodySr != null) _bodySr.color = _originalColor;
            ApplyClassVisuals();
            UpdateOrbitalBladesVisual();
        }

        public void ApplyCharacterScale(float scaleMultiplier)
        {
            _charScaleMultiplier = Mathf.Max(0.5f, scaleMultiplier);
            if (_bodyVisualGo != null) _bodyVisualGo.transform.localScale = Vector3.one * (1.5f * _charScaleMultiplier);
            if (_shadowGo != null) _shadowGo.transform.localScale = new Vector3(1.6f * _charScaleMultiplier, 0.8f * _charScaleMultiplier, 1f);
            _weaponAnimator.ApplyCharacterScale(_charScaleMultiplier);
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
            _weaponAnimator.ApplyClassWeaponSprite(_classType);
            RefreshCharacterScaleFromConfig();
        }

        public void SetPreviewDirection(HeroSpriteHelper.ViewDirection? dir, bool? facingLeft)
        {
            _previewDirection = dir;
            _previewFacingLeft = facingLeft;
        }

        private void Update()
        {
            if (_entity == null || _entity.IsDead || !IsGameStarted) return;
            float dt = Time.deltaTime;

            if (_flashTimer > 0f)
            {
                _flashTimer -= dt;
                if (_flashTimer <= 0f && _bodySr != null) _bodySr.color = _originalColor;
            }

            Vector3 deltaMove = transform.position - _lastPos;
            _lastPos = transform.position;
            float moveDist = deltaMove.magnitude;
            Vector2 moveDir = moveDist > 0.0001f ? new Vector2(deltaMove.x, deltaMove.y).normalized : Vector2.zero;
            CurrentMoveDirection = moveDir;

            Vector2 mouseAimDir = Vector2.right;
            if (Camera.main != null)
            {
                Vector3 mouseScreenPos = UnityEngine.InputSystem.Mouse.current != null
                    ? (Vector3)UnityEngine.InputSystem.Mouse.current.position.ReadValue()
                    : Input.mousePosition;
                mouseScreenPos.z = -Camera.main.transform.position.z;
                Vector3 mouseWorldPos = Camera.main.ScreenToWorldPoint(mouseScreenPos);
                _entity.AimTargetPosition = new Vector2D(mouseWorldPos.x, mouseWorldPos.y);
                Vector2 offset = new Vector2(mouseWorldPos.x - transform.position.x, mouseWorldPos.y - transform.position.y);
                if (offset.sqrMagnitude > 0.001f) mouseAimDir = offset.normalized;
            }

            SortingLayerHelper.ApplyActorYSort(_bodySr, transform.position.y, 0);
            UpdateHeroAimVisuals(mouseAimDir, moveDir, dt);

            _entity.Update(dt, _spawnerView?.MonsterGrid, _projectileManagerView?.DomainManager);
            UpdateWalkBobVisuals(dt, deltaMove, moveDist);

            _weaponAnimator.ApplyRecoilKickback(_bodyVisualGo);
            _weaponAnimator.UpdateSlashVisuals(dt, transform.position.y, _bodySr);

            if (_projectileManagerView != null && _spawnerView != null)
            {
                _projectileManagerView.UpdateProjectiles(dt, _spawnerView.MonsterGrid);
            }
            UpdateOrbitalBladesVisual();
        }

        private void UpdateWalkBobVisuals(float dt, Vector3 deltaMove, float moveDist)
        {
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
        }

        private void UpdateHeroAimVisuals(Vector2 mouseAimDir, Vector2 moveDir, float dt)
        {
            bool isMoving = moveDir.sqrMagnitude > 0.001f;
            bool isMouseActive = Cameras.AimReticleView.IsMouseAimActive;
            bool isMouseMoving = Cameras.AimReticleView.IsMouseActivelyMoving;

            HeroSpriteHelper.ViewDirection newDir;
            bool isFacingLeft;
            Vector2 finalSkillAimDir;

            if (isMoving && !isMouseMoving)
            {
                float moveAngleDeg = Mathf.Atan2(moveDir.y, moveDir.x) * Mathf.Rad2Deg;
                isFacingLeft = moveDir.x < -0.05f;
                newDir = EvaluateViewDirection(moveAngleDeg);
                finalSkillAimDir = isMouseActive ? mouseAimDir : moveDir;
            }
            else if (isMouseActive)
            {
                float angleDeg = Mathf.Atan2(mouseAimDir.y, mouseAimDir.x) * Mathf.Rad2Deg;
                isFacingLeft = mouseAimDir.x < -0.05f;
                newDir = EvaluateViewDirection(angleDeg);
                finalSkillAimDir = mouseAimDir;
            }
            else if (isMoving)
            {
                float moveAngleDeg = Mathf.Atan2(moveDir.y, moveDir.x) * Mathf.Rad2Deg;
                isFacingLeft = moveDir.x < -0.05f;
                newDir = EvaluateViewDirection(moveAngleDeg);
                finalSkillAimDir = moveDir;
            }
            else
            {
                newDir = HeroSpriteHelper.ViewDirection.Front;
                isFacingLeft = false;
                finalSkillAimDir = Vector2.down;
            }

            if (_previewDirection.HasValue)
            {
                newDir = _previewDirection.Value;
                if (_previewFacingLeft.HasValue) isFacingLeft = _previewFacingLeft.Value;
            }

            _entity.AimDirection = new Vector2D(finalSkillAimDir.x, finalSkillAimDir.y);

            if (_currentViewDir != newDir || _bodySr.sprite == null)
            {
                _currentViewDir = newDir;
                _bodySr.sprite = HeroSpriteHelper.GetHeroSprite(_classType, _currentViewDir, 32);
            }

            _bodySr.flipX = isFacingLeft;
            float hop = _bodyVisualGo != null ? _bodyVisualGo.transform.localPosition.y : 0f;
            _weaponAnimator.UpdateWeaponAndClassVisuals(dt, _classType, transform.position.y, hop, _charScaleMultiplier, isFacingLeft, newDir);
        }

        private static HeroSpriteHelper.ViewDirection EvaluateViewDirection(float angleDeg)
        {
            if (angleDeg >= -112.5f && angleDeg <= -67.5f) return HeroSpriteHelper.ViewDirection.Front;
            if ((angleDeg > -157.5f && angleDeg < -112.5f) || (angleDeg > -67.5f && angleDeg < -22.5f)) return HeroSpriteHelper.ViewDirection.FrontDiagonal;
            if (angleDeg >= 67.5f && angleDeg <= 112.5f) return HeroSpriteHelper.ViewDirection.Back;
            if ((angleDeg > 22.5f && angleDeg < 67.5f) || (angleDeg > 112.5f && angleDeg < 157.5f)) return HeroSpriteHelper.ViewDirection.BackDiagonal;
            return HeroSpriteHelper.ViewDirection.Side;
        }

        private void UpdateOrbitalBladesVisual()
        {
            if (_entity == null || _orbitingBladeView == null) return;

            Domain.Skills.ISkill orbitalSkill = null;
            var skills = _entity.Skills;
            for (int i = 0; i < skills.Count; i++)
            {
                if (skills[i].Id == "orbital") { orbitalSkill = skills[i]; break; }
            }

            if (orbitalSkill != null)
            {
                if (!_orbitingBladeView.gameObject.activeSelf) _orbitingBladeView.gameObject.SetActive(true);
                var orbitalEffect = (orbitalSkill as Domain.Skills.CompositeSkill)?.Effect as Domain.Skills.Effects.OrbitingBladesEffect;
                int bladeCount = orbitalEffect != null ? orbitalEffect.BladeCount : (2 + (orbitalSkill.Level - 1));
                float radius = (orbitalEffect != null ? orbitalEffect.OrbitRadius : 2.0f) * _entity.Stats.AreaMultiplier;

                if (_cachedOrbitalLevel != bladeCount || Mathf.Abs(_cachedOrbitalArea - radius) > 0.01f)
                {
                    _cachedOrbitalLevel = bladeCount;
                    _cachedOrbitalArea = radius;
                    _orbitingBladeView.SetBlades(bladeCount, radius);
                }
            }
            else if (_orbitingBladeView.gameObject.activeSelf)
            {
                _orbitingBladeView.gameObject.SetActive(false);
            }
        }

        private void OnPlayerSlashExecuted(PlayerSlashExecutedEvent evt) =>
            _weaponAnimator.ExecuteSlashVisual(transform.position.y, evt.DirectionAngleDegrees, evt.ArcAngleDegrees, evt.Radius, SpriteHelper.GetOrCreateSlashArcSprite(), Color.white);

        private void OnBloodEaterExecuted(BloodEaterExecutedEvent evt) =>
            _weaponAnimator.ExecuteSlashVisual(transform.position.y, evt.DirectionAngleDegrees, evt.ArcAngleDegrees, evt.Radius, SpriteHelper.GetOrCreateBloodSlashArcSprite(), new Color(1.0f, 0.35f, 0.45f, 1f));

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

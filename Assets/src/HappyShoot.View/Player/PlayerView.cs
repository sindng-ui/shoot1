using UnityEngine;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.CharacterMotion;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Player
{
    /// <summary>
    /// Unity MonoBehaviour View for Player characters.
    /// Delegates cute chibi locomotion, 2.5D turnaround flip, and 4-beat combat choreography
    /// to the shared HeroCharacterRigView.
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

        private HeroCharacterRigView _rigView;
        private Projectiles.OrbitingBladeView _orbitingBladeView;
        private Camera _cachedMainCam;
        private int _cachedOrbitalLevel = -1;
        private float _cachedOrbitalArea = -1f;
        private float _visualTierSyncTimer;
        private bool _hasEvolutionPreviewOverride;
        private float? _healthRatioPreviewOverride;

        private Vector3 _lastPos;

        public PlayerEntity Entity => _entity;
        public SpriteRenderer BodyRenderer => _rigView != null ? _rigView.BodyRenderer : null;
        public SpriteRenderer WeaponRenderer => _rigView != null ? _rigView.WeaponRenderer : null;
        public Transform BodyVisualTransform => _rigView != null ? _rigView.BodyVisualTransform : null;
        public HeroCharacterRigView RigView => _rigView;
        public EventBus EventBus => _eventBus;
        public Vector2 CurrentMoveDirection { get; private set; } = Vector2.zero;
        public bool IsGameStarted { get; set; }
        public CharacterClassType ClassType => _classType;
        public bool HasEvolutionPreviewOverride => _hasEvolutionPreviewOverride;
        public float? HealthRatioPreviewOverride => _healthRatioPreviewOverride;
        public Vector2 LastAimDirection => _entity != null ? new Vector2((float)_entity.AimDirection.X, (float)_entity.AimDirection.Y) : Vector2.right;

        public void SetExternalSystems(Monsters.MonsterSpawnerView spawnerView, Projectiles.ProjectileManagerView projectileManagerView)
        {
            _spawnerView = spawnerView;
            _projectileManagerView = projectileManagerView;
        }

        private void Awake()
        {
            _rigView = gameObject.AddComponent<HeroCharacterRigView>();
            _rigView.Initialize(_classType, isPlayer: true);
            if (_rigView.BodyRenderer != null) _originalColor = _rigView.BodyRenderer.color;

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
            _eventBus.Subscribe<PlayerLoadoutChangedEvent>(OnPlayerLoadoutChanged);
            _eventBus.Subscribe<SkillAnticipationEvent>(OnSkillAnticipation);
            _eventBus.Subscribe<PlayerLevelUpEvent>(_ => _rigView?.TriggerHappyExpression(1.7f));
            _eventBus.Subscribe<SkillEvolvedEvent>(_ => _rigView?.TriggerHappyExpression(2.0f));
            _eventBus.Subscribe<GameStateChangedEvent>(e => { if (e.NewState == GameState.Victory) _rigView?.TriggerHappyExpression(4.0f); });

            // Warrior 4-beat motions
            _eventBus.Subscribe<PlayerSlashExecutedEvent>(OnPlayerSlashExecuted);
            _eventBus.Subscribe<BloodEaterExecutedEvent>(OnBloodEaterExecuted);
            _eventBus.Subscribe<GroundStompExecutedEvent>(e => _rigView?.TriggerWarriorGroundStomp(new Vector2(e.MainDirection.X, e.MainDirection.Y), isEarthshaker: false));
            _eventBus.Subscribe<EarthshakerExecutedEvent>(_ => _rigView?.TriggerWarriorGroundStomp(LastAimDirection, isEarthshaker: true));
            _eventBus.Subscribe<WhirlwindExecutedEvent>(_ => _rigView?.TriggerWarriorWhirlwind(isTempest: false));
            _eventBus.Subscribe<TempestWhirlwindExecutedEvent>(_ => _rigView?.TriggerWarriorWhirlwind(isTempest: true));

            // Ranger 360-aim, bow tension & acrobatic motions
            _eventBus.Subscribe<PiercingArrowExecutedEvent>(e => _rigView?.TriggerRangerShot(new Vector2(e.TargetDirection.X, e.TargetDirection.Y), e.ArrowCount, isStormBow: false));
            _eventBus.Subscribe<StormBowExecutedEvent>(e => _rigView?.TriggerRangerShot(new Vector2(e.TargetDirection.X, e.TargetDirection.Y), e.ArrowCount, isStormBow: true));
            _eventBus.Subscribe<WindGlaiveExecutedEvent>(e => _rigView?.TriggerRangerGlaiveThrow(new Vector2(e.TargetDirection.X, e.TargetDirection.Y), isPhantom: false));
            _eventBus.Subscribe<PhantomGlaiveExecutedEvent>(e => _rigView?.TriggerRangerGlaiveThrow(new Vector2(e.TargetDirection.X, e.TargetDirection.Y), isPhantom: true));
            _eventBus.Subscribe<ArrowRainExecutedEvent>(_ => _rigView?.TriggerRangerArrowRain(isStellarRain: false));
            _eventBus.Subscribe<StellarRainExecutedEvent>(_ => _rigView?.TriggerRangerArrowRain(isStellarRain: true));

            // Wizard 4-color spell choreography (including previously unwired Blizzard & GlacialCataclysm)
            _eventBus.Subscribe<FireballLaunchedEvent>(e => _rigView?.TriggerWizardCast("fireball", ResolveDir(e.StartPosition, e.TargetPosition)));
            _eventBus.Subscribe<MeteorStrikeLaunchedEvent>(e => _rigView?.TriggerWizardCast("meteor_strike", ResolveDir(e.StartPosition, e.TargetPosition)));
            _eventBus.Subscribe<MeteorStrikeExecutedEvent>(_ => _rigView?.TriggerWizardCast("meteor_strike", LastAimDirection));
            _eventBus.Subscribe<ChainLightningExecutedEvent>(_ => _rigView?.TriggerWizardCast("chain_lightning", LastAimDirection));
            _eventBus.Subscribe<GigastormLightningExecutedEvent>(_ => _rigView?.TriggerWizardCast("gigastorm_lightning", LastAimDirection));
            _eventBus.Subscribe<FrostNovaExecutedEvent>(_ => _rigView?.TriggerWizardCast("frost_nova", LastAimDirection));
            _eventBus.Subscribe<BlizzardNovaExecutedEvent>(_ => _rigView?.TriggerWizardCast("blizzard_nova", LastAimDirection));
            _eventBus.Subscribe<BlizzardExecutedEvent>(_ => _rigView?.TriggerWizardCast("blizzard", LastAimDirection));
            _eventBus.Subscribe<GlacialCataclysmExecutedEvent>(_ => _rigView?.TriggerWizardCast("glacial_cataclysm", LastAimDirection));
        }

        private Vector2 ResolveDir(Vector2D from, Vector2D to)
        {
            Vector2 d = new Vector2(to.X - from.X, to.Y - from.Y);
            return d.sqrMagnitude > 0.001f ? d.normalized : LastAimDirection;
        }

        private void OnSkillAnticipation(SkillAnticipationEvent evt)
        {
            if (evt.IsCompanion || _entity == null || evt.CasterId != _entity.Id) return;
            _rigView?.TriggerAnticipation(evt.SkillId, new Vector2(evt.AimDirection.X, evt.AimDirection.Y), evt.LeadSeconds);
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
            _rigView?.ResetMotionState();
            _cachedOrbitalLevel = -1;
            _cachedOrbitalArea = -1f;
            _rigView?.SetBodyTint(_originalColor);
            ApplyClassVisuals();
            SyncWeaponVisualTier();
            UpdateOrbitalBladesVisual();
        }

        public void ApplyCharacterScale(float scaleMultiplier)
        {
            _rigView?.ApplyCharacterScale(scaleMultiplier);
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
            _rigView?.SetClassType(_classType);
            RefreshCharacterScaleFromConfig();
        }

        public void SetPreviewDirection(HeroSpriteHelper.ViewDirection? dir, bool? facingLeft)
        {
            _rigView?.SetPreviewDirection(dir, facingLeft);
        }

        public void SetEvolutionPreviewOverride(bool active)
        {
            _hasEvolutionPreviewOverride = active;
            if (!active) SyncWeaponVisualTier();
        }

        public void SetHealthRatioPreviewOverride(float? ratio)
        {
            _healthRatioPreviewOverride = ratio;
            if (ratio.HasValue) _rigView?.SetHealthRatio(ratio.Value);
        }

        public void ClearMotionLabOverrides()
        {
            _hasEvolutionPreviewOverride = false;
            _healthRatioPreviewOverride = null;
            _rigView?.SetPreviewDirection(null, null);
            SyncWeaponVisualTier();
        }

        private void Update()
        {
            if (_entity == null || _entity.IsDead || !IsGameStarted) return;
            float dt = Time.deltaTime;

            if (_flashTimer > 0f)
            {
                _flashTimer -= dt;
                if (_flashTimer <= 0f) _rigView?.SetBodyTint(_originalColor);
            }

            Vector3 deltaMove = transform.position - _lastPos;
            _lastPos = transform.position;
            float moveDist = deltaMove.magnitude;
            Vector2 moveDir = moveDist > 0.0001f ? new Vector2(deltaMove.x, deltaMove.y).normalized : Vector2.zero;
            CurrentMoveDirection = moveDir;

            Vector2 mouseAimDir = Vector2.right;
            if (_cachedMainCam == null) _cachedMainCam = Camera.main;
            if (_cachedMainCam != null)
            {
                Vector3 mouseScreenPos = UnityEngine.InputSystem.Mouse.current != null
                    ? (Vector3)UnityEngine.InputSystem.Mouse.current.position.ReadValue()
                    : Input.mousePosition;
                mouseScreenPos.z = -_cachedMainCam.transform.position.z;
                Vector3 mouseWorldPos = _cachedMainCam.ScreenToWorldPoint(mouseScreenPos);
                _entity.AimTargetPosition = new Vector2D(mouseWorldPos.x, mouseWorldPos.y);
                Vector2 offset = new Vector2(mouseWorldPos.x - transform.position.x, mouseWorldPos.y - transform.position.y);
                if (offset.sqrMagnitude > 0.001f) mouseAimDir = offset.normalized;
            }

            EvaluateAimAndDirection(mouseAimDir, moveDir, out var newDir, out bool isFacingLeft, out Vector2 finalSkillAimDir);
            _entity.AimDirection = new Vector2D(finalSkillAimDir.x, finalSkillAimDir.y);

            _entity.Update(dt, _spawnerView?.MonsterGrid, _projectileManagerView?.DomainManager);
            if (!_hasEvolutionPreviewOverride)
            {
                _visualTierSyncTimer -= dt;
                if (_visualTierSyncTimer <= 0f)
                {
                    _visualTierSyncTimer = 0.25f;
                    SyncWeaponVisualTier();
                }
            }
            if (_rigView != null)
            {
                float maxHp = _entity.Stats.MaxHealth;
                float hpRatio = _healthRatioPreviewOverride ?? (maxHp > 0f ? _entity.CurrentHealth / maxHp : 1f);
                _rigView.SetHealthRatio(hpRatio);
                _rigView.SetAimDirection(finalSkillAimDir);
                _rigView.UpdateTopDown(dt, deltaMove, newDir, isFacingLeft, transform.position.y);
            }

            if (_projectileManagerView != null && _spawnerView != null)
            {
                _projectileManagerView.UpdateProjectiles(dt, _spawnerView.MonsterGrid);
            }
            UpdateOrbitalBladesVisual();
        }

        private static void EvaluateAimAndDirection(
            Vector2 mouseAimDir,
            Vector2 moveDir,
            out HeroSpriteHelper.ViewDirection newDir,
            out bool isFacingLeft,
            out Vector2 finalSkillAimDir)
        {
            bool isMoving = moveDir.sqrMagnitude > 0.001f;
            bool isMouseActive = Cameras.AimReticleView.IsMouseAimActive;
            bool isMouseMoving = Cameras.AimReticleView.IsMouseActivelyMoving;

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
            _rigView?.TriggerWarriorSlash(evt.DirectionAngleDegrees, evt.ArcAngleDegrees, evt.Radius, isBloodEater: false);

        private void OnBloodEaterExecuted(BloodEaterExecutedEvent evt) =>
            _rigView?.TriggerWarriorSlash(evt.DirectionAngleDegrees, evt.ArcAngleDegrees, evt.Radius, isBloodEater: true);

        private void SyncWeaponVisualTier()
        {
            if (_entity == null || _rigView == null) return;
            _rigView.SetWeaponVisualState(Domain.Combat.HeroWeaponTierResolver.ResolveForPlayer(_entity));
            _rigView.SetEvolutionSnapshot(Domain.Combat.HeroStageDResolver.ResolveEvolutionForPlayer(_entity));
        }

        private void OnPlayerLoadoutChanged(PlayerLoadoutChangedEvent evt)
        {
            if (_entity == null || evt.PlayerId != _entity.Id || _hasEvolutionPreviewOverride) return;
            SyncWeaponVisualTier();
        }

        private void OnPlayerMoved(PlayerMovedEvent evt)
        {
            if (_entity == null || evt.PlayerId != _entity.Id) return;
            transform.position = new Vector3(evt.Position.X, evt.Position.Y, transform.position.z);
        }

        private void OnPlayerDamaged(PlayerDamagedEvent evt)
        {
            if (_entity == null || evt.PlayerId != _entity.Id) return;
            _rigView?.SetBodyTint(_flashDamageColor);
            _rigView?.TriggerHurtExpression();
            _flashTimer = _flashDuration;
        }

        private void OnPlayerDied(PlayerDiedEvent evt)
        {
            if (_entity == null || evt.PlayerId != _entity.Id) return;
            _rigView?.SetBodyTint(Color.gray);
        }

        private void OnDestroy() => _eventBus?.Clear();
    }
}

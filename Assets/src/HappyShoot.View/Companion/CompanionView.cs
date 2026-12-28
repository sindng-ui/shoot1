using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.CharacterMotion;
using HappyShoot.View.Config;
using HappyShoot.View.Monsters;
using HappyShoot.View.Projectiles;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Companion
{
    /// <summary>
    /// Presentation View for an AI companion (Warrior, Ranger, or Wizard).
    /// Delegates O(k) SpatialGrid2D targeting/combat to CompanionCombatResolver
    /// and shares full 4-beat cute chibi motion choreography via HeroCharacterRigView.
    /// </summary>
    public class CompanionView : MonoBehaviour
    {
        public CompanionEntity Entity { get; private set; }
        public bool IsSideScrollMode { get; set; }
        public bool IsMountedOnCarriage { get; set; }
        public HeroCharacterRigView RigView => _rigView;
        public bool IsMeleeChasing => _isMeleeChasing;
        public Vector2 CurrentVelocity => _currentVelocity;

        private Player.PlayerView _playerView;
        private MonsterSpawnerView _spawnerView;
        private ProjectileManagerView _projManager;
        private EventBus _eventBus;
        private CompanionManagerView _companionManager;
        private SideScroll.SideScrollPlatformManager _sideScrollPlatformManager;

        public void SetSideScrollPlatformManager(SideScroll.SideScrollPlatformManager platformManager) => _sideScrollPlatformManager = platformManager;
        public void SetCompanionManager(CompanionManagerView manager) => _companionManager = manager;
        public void TickMovementForTests(float dt, CompanionTuningConfig compCfg = null) => UpdatePositionAndAnimation(dt, compCfg);

        public void ResetLocomotionState()
        {
            _lastPos = transform.position;
            _isRegrouping = false;
            _isMeleeChasing = false;
            _currentVelocity = Vector2.zero;
        }

        private HeroCharacterRigView _rigView;
        private CompanionSpeechBubbleView _speechBubble;

        private const float TargetRescanInterval = 0.10f;

        private Vector2 _formationOffset;
        private Vector3 _lastPos;
        private MonsterEntity _currentTarget;
        private float _targetScanTimer;
        private SkillConfigData _activeSkillCfg;
        private System.Action<float> _cachedOnSlashTriggered;
        private System.Action<string, Vector2, int> _cachedOnSkillVisualTriggered;
        private bool _isRegrouping;
        private bool _isMeleeChasing;
        private Vector2 _currentVelocity;
        private Vector3 _regroupTarget;
        private CompanionTacticsMode _lastTacticsMode = CompanionTacticsMode.Assault;

        public void Initialize(
            CompanionEntity entity,
            Player.PlayerView playerView,
            MonsterSpawnerView spawnerView,
            ProjectileManagerView projManager,
            EventBus eventBus)
        {
            Entity = entity;
            _playerView = playerView;
            _spawnerView = spawnerView;
            _projManager = projManager;
            _eventBus = eventBus;

            _formationOffset = Entity.Type switch
            {
                CompanionType.Warrior => new Vector2(-1.95f, 0.55f),
                CompanionType.Ranger => new Vector2(1.95f, -0.65f),
                CompanionType.Wizard => new Vector2(0f, -1.85f),
                _ => new Vector2(-1.95f, 0.55f)
            };

            _eventBus?.Subscribe<CompanionRoleAbilityTriggeredEvent>(OnRoleAbilityTriggered);
            _eventBus?.Subscribe<PlayerLevelUpEvent>(OnPlayerLevelUp);
            _eventBus?.Subscribe<GameStateChangedEvent>(OnGameStateChanged);
            _cachedOnSlashTriggered = HandleSlashTriggered;
            _cachedOnSkillVisualTriggered = HandleSkillVisualTriggered;
            BuildVisuals();
        }

        private void OnDestroy()
        {
            _eventBus?.Unsubscribe<CompanionRoleAbilityTriggeredEvent>(OnRoleAbilityTriggered);
            _eventBus?.Unsubscribe<PlayerLevelUpEvent>(OnPlayerLevelUp);
            _eventBus?.Unsubscribe<GameStateChangedEvent>(OnGameStateChanged);
        }

        private void OnPlayerLevelUp(PlayerLevelUpEvent evt) => _rigView?.TriggerHappyExpression(1.5f);

        private void OnGameStateChanged(GameStateChangedEvent evt)
        {
            if (evt.NewState == GameState.Victory) _rigView?.TriggerHappyExpression(4.0f);
        }

        public void ShowBanter(string message, Color themeColor)
        {
            _speechBubble?.ShowMessage(message, themeColor);
        }

        private void OnRoleAbilityTriggered(CompanionRoleAbilityTriggeredEvent evt)
        {
            if (Entity == null || evt.CompanionType != Entity.Type || _speechBubble == null) return;
            _rigView?.TriggerHappyExpression(1.1f);
            (string msg, Color col) = evt.Role switch
            {
                CompanionRole.Tank => ("이쪽을 봐라! 도발!", new Color(1.0f, 0.72f, 0.25f)),
                CompanionRole.Dps => ("약점 포착! 집중 사격!", new Color(1.0f, 0.42f, 0.75f)),
                CompanionRole.Support => ("비전 가속! 체력 회복!", new Color(0.40f, 0.92f, 1.0f)),
                _ => ("전술 지원!", Color.white)
            };
            _speechBubble.ShowMessage(msg, col);
        }

        private CharacterClassType GetCompanionClassType() => Entity.Type switch
        {
            CompanionType.Warrior => CharacterClassType.Warrior,
            CompanionType.Ranger => CharacterClassType.Ranger,
            CompanionType.Wizard => CharacterClassType.Wizard,
            _ => CharacterClassType.Warrior
        };

        private void BuildVisuals()
        {
            var charClass = GetCompanionClassType();

            _rigView = gameObject.AddComponent<HeroCharacterRigView>();
            _rigView.Initialize(charClass, isPlayer: false);

            var bubbleGo = new GameObject("SpeechBubble");
            _speechBubble = bubbleGo.AddComponent<CompanionSpeechBubbleView>();
            _speechBubble.Initialize(transform);

            _lastPos = transform.position;
            RefreshCharacterScaleFromConfig();
        }

        public void ApplyCharacterScale(float scaleMultiplier) => _rigView?.ApplyCharacterScale(scaleMultiplier);

        public void RefreshCharacterScaleFromConfig()
        {
            var cfg = SkillConfigRepository.Instance.GetConfig()?.CharacterScale;
            if (cfg == null) return;
            float mul = Entity.Type switch
            {
                CompanionType.Warrior => cfg.WarriorScale,
                CompanionType.Ranger => cfg.RangerScale,
                CompanionType.Wizard => cfg.WizardScale,
                _ => 1.0f
            };
            ApplyCharacterScale(mul);
        }

        private void Update()
        {
            if (Entity == null || _playerView == null) return;

            float dt = Time.deltaTime;
            var cfg = SkillConfigRepository.Instance.GetConfig();
            var compCfg = cfg?.Companion;
            if (compCfg != null)
            {
                Entity.FinalDamageScale = compCfg.FinalDamageScale;
                Entity.PassiveScale = compCfg.PassiveScale;
            }

            if (Entity.TacticsMode != _lastTacticsMode)
            {
                _lastTacticsMode = Entity.TacticsMode;
                TriggerTacticsSpeech(_lastTacticsMode);
            }

            Entity.Update(dt);
            if (!IsSideScrollMode && !IsMountedOnCarriage && _spawnerView != null)
            {
                CompanionRoleResolver.TickRoleAbility(Entity, _playerView.Entity, _spawnerView.MonsterGrid, _eventBus);
            }
            UpdateCombat(dt, compCfg, cfg);
            _rigView?.SetWeaponVisualState(HeroWeaponTierResolver.ResolveForCompanion(Entity));
            _rigView?.SetEvolutionSnapshot(HeroStageDResolver.ResolveEvolutionForCompanion(Entity));
            UpdatePositionAndAnimation(dt, compCfg);
        }

        private void TriggerTacticsSpeech(CompanionTacticsMode mode)
        {
            if (_speechBubble == null) return;

            if (mode == CompanionTacticsMode.DefendCore)
            {
                string msg = Entity.Type switch
                {
                    CompanionType.Warrior => "코어는 내가 지킨다!",
                    CompanionType.Ranger => "코어 접근자부터 저격!",
                    CompanionType.Wizard => "마력 집중! 코어 방어!",
                    _ => "코어 수호!"
                };
                _speechBubble.ShowMessage(msg, new Color(0.35f, 0.90f, 1.0f));
            }
            else
            {
                string msg = Entity.Type switch
                {
                    CompanionType.Warrior => "적들을 쓸어버린다!",
                    CompanionType.Ranger => "자유 사격 개시!",
                    CompanionType.Wizard => "비전 마법 전개!",
                    _ => "돌격 개시!"
                };
                _speechBubble.ShowMessage(msg, new Color(1.0f, 0.65f, 0.25f));
            }
        }

        private void UpdatePositionAndAnimation(float dt, CompanionTuningConfig compCfg)
        {
            if (IsMountedOnCarriage)
            {
                ResolveCompanionFacing(Vector3.zero, out var mountedDir, out bool mountedLeft);
                if (_rigView != null)
                {
                    Vector2 lookDir = (_currentTarget != null && !_currentTarget.IsDead)
                        ? new Vector2(_currentTarget.Position.X - transform.position.x, _currentTarget.Position.Y - transform.position.y)
                        : Vector2.right;
                    if (lookDir.sqrMagnitude > 0.001f) _rigView.SetAimDirection(lookDir);
                    _rigView.UpdateTopDown(dt, Vector3.zero, mountedDir, mountedLeft, transform.position.y);
                }
                return;
            }

            Vector3 playerPos = _playerView.transform.position;
            if (IsSideScrollMode)
            {
                UpdateSideScrollMovement(dt, playerPos);
                return;
            }

            var activeCore = _spawnerView != null ? _spawnerView.ActiveCore : null;
            bool isDefendingCore = Entity.TacticsMode == CompanionTacticsMode.DefendCore &&
                                   activeCore != null && activeCore.IsActive && !activeCore.IsDead;

            Vector3 anchorPos = isDefendingCore
                ? new Vector3(activeCore.Position.X, activeCore.Position.Y, 0f)
                : playerPos;
            Vector2 formation = isDefendingCore
                ? Entity.Type switch
                {
                    CompanionType.Warrior => new Vector2(1.8f, -0.4f),
                    CompanionType.Ranger => new Vector2(-2.2f, 1.0f),
                    CompanionType.Wizard => new Vector2(0f, -2.0f),
                    _ => new Vector2(1.8f, -0.4f)
                }
                : _formationOffset;

            float distToAnchor = Vector3.Distance(anchorPos, transform.position);
            if (distToAnchor > 18f)
            {
                transform.position = anchorPos + (Vector3)formation;
                Entity.Position = new Vector2D(transform.position.x, transform.position.y);
                ResetLocomotionState();
                if (_rigView != null)
                {
                    ResolveCompanionFacing(Vector3.zero, out var warpDir, out bool warpLeft);
                    _rigView.UpdateTopDown(dt, Vector3.zero, warpDir, warpLeft, transform.position.y);
                }
                return;
            }

            float speedMult = compCfg != null ? compCfg.MoveSpeedMultiplier : 1.0f;
            float moveSpeed = ((_playerView.Entity != null) ? _playerView.Entity.Stats.MoveSpeed : 5.0f) * speedMult;
            float regroupRadius = compCfg != null ? compCfg.RegroupRadius : 5.0f;
            float arrivalDist = compCfg != null ? compCfg.RegroupArrivalDistance : 2.6f;

            if (!_isRegrouping && distToAnchor > regroupRadius)
            {
                _isRegrouping = true;
                _regroupTarget = anchorPos + (Vector3)formation;
            }
            else if (_isRegrouping && distToAnchor < arrivalDist)
            {
                _isRegrouping = false;
            }

            Vector3 moveTargetPos = transform.position;
            bool shouldMove = false;
            if (_isRegrouping)
            {
                _isMeleeChasing = false;
                _regroupTarget = anchorPos + (Vector3)formation;
                moveTargetPos = _regroupTarget;
                shouldMove = true;
            }
            else if (_currentTarget != null && !_currentTarget.IsDead && Entity.Type == CompanionType.Warrior)
            {
                Vector3 monsterPos = new Vector3(_currentTarget.Position.X, _currentTarget.Position.Y, 0f);
                float distToMonster = Vector3.Distance(monsterPos, transform.position);
                _isMeleeChasing = CompanionLocomotionHelper.EvaluateMeleeChase(_isMeleeChasing, distToMonster);
                if (_isMeleeChasing)
                {
                    moveTargetPos = monsterPos;
                    shouldMove = true;
                }
            }
            else
            {
                _isMeleeChasing = false;
            }

            Vector2 sepVel = CompanionLocomotionHelper.ComputeSeparationVelocity(
                transform.position, playerPos, this, _companionManager, moveSpeed);
            transform.position = CompanionLocomotionHelper.StepSmoothedPosition(
                transform.position, moveTargetPos, shouldMove, moveSpeed, dt, sepVel, ref _currentVelocity);
            Entity.Position = new Vector2D(transform.position.x, transform.position.y);

            Vector3 deltaMove = transform.position - _lastPos;
            _lastPos = transform.position;

            ResolveCompanionFacing(deltaMove, out var viewDir, out bool faceLeft);
            if (_rigView != null)
            {
                Vector2 lookDir = (_currentTarget != null && !_currentTarget.IsDead)
                    ? new Vector2(_currentTarget.Position.X - transform.position.x, _currentTarget.Position.Y - transform.position.y)
                    : new Vector2(deltaMove.x, deltaMove.y);
                if (lookDir.sqrMagnitude > 0.001f) _rigView.SetAimDirection(lookDir);
                _rigView.UpdateTopDown(dt, deltaMove, viewDir, faceLeft, transform.position.y);
            }
        }

        private void ResolveCompanionFacing(Vector3 deltaMove, out HeroSpriteHelper.ViewDirection viewDir, out bool faceLeft)
        {
            bool currentLeft = _rigView != null && _rigView.IsFacingLeft;
            CompanionLocomotionHelper.ResolveFacing(deltaMove, transform.position, _currentTarget, currentLeft, out viewDir, out faceLeft);
        }

        private void UpdateSideScrollMovement(float dt, Vector3 playerPos)
        {
            float distToWizardX = Mathf.Abs(playerPos.x - transform.position.x);
            float sideSpeed = (_playerView.Entity != null) ? _playerView.Entity.Stats.MoveSpeed : 5.0f;
            float moveX = transform.position.x;
            bool isWalking = false;

            if (distToWizardX > 4.5f) _isRegrouping = true;
            else if (distToWizardX < 2.0f) _isRegrouping = false;

            if (_isRegrouping)
            {
                float targetX = playerPos.x + (Entity.Type == CompanionType.Warrior ? 1.5f : -1.5f);
                moveX = Mathf.MoveTowards(transform.position.x, targetX, sideSpeed * dt);
                isWalking = true;
            }
            else if (_currentTarget != null && !_currentTarget.IsDead)
            {
                float monsterX = _currentTarget.Position.X;
                if (Mathf.Abs(monsterX - playerPos.x) <= 5.0f)
                {
                    float targetX = Entity.Type == CompanionType.Warrior
                        ? monsterX
                        : (transform.position.x < monsterX ? monsterX - 2.5f : monsterX + 2.5f);
                    moveX = Mathf.MoveTowards(transform.position.x, targetX, sideSpeed * dt);
                    isWalking = true;
                }
            }

            float targetGroundY = _sideScrollPlatformManager != null
                ? _sideScrollPlatformManager.GetHighestSurfaceYAt(moveX)
                : -1.8f;

            float sideHop = _rigView != null ? _rigView.AdvanceSideScrollBob(isWalking, dt) : 0f;
            float currentBaseY = Mathf.MoveTowards(transform.position.y - sideHop, targetGroundY, 12.0f * dt);

            float prevX = transform.position.x;
            Vector3 prevPos = transform.position;
            transform.position = new Vector3(moveX, currentBaseY + sideHop, 0f);
            Entity.Position = new Vector2D(moveX, currentBaseY);

            if (_rigView != null)
            {
                bool faceLeft = Mathf.Abs(moveX - prevX) > 0.001f ? (moveX < prevX) : _rigView.IsFacingLeft;
                Vector3 sideDelta = transform.position - prevPos;
                _rigView.UpdateTopDown(dt, sideDelta, HeroSpriteHelper.ViewDirection.Side, faceLeft, currentBaseY);
            }
        }

        private void UpdateCombat(float dt, CompanionTuningConfig compCfg, SkillConfigData cfg)
        {
            if (_spawnerView == null || Entity == null || Entity.Skills == null || Entity.Skills.Count == 0) return;

            float range = Entity.Type switch
            {
                CompanionType.Warrior => compCfg != null ? compCfg.WarriorEngageRange : 3.8f,
                CompanionType.Wizard => 10.0f,
                _ => compCfg != null ? compCfg.RangerSnipingRange : 12.0f
            };

            // Throttle expensive SpatialGrid2D target scans to 10Hz while immediately re-acquiring if current target dies or goes out of range
            _targetScanTimer -= dt;
            bool needRescan = _targetScanTimer <= 0f || _currentTarget == null || !_currentTarget.IsActive || _currentTarget.IsDead;
            if (!needRescan)
            {
                float dx = _currentTarget.Position.X - Entity.Position.X;
                float dy = _currentTarget.Position.Y - Entity.Position.Y;
                if ((dx * dx + dy * dy) > (range * range * 1.25f)) needRescan = true;
            }

            if (needRescan)
            {
                _targetScanTimer = TargetRescanInterval;
                bool protectWizard = compCfg != null && compCfg.PrioritizeProtectWizard;
                Vector2D ownerPos = (_playerView != null && _playerView.Entity != null) ? _playerView.Entity.Position : Entity.Position;
                _currentTarget = CompanionCombatResolver.FindBestTarget(
                    Entity, ownerPos, _spawnerView.ActiveCore, range, protectWizard, _spawnerView.MonsterGrid);
            }

            if (_currentTarget == null || !_currentTarget.IsActive || _currentTarget.IsDead) return;

            Vector2 attackDir = new Vector2(
                _currentTarget.Position.X - Entity.Position.X,
                _currentTarget.Position.Y - Entity.Position.Y).normalized;

            var motionCfg = CharacterMotionRuntime.ActiveConfig;
            float leadSeconds = motionCfg.GetClampedLeadSeconds();
            _activeSkillCfg = cfg;

            for (int i = 0; i < Entity.Skills.Count; i++)
            {
                var skillInstance = Entity.Skills[i];
                if (!skillInstance.IsReady)
                {
                    if (motionCfg.EnablePreAnticipation && motionCfg.EnableCompanionFullMotion && skillInstance.TryConsumeAnticipation(leadSeconds))
                    {
                        _rigView?.TriggerAnticipation(skillInstance.SkillId, attackDir, leadSeconds);
                    }
                    continue;
                }

                float baseCd = GetSkillBaseCooldown(skillInstance.SkillId, cfg);
                skillInstance.Trigger(Entity.CalculateEffectiveCooldown(baseCd));

                CompanionSkillExecutor.ExecuteSkill(
                    skillInstance.SkillId,
                    skillInstance.Level,
                    Entity,
                    attackDir,
                    _spawnerView,
                    _projManager,
                    _eventBus,
                    onSlashTriggered: _cachedOnSlashTriggered,
                    companionTransform: transform,
                    onSkillVisualTriggered: _cachedOnSkillVisualTriggered);
                break;
            }
        }

        private void HandleSlashTriggered(float angle)
        {
            if (_rigView == null || _activeSkillCfg == null || Entity == null) return;
            _rigView.TriggerWarriorSlash(angle, _activeSkillCfg.Slash.ArcAngle, _activeSkillCfg.Slash.Radius * Entity.GetEffectiveAreaMultiplier(), isBloodEater: false);
        }

        private void HandleSkillVisualTriggered(string sid, Vector2 dir, int count)
        {
            if (_rigView == null || _activeSkillCfg == null || Entity == null) return;
            _rigView.TriggerSkillVisual(sid, dir, _activeSkillCfg.Slash.Radius * Entity.GetEffectiveAreaMultiplier(), _activeSkillCfg.Slash.ArcAngle, count, isEvolved: false);
        }

        private static float GetSkillBaseCooldown(string skillId, SkillConfigData cfg) => skillId switch
        {
            SkillIds.Slash => cfg.Slash.Cooldown,
            SkillIds.GroundStomp => cfg.GroundStomp.Cooldown,
            SkillIds.Whirlwind => cfg.Whirlwind.Cooldown,
            SkillIds.Bow => cfg.Bow.Cooldown,
            SkillIds.Glaive => cfg.Glaive.Cooldown,
            SkillIds.ArrowRain => cfg.ArrowRain.Cooldown,
            SkillIds.Fireball => cfg.Fireball.Cooldown,
            SkillIds.Blizzard => cfg.Blizzard.Cooldown,
            SkillIds.ChainLightning => cfg.ChainLightning.Cooldown,
            _ => 1.0f
        };
    }
}

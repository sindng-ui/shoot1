using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Config;
using HappyShoot.View.Monsters;
using HappyShoot.View.Projectiles;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Companion
{
    /// <summary>
    /// Presentation View for an AI companion (Warrior, Ranger, or Wizard).
    /// Delegates O(k) SpatialGrid2D targeting and skill combat to Domain CompanionCombatResolver,
    /// and bobbing/weapon animation to CompanionVisualAnimator.
    /// </summary>
    public class CompanionView : MonoBehaviour
    {
        public CompanionEntity Entity { get; private set; }
        public bool IsSideScrollMode { get; set; }
        public bool IsMountedOnCarriage { get; set; }

        private Player.PlayerView _playerView;
        private MonsterSpawnerView _spawnerView;
        private ProjectileManagerView _projManager;
        private EventBus _eventBus;

        private SpriteRenderer _bodySr;
        private CompanionSlashEffect _slashEffect;
        private CompanionVisualAnimator _animator;
        private CompanionSpeechBubbleView _speechBubble;

        private Vector2 _formationOffset;
        private Vector3 _lastPos;
        private MonsterEntity _currentTarget;
        private bool _isRegrouping;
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
            BuildVisuals();
        }

        private void OnDestroy()
        {
            _eventBus?.Unsubscribe<CompanionRoleAbilityTriggeredEvent>(OnRoleAbilityTriggered);
        }

        private void OnRoleAbilityTriggered(CompanionRoleAbilityTriggeredEvent evt)
        {
            if (Entity == null || evt.CompanionType != Entity.Type || _speechBubble == null) return;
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

            var bodyVisualGo = new GameObject("BodyVisual");
            bodyVisualGo.transform.SetParent(transform, false);
            bodyVisualGo.transform.localScale = Vector3.one * 1.5f;
            _bodySr = bodyVisualGo.AddComponent<SpriteRenderer>();
            _bodySr.sprite = HeroSpriteHelper.GetHeroSprite(charClass, HeroSpriteHelper.ViewDirection.Front, 32);
            SortingLayerHelper.ApplyActorYSort(_bodySr, transform.position.y, 0);

            var shadowGo = new GameObject("BlobShadow");
            shadowGo.transform.SetParent(transform, false);
            shadowGo.transform.localPosition = new Vector3(0f, -0.36f, 0f);
            shadowGo.transform.localScale = new Vector3(1.6f, 0.8f, 1f);
            var shadowSr = shadowGo.AddComponent<SpriteRenderer>();
            shadowSr.sprite = SpriteHelper.GetOrCreateBlobShadowSprite();
            SortingLayerHelper.ApplyLayer(shadowSr, SortingLayerHelper.GroundDecalId, 0);

            var weaponPivotGo = new GameObject("WeaponPivot");
            weaponPivotGo.transform.SetParent(transform, false);
            weaponPivotGo.transform.localPosition = new Vector3(0.25f, -0.05f, 0f);

            var weaponGo = new GameObject("WeaponSprite");
            weaponGo.transform.SetParent(weaponPivotGo.transform, false);
            weaponGo.transform.localPosition = Vector3.zero;
            weaponGo.transform.localScale = Vector3.one * 1.3f;
            var weaponSr = weaponGo.AddComponent<SpriteRenderer>();
            weaponSr.sprite = HeroSpriteHelper.GetWeaponSprite(charClass, 32);
            SortingLayerHelper.ApplyActorYSort(weaponSr, transform.position.y, 1);

            if (Entity.Type == CompanionType.Warrior)
            {
                _slashEffect = gameObject.AddComponent<CompanionSlashEffect>();
                _slashEffect.Initialize(weaponPivotGo, weaponSr, _bodySr);
            }

            var bubbleGo = new GameObject("SpeechBubble");
            _speechBubble = bubbleGo.AddComponent<CompanionSpeechBubbleView>();
            _speechBubble.Initialize(transform);

            _animator = new CompanionVisualAnimator(
                transform, bodyVisualGo, _bodySr, shadowGo, weaponPivotGo, weaponSr, _slashEffect, Entity.Type, charClass);

            _lastPos = transform.position;
            RefreshCharacterScaleFromConfig();
        }

        public void ApplyCharacterScale(float scaleMultiplier) => _animator?.SetScale(scaleMultiplier);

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
            UpdateCombat(compCfg, cfg);
            UpdatePositionAndAnimation(dt, compCfg);
            SortingLayerHelper.ApplyActorYSort(_bodySr, transform.position.y, 0);
            _slashEffect?.UpdateSlash(dt);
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
            if (IsMountedOnCarriage) return;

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
                _lastPos = transform.position;
                _isRegrouping = false;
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
                _regroupTarget = anchorPos + (Vector3)formation;
                moveTargetPos = _regroupTarget;
                shouldMove = true;
            }
            else if (_currentTarget != null && !_currentTarget.IsDead && Entity.Type == CompanionType.Warrior)
            {
                Vector3 monsterPos = new Vector3(_currentTarget.Position.X, _currentTarget.Position.Y, 0f);
                if (Vector3.Distance(monsterPos, transform.position) > 1.5f)
                {
                    moveTargetPos = monsterPos;
                    shouldMove = true;
                }
            }

            if (shouldMove)
            {
                transform.position = Vector3.MoveTowards(transform.position, moveTargetPos, moveSpeed * dt);
            }
            Entity.Position = new Vector2D(transform.position.x, transform.position.y);

            Vector3 deltaMove = transform.position - _lastPos;
            _lastPos = transform.position;
            _animator?.UpdateTopDownAnimation(dt, deltaMove, _currentTarget);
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

            float targetGroundY = SideScroll.SideScrollPlatformManager.Instance != null
                ? SideScroll.SideScrollPlatformManager.Instance.GetHighestSurfaceYAt(moveX)
                : -1.8f;

            float sideHop = _animator != null ? _animator.AdvanceSideScrollBob(isWalking, dt) : 0f;
            float currentBaseY = Mathf.MoveTowards(transform.position.y - sideHop, targetGroundY, 12.0f * dt);

            float prevX = transform.position.x;
            transform.position = new Vector3(moveX, currentBaseY + sideHop, 0f);
            Entity.Position = new Vector2D(moveX, currentBaseY);

            if (_bodySr != null && Mathf.Abs(moveX - prevX) > 0.001f)
                _bodySr.flipX = moveX < prevX;
        }

        private void UpdateCombat(CompanionTuningConfig compCfg, SkillConfigData cfg)
        {
            if (_spawnerView == null || Entity == null || Entity.Skills == null || Entity.Skills.Count == 0) return;

            float range = Entity.Type switch
            {
                CompanionType.Warrior => compCfg != null ? compCfg.WarriorEngageRange : 3.8f,
                CompanionType.Wizard => 10.0f,
                _ => compCfg != null ? compCfg.RangerSnipingRange : 12.0f
            };

            bool protectWizard = compCfg != null && compCfg.PrioritizeProtectWizard;
            Vector2D ownerPos = (_playerView != null && _playerView.Entity != null) ? _playerView.Entity.Position : Entity.Position;
            _currentTarget = CompanionCombatResolver.FindBestTarget(
                Entity, ownerPos, _spawnerView.ActiveCore, range, protectWizard, _spawnerView.MonsterGrid);

            if (_currentTarget == null || _currentTarget.IsDead) return;

            Vector2 attackDir = new Vector2(
                _currentTarget.Position.X - Entity.Position.X,
                _currentTarget.Position.Y - Entity.Position.Y).normalized;

            for (int i = 0; i < Entity.Skills.Count; i++)
            {
                var skillInstance = Entity.Skills[i];
                if (!skillInstance.IsReady) continue;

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
                    onSlashTriggered: angle => _slashEffect?.TriggerSlash(angle),
                    companionTransform: transform);
                break;
            }
        }

        private static float GetSkillBaseCooldown(string skillId, SkillConfigData cfg) => skillId switch
        {
            "slash" => cfg.Slash.Cooldown,
            "ground_stomp" => cfg.GroundStomp.Cooldown,
            "whirlwind" => cfg.Whirlwind.Cooldown,
            "bow" => cfg.Bow.Cooldown,
            "glaive" => cfg.Glaive.Cooldown,
            "arrow_rain" => cfg.ArrowRain.Cooldown,
            "fireball" => cfg.Fireball.Cooldown,
            "blizzard" => cfg.Blizzard.Cooldown,
            "chain_lightning" => cfg.ChainLightning.Cooldown,
            _ => 1.0f
        };
    }
}

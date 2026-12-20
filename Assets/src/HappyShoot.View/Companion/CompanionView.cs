using System.Collections.Generic;
using UnityEngine;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Audio;
using HappyShoot.View.Config;
using HappyShoot.View.Monsters;
using HappyShoot.View.Projectiles;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Companion
{
    /// <summary>
    /// View component for an AI companion (Warrior or Ranger) escorting the Wizard.
    /// Manages formation tracking, walking bobbing, auto-targeting, and combat skills.
    /// Strictly modular and under 500 lines.
    /// </summary>
    public class CompanionView : MonoBehaviour
    {
        public CompanionEntity Entity { get; private set; }

        private Player.PlayerView _playerView;
        private MonsterSpawnerView _spawnerView;
        private ProjectileManagerView _projManager;
        private EventBus _eventBus;

        private GameObject _bodyVisualGo;
        private SpriteRenderer _bodySr;
        private GameObject _shadowGo;
        private SpriteRenderer _shadowSr;
        private GameObject _weaponPivotGo;
        private SpriteRenderer _weaponSr;
        private CompanionSlashEffect _slashEffect;

        private Vector2 _formationOffset;
        private Vector3 _lastPos;
        private float _walkBobTimer;
        private MonsterEntity _currentTarget;
        private HeroSpriteHelper.ViewDirection _currentViewDir = HeroSpriteHelper.ViewDirection.Front;
        private bool _isRegrouping = false;
        private Vector3 _regroupTarget;
        private float _charScaleMultiplier = 1.0f;
        private CompanionSpeechBubbleView _speechBubble;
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

            BuildVisuals();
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

            // 1. Root Body Visual (Scale 1.5x - Identical to PlayerView)
            _bodyVisualGo = new GameObject("BodyVisual");
            _bodyVisualGo.transform.SetParent(transform, false);
            _bodyVisualGo.transform.localScale = Vector3.one * 1.5f;

            _bodySr = _bodyVisualGo.AddComponent<SpriteRenderer>();
            _bodySr.sprite = HeroSpriteHelper.GetHeroSprite(charClass, HeroSpriteHelper.ViewDirection.Front, 32);
            SortingLayerHelper.ApplyActorYSort(_bodySr, transform.position.y, 0);

            // 2. 2.5D Blob Shadow (Identical to PlayerView)
            _shadowGo = new GameObject("BlobShadow");
            _shadowGo.transform.SetParent(transform, false);
            _shadowGo.transform.localPosition = new Vector3(0f, -0.36f, 0f);
            _shadowGo.transform.localScale = new Vector3(1.6f, 0.8f, 1f);
            _shadowSr = _shadowGo.AddComponent<SpriteRenderer>();
            _shadowSr.sprite = SpriteHelper.GetOrCreateBlobShadowSprite();
            SortingLayerHelper.ApplyLayer(_shadowSr, SortingLayerHelper.GroundDecalId, 0);

            // 3. Weapon Visual (Scale 1.3x - Identical to PlayerView)
            _weaponPivotGo = new GameObject("WeaponPivot");
            _weaponPivotGo.transform.SetParent(transform, false);
            _weaponPivotGo.transform.localPosition = new Vector3(0.25f, -0.05f, 0f);

            var weaponGo = new GameObject("WeaponSprite");
            weaponGo.transform.SetParent(_weaponPivotGo.transform, false);
            weaponGo.transform.localPosition = Vector3.zero;
            weaponGo.transform.localScale = Vector3.one * 1.3f;

            _weaponSr = weaponGo.AddComponent<SpriteRenderer>();
            _weaponSr.sprite = HeroSpriteHelper.GetWeaponSprite(charClass, 32);
            SortingLayerHelper.ApplyActorYSort(_weaponSr, transform.position.y, 1);

            // 4. Slash Visualizer for Warrior
            if (Entity.Type == CompanionType.Warrior)
            {
                _slashEffect = gameObject.AddComponent<CompanionSlashEffect>();
                _slashEffect.Initialize(_weaponPivotGo, _weaponSr, _bodySr);
            }

            // 5. Overhead Tactical Speech Bubble
            var bubbleGo = new GameObject("SpeechBubble");
            _speechBubble = bubbleGo.AddComponent<CompanionSpeechBubbleView>();
            _speechBubble.Initialize(transform);

            _lastPos = transform.position;
            RefreshCharacterScaleFromConfig();
        }

        public void ApplyCharacterScale(float scaleMultiplier)
        {
            _charScaleMultiplier = Mathf.Max(0.5f, scaleMultiplier);
            if (_bodyVisualGo != null) _bodyVisualGo.transform.localScale = Vector3.one * (1.5f * _charScaleMultiplier);
            if (_weaponSr != null && _weaponSr.transform != null) _weaponSr.transform.localScale = Vector3.one * (1.3f * _charScaleMultiplier);
            if (_shadowGo != null) _shadowGo.transform.localScale = new Vector3(1.6f * _charScaleMultiplier, 0.8f * _charScaleMultiplier, 1f);
        }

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

            // Check tactical stance mode change and trigger dynamic overhead speech
            if (Entity.TacticsMode != _lastTacticsMode)
            {
                _lastTacticsMode = Entity.TacticsMode;
                TriggerTacticsSpeech(_lastTacticsMode);
            }

            Entity.Update(dt);

            UpdateCombat(dt, compCfg);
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

        public bool IsSideScrollMode { get; set; }
        public bool IsMountedOnCarriage { get; set; }

        private void UpdatePositionAndAnimation(float dt, CompanionTuningConfig compCfg)
        {
            if (IsMountedOnCarriage) return;

            Vector3 playerPos = _playerView.transform.position;

            if (IsSideScrollMode)
            {
                // Free-Roam AI: Never glued to Wizard, roams freely within 4.5m of Wizard
                float distToWizardX = Mathf.Abs(playerPos.x - transform.position.x);
                float sideSpeed = ((_playerView.Entity != null) ? _playerView.Entity.Stats.MoveSpeed : 5.0f);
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
                    float monsterX = (float)_currentTarget.Position.X;
                    if (Mathf.Abs(monsterX - playerPos.x) <= 5.0f)
                    {
                        float targetX = Entity.Type == CompanionType.Warrior ? monsterX : (transform.position.x < monsterX ? monsterX - 2.5f : monsterX + 2.5f);
                        moveX = Mathf.MoveTowards(transform.position.x, targetX, sideSpeed * dt);
                        isWalking = true;
                    }
                }

                // Dynamic variable platform surface detection
                float targetGroundY = SideScroll.SideScrollPlatformManager.Instance != null
                    ? SideScroll.SideScrollPlatformManager.Instance.GetHighestSurfaceYAt(moveX)
                    : -1.8f;

                float sideHop = 0f;
                if (isWalking)
                {
                    _walkBobTimer += dt * 14f;
                    sideHop = Mathf.Abs(Mathf.Sin(_walkBobTimer)) * 0.12f;
                }

                float currentBaseY = Mathf.MoveTowards(transform.position.y - sideHop, targetGroundY, 12.0f * dt);
                float finalY = currentBaseY + sideHop;

                float prevX = transform.position.x;
                transform.position = new Vector3(moveX, finalY, 0f);
                Entity.Position = new Vector2D(moveX, currentBaseY);

                if (_bodySr != null && Mathf.Abs(moveX - prevX) > 0.001f)
                    _bodySr.flipX = (moveX < prevX);
                return;
            }

            var activeCore = _spawnerView != null ? _spawnerView.ActiveCore : null;
            bool isDefendingCore = (Entity.TacticsMode == CompanionTacticsMode.DefendCore) &&
                                   (activeCore != null && activeCore.IsActive && !activeCore.IsDead);

            Vector3 anchorPos;
            Vector2 formation;

            if (isDefendingCore)
            {
                anchorPos = new Vector3((float)activeCore.Position.X, (float)activeCore.Position.Y, 0f);
                // Warrior guards front-right of the core; Ranger provides sniper overwatch from upper-left
                formation = Entity.Type switch
                {
                    CompanionType.Warrior => new Vector2(1.8f, -0.4f),
                    CompanionType.Ranger => new Vector2(-2.2f, 1.0f),
                    CompanionType.Wizard => new Vector2(0f, -2.0f),
                    _ => new Vector2(1.8f, -0.4f)
                };
            }
            else
            {
                anchorPos = playerPos;
                formation = _formationOffset;
            }

            float distToAnchor = Vector3.Distance(anchorPos, transform.position);

            // 1. 긴급 워프 (너무 멀리 화면 밖으로 벗어난 경우에만)
            if (distToAnchor > 18f)
            {
                transform.position = anchorPos + (Vector3)formation;
                _lastPos = transform.position;
                _isRegrouping = false;
                return;
            }

            // 샌드박스 튜닝 파라미터 적용 (이속 배율, 재합류 반경, 안착 거리)
            float speedMult = compCfg != null ? compCfg.MoveSpeedMultiplier : 1.0f;
            float moveSpeed = ((_playerView.Entity != null) ? _playerView.Entity.Stats.MoveSpeed : 5.0f) * speedMult;
            float regroupRadius = compCfg != null ? compCfg.RegroupRadius : 5.0f;
            float arrivalDist = compCfg != null ? compCfg.RegroupArrivalDistance : 2.6f;

            // 2. 재합류(Regroup) 상태 판정
            if (!_isRegrouping && distToAnchor > regroupRadius)
            {
                _isRegrouping = true;
                _regroupTarget = anchorPos + (Vector3)formation;
            }
            else if (_isRegrouping && distToAnchor < arrivalDist)
            {
                _isRegrouping = false;
            }

            Vector3 moveTargetPos = transform.position; // 기본은 제자리 대기
            bool shouldMove = false;

            if (_isRegrouping)
            {
                _regroupTarget = anchorPos + (Vector3)formation;
                moveTargetPos = _regroupTarget;
                shouldMove = true;
            }
            else
            {
                // [평소: 유저가 조종하지 않는 완전 독립 AI 캐릭터 - 절대 마법사에게 딸려가지 않음]
                if (_currentTarget != null && !_currentTarget.IsDead)
                {
                    Vector3 monsterPos = new Vector3((float)_currentTarget.Position.X, (float)_currentTarget.Position.Y, 0f);
                    float distToMonster = Vector3.Distance(monsterPos, transform.position);

                    if (Entity.Type == CompanionType.Warrior)
                    {
                        // 전사: 몬스터가 1.5m보다 멀면 몬스터를 향해 스스로 걸어가서 공격
                        if (distToMonster > 1.5f)
                        {
                            moveTargetPos = monsterPos;
                            shouldMove = true;
                        }
                    }
                    // 궁수는 제자리에서 조준 사격
                }
            }

            // 3. 독립적 정속 보행 (마법사 걷는 속도와 100% 동일, 딸려오지 않음)
            if (shouldMove)
            {
                transform.position = Vector3.MoveTowards(transform.position, moveTargetPos, moveSpeed * dt);
            }
            Entity.Position = new Vector2D(transform.position.x, transform.position.y);

            // 4. 이동 감지 및 애니메이션
            Vector3 deltaMove = transform.position - _lastPos;
            float moveDist = deltaMove.sqrMagnitude;
            _lastPos = transform.position;
            bool isMoving = moveDist > 0.0001f;

            // 5. Brotato Movement Bobbing (마법사와 100% 동일한 통통 튀는 보빙)
            float hop = 0f;
            float baseScale = 1.5f * _charScaleMultiplier;
            if (isMoving)
            {
                _walkBobTimer += dt * 16f; // 마법사와 동일한 16f 템포
                hop = Mathf.Abs(Mathf.Sin(_walkBobTimer)) * 0.14f; // 통통 튀어오름
                float squashY = Mathf.Sin(_walkBobTimer * 2f) * 0.10f; // 착지 탄성
                float tiltZ = Mathf.Sin(_walkBobTimer) * 8.5f; // 발 디딜 때마다 좌우 락킹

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
                if (_shadowGo != null)
                {
                    _shadowGo.transform.localScale = new Vector3(1.6f * _charScaleMultiplier, 0.8f * _charScaleMultiplier, 1f);
                }
            }

            // 6. 시선 및 5방향 스프라이트 전환
            // ★ 핵심: 걸어갈 때는 무조건 걸어가는 방향(deltaMove)을 바라봄! (미끄러짐 방지)
            Vector2 aimOrMoveDir;
            bool faceLeft;

            if (isMoving && deltaMove.sqrMagnitude > 0.0001f)
            {
                aimOrMoveDir = new Vector2(deltaMove.x, deltaMove.y);
                faceLeft = (deltaMove.x < -0.01f);
            }
            else if (_currentTarget != null && !_currentTarget.IsDead)
            {
                aimOrMoveDir = new Vector2((float)(_currentTarget.Position.X - transform.position.x), (float)(_currentTarget.Position.Y - transform.position.y));
                faceLeft = (_currentTarget.Position.X < transform.position.x);
            }
            else
            {
                aimOrMoveDir = Vector2.down;
                faceLeft = false;
            }

            if (aimOrMoveDir.sqrMagnitude > 0.0001f)
            {
                float angleDeg = Mathf.Atan2(aimOrMoveDir.y, aimOrMoveDir.x) * Mathf.Rad2Deg;
                var newDir = EvaluateViewDirection(angleDeg);
                if (newDir != _currentViewDir || _bodySr.sprite == null)
                {
                    _currentViewDir = newDir;
                    _bodySr.sprite = HeroSpriteHelper.GetHeroSprite(GetCompanionClassType(), _currentViewDir, 32);
                }
            }

            if (_bodySr != null) _bodySr.flipX = faceLeft;

            // 7. 무기 포즈 (무기도 몸통 hop에 맞춰 통통 튐 & 캐릭터 스케일 비례 손 위치 동기화!)
            if (_slashEffect == null || !_slashEffect.IsSlashing)
            {
                if (_weaponPivotGo != null)
                {
                    float compHandX = (faceLeft ? -0.26f : 0.26f) * _charScaleMultiplier;
                    float compHandY = -0.08f * _charScaleMultiplier;
                    _weaponPivotGo.transform.localPosition = new Vector3(compHandX, compHandY + hop, 0f);
                    float weaponWobble = isMoving ? Mathf.Sin(_walkBobTimer) * 8f : 0f;
                    float baseRestAngle = (Entity.Type == CompanionType.Warrior)
                        ? (faceLeft ? 135f : -45f)
                        : (faceLeft ? 25f : -25f);
                    _weaponPivotGo.transform.localRotation = Quaternion.Euler(0f, 0f, baseRestAngle + weaponWobble);
                }

                if (_weaponSr != null) _weaponSr.transform.localScale = Vector3.one * (1.3f * _charScaleMultiplier);

                if (_weaponSr != null)
                {
                    _weaponSr.flipX = faceLeft;
                    bool isBack = (_currentViewDir == HeroSpriteHelper.ViewDirection.Back || _currentViewDir == HeroSpriteHelper.ViewDirection.BackDiagonal);
                    SortingLayerHelper.ApplyActorYSort(_weaponSr, transform.position.y, isBack ? -1 : 1);
                }
            }
        }

        private HeroSpriteHelper.ViewDirection EvaluateViewDirection(float angleDeg)
        {
            if (angleDeg >= -112.5f && angleDeg <= -67.5f) return HeroSpriteHelper.ViewDirection.Front;
            if ((angleDeg > -157.5f && angleDeg < -112.5f) || (angleDeg > -67.5f && angleDeg < -22.5f)) return HeroSpriteHelper.ViewDirection.FrontDiagonal;
            if (angleDeg >= 67.5f && angleDeg <= 112.5f) return HeroSpriteHelper.ViewDirection.Back;
            if ((angleDeg > 22.5f && angleDeg < 67.5f) || (angleDeg > 112.5f && angleDeg < 157.5f)) return HeroSpriteHelper.ViewDirection.BackDiagonal;
            return HeroSpriteHelper.ViewDirection.Side;
        }

        private void UpdateCombat(float dt, CompanionTuningConfig compCfg)
        {
            if (_spawnerView == null || Entity == null || Entity.Skills == null || Entity.Skills.Count == 0) return;

            float range = Entity.Type switch
            {
                CompanionType.Warrior => (compCfg != null ? compCfg.WarriorEngageRange : 3.8f),
                CompanionType.Wizard => 10.0f,
                _ => (compCfg != null ? compCfg.RangerSnipingRange : 12.0f)
            };

            bool protectWizard = compCfg != null && compCfg.PrioritizeProtectWizard;
            _currentTarget = FindClosestMonster(range, protectWizard);
            if (_currentTarget == null || _currentTarget.IsDead) return;

            var cfg = SkillConfigRepository.Instance.GetConfig();
            Vector2 attackDir = new Vector2(
                (float)(_currentTarget.Position.X - Entity.Position.X),
                (float)(_currentTarget.Position.Y - Entity.Position.Y)).normalized;

            for (int i = 0; i < Entity.Skills.Count; i++)
            {
                var skillInstance = Entity.Skills[i];
                if (!skillInstance.IsReady) continue;

                float baseCd = GetSkillBaseCooldown(skillInstance.SkillId, cfg);
                float effectiveCd = Entity.CalculateEffectiveCooldown(baseCd);
                skillInstance.Trigger(effectiveCd);

                CompanionSkillExecutor.ExecuteSkill(
                    skillInstance.SkillId,
                    skillInstance.Level,
                    Entity,
                    attackDir,
                    _spawnerView,
                    _projManager,
                    _eventBus,
                    onSlashTriggered: (angle) => _slashEffect?.TriggerSlash(angle),
                    companionTransform: transform);

                break;
            }
        }

        private float GetSkillBaseCooldown(string skillId, SkillConfigData cfg) => skillId switch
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

        private MonsterEntity FindClosestMonster(float maxRange, bool prioritizeProtectWizard)
        {
            if (_spawnerView == null) return null;
            var activeList = _spawnerView.DomainSpawner?.ActiveMonsters;
            if (activeList == null || activeList.Count == 0) return null;

            var activeCore = _spawnerView.ActiveCore;
            bool isDefendingCore = (Entity.TacticsMode == CompanionTacticsMode.DefendCore) &&
                                   (activeCore != null && activeCore.IsActive && !activeCore.IsDead);

            MonsterEntity closest = null;
            float minScore = float.MaxValue;
            Vector2D myPos = Entity.Position;
            Vector2D wizardPos = (_playerView != null && _playerView.Entity != null) ? _playerView.Entity.Position : myPos;
            Vector2D centerPos = isDefendingCore ? activeCore.Position : (prioritizeProtectWizard ? wizardPos : myPos);
            float maxRangeSqr = maxRange * maxRange;

            for (int i = 0; i < activeList.Count; i++)
            {
                var m = activeList[i];
                if (m == null || m.IsDead) continue;

                float distToMeSqr = (float)(m.Position - myPos).SqrMagnitude;
                if (distToMeSqr > maxRangeSqr) continue;

                float distToCenter = (float)(m.Position - centerPos).Magnitude;
                float score = distToCenter;

                if (isDefendingCore)
                {
                    // Siege monsters threatening the core get massive targeting priority
                    if (m.Type == MonsterType.BomberGoblin) score -= 4.0f;
                    else if (m.Type == MonsterType.BatteringRamGolem) score -= 3.5f;
                    else if (m.Type == MonsterType.BoneMortar) score -= 2.5f;
                    else if (m.Type == MonsterType.IroncladPhalanx) score -= 2.0f;
                }

                if (score < minScore)
                {
                    minScore = score;
                    closest = m;
                }
            }
            return closest;
        }
    }
}

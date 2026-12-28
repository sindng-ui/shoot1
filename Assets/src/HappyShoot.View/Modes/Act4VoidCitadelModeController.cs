using System.Collections.Generic;
using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.LevelDesign;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Spatial;
using HappyShoot.Domain.Waves;
using HappyShoot.View.Assets;
using HappyShoot.View.Flow;
using HappyShoot.View.Monsters;
using HappyShoot.View.Player;
using HappyShoot.View.Projectiles;
using HappyShoot.View.UI;
using HappyShoot.View.UI.Core;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Modes
{
    /// <summary>
    /// Dedicated IGameModeController for Act 4 (Void Citadel).
    /// Delegates wave pacing & destructible Void Rifts to Domain Act4VoidSimulation and
    /// Void Emperor Oblivion patterns to unified BossPatternDispatcher (OblivionBossPatternController).
    /// </summary>
    public sealed class Act4VoidCitadelModeController : MonoBehaviour, IGameModeController
    {
        private sealed class VoidRiftVisual
        {
            public int RiftId;
            public GameObject Root;
            public SpriteRenderer Sr;
            public Transform Tf;
        }

        private readonly Act4VoidSimulation _sim = new Act4VoidSimulation();
        private readonly WavePressureBalancer _pressureBalancer = new WavePressureBalancer();
        private readonly List<VoidRiftVisual> _riftVisuals = new List<VoidRiftVisual>(4);
        private SquadFormationDirector _squadDirector;

        private OblivionBossPatternController _oblivionPatternCtrl;
        private MidBossPatternController _executorPatternCtrl;
        private BossPatternDispatcher _bossDispatcher;

        private PlayerView _playerView;
        private PartySwitchController _partySwitchCtrl;
        private MonsterSpawnerView _spawnerView;
        private EnemyProjectileManagerView _enemyProjManager;
        private StageVictoryUiView _victoryUiView;
        private GameSessionEntity _gameSession;
        private EventBus _eventBus;
        private Sprite _circleSprite;

        private MonsterEntity _activeMidBoss;
        private MonsterEntity _activeBoss;
        private float _animTime;

        public GamePlayMode ModeId => GamePlayMode.Act4VoidCitadel;
        public GameAct DefaultAct => GameAct.Act4;
        public bool IsModeActive { get; private set; }

        public void SetBossPatternDispatcher(BossPatternDispatcher dispatcher)
        {
            _bossDispatcher = dispatcher ?? new BossPatternDispatcher();
            _oblivionPatternCtrl ??= new OblivionBossPatternController(_sim);
            _executorPatternCtrl ??= new MidBossPatternController(BossVariantId.VoidExecutor);
            _bossDispatcher.Register(_oblivionPatternCtrl);
            _bossDispatcher.Register(_executorPatternCtrl);
        }

        public void Initialize(
            PlayerView playerView,
            PartySwitchController partySwitchCtrl,
            MonsterSpawnerView spawnerView,
            EnemyProjectileManagerView enemyProjManager,
            StageVictoryUiView victoryUiView,
            GameSessionEntity gameSession,
            EventBus eventBus,
            BossPatternDispatcher bossDispatcher = null)
        {
            _playerView = playerView;
            _partySwitchCtrl = partySwitchCtrl;
            _spawnerView = spawnerView;
            _enemyProjManager = enemyProjManager;
            _victoryUiView = victoryUiView;
            _gameSession = gameSession;
            _eventBus = eventBus;
            _squadDirector = new SquadFormationDirector(eventBus: _eventBus);
            _circleSprite = SpriteHelper.GetOrCreateWarningCircleSprite(64);

            SetBossPatternDispatcher(bossDispatcher ?? _bossDispatcher);

            _eventBus?.Subscribe<BossDiedEvent>(OnBossDied);
            _eventBus?.Subscribe<FireballExplodedEvent>(OnPlayerAoEForRifts);
            _eventBus?.Subscribe<PlayerSlashExecutedEvent>(OnPlayerSlashForRifts);
            _eventBus?.Subscribe<FieldObjectActivatedEvent>(OnFieldObjectActivated);
        }

        private void OnDestroy()
        {
            ClearVisuals();
            if (_eventBus == null) return;
            _eventBus.Unsubscribe<BossDiedEvent>(OnBossDied);
            _eventBus.Unsubscribe<FireballExplodedEvent>(OnPlayerAoEForRifts);
            _eventBus.Unsubscribe<PlayerSlashExecutedEvent>(OnPlayerSlashForRifts);
            _eventBus.Unsubscribe<FieldObjectActivatedEvent>(OnFieldObjectActivated);
        }

        public void Enter(in ModeTransitionContext ctx)
        {
            ResetForNewRun();
            IsModeActive = true;
            if (_spawnerView != null) _spawnerView.IsSpawningSuppressed = false;
            ScreenTransitionView.Instance?.PlayRevealFadeIn(0.38f, new Color(0.07f, 0.03f, 0.18f, 0.92f));

            _eventBus?.Publish(new PlayBgmEvent(BgmTrackType.Act4Void, 1.0f, 0.9f));
            _eventBus?.Publish(new BattleBannerEvent(
                "Act 4: 공허 성채 최종 결전!", "공허 균열을 파괴해 전원 태그-인 쿨다운을 초기화하세요!", "portal", 3.2f, colorTheme: 2));
        }

        public void Tick(float dt)
        {
            if (!IsModeActive || dt <= 0f) return;
            if (_playerView == null || _playerView.Entity == null || _playerView.Entity.IsDead) return;
            if (_gameSession != null && !_gameSession.IsPlaying) return;

            _animTime += dt;
            Vector2D playerPos = _playerView.Entity.Position;
            _pressureBalancer.Update(dt);
            var step = _sim.Update(dt);

            if (step.PhaseAdvanced)
            {
                _eventBus?.Publish(new BattleBannerEvent(
                    $"Act 4 — Phase {step.CurrentWave} 돌입!",
                    step.CurrentWave == 2 ? "공허 내성 진입 — 곧 중간보스가 출현합니다!" : "최종 성채 돌입 — 공허 황제 오블리비온이 강림합니다!",
                    "portal", 2.6f, colorTheme: 2));
            }

            if (step.ShouldSpawnMob && _spawnerView != null && _spawnerView.ActiveViewCount < 340)
            {
                int activeRanged = WavePressureBalancer.CountActiveRangedNonBoss(_spawnerView.DomainSpawner.ActiveMonsters);
                MonsterType finalType = WavePressureBalancer.SubstituteMeleeIfRangedCapped(
                    step.MobType, activeRanged, step.CurrentWave, _spawnerView.HasActiveBoss, MonsterType.VoidStalker);
                Vector2 moveDir = _playerView.CurrentMoveDirection;
                float a = _pressureBalancer.ComputeDirectionalSpawnAngle(
                    new Vector2D(moveDir.x, moveDir.y), Random.value, Random.value);
                var scaling = MonsterScalingCalculator.GetCampaignScaling(
                    GameAct.Act4, _spawnerView.LevelSystem, _sim.ElapsedTime, isBoss: false);
                _spawnerView.SpawnScaledMonster(
                    finalType, playerPos + new Vector2D(Mathf.Cos(a) * 16f, Mathf.Sin(a) * 16f),
                    scaling.HpMultiplier, scaling.DamageMultiplier);
            }

            if (step.ShouldSpawnRift)
            {
                Vector2D riftPos = playerPos + new Vector2D(Random.Range(-7.0f, 7.0f), Random.Range(-5.0f, 5.0f));
                var rift = _sim.SpawnVoidRift(riftPos);
                if (rift != null)
                {
                    SpawnVoidRiftVisual(rift);
                    _eventBus?.Publish(new BattleBannerEvent("공허 균열 출현!", "근접/광역 공격으로 균열을 파괴하면 태그-인 쿨다운 초기화!", "portal", 2.2f, colorTheme: 2));
                }
            }

            if (_sim.ActiveRifts.Count > 0)
            {
                _sim.DamageVoidRiftsNear(playerPos, 2.6f, 160f * dt, _playerView.Entity, _partySwitchCtrl?.Party, _spawnerView?.MonsterGrid, _eventBus);
            }

            if (step.ShouldSpawnMidBoss && _spawnerView != null)
            {
                Vector2D midPos = playerPos + new Vector2D(0f, 10.5f);
                var midScaling = MonsterScalingCalculator.GetCampaignScaling(
                    GameAct.Act4, _spawnerView.LevelSystem, _sim.ElapsedTime, isBoss: true);
                _activeMidBoss = _spawnerView.SpawnBossVariant(
                    BossVariantId.VoidExecutor, midPos, midScaling.HpMultiplier, midScaling.DamageMultiplier);
                var midCtx = new BossPatternBindContext(
                    _activeMidBoss, _playerView, _enemyProjManager, _spawnerView.DomainSpawner, null, _eventBus);
                _bossDispatcher?.TryBind(in midCtx);

                _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.BossRoar, 1.20f));
                _eventBus?.Publish(new BattleBannerEvent(
                    "중간보스 출현: 공허 집행관!", "격파 시 전원 태그-인 초기화 + 공허 보물 상자 드랍!", "portal", 2.8f, colorTheme: 2));
            }

            if (step.ShouldSpawnBoss && _spawnerView != null)
            {
                Vector2D bossPos = playerPos + new Vector2D(0f, 11.0f);
                var bossScaling = MonsterScalingCalculator.GetCampaignScaling(
                    GameAct.Act4, _spawnerView.LevelSystem, _sim.ElapsedTime, isBoss: true);
                _activeBoss = _spawnerView.SpawnScaledMonster(
                    MonsterType.BossOblivionEmperor, bossPos, bossScaling.HpMultiplier, bossScaling.DamageMultiplier);
                var bindCtx = new BossPatternBindContext(
                    _activeBoss, _playerView, _enemyProjManager, _spawnerView.DomainSpawner, null, _eventBus);
                _bossDispatcher?.TryBind(in bindCtx);

                _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.BossRoar, 1.35f));
                _eventBus?.Publish(new PlayBgmEvent(BgmTrackType.BossBattle, 1.0f, 0.8f));
                _eventBus?.Publish(new BattleBannerEvent("최종 진보스: 공허 황제 오블리비온!", "모든 원정대의 힘으로 공허를 종결하세요!", "portal", 3.0f, colorTheme: 2));
            }

            _bossDispatcher?.Tick(dt);
            if (_squadDirector != null && _spawnerView != null)
            {
                var sqScaling = MonsterScalingCalculator.GetCampaignScaling(
                    GameAct.Act4, _spawnerView.LevelSystem, _sim.ElapsedTime, isBoss: false);
                MonsterSquadSpawnHelper.TryTickAndSpawnSquad(
                    _squadDirector, _spawnerView, GameAct.Act4, step.CurrentWave,
                    dt, _sim.ElapsedTime, playerPos, _playerView.CurrentMoveDirection,
                    sqScaling.HpMultiplier, sqScaling.DamageMultiplier, MonsterType.VoidStalker);
            }
            SyncVoidRiftVisuals(dt);
        }

        public void Exit()
        {
            IsModeActive = false;
            ClearVisuals();
        }

        public void ResetForNewRun()
        {
            IsModeActive = false;
            _sim.Reset();
            _pressureBalancer.Reset();
            _squadDirector?.Reset();
            _animTime = 0f;
            ClearVisuals();
        }

        private void ClearVisuals()
        {
            _activeMidBoss = null;
            _activeBoss = null;
            _bossDispatcher?.ClearAll();
            for (int i = 0; i < _riftVisuals.Count; i++)
            {
                if (_riftVisuals[i].Root != null)
                {
                    if (Application.isPlaying) Destroy(_riftVisuals[i].Root);
                    else DestroyImmediate(_riftVisuals[i].Root);
                }
            }
            _riftVisuals.Clear();
        }

        private void OnPlayerAoEForRifts(FireballExplodedEvent evt)
        {
            if (!IsModeActive) return;
            _sim.DamageVoidRiftsNear(evt.CenterPosition, evt.Radius + 1.2f, evt.Damage, _playerView?.Entity, _partySwitchCtrl?.Party, _spawnerView?.MonsterGrid, _eventBus);
        }

        private void OnPlayerSlashForRifts(PlayerSlashExecutedEvent evt)
        {
            if (!IsModeActive) return;
            _sim.DamageVoidRiftsNear(evt.CenterPosition, evt.Radius + 1.2f, 110f, _playerView?.Entity, _partySwitchCtrl?.Party, _spawnerView?.MonsterGrid, _eventBus);
        }

        private void OnFieldObjectActivated(FieldObjectActivatedEvent evt)
        {
            if (!IsModeActive || evt.Type != FieldObjectType.DimensionalStabilizer) return;
            _sim.WeakenActiveRifts(0.50f);
        }

        private void OnBossDied(BossDiedEvent evt)
        {
            if (!IsModeActive) return;
            if (_activeMidBoss != null && evt.BossId == _activeMidBoss.Id)
            {
                _activeMidBoss = null;
                _partySwitchCtrl?.Party?.ResetAllTagInCooldowns();
                _eventBus?.Publish(new BattleBannerEvent(
                    "공허 집행관 격파!", "전원 태그-인 즉시 초기화 + 공허 보물 상자 드랍!", "star", 2.6f, colorTheme: 2));
                return;
            }
            if (_activeBoss == null || evt.BossId != _activeBoss.Id) return;
            Exit();
            _spawnerView?.ClearAllMonstersAndBosses();
            _victoryUiView?.ShowVictoryPopup();
        }

        private void SpawnVoidRiftVisual(VoidRiftAnchor rift)
        {
            var go = new GameObject($"VoidRift_{rift.Id}");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(rift.Position.X, rift.Position.Y, 0f);
            go.transform.localScale = Vector3.one * 2.2f;
            var sr = go.AddComponent<SpriteRenderer>();
            Sprite customRift = BattleVfxArtCatalog.VoidRiftPortal;
            sr.sprite = customRift != null ? customRift : _circleSprite;
            sr.color = customRift != null ? new Color(0.96f, 0.94f, 1.0f, 0.94f) : new Color(0.66f, 0.24f, 1.0f, 0.88f);
            SortingLayerHelper.ApplyLayer(sr, SortingLayerHelper.VfxProjectilesId, 16);
            _riftVisuals.Add(new VoidRiftVisual { RiftId = rift.Id, Root = go, Sr = sr, Tf = go.transform });
        }

        private void SyncVoidRiftVisuals(float dt)
        {
            var active = _sim.ActiveRifts;
            for (int i = _riftVisuals.Count - 1; i >= 0; i--)
            {
                var vis = _riftVisuals[i];
                bool stillAlive = false;
                for (int j = 0; j < active.Count; j++)
                {
                    if (active[j].Id == vis.RiftId && active[j].IsActive) { stillAlive = true; break; }
                }
                if (!stillAlive)
                {
                    if (vis.Root != null)
                    {
                        if (Application.isPlaying) Destroy(vis.Root);
                        else DestroyImmediate(vis.Root);
                    }
                    _riftVisuals.RemoveAt(i);
                }
                else if (vis.Tf != null)
                {
                    float pulse = 2.0f + Mathf.Sin(_animTime * 6f) * 0.25f;
                    vis.Tf.localScale = Vector3.one * pulse;
                    vis.Tf.Rotate(0f, 0f, 90f * dt);
                }
            }
        }
    }
}

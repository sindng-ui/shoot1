using System.Collections.Generic;
using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Background;
using HappyShoot.View.Effects;
using HappyShoot.View.Monsters;
using HappyShoot.View.Player;
using HappyShoot.View.Projectiles;
using HappyShoot.View.UI;
using HappyShoot.View.UI.Core;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Modes
{
    /// <summary>
    /// Presentation orchestrator for Act 3 (Volcanic Caldera) & Act 4 (Void Citadel).
    /// Delegates wave pacing, magma pools, destructible Void Rifts, and boss attack logic to Pure C# Domain
    /// Act3VolcanoSimulation & Act4VoidSimulation (zero View combat mutations).
    /// </summary>
    public sealed class Act3Act4CampaignController : MonoBehaviour
    {
        public static Act3Act4CampaignController Instance { get; private set; }

        private sealed class MagmaPoolVisual
        {
            public GameObject Root;
            public SpriteRenderer Sr;
            public Vector2D Position;
            public float Radius;
            public float TelegraphRemaining;
            public float PoolRemaining;
        }

        private sealed class VoidRiftVisual
        {
            public int RiftId;
            public GameObject Root;
            public SpriteRenderer Sr;
            public Transform Tf;
        }

        private readonly Act3VolcanoSimulation _act3Sim = new Act3VolcanoSimulation();
        private readonly Act4VoidSimulation _act4Sim = new Act4VoidSimulation();
        private readonly PooledActiveList<MagmaPoolVisual> _magmaPools = new PooledActiveList<MagmaPoolVisual>(16);
        private readonly List<VoidRiftVisual> _riftVisuals = new List<VoidRiftVisual>(4);

        private PlayerView _playerView;
        private PartySwitchController _partySwitchCtrl;
        private MonsterSpawnerView _spawnerView;
        private EnemyProjectileManagerView _enemyProjManager;
        private StageVictoryUiView _victoryUiView;
        private GameSessionEntity _gameSession;
        private EventBus _eventBus;
        private Sprite _circleSprite;

        private bool _isAct3Active;
        private bool _isAct4Active;
        private MonsterEntity _activeCampaignBoss;
        private float _pendingCollapseTimer;
        private Vector2D _pendingCollapseCenter;
        private bool _pendingCollapseSafeInside;
        private float _animTime;

        public bool IsCampaignModeActive => _isAct3Active || _isAct4Active;

        private void Awake() => Instance = this;

        public void Initialize(
            PlayerView playerView,
            PartySwitchController partySwitchCtrl,
            MonsterSpawnerView spawnerView,
            EnemyProjectileManagerView enemyProjManager,
            StageVictoryUiView victoryUiView,
            GameSessionEntity gameSession,
            EventBus eventBus)
        {
            _playerView = playerView;
            _partySwitchCtrl = partySwitchCtrl;
            _spawnerView = spawnerView;
            _enemyProjManager = enemyProjManager;
            _victoryUiView = victoryUiView;
            _gameSession = gameSession;
            _eventBus = eventBus;
            _circleSprite = SpriteHelper.GetOrCreateWarningCircleSprite(64);

            _magmaPools.Prewarm(12, CreateMagmaPoolVisual);
            _eventBus?.Subscribe<BossDiedEvent>(OnBossDied);
            _eventBus?.Subscribe<FireballExplodedEvent>(OnPlayerAoEForRifts);
            _eventBus?.Subscribe<PlayerSlashExecutedEvent>(OnPlayerSlashForRifts);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_eventBus == null) return;
            _eventBus.Unsubscribe<BossDiedEvent>(OnBossDied);
            _eventBus.Unsubscribe<FireballExplodedEvent>(OnPlayerAoEForRifts);
            _eventBus.Unsubscribe<PlayerSlashExecutedEvent>(OnPlayerSlashForRifts);
        }

        public void StartAct3Volcano()
        {
            ClearCampaignState();
            _isAct3Active = true;
            _act3Sim.Reset();
            _gameSession?.StartAct3Volcano();
            _spawnerView?.ClearAllMonstersAndBosses();
            BackgroundManager.Instance?.SetBiomeTheme(GameAct.Act3);
            ScreenTransitionView.Instance?.PlayRevealFadeIn(0.38f, new Color(0.18f, 0.05f, 0.02f, 0.92f));

            _eventBus?.Publish(new PlayBgmEvent(BgmTrackType.Act3Volcano, 1.0f, 0.9f));
            _eventBus?.Publish(new BattleBannerEvent(
                "Act 3: 화산 심연 진입!", "용암 분출로 적에게 화상을 유도해 원소 반응을 터뜨리세요!", "fire", 3.2f, colorTheme: 1));
        }

        public void StartAct4VoidCitadel()
        {
            ClearCampaignState();
            _isAct4Active = true;
            _act4Sim.Reset();
            _gameSession?.StartAct4VoidCitadel();
            _spawnerView?.ClearAllMonstersAndBosses();
            BackgroundManager.Instance?.SetBiomeTheme(GameAct.Act4);
            ScreenTransitionView.Instance?.PlayRevealFadeIn(0.38f, new Color(0.07f, 0.03f, 0.18f, 0.92f));

            _eventBus?.Publish(new PlayBgmEvent(BgmTrackType.Act4Void, 1.0f, 0.9f));
            _eventBus?.Publish(new BattleBannerEvent(
                "Act 4: 공허 성채 최종 결전!", "공허 균열을 파괴해 전원 태그-인 쿨다운을 초기화하세요!", "portal", 3.2f, colorTheme: 2));
        }

        public void ClearCampaignState()
        {
            _isAct3Active = false;
            _isAct4Active = false;
            _activeCampaignBoss = null;
            _pendingCollapseTimer = 0f;
            _magmaPools.ReleaseAll(p => { if (p.Root != null) p.Root.SetActive(false); });
            for (int i = 0; i < _riftVisuals.Count; i++)
            {
                if (_riftVisuals[i].Root != null) Destroy(_riftVisuals[i].Root);
            }
            _riftVisuals.Clear();
        }

        private MagmaPoolVisual CreateMagmaPoolVisual(int idx)
        {
            var go = new GameObject($"Act3MagmaPool_{idx}");
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            Sprite customMagma = Phase11BArtLoader.MagmaPoolSurface;
            sr.sprite = customMagma != null ? customMagma : _circleSprite;
            SortingLayerHelper.ApplyLayer(sr, SortingLayerHelper.GroundDecalId, 18);
            go.SetActive(false);
            return new MagmaPoolVisual { Root = go, Sr = sr };
        }

        private void OnPlayerAoEForRifts(FireballExplodedEvent evt)
        {
            if (!_isAct4Active) return;
            _act4Sim.DamageVoidRiftsNear(evt.CenterPosition, evt.Radius + 1.2f, evt.Damage, _playerView?.Entity, _partySwitchCtrl?.Party, _spawnerView?.MonsterGrid, _eventBus);
        }

        private void OnPlayerSlashForRifts(PlayerSlashExecutedEvent evt)
        {
            if (!_isAct4Active) return;
            _act4Sim.DamageVoidRiftsNear(evt.CenterPosition, evt.Radius + 1.2f, 110f, _playerView?.Entity, _partySwitchCtrl?.Party, _spawnerView?.MonsterGrid, _eventBus);
        }

        private void OnBossDied(BossDiedEvent evt)
        {
            if (_isAct3Active && _activeCampaignBoss != null && evt.BossId == _activeCampaignBoss.Id)
            {
                ClearCampaignState();
                _spawnerView?.ClearAllMonstersAndBosses();
                _victoryUiView?.ShowVictoryPopup();
            }
            else if (_isAct4Active && _activeCampaignBoss != null && evt.BossId == _activeCampaignBoss.Id)
            {
                ClearCampaignState();
                _spawnerView?.ClearAllMonstersAndBosses();
                _victoryUiView?.ShowVictoryPopup();
            }
        }

        private void Update()
        {
            if (!IsCampaignModeActive || _playerView == null || _playerView.Entity == null || _playerView.Entity.IsDead)
                return;
            if (_gameSession == null || !_gameSession.IsPlaying) return;

            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            _animTime += dt;

            if (_isAct3Active) UpdateAct3(dt);
            else if (_isAct4Active) UpdateAct4(dt);
        }

        private void UpdateAct3(float dt)
        {
            Vector2D playerPos = _playerView.Entity.Position;
            var step = _act3Sim.Update(dt);

            if (step.ShouldSpawnMob && _spawnerView != null && _spawnerView.ActiveViewCount < 320)
            {
                float a = Random.Range(0f, Mathf.PI * 2f);
                _spawnerView.SpawnScaledMonster(step.MobType, playerPos + new Vector2D(Mathf.Cos(a) * 16f, Mathf.Sin(a) * 16f), 1.0f, 1.0f);
            }

            if (step.ShouldTriggerEruption)
            {
                _eventBus?.Publish(new BattleBannerEvent("화산 지진 분출!", "용암 지대를 회피하고 몬스터를 유인하세요!", "fire", 2.0f, colorTheme: 1));
                for (int i = 0; i < step.EruptionZoneCount; i++)
                {
                    Vector2D zonePos = playerPos + new Vector2D(Random.Range(-7.5f, 7.5f), Random.Range(-5.5f, 5.5f));
                    SpawnMagmaPool(zonePos, 2.5f);
                }
            }

            if (step.ShouldSpawnBoss && _spawnerView != null)
            {
                Vector2D bossPos = playerPos + new Vector2D(0f, 10.5f);
                _activeCampaignBoss = _spawnerView.SpawnScaledMonster(MonsterType.BossIgnisLord, bossPos, 1.0f, 1.0f);
                _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.BossRoar, 1.25f));
                _eventBus?.Publish(new PlayBgmEvent(BgmTrackType.BossBattle, 1.0f, 0.8f));
                _eventBus?.Publish(new BattleBannerEvent("보스 출현: 화산 군주 이그니스!", "작열하는 용암 군주를 격파하세요!", "fire", 2.8f, colorTheme: 1));
            }

            if (_activeCampaignBoss != null && _activeCampaignBoss.IsActive && !_activeCampaignBoss.IsDead)
            {
                var cmd = _act3Sim.UpdateBossPattern(_activeCampaignBoss, dt);
                if (cmd.JustEnraged)
                {
                    _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.BossRoar, 1.35f));
                    _eventBus?.Publish(new BattleBannerEvent("이그니스 화산 폭주!", "체력 50% 이하 — 공격 템포가 급격히 빨라집니다!", "warning", 2.5f, colorTheme: 1));
                }
                if (cmd.FireEightWayMagma) FireRadialProjectiles(_activeCampaignBoss.Position, 8, 5.2f, 38f, isFlame: true);
                if (cmd.DropTripleLava)
                {
                    for (int i = 0; i < 3; i++)
                        SpawnMagmaPool(playerPos + new Vector2D(Random.Range(-3.5f, 3.5f), Random.Range(-3.5f, 3.5f)), 2.8f);
                }
                if (cmd.PulseFlameRing) FireRadialProjectiles(_activeCampaignBoss.Position, 12, 6.0f, 42f, isFlame: true);
            }

            UpdateMagmaPools(dt);
        }

        private void UpdateAct4(float dt)
        {
            Vector2D playerPos = _playerView.Entity.Position;
            var step = _act4Sim.Update(dt);

            if (step.ShouldSpawnMob && _spawnerView != null && _spawnerView.ActiveViewCount < 340)
            {
                float a = Random.Range(0f, Mathf.PI * 2f);
                _spawnerView.SpawnScaledMonster(step.MobType, playerPos + new Vector2D(Mathf.Cos(a) * 16f, Mathf.Sin(a) * 16f), 1.0f, 1.0f);
            }

            if (step.ShouldSpawnRift)
            {
                Vector2D riftPos = playerPos + new Vector2D(Random.Range(-7.0f, 7.0f), Random.Range(-5.0f, 5.0f));
                var rift = _act4Sim.SpawnVoidRift(riftPos);
                if (rift != null)
                {
                    SpawnVoidRiftVisual(rift);
                    _eventBus?.Publish(new BattleBannerEvent("공허 균열 출현!", "근접/광역 공격으로 균열을 파괴하면 태그-인 쿨다운 초기화!", "portal", 2.2f, colorTheme: 2));
                }
            }

            // Proximity passive strike damage onto Void Rifts so melee/all classes can shatter them reliably
            if (_act4Sim.ActiveRifts.Count > 0)
            {
                _act4Sim.DamageVoidRiftsNear(playerPos, 2.6f, 160f * dt, _playerView.Entity, _partySwitchCtrl?.Party, _spawnerView?.MonsterGrid, _eventBus);
            }

            if (step.ShouldSpawnBoss && _spawnerView != null)
            {
                Vector2D bossPos = playerPos + new Vector2D(0f, 11.0f);
                _activeCampaignBoss = _spawnerView.SpawnScaledMonster(MonsterType.BossOblivionEmperor, bossPos, 1.0f, 1.0f);
                _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.BossRoar, 1.35f));
                _eventBus?.Publish(new PlayBgmEvent(BgmTrackType.BossBattle, 1.0f, 0.8f));
                _eventBus?.Publish(new BattleBannerEvent("최종 진보스: 공허 황제 오블리비온!", "모든 원정대의 힘으로 공허를 종결하세요!", "portal", 3.0f, colorTheme: 2));
            }

            if (_activeCampaignBoss != null && _activeCampaignBoss.IsActive && !_activeCampaignBoss.IsDead)
            {
                var cmd = _act4Sim.UpdateBossPattern(_activeCampaignBoss, dt);
                if (cmd.EnteredPhase2)
                {
                    _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.SupernovaBlast, 1.2f));
                    _eventBus?.Publish(new BattleBannerEvent("오블리비온 2페이즈: 차원 붕괴!", "안전지대 링을 확인하며 리더 스위칭으로 돌파하세요!", "warning", 2.8f, colorTheme: 2));
                }
                if (cmd.FireCrossLasers) FireRadialProjectiles(_activeCampaignBoss.Position, 8, 6.4f, 44f, isFlame: false);
                if (cmd.FireSpiralBarrage) FireRadialProjectiles(_activeCampaignBoss.Position, 12, 5.0f, 36f, isFlame: false);
                if (cmd.PulseSafeRingCollapse)
                {
                    _pendingCollapseCenter = _activeCampaignBoss.Position;
                    _pendingCollapseSafeInside = cmd.SafeInsideRing;
                    _pendingCollapseTimer = 1.5f;
                    AttackTelegraphManagerView.Instance?.SpawnCircleTelegraph(
                        new Vector2(_pendingCollapseCenter.X, _pendingCollapseCenter.Y), 6.0f, 1.5f,
                        cmd.SafeInsideRing ? new Color(0.25f, 0.95f, 0.65f, 0.85f) : new Color(0.75f, 0.22f, 1.0f, 0.85f));
                }
            }

            if (_pendingCollapseTimer > 0f)
            {
                _pendingCollapseTimer -= dt;
                if (_pendingCollapseTimer <= 0f)
                {
                    Act4VoidSimulation.ResolveSafeRingCollapse(_pendingCollapseCenter, 6.0f, _pendingCollapseSafeInside, _playerView.Entity, 55f);
                    _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.SupernovaBlast, 0.95f));
                }
            }

            SyncVoidRiftVisuals();
        }

        private void SpawnMagmaPool(Vector2D pos, float radius)
        {
            var pool = _magmaPools.Acquire(CreateMagmaPoolVisual, recycleOldestWhenFull: true);
            if (pool == null) return;
            pool.Position = pos;
            pool.Radius = radius;
            pool.TelegraphRemaining = 1.4f;
            pool.PoolRemaining = 3.0f;
            pool.Root.transform.position = new Vector3(pos.X, pos.Y, 0f);
            pool.Root.transform.localScale = new Vector3(radius * 2f, radius * 2f, 1f);
            bool hasCustomMagma = Phase11BArtLoader.MagmaPoolSurface != null;
            pool.Sr.color = hasCustomMagma ? new Color(1.0f, 0.94f, 0.88f, 0.88f) : new Color(1.0f, 0.36f, 0.08f, 0.42f);
            pool.Root.SetActive(false);

            AttackTelegraphManagerView.Instance?.SpawnCircleTelegraph(new Vector2(pos.X, pos.Y), radius, 1.4f, new Color(1.0f, 0.35f, 0.10f, 0.85f));
        }

        private void UpdateMagmaPools(float dt)
        {
            for (int i = _magmaPools.ActiveCount - 1; i >= 0; i--)
            {
                var p = _magmaPools[i];
                if (p.TelegraphRemaining > 0f)
                {
                    p.TelegraphRemaining -= dt;
                    if (p.TelegraphRemaining <= 0f) p.Root.SetActive(true);
                    continue;
                }

                p.PoolRemaining -= dt;
                Act3VolcanoSimulation.ResolveMagmaPoolTick(p.Position, p.Radius, dt, _playerView?.Entity, _spawnerView?.MonsterGrid);
                if (p.PoolRemaining <= 0f)
                {
                    p.Root.SetActive(false);
                    _magmaPools.ReleaseAt(i);
                }
            }
        }

        private void SpawnVoidRiftVisual(VoidRiftAnchor rift)
        {
            var go = new GameObject($"VoidRift_{rift.Id}");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(rift.Position.X, rift.Position.Y, 0f);
            go.transform.localScale = Vector3.one * 2.2f;
            var sr = go.AddComponent<SpriteRenderer>();
            Sprite customRift = Phase11BArtLoader.VoidRiftPortal;
            sr.sprite = customRift != null ? customRift : _circleSprite;
            sr.color = customRift != null ? new Color(0.96f, 0.94f, 1.0f, 0.94f) : new Color(0.66f, 0.24f, 1.0f, 0.88f);
            SortingLayerHelper.ApplyLayer(sr, SortingLayerHelper.VfxProjectilesId, 16);
            _riftVisuals.Add(new VoidRiftVisual { RiftId = rift.Id, Root = go, Sr = sr, Tf = go.transform });
        }

        private void SyncVoidRiftVisuals()
        {
            var active = _act4Sim.ActiveRifts;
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
                    if (vis.Root != null) Destroy(vis.Root);
                    _riftVisuals.RemoveAt(i);
                }
                else if (vis.Tf != null)
                {
                    float pulse = 2.0f + Mathf.Sin(_animTime * 6f) * 0.25f;
                    vis.Tf.localScale = Vector3.one * pulse;
                    vis.Tf.Rotate(0f, 0f, 90f * Time.deltaTime);
                }
            }
        }

        private void FireRadialProjectiles(Vector2D origin, int count, float speed, float damage, bool isFlame)
        {
            if (_enemyProjManager == null) return;
            Vector2 o = new Vector2(origin.X, origin.Y);
            float step = (Mathf.PI * 2f) / count;
            float offset = _animTime * 0.8f;
            for (int i = 0; i < count; i++)
            {
                float a = offset + step * i;
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                if (isFlame) _enemyProjManager.SpawnBossFlameProjectile(o, dir, speed, damage);
                else _enemyProjManager.SpawnSoulOrbProjectile(o, dir, speed, damage);
            }
        }
    }
}

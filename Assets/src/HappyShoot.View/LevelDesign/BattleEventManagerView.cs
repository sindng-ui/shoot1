using System.Collections.Generic;
using UnityEngine;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Gems;
using HappyShoot.Domain.LevelDesign;
using HappyShoot.Domain.Leveling;
using HappyShoot.Domain.Save;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Assets;
using HappyShoot.View.Chests;
using HappyShoot.View.Monsters;
using HappyShoot.View.Player;
using HappyShoot.View.Projectiles;
using HappyShoot.View.Utils;

namespace HappyShoot.View.LevelDesign
{
    /// <summary>
    /// Thin Unity presentation coordinator for Phase 10 Domain systems:
    /// WavePacingDirector, BattleEventDirector (6 Rule-Breaker events + Weather),
    /// FeverGaugeSystem, RelicManager, and RunBountyManager.
    /// Zero direct combat/status mutations; all gameplay math executes in HappyShoot.Domain.
    /// </summary>
    public sealed class BattleEventManagerView : MonoBehaviour
    {
        private sealed class OrbVisualSlot
        {
            public int BoundOrbId;
            public BattleOrbEntity Entity;
            public GameObject Root;
            public Transform Tf;
            public SpriteRenderer BodySr;
            public SpriteRenderer GlowSr;
            public SpriteRenderer RingSr;
            public Transform RingTf;
        }

        private readonly List<OrbVisualSlot> _orbSlots = new List<OrbVisualSlot>(BattleEventDirector.MaxOrbPoolCapacity);
        private readonly SpriteRenderer[] _meteorRings = new SpriteRenderer[4];
        private readonly BattleEventVisualHelper _visualHelper = new BattleEventVisualHelper();
        private readonly AscensionRuntimeApplier _ascensionApplier = new AscensionRuntimeApplier();
        private Domain.World.FieldObjectManager _fieldObjectManager;

        private WavePacingDirector _pacingDirector;
        private BattleEventDirector _eventDirector;
        private FeverGaugeSystem _feverSystem;
        private RelicManager _relicManager;
        private RunBountyManager _bountyManager;

        private PlayerView _playerView;
        private MonsterSpawnerView _spawnerView;
        private EnemyProjectileManagerView _enemyProjView;
        private GemManager _gemManager;
        private TreasureChestManagerView _chestView;
        private GameSessionEntity _gameSession;
        private UnifiedSaveManager _saveManager;
        private EventBus _eventBus;

        private GameObject _mirrorShieldGo;
        private SpriteRenderer _mirrorShieldSr;
        private GameObject _singularityGo;
        private SpriteRenderer _singularitySr;
        private Transform _singularityInnerTf;
        private Sprite _ringSprite;
        private Sprite _orbSprite;
        private float _animTime;
        private AscensionContract _activeContract = AscensionContract.ForTier(0);

        public WavePacingDirector PacingDirector => _pacingDirector;
        public BattleEventDirector EventDirector => _eventDirector;
        public FeverGaugeSystem FeverSystem => _feverSystem;
        public RelicManager RelicManager => _relicManager;
        public RunBountyManager BountyManager => _bountyManager;
        public AscensionContract ActiveContract => _activeContract;
        public Sprite MirrorShieldSprite => _mirrorShieldSr != null ? _mirrorShieldSr.sprite : null;
        public Sprite SingularitySprite => _singularitySr != null ? _singularitySr.sprite : null;
        public void SetFieldObjectManager(Domain.World.FieldObjectManager mgr) => _fieldObjectManager = mgr;

        public void Initialize(
            PlayerView playerView,
            MonsterSpawnerView spawnerView,
            EnemyProjectileManagerView enemyProjView,
            GemManager gemManager,
            TreasureChestManagerView chestView,
            GameSessionEntity gameSession,
            UnifiedSaveManager saveManager,
            EventBus eventBus,
            WavePacingDirector pacingDirector,
            BattleEventDirector eventDirector,
            FeverGaugeSystem feverSystem,
            RelicManager relicManager,
            RunBountyManager bountyManager)
        {
            _playerView = playerView;
            _spawnerView = spawnerView;
            _enemyProjView = enemyProjView;
            _gemManager = gemManager;
            _chestView = chestView;
            _gameSession = gameSession;
            _saveManager = saveManager;
            _eventBus = eventBus;
            _pacingDirector = pacingDirector;
            _eventDirector = eventDirector;
            _feverSystem = feverSystem;
            _relicManager = relicManager;
            _bountyManager = bountyManager;

            _ringSprite = SpriteHelper.GetOrCreateWarningCircleSprite(64);
            _orbSprite = SpriteHelper.GetOrCreateWhiteSprite();

            BuildVisualPools();
            WireCallbacks();
        }

        private void BuildVisualPools()
        {
            for (int i = 0; i < BattleEventDirector.MaxOrbPoolCapacity; i++)
            {
                var root = new GameObject($"RuleBreakerOrb_{i}");
                root.transform.SetParent(transform, false);

                var bodyGo = new GameObject("Body");
                bodyGo.transform.SetParent(root.transform, false);
                bodyGo.transform.localScale = Vector3.one * 0.95f;
                var bodySr = bodyGo.AddComponent<SpriteRenderer>();
                bodySr.sprite = _orbSprite;
                SortingLayerHelper.ApplyLayer(bodySr, SortingLayerHelper.VfxProjectilesId, 18);

                var glowGo = new GameObject("Glow");
                glowGo.transform.SetParent(root.transform, false);
                glowGo.transform.localScale = Vector3.one * 2.2f;
                var glowSr = glowGo.AddComponent<SpriteRenderer>();
                glowSr.sprite = BattleEventVisualHelper.GetOrbGlowSprite();
                SortingLayerHelper.ApplyLayer(glowSr, SortingLayerHelper.GroundDecalId, 17);

                var ringGo = new GameObject("Ring");
                ringGo.transform.SetParent(root.transform, false);
                var ringSr = ringGo.AddComponent<SpriteRenderer>();
                ringSr.sprite = _ringSprite;
                SortingLayerHelper.ApplyLayer(ringSr, SortingLayerHelper.GroundDecalId, 16);

                root.SetActive(false);
                _orbSlots.Add(new OrbVisualSlot
                {
                    Root = root,
                    Tf = root.transform,
                    BodySr = bodySr,
                    GlowSr = glowSr,
                    RingSr = ringSr,
                    RingTf = ringGo.transform
                });
            }

            Sprite mirrorSprite = BattleVfxArtCatalog.MirrorShieldRing;
            _mirrorShieldGo = new GameObject("MirrorReflectorShield");
            _mirrorShieldGo.transform.SetParent(transform, false);
            _mirrorShieldSr = _mirrorShieldGo.AddComponent<SpriteRenderer>();
            _mirrorShieldSr.sprite = mirrorSprite != null ? mirrorSprite : _ringSprite;
            _mirrorShieldSr.color = mirrorSprite != null
                ? new Color(0.88f, 0.98f, 1.0f, 0.88f)
                : new Color(0.32f, 0.96f, 1.0f, 0.78f);
            SortingLayerHelper.ApplyLayer(_mirrorShieldSr, SortingLayerHelper.VfxProjectilesId, 20);
            _mirrorShieldGo.SetActive(false);

            Sprite singSprite = BattleVfxArtCatalog.SingularityVortex;
            _singularityGo = new GameObject("SingularityVortex");
            _singularityGo.transform.SetParent(transform, false);
            _singularitySr = _singularityGo.AddComponent<SpriteRenderer>();
            _singularitySr.sprite = singSprite != null ? singSprite : _ringSprite;
            _singularitySr.color = singSprite != null
                ? new Color(0.95f, 0.90f, 1.0f, 0.92f)
                : new Color(0.62f, 0.20f, 1.0f, 0.72f);
            SortingLayerHelper.ApplyLayer(_singularitySr, SortingLayerHelper.GroundDecalId, 17);

            var innerGo = new GameObject("SingularityInnerSwirl");
            innerGo.transform.SetParent(_singularityGo.transform, false);
            innerGo.transform.localScale = Vector3.one * 0.58f;
            var innerSr = innerGo.AddComponent<SpriteRenderer>();
            innerSr.sprite = singSprite != null ? singSprite : _ringSprite;
            innerSr.color = new Color(0.45f, 0.88f, 1.0f, 0.65f);
            SortingLayerHelper.ApplyLayer(innerSr, SortingLayerHelper.GroundDecalId, 18);
            _singularityInnerTf = innerGo.transform;
            _singularityGo.SetActive(false);

            for (int i = 0; i < _meteorRings.Length; i++)
            {
                var mGo = new GameObject($"WeatherMeteorRing_{i}");
                mGo.transform.SetParent(transform, false);
                var sr = mGo.AddComponent<SpriteRenderer>();
                sr.sprite = _ringSprite;
                sr.color = new Color(1.0f, 0.35f, 0.12f, 0.65f);
                SortingLayerHelper.ApplyLayer(sr, SortingLayerHelper.GroundDecalId, 18);
                mGo.SetActive(false);
                _meteorRings[i] = sr;
            }

            _visualHelper.InitializeMeteorPool(transform);
        }

        private void WireCallbacks()
        {
            if (_eventDirector != null)
            {
                _eventDirector.OnSpawnTreasureGoblinRequested = pos => _spawnerView?.SpawnTreasureGoblin(pos);
                _eventDirector.OnSpawnCursedEliteRequested = (pos, affix) => _spawnerView?.SpawnAffixElite(pos, affix, isCursedPact: true);
                _eventDirector.OnMajorEventRewardRequested = (pos, isShrine) =>
                {
                    _chestView?.DomainManager?.SpawnChest(pos, isShrine ? 220 : 180);
                    if (isShrine) _relicManager?.OnFieldOrShrineActivated(_playerView?.Entity);
                };
            }

            if (_eventBus != null)
            {
                _eventBus.Subscribe<MonsterDiedEvent>(OnMonsterDied);
                _eventBus.Subscribe<MonsterActionInterruptedEvent>(OnMonsterActionInterrupted);
                _eventBus.Subscribe<FieldObjectActivatedEvent>(OnFieldObjectActivated);
                _eventBus.Subscribe<GameModeChangedEvent>(OnModeChanged);
                _eventBus.Subscribe<BossGroggyStateChangedEvent>(OnBossGroggyStateChanged);
                _eventBus.Subscribe<BossPhaseBreatherPulseEvent>(OnBossPhaseBreatherPulse);
                _eventBus.Subscribe<BossPhaseTransitionedEvent>(OnBossPhaseTransitioned);
                _eventBus.Subscribe<ElementalReactionTriggeredEvent>(OnElementalReactionTriggered);
                _eventBus.Subscribe<BossDiedEvent>(OnBossDied);
            }
        }

        private void OnDestroy()
        {
            if (_eventBus != null)
            {
                _eventBus.Unsubscribe<MonsterDiedEvent>(OnMonsterDied);
                _eventBus.Unsubscribe<MonsterActionInterruptedEvent>(OnMonsterActionInterrupted);
                _eventBus.Unsubscribe<FieldObjectActivatedEvent>(OnFieldObjectActivated);
                _eventBus.Unsubscribe<GameModeChangedEvent>(OnModeChanged);
                _eventBus.Unsubscribe<BossGroggyStateChangedEvent>(OnBossGroggyStateChanged);
                _eventBus.Unsubscribe<BossPhaseBreatherPulseEvent>(OnBossPhaseBreatherPulse);
                _eventBus.Unsubscribe<BossPhaseTransitionedEvent>(OnBossPhaseTransitioned);
                _eventBus.Unsubscribe<ElementalReactionTriggeredEvent>(OnElementalReactionTriggered);
                _eventBus.Unsubscribe<BossDiedEvent>(OnBossDied);
            }
            _bountyManager?.Unsubscribe();
        }

        public void BeginNewRun(int ascensionTier)
        {
            _activeContract = AscensionContract.ForTier(ascensionTier);
            _feverSystem?.Reset();
            _relicManager?.SyncUnlocksFromSave(_saveManager?.Data);
            _relicManager?.ResetRun();
            _relicManager?.ApplyModifiersTo(_playerView?.Entity, _feverSystem);
            _bountyManager?.RollNewRunBounties();

            var leader = _playerView?.Entity;
            if (leader != null)
            {
                leader.OnPhoenixReviveTriggered -= HandlePhoenixRevive;
                leader.OnPhoenixReviveTriggered += HandlePhoenixRevive;
            }

            _ascensionApplier.ApplyForNewRun(
                in _activeContract, _pacingDirector, _eventDirector, _fieldObjectManager,
                _spawnerView, _enemyProjView, _gemManager, leader, _relicManager, _feverSystem, _eventBus);
        }

        private void HandlePhoenixRevive(PlayerEntity leader) => _relicManager?.OnPhoenixReviveTriggered(leader, _spawnerView?.MonsterGrid);
        private void OnBossPhaseTransitioned(BossPhaseTransitionedEvent evt) => _ascensionApplier.HandleBossPhaseTransition(evt, in _activeContract, _spawnerView, _eventBus);
        private void OnElementalReactionTriggered(ElementalReactionTriggeredEvent _) => _relicManager?.OnElementalReactionTriggered(_playerView?.Entity, _feverSystem);

        public void NotifyPlayerDashed()
        {
            if (_playerView == null || _spawnerView == null) return;
            _relicManager?.OnPlayerDashed(_playerView.Entity, _spawnerView.MonsterGrid);
        }

        private void OnMonsterDied(MonsterDiedEvent evt)
        {
            var leader = _playerView?.Entity;
            if (leader == null || leader.IsDead) return;

            _feverSystem?.RegisterKill(evt.IsBoss, evt.IsElite, leader);
            _relicManager?.OnMonsterKilled(leader, evt.Position, evt.IsBoss ? 600f : (evt.IsElite ? 220f : 60f), _spawnerView?.MonsterGrid);

            if (_eventDirector != null && _eventDirector.CursedElitesRemaining > 0 && evt.IsElite && !evt.IsBoss)
            {
                _eventDirector.NotifyCursedEliteKilled(evt.Position, _gameSession);
            }
        }

        private void OnFieldObjectActivated(FieldObjectActivatedEvent _)
        {
            _relicManager?.OnFieldOrShrineActivated(_playerView?.Entity);
        }

        private void OnMonsterActionInterrupted(MonsterActionInterruptedEvent evt)
        {
            var leader = _playerView?.Entity;
            if (leader == null || leader.IsDead) return;
            _feverSystem?.AddBonusCharge(evt.FeverBonusCharge, leader);
        }

        private void OnBossGroggyStateChanged(BossGroggyStateChangedEvent evt)
        {
            if (!evt.IsGroggy || evt.FeverBonusCharge <= 0f) return;
            var leader = _playerView?.Entity;
            if (leader != null && !leader.IsDead) _feverSystem?.AddBonusCharge(evt.FeverBonusCharge, leader);
        }

        private void OnBossPhaseBreatherPulse(BossPhaseBreatherPulseEvent evt)
        {
            var leader = _playerView?.Entity;
            if (leader == null || leader.IsDead || evt.ClearRadius <= 0f) return;
            _enemyProjView?.ClearProjectilesAround(new Vector2(leader.Position.X, leader.Position.Y), evt.ClearRadius);
        }

        private void OnBossDied(BossDiedEvent evt)
        {
            if (evt.Variant != BossVariantId.None) _chestView?.DomainManager?.SpawnChest(evt.Position, 260);
            bool isFever = _feverSystem != null && _feverSystem.IsFeverActive;
            var outcome = BossFinisherResolver.TryExecuteFinisher(evt, isFever, _eventBus, evt.BossId);
            if (!outcome.IsTriggered) return;
            for (int i = 0; i < outcome.BonusGemCount; i++)
            {
                Vector2D offset = new Vector2D(i == 0 ? -0.6f : 0.6f, 0.4f);
                _gemManager?.SpawnGemStone(evt.Position + offset, outcome.BonusGemType);
            }
            var leader = _playerView?.Entity;
            if (outcome.FeverRefundPercent > 0f && leader != null && !leader.IsDead)
                _feverSystem?.AddBonusCharge(outcome.FeverRefundPercent, leader);
        }

        public void ClearActiveRunVisuals()
        {
            _pacingDirector?.Reset();
            _eventDirector?.Reset();
            _feverSystem?.Reset();
            _ascensionApplier.ResetGlobalState(_spawnerView, _fieldObjectManager);
            for (int i = 0; i < _orbSlots.Count; i++) if (_orbSlots[i]?.Root != null) _orbSlots[i].Root.SetActive(false);
            for (int i = 0; i < _meteorRings.Length; i++) if (_meteorRings[i] != null) _meteorRings[i].gameObject.SetActive(false);
            if (_mirrorShieldGo != null) _mirrorShieldGo.SetActive(false);
            if (_singularityGo != null) _singularityGo.SetActive(false);
            _visualHelper.HideAllMeteors();
        }

        private void OnModeChanged(GameModeChangedEvent evt)
        {
            if (evt.NewMode == GamePlayMode.HubSanctuary)
            {
                ClearActiveRunVisuals();
            }
        }

        private void Update()
        {
            if (_gameSession == null || !_gameSession.IsPlaying || !_gameSession.AllowFieldObjects) return;
            if (_playerView == null || _playerView.Entity == null || _playerView.Entity.IsDead) return;

            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            _animTime += dt;

            var leader = _playerView.Entity;
            var spawner = _spawnerView?.DomainSpawner;

            // 1. Heartbeat Wave Pacing Director
            if (_pacingDirector != null)
            {
                _pacingDirector.IsBossActive = _spawnerView != null && _spawnerView.HasActiveBoss;
                var step = _pacingDirector.Update(dt, _activeContract.EliteAffixRateMult);
                float weatherSpawn = _eventDirector != null ? _eventDirector.WeatherSpawnMultiplier : 1.0f;
                MonsterScalingCalculator.ExternalSpawnRateMultiplier = step.SpawnRateMultiplier * weatherSpawn;

                if (step.ShouldSpawnAffixElite && _spawnerView != null && !_spawnerView.IsSpawningSuppressed)
                {
                    float ang = Random.Range(0f, Mathf.PI * 2f);
                    Vector2D pos = leader.Position + new Vector2D(Mathf.Cos(ang) * 14f, Mathf.Sin(ang) * 14f);
                    _spawnerView.SpawnAffixElite(pos, step.EliteAffix, isCursedPact: false, secondaryAffix: step.SecondaryEliteAffix);
                }
                _ascensionApplier.TickOpeningEscort(dt, leader, _spawnerView);
                if (step.ShouldTriggerWildEvent && _eventDirector != null && (_spawnerView == null || !_spawnerView.IsSpawningSuppressed))
                {
                    _eventDirector.TriggerRandomWildEvent(leader.Position, _pacingDirector.IsBossActive);
                }
            }

            // 2. Rule-Breaker Battle Event Director, Fever & Relics
            _eventDirector?.Update(dt, leader, spawner, _gameSession, allowWeatherCycle: true);
            _feverSystem?.Update(dt, leader);
            _relicManager?.Update(dt, leader, _spawnerView?.MonsterGrid);

            // 3. Sync Time Scale & Weather EXP Boost
            float enemyTime = _eventDirector != null ? _eventDirector.EnemyTimeScale : 1.0f;
            float enemySpd = _activeContract.MonsterSpeedMult * (_eventDirector != null ? _eventDirector.EnemySpeedBonusMultiplier : 1.0f);
            if (spawner != null)
            {
                spawner.EnemyTimeScale = enemyTime;
                spawner.EnemySpeedMultiplier = enemySpd;
            }
            if (_enemyProjView != null)
            {
                _enemyProjView.EnemyTimeScale = enemyTime;
                float weatherProj = _eventDirector != null ? _eventDirector.WeatherEnemyProjectileSpeedMultiplier : 1.0f;
                _enemyProjView.ProjectileSpeedMultiplier = _activeContract.EnemyProjectileSpeedMult * weatherProj;
            }
            if (_gemManager != null && _eventDirector != null)
            {
                _gemManager.BonusExpMultiplier = _eventDirector.WeatherRewardMultiplier;
            }

            SyncWorldVisuals(leader);
        }

        private void SyncWorldVisuals(PlayerEntity leader)
        {
            // Orbs
            var activeOrbs = _eventDirector != null ? _eventDirector.ActiveOrbs : null;
            for (int i = 0; i < _orbSlots.Count; i++)
            {
                var slot = _orbSlots[i];
                if (activeOrbs != null && i < activeOrbs.Count && activeOrbs[i].IsActive)
                {
                    var orb = activeOrbs[i];
                    slot.Entity = orb;
                    slot.BoundOrbId = orb.Id;
                    float bob = Mathf.Sin(_animTime * 4.5f + i) * 0.14f;
                    slot.Tf.position = new Vector3(orb.Position.X, orb.Position.Y + bob, 0f);
                    Color c = GetOrbColor(orb.EventType);
                    BattleEventVisualHelper.ApplyOrbVisual(slot.BodySr, slot.GlowSr, orb.EventType, _orbSprite, c, _animTime, i);
                    float diam = orb.PickupRadius * 2.0f;
                    slot.RingTf.localScale = new Vector3(diam, diam, 1f);
                    slot.RingSr.color = new Color(c.r, c.g, c.b, 0.50f + orb.ChannelProgress * 0.40f);
                    slot.Root.SetActive(true);
                }
                else if (slot.Root.activeSelf)
                {
                    slot.Root.SetActive(false);
                }
            }

            // Mirror Reflector Shield Ring
            bool showMirror = leader.HasMirrorReflector;
            if (_mirrorShieldGo.activeSelf != showMirror) _mirrorShieldGo.SetActive(showMirror);
            if (showMirror)
            {
                _mirrorShieldGo.transform.position = new Vector3(leader.Position.X, leader.Position.Y, 0f);
                float pulse = 1.0f + Mathf.Sin(_animTime * 10f) * 0.05f;
                float d = leader.MirrorReflectRadius * 2.0f * pulse;
                _mirrorShieldGo.transform.localScale = new Vector3(d, d, 1f);
                _mirrorShieldGo.transform.rotation = Quaternion.Euler(0f, 0f, _animTime * 90f);
            }

            // Singularity Vortex
            var sing = _eventDirector != null ? _eventDirector.Singularity : default;
            if (_singularityGo.activeSelf != sing.IsActive) _singularityGo.SetActive(sing.IsActive);
            if (sing.IsActive)
            {
                _singularityGo.transform.position = new Vector3(sing.Position.X, sing.Position.Y, 0f);
                float d = Mathf.Lerp(1.6f, 6.5f, Mathf.Clamp01(sing.RemainingDuration / BattleEventDirector.SingularityDuration));
                _singularityGo.transform.localScale = new Vector3(d, d, 1f);
                _singularityGo.transform.rotation = Quaternion.Euler(0f, 0f, -_animTime * 180f);
                if (_singularityInnerTf != null) _singularityInnerTf.localRotation = Quaternion.Euler(0f, 0f, _animTime * 340f);
            }

            // Weather Meteors (ground rings + falling fiery streaks)
            var meteors = _eventDirector != null ? _eventDirector.PendingMeteors : null;
            for (int i = 0; i < _meteorRings.Length; i++)
            {
                var sr = _meteorRings[i];
                if (meteors != null && i < meteors.Count)
                {
                    var m = meteors[i];
                    sr.transform.position = new Vector3(m.Position.X, m.Position.Y, 0f);
                    float d = m.Radius * 2.0f;
                    sr.transform.localScale = new Vector3(d, d, 1f);
                    sr.gameObject.SetActive(true);
                }
                else if (sr.gameObject.activeSelf)
                {
                    sr.gameObject.SetActive(false);
                }
            }
            _visualHelper.SyncMeteorStreaks(meteors);
        }

        private static Color GetOrbColor(BattleRuleBreakerType type)
        {
            switch (type)
            {
                case BattleRuleBreakerType.MirrorReflector: return new Color(0.28f, 0.95f, 1.0f, 1f);
                case BattleRuleBreakerType.OverdriveFrenzy: return new Color(1.0f, 0.85f, 0.20f, 1f);
                case BattleRuleBreakerType.ChronoStasis: return new Color(0.65f, 0.55f, 1.0f, 1f);
                case BattleRuleBreakerType.SingularityCore: return new Color(0.75f, 0.25f, 1.0f, 1f);
                case BattleRuleBreakerType.CursedShrine: return new Color(0.95f, 0.22f, 0.45f, 1f);
                default: return new Color(1.0f, 0.88f, 0.25f, 1f);
            }
        }
    }
}

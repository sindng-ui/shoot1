using System.Collections.Generic;
using UnityEngine;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Gems;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Spatial;
using HappyShoot.Domain.World;
using HappyShoot.View.Background;
using HappyShoot.View.Monsters;
using HappyShoot.View.Player;
using HappyShoot.View.Utils;

namespace HappyShoot.View.World
{
    /// <summary>
    /// Presentation View for Domain FieldObjectManager backed by an O(1) 16-slot PooledActiveList.
    /// Renders tactical barrels, healing shrines, power pylons, and gold magnet obelisks with pulsing rings.
    /// Zero direct combat mutations in View layer.
    /// </summary>
    public sealed class FieldObjectManagerView : MonoBehaviour
    {
        private sealed class FieldObjectVisualSlot
        {
            public int BoundEntityId;
            public FieldObjectEntity Entity;
            public GameObject Root;
            public Transform RootTf;
            public Transform BodyTf;
            public SpriteRenderer BodySr;
            public SpriteRenderer GlowSr;
            public SpriteRenderer RingSr;
            public Transform RingTf;
            public SpriteRenderer FillSr;
            public Transform FillTf;
        }

        private readonly PooledActiveList<FieldObjectVisualSlot> _pool = new PooledActiveList<FieldObjectVisualSlot>(FieldObjectManager.MaxPoolCapacity);
        private readonly Dictionary<int, FieldObjectVisualSlot> _boundMap = new Dictionary<int, FieldObjectVisualSlot>(FieldObjectManager.MaxPoolCapacity);

        private FieldObjectManager _domainManager;
        private PlayerView _playerView;
        private PartySwitchController _partySwitchCtrl;
        private MonsterSpawnerView _spawnerView;
        private GemManager _gemManager;
        private GameSessionEntity _gameSession;
        private EventBus _eventBus;
        private Sprite _ringSprite;
        private float _animTime;

        public FieldObjectManager DomainManager => _domainManager;

        public void Initialize(
            PlayerView playerView,
            PartySwitchController partySwitchCtrl,
            MonsterSpawnerView spawnerView,
            GemManager gemManager,
            GameSessionEntity gameSession,
            EventBus eventBus)
        {
            _playerView = playerView;
            _partySwitchCtrl = partySwitchCtrl;
            _spawnerView = spawnerView;
            _gemManager = gemManager;
            _gameSession = gameSession;
            _eventBus = eventBus;
            _ringSprite = SpriteHelper.GetOrCreateWarningCircleSprite(64);

            _domainManager = new FieldObjectManager(_eventBus);
            _pool.Prewarm(FieldObjectManager.MaxPoolCapacity, CreateSlot);

            _eventBus?.Subscribe<FieldObjectSpawnedEvent>(OnObjectSpawned);
            _eventBus?.Subscribe<FireballExplodedEvent>(OnPlayerExplosionNearBarrels);
            _eventBus?.Subscribe<PlayerSlashExecutedEvent>(OnPlayerSlashNearBarrels);
            _eventBus?.Subscribe<GameModeChangedEvent>(OnModeChanged);
        }

        private void OnDestroy()
        {
            if (_eventBus == null) return;
            _eventBus.Unsubscribe<FieldObjectSpawnedEvent>(OnObjectSpawned);
            _eventBus.Unsubscribe<FireballExplodedEvent>(OnPlayerExplosionNearBarrels);
            _eventBus.Unsubscribe<PlayerSlashExecutedEvent>(OnPlayerSlashNearBarrels);
            _eventBus.Unsubscribe<GameModeChangedEvent>(OnModeChanged);
        }

        private FieldObjectVisualSlot CreateSlot(int index)
        {
            var root = new GameObject($"FieldObject_{index}");
            root.transform.SetParent(transform, false);

            var bodyGo = new GameObject("Body");
            bodyGo.transform.SetParent(root.transform, false);
            bodyGo.transform.localScale = Vector3.one * 1.45f;
            var bodySr = bodyGo.AddComponent<SpriteRenderer>();
            SortingLayerHelper.ApplyActorYSort(bodySr, 0f, 0);

            var glowGo = new GameObject("GlowHalo");
            glowGo.transform.SetParent(root.transform, false);
            glowGo.transform.localPosition = new Vector3(0f, 0.15f, 0f);
            glowGo.transform.localScale = Vector3.one * 2.15f;
            var glowSr = glowGo.AddComponent<SpriteRenderer>();
            glowSr.sprite = BackgroundSpriteHelper.GetOrCreateSoftGlowSprite();
            SortingLayerHelper.ApplyLayer(glowSr, SortingLayerHelper.GroundDecalId, 13);

            var ringGo = new GameObject("InteractRing");
            ringGo.transform.SetParent(root.transform, false);
            var ringSr = ringGo.AddComponent<SpriteRenderer>();
            ringSr.sprite = _ringSprite;
            SortingLayerHelper.ApplyLayer(ringSr, SortingLayerHelper.GroundDecalId, 14);

            var fillGo = new GameObject("ProgressFill");
            fillGo.transform.SetParent(root.transform, false);
            var fillSr = fillGo.AddComponent<SpriteRenderer>();
            fillSr.sprite = _ringSprite;
            SortingLayerHelper.ApplyLayer(fillSr, SortingLayerHelper.GroundDecalId, 15);

            root.SetActive(false);
            return new FieldObjectVisualSlot
            {
                Root = root,
                RootTf = root.transform,
                BodyTf = bodyGo.transform,
                BodySr = bodySr,
                GlowSr = glowSr,
                RingSr = ringSr,
                RingTf = ringGo.transform,
                FillSr = fillSr,
                FillTf = fillGo.transform
            };
        }

        private void OnObjectSpawned(FieldObjectSpawnedEvent evt)
        {
            var actives = _domainManager.ActiveObjects;
            for (int i = 0; i < actives.Count; i++)
            {
                if (actives[i].Id == evt.ObjectId)
                {
                    BindSlot(actives[i]);
                    return;
                }
            }
        }

        private void OnPlayerExplosionNearBarrels(FireballExplodedEvent evt)
        {
            _domainManager?.TryIgniteBarrelsNear(evt.CenterPosition, evt.Radius + 0.6f, 0.20f);
        }

        private void OnPlayerSlashNearBarrels(PlayerSlashExecutedEvent evt)
        {
            _domainManager?.TryIgniteBarrelsNear(evt.CenterPosition, evt.Radius + 0.8f, 0.20f);
        }

        private void OnModeChanged(GameModeChangedEvent evt)
        {
            if (_gameSession != null && !_gameSession.AllowFieldObjects)
            {
                ClearAll();
            }
        }

        public void ClearAll()
        {
            _domainManager?.ClearAll();
            _boundMap.Clear();
            _pool.ReleaseAll(s => { if (s.Root != null) s.Root.SetActive(false); s.Entity = null; });
        }

        private void BindSlot(FieldObjectEntity entity)
        {
            if (entity == null || _boundMap.ContainsKey(entity.Id)) return;
            var slot = _pool.Acquire(CreateSlot);
            if (slot == null) return;

            slot.BoundEntityId = entity.Id;
            slot.Entity = entity;
            slot.RootTf.position = new Vector3(entity.Position.X, entity.Position.Y, 0f);
            slot.BodySr.sprite = FieldObjectSpriteHelper.GetSprite(entity.Type);
            slot.BodySr.color = Color.white;
            SortingLayerHelper.ApplyActorYSort(slot.BodySr, entity.Position.Y, 0);

            Color accent = FieldObjectSpriteHelper.GetAccentColor(entity.Type);
            if (slot.BodyTf != null) slot.BodyTf.localPosition = Vector3.zero;
            if (slot.GlowSr != null) slot.GlowSr.color = new Color(accent.r, accent.g, accent.b, 0.34f);
            float diam = entity.InteractionRadius * 2.0f;
            slot.RingTf.localScale = new Vector3(diam, diam, 1f);
            slot.RingSr.color = new Color(accent.r, accent.g, accent.b, 0.45f);
            slot.FillTf.localScale = Vector3.zero;
            slot.FillSr.color = new Color(accent.r, accent.g, accent.b, 0.32f);
            slot.Root.SetActive(true);
            _boundMap[entity.Id] = slot;
        }

        private void Update()
        {
            if (_domainManager == null || _playerView == null || !_playerView.IsGameStarted) return;
            if (_gameSession == null || !_gameSession.IsPlaying) return;

            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            _animTime += dt;

            _domainManager.Update(
                dt,
                _playerView.Entity,
                _partySwitchCtrl?.Party,
                _spawnerView?.MonsterGrid,
                _gemManager,
                _gameSession,
                allowAutoSpawn: _gameSession.AllowFieldObjects,
                activeCore: _spawnerView?.ActiveCore);

            for (int i = _pool.ActiveCount - 1; i >= 0; i--)
            {
                var slot = _pool[i];
                var entity = slot.Entity;
                if (entity == null || !entity.IsActive)
                {
                    _boundMap.Remove(slot.BoundEntityId);
                    slot.Entity = null;
                    slot.Root.SetActive(false);
                    _pool.ReleaseAt(i);
                    continue;
                }

                Color accent = FieldObjectSpriteHelper.GetAccentColor(entity.Type);
                if (slot.BodyTf != null && entity.Type != FieldObjectType.ExplosiveBarrel)
                {
                    float bob = Mathf.Sin(_animTime * 2.8f + slot.BoundEntityId) * 0.08f;
                    slot.BodyTf.localPosition = new Vector3(0f, bob, 0f);
                }
                if (slot.GlowSr != null)
                {
                    float gp = entity.IsFusing ? (0.45f + 0.35f * Mathf.PingPong(_animTime * 18f, 1f)) : (0.26f + 0.14f * Mathf.Sin(_animTime * 3.4f + slot.BoundEntityId));
                    slot.GlowSr.color = new Color(accent.r, accent.g, accent.b, gp);
                }
                if (entity.IsFusing)
                {
                    float flash = Mathf.PingPong(_animTime * 24f, 1f);
                    slot.BodySr.color = Color.Lerp(Color.red, Color.white, flash);
                    float blastDiam = FieldObjectManager.BarrelBlastRadius * 2.0f;
                    slot.RingTf.localScale = new Vector3(blastDiam, blastDiam, 1f);
                    slot.RingSr.color = new Color(1f, 0.25f, 0.12f, 0.75f);
                    slot.FillTf.localScale = new Vector3(blastDiam * (1f - entity.FuseRemaining * 3f), blastDiam * (1f - entity.FuseRemaining * 3f), 1f);
                }
                else if (entity.IsAuraActive)
                {
                    float auraDiam = entity.AuraRadius * 2.0f;
                    float pulse = 1f + Mathf.Sin(_animTime * 5f) * 0.04f;
                    slot.RingTf.localScale = new Vector3(auraDiam * pulse, auraDiam * pulse, 1f);
                    slot.RingSr.color = new Color(accent.r, accent.g, accent.b, 0.65f);
                    slot.FillTf.localScale = new Vector3(auraDiam * 0.92f, auraDiam * 0.92f, 1f);
                    slot.FillSr.color = new Color(accent.r, accent.g, accent.b, 0.16f);
                }
                else
                {
                    float diam = entity.InteractionRadius * 2.0f;
                    float fillScale = diam * Mathf.Clamp01(entity.ActivationProgress);
                    slot.FillTf.localScale = new Vector3(fillScale, fillScale, 1f);
                }
            }
        }
    }
}

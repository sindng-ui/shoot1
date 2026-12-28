using UnityEngine;
using HappyShoot.Domain.Gems;
using HappyShoot.Domain.LevelDesign;
using HappyShoot.Domain.Session;
using HappyShoot.View.Monsters;
using HappyShoot.View.Player;
using HappyShoot.View.UI;
using HappyShoot.View.Utils;

namespace HappyShoot.View.LevelDesign
{
    /// <summary>
    /// Lightweight non-singleton world beacon renderer & Update driver for StrategicEventDirector
    /// (Wandering Arcane Merchant, Trial Monolith 6m hold ring, Blood Pact Altar). Zero-Blur & 0-GC.
    /// </summary>
    public sealed class StrategicEventWorldView : MonoBehaviour
    {
        private StrategicEventDirector _director;
        private PlayerView _playerView;
        private MonsterSpawnerView _spawnerView;
        private GemManager _gemManager;
        private GameSessionEntity _session;
        private LevelUpUiView _levelUpView;

        private GameObject _merchantGo;
        private GameObject _trialGo;
        private Transform _trialFillTf;
        private GameObject _bloodPactGo;
        private Sprite _ringSprite;

        public StrategicEventDirector Director => _director;

        public void Initialize(
            StrategicEventDirector director,
            PlayerView playerView,
            MonsterSpawnerView spawnerView,
            GemManager gemManager,
            GameSessionEntity session,
            LevelUpUiView levelUpView)
        {
            _director = director;
            _playerView = playerView;
            _spawnerView = spawnerView;
            _gemManager = gemManager;
            _session = session;
            _levelUpView = levelUpView;
            _ringSprite = SpriteHelper.GetOrCreateWarningCircleSprite(64);

            if (_director != null)
            {
                _director.OnTrialLegendaryCardRequested = _ =>
                {
                    int lv = _session != null ? _session.PlayerLevel : 1;
                    _levelUpView?.ShowLevelUpPopup(lv);
                };
            }

            BuildBeacons();
            ClearAll();
        }

        public void ClearAll()
        {
            _director?.Reset();
            if (_merchantGo != null) _merchantGo.SetActive(false);
            if (_trialGo != null) _trialGo.SetActive(false);
            if (_bloodPactGo != null) _bloodPactGo.SetActive(false);
        }

        private void BuildBeacons()
        {
            _merchantGo = CreateBeacon("WanderingMerchantBeacon", new Color(1.0f, 0.85f, 0.22f, 0.85f), 4.0f);
            _trialGo = CreateBeacon("TrialMonolithBeacon", new Color(0.68f, 0.36f, 1.0f, 0.80f), 12.0f);
            var fillGo = new GameObject("TrialProgressFill");
            fillGo.transform.SetParent(_trialGo.transform, false);
            var fillSr = fillGo.AddComponent<SpriteRenderer>();
            fillSr.sprite = _ringSprite;
            fillSr.color = new Color(0.32f, 0.95f, 0.72f, 0.32f);
            SortingLayerHelper.ApplyLayer(fillSr, SortingLayerHelper.GroundDecalId, 16);
            _trialFillTf = fillGo.transform;
            _bloodPactGo = CreateBeacon("BloodPactAltarBeacon", new Color(0.95f, 0.16f, 0.28f, 0.85f), 4.0f);
        }

        private GameObject CreateBeacon(string name, Color color, float diameter)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _ringSprite;
            sr.color = color;
            go.transform.localScale = new Vector3(diameter, diameter, 1f);
            SortingLayerHelper.ApplyLayer(sr, SortingLayerHelper.GroundDecalId, 15);
            go.SetActive(false);
            return go;
        }

        private void Update()
        {
            if (_director == null || _session == null || !_session.IsPlaying || !_session.AllowFieldObjects) return;
            if (_playerView == null || _playerView.Entity == null || _playerView.Entity.IsDead) return;

            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            _director.Update(dt, _playerView.Entity, _spawnerView?.MonsterGrid, _gemManager, _session, allowAutoSchedule: true);
            SyncBeacon(_merchantGo, _director.IsMerchantActive, _director.MerchantPosition);
            SyncBeacon(_trialGo, _director.IsTrialActive, _director.TrialPosition);
            if (_director.IsTrialActive && _trialFillTf != null)
            {
                float p = _director.TrialProgressNormalized;
                _trialFillTf.localScale = new Vector3(p, p, 1f);
            }
            SyncBeacon(_bloodPactGo, _director.IsBloodPactActive, _director.BloodPactPosition);
        }

        private static void SyncBeacon(GameObject go, bool active, Domain.Spatial.Vector2D pos)
        {
            if (go == null) return;
            if (go.activeSelf != active) go.SetActive(active);
            if (active) go.transform.position = new Vector3(pos.X, pos.Y, 0f);
        }
    }
}

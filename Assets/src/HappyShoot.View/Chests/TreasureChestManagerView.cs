using System.Collections.Generic;
using UnityEngine;
using HappyShoot.Domain.Chests;
using HappyShoot.Domain.Leveling;
using HappyShoot.View.Player;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Chests
{
    /// <summary>
    /// Manages spawning and O(1) visual pooling of treasure chest views in the Unity scene.
    /// </summary>
    public class TreasureChestManagerView : MonoBehaviour
    {
        private TreasureChestManager _domainManager;
        private PlayerView _playerView;
        private SkillRewardManager _rewardManager;
        private PooledActiveList<TreasureChestView> _viewPool;
        private readonly Dictionary<TreasureChestEntity, TreasureChestView> _boundViews = new Dictionary<TreasureChestEntity, TreasureChestView>(16);
        private int _createdCount;

        public TreasureChestManager DomainManager => _domainManager;
        public int ActiveViewCount => _viewPool != null ? _viewPool.ActiveCount : 0;

        public void ClearAll()
        {
            _domainManager?.Clear();
            _boundViews.Clear();
            if (_viewPool != null)
            {
                _viewPool.ReleaseAll(v => { if (v != null) v.gameObject.SetActive(false); });
            }
        }

        public void Initialize(PlayerView playerView, SkillRewardManager rewardManager)
        {
            _playerView = playerView;
            _rewardManager = rewardManager;
            _domainManager = new TreasureChestManager(playerView != null ? playerView.EventBus : null)
            {
                UseJackpotRoulette = true
            };

            if (_viewPool == null)
            {
                _viewPool = new PooledActiveList<TreasureChestView>(16, CreateChestView, maxCapacity: 32);
                _viewPool.Prewarm(8);
            }
        }

        private TreasureChestView CreateChestView()
        {
            var go = new GameObject($"ChestView_{++_createdCount}");
            go.transform.SetParent(transform, false);
            var view = go.AddComponent<TreasureChestView>();
            go.SetActive(false);
            return view;
        }

        private void Update()
        {
            if (_domainManager == null || _playerView == null || _playerView.Entity == null || _playerView.Entity.IsDead)
                return;

            _domainManager.Update(_playerView.Entity, _rewardManager, pickupRadius: 0.9f);

            var activeChests = _domainManager.ActiveChests;
            for (int i = 0; i < activeChests.Count; i++)
            {
                var chest = activeChests[i];
                if (!_boundViews.ContainsKey(chest))
                {
                    var view = _viewPool.Rent();
                    if (view != null)
                    {
                        view.Bind(chest);
                        _boundViews[chest] = view;
                    }
                }
            }

            if (_viewPool == null || _viewPool.ActiveCount == 0) return;

            var activeViews = _viewPool.ActiveItems;
            for (int i = activeViews.Count - 1; i >= 0; i--)
            {
                var view = activeViews[i];
                view.UpdateView();
                if (!view.gameObject.activeSelf)
                {
                    if (view.Entity != null) _boundViews.Remove(view.Entity);
                    _viewPool.ReturnAt(i);
                }
            }
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Leveling;
using HappyShoot.Domain.Progression;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Monsters;
using HappyShoot.View.Player;
using HappyShoot.View.Projectiles;

namespace HappyShoot.View.Companion
{
    /// <summary>
    /// Manages the spawning, lifecycle, runtime toggling, and growth synchronization of AI companions.
    /// Strictly modular and under 500 lines.
    /// </summary>
    public class CompanionManagerView : MonoBehaviour
    {
        private PlayerView _playerView;
        private MonsterSpawnerView _spawnerView;
        private ProjectileManagerView _projManager;
        private EventBus _eventBus;
        private SkillTreeManager _skillTreeManager;

        private CompanionView _warriorView;
        private CompanionView _rangerView;
        private CompanionView _wizardView;
        private SideScroll.SideScrollPlatformManager _sideScrollPlatformManager;

        public bool IsWarriorActive => _warriorView != null && _warriorView.gameObject.activeSelf;
        public bool IsRangerActive => _rangerView != null && _rangerView.gameObject.activeSelf;
        public bool IsWizardActive => _wizardView != null && _wizardView.gameObject.activeSelf;
        public bool HasAnyCompanionActive => IsWarriorActive || IsRangerActive || IsWizardActive;

        public CompanionView WarriorView => _warriorView;
        public CompanionView RangerView => _rangerView;
        public CompanionView WizardView => _wizardView;

        public event Action OnCompanionsChanged;

        public void SetTacticsModeForAll(CompanionTacticsMode mode)
        {
            if (IsWarriorActive && _warriorView?.Entity != null) _warriorView.Entity.SetTacticsMode(mode);
            if (IsRangerActive && _rangerView?.Entity != null) _rangerView.Entity.SetTacticsMode(mode);
            if (IsWizardActive && _wizardView?.Entity != null) _wizardView.Entity.SetTacticsMode(mode);
        }

        public bool TryGetCompanionPosition(CompanionType type, out Vector2D pos)
        {
            CompanionView view = GetCompanionView(type);
            if (view != null && view.gameObject.activeSelf)
            {
                Vector3 p = view.transform.position;
                pos = new Vector2D(p.x, p.y);
                return true;
            }
            pos = Vector2D.Zero;
            return false;
        }

        public void TriggerCompanionGlaiveCatch(CompanionType type)
        {
            CompanionView view = GetCompanionView(type);
            if (view != null && view.gameObject.activeSelf)
            {
                view.RigView?.TriggerGlaiveCatch();
            }
        }

        private CompanionView GetCompanionView(CompanionType type) => type switch
        {
            CompanionType.Warrior => _warriorView,
            CompanionType.Ranger => _rangerView,
            CompanionType.Wizard => _wizardView,
            _ => null
        };

        public void Initialize(
            PlayerView playerView,
            MonsterSpawnerView spawnerView,
            ProjectileManagerView projManager,
            EventBus eventBus,
            SkillTreeManager skillTreeManager)
        {
            _playerView = playerView;
            _spawnerView = spawnerView;
            _projManager = projManager;
            _eventBus = eventBus;
            _skillTreeManager = skillTreeManager;

            // Subscribe to wizard reward synchronization event
            _eventBus?.Subscribe<CompanionRewardSyncEvent>(OnWizardRewardSelected);

            // Spawn companions based on permanent progression clear count
            if (_skillTreeManager != null)
            {
                if (_skillTreeManager.IsWarriorUnlocked)
                {
                    SetWarriorActive(true);
                }
                if (_skillTreeManager.IsRangerUnlocked)
                {
                    SetRangerActive(true);
                }
            }
        }

        private void OnDestroy()
        {
            _eventBus?.Unsubscribe<CompanionRewardSyncEvent>(OnWizardRewardSelected);
        }

        private void OnWizardRewardSelected(CompanionRewardSyncEvent evt)
        {
            switch (evt.Category)
            {
                case RewardCategory.NewActiveSkill:
                case RewardCategory.EvolveSkill:
                    if (IsWarriorActive && _warriorView?.Entity != null) _warriorView.Entity.LearnNewSkillRandomly();
                    if (IsRangerActive && _rangerView?.Entity != null) _rangerView.Entity.LearnNewSkillRandomly();
                    if (IsWizardActive && _wizardView?.Entity != null) _wizardView.Entity.LearnNewSkillRandomly();
                    break;

                case RewardCategory.UpgradeActiveSkill:
                    if (IsWarriorActive && _warriorView?.Entity != null) _warriorView.Entity.LevelUpRandomSkill();
                    if (IsRangerActive && _rangerView?.Entity != null) _rangerView.Entity.LevelUpRandomSkill();
                    if (IsWizardActive && _wizardView?.Entity != null) _wizardView.Entity.LevelUpRandomSkill();
                    break;

                case RewardCategory.NewPassive:
                case RewardCategory.UpgradePassive:
                    // Passive bonuses apply automatically via 1/3 scaler in CompanionEntity
                    Debug.Log($"[CompanionManager] Companions synchronized passive: {evt.RewardId} (1/3 scaling applied)");
                    break;
            }
        }

        public void ToggleWarrior()
        {
            SetWarriorActive(!IsWarriorActive);
        }

        public void ToggleRanger()
        {
            SetRangerActive(!IsRangerActive);
        }

        public void SetWarriorActive(bool active)
        {
            if (active)
            {
                bool wasActive = _warriorView != null && _warriorView.gameObject.activeSelf;
                if (_warriorView == null)
                {
                    _warriorView = CreateCompanion(CompanionType.Warrior);
                }
                else if (!wasActive)
                {
                    SnapCompanionToLeader(_warriorView);
                }
                _warriorView.gameObject.SetActive(true);
            }
            else if (_warriorView != null)
            {
                _warriorView.gameObject.SetActive(false);
            }

            OnCompanionsChanged?.Invoke();
        }

        public void SetRangerActive(bool active)
        {
            if (active)
            {
                bool wasActive = _rangerView != null && _rangerView.gameObject.activeSelf;
                if (_rangerView == null)
                {
                    _rangerView = CreateCompanion(CompanionType.Ranger);
                }
                else if (!wasActive)
                {
                    SnapCompanionToLeader(_rangerView);
                }
                _rangerView.gameObject.SetActive(true);
            }
            else if (_rangerView != null)
            {
                _rangerView.gameObject.SetActive(false);
            }

            OnCompanionsChanged?.Invoke();
        }

        public void SetWizardActive(bool active)
        {
            if (active)
            {
                bool wasActive = _wizardView != null && _wizardView.gameObject.activeSelf;
                if (_wizardView == null)
                {
                    _wizardView = CreateCompanion(CompanionType.Wizard);
                }
                else if (!wasActive)
                {
                    SnapCompanionToLeader(_wizardView);
                }
                _wizardView.gameObject.SetActive(true);
            }
            else if (_wizardView != null)
            {
                _wizardView.gameObject.SetActive(false);
            }

            OnCompanionsChanged?.Invoke();
        }

        private void SnapCompanionToLeader(CompanionView view)
        {
            if (view == null || _playerView == null) return;
            Vector3 leaderPos = _playerView.transform.position;
            view.transform.position = leaderPos;
            if (view.Entity != null)
            {
                view.Entity.Position = new Vector2D(leaderPos.x, leaderPos.y);
            }
            view.ResetLocomotionState();
        }

        /// <summary>
        /// Synchronizes active AI companions with the current expedition leader.
        /// The active leader is hidden as a companion while all other unlocked alive heroes fight as AI companions.
        /// </summary>
        public void SyncWithActiveLeader(
            CharacterClassType activeLeader,
            bool warriorUnlocked,
            bool rangerUnlocked,
            ExpeditionParty party = null)
        {
            bool showWizard = activeLeader != CharacterClassType.Wizard
                && (party == null || !party.GetHero(CharacterClassType.Wizard).IsDead);
            bool showWarrior = activeLeader != CharacterClassType.Warrior && warriorUnlocked
                && (party == null || !party.GetHero(CharacterClassType.Warrior).IsDead);
            bool showRanger = activeLeader != CharacterClassType.Ranger && rangerUnlocked
                && (party == null || !party.GetHero(CharacterClassType.Ranger).IsDead);

            SetWizardActive(showWizard);
            SetWarriorActive(showWarrior);
            SetRangerActive(showRanger);

            if (party != null)
            {
                if (showWizard && _wizardView?.Entity != null)
                    _wizardView.Entity.SyncSkillsFromPlayer(party.GetHero(CharacterClassType.Wizard));
                if (showWarrior && _warriorView?.Entity != null)
                    _warriorView.Entity.SyncSkillsFromPlayer(party.GetHero(CharacterClassType.Warrior));
                if (showRanger && _rangerView?.Entity != null)
                    _rangerView.Entity.SyncSkillsFromPlayer(party.GetHero(CharacterClassType.Ranger));
            }

            if (_playerView?.Entity != null)
            {
                RebindOwner(_playerView.Entity);
            }
        }

        /// <summary>
        /// Resets all companions: deactivates and destroys companion views immediately.
        /// </summary>
        public void ResetCompanions()
        {
            if (_warriorView != null) { Destroy(_warriorView.gameObject); _warriorView = null; }
            if (_rangerView != null) { Destroy(_rangerView.gameObject); _rangerView = null; }
            if (_wizardView != null) { Destroy(_wizardView.gameObject); _wizardView = null; }
            OnCompanionsChanged?.Invoke();
        }

        /// <summary>
        /// Zero-GC capture and hide of ONLY currently active companions (replaces FindObjectsByType in SideScroll).
        /// </summary>
        public void CaptureAndHideActiveCompanions(List<CompanionView> hiddenBuffer)
        {
            if (hiddenBuffer != null) hiddenBuffer.Clear();
            HideIfActive(_warriorView, hiddenBuffer);
            HideIfActive(_rangerView, hiddenBuffer);
            HideIfActive(_wizardView, hiddenBuffer);
        }

        private static void HideIfActive(CompanionView view, List<CompanionView> hiddenBuffer)
        {
            if (view != null && view.gameObject.activeSelf)
            {
                hiddenBuffer?.Add(view);
                view.gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// Hides active companions when returning to Hub Sanctuary without wiping permanent unlock flags.
        /// </summary>
        public void HideAllForHub()
        {
            if (_warriorView != null) _warriorView.gameObject.SetActive(false);
            if (_rangerView != null) _rangerView.gameObject.SetActive(false);
            if (_wizardView != null) _wizardView.gameObject.SetActive(false);
        }

        public void SetSideScrollPlatformManager(SideScroll.SideScrollPlatformManager platformManager)
        {
            _sideScrollPlatformManager = platformManager;
            _warriorView?.SetSideScrollPlatformManager(platformManager);
            _rangerView?.SetSideScrollPlatformManager(platformManager);
            _wizardView?.SetSideScrollPlatformManager(platformManager);
        }

        /// <summary>
        /// Rebinds all active/inactive companions to a new leader PlayerEntity so passive sync never reads a stale entity.
        /// </summary>
        public void RebindOwner(PlayerEntity newOwner)
        {
            if (newOwner == null) return;
            _warriorView?.Entity?.RebindOwner(newOwner);
            _rangerView?.Entity?.RebindOwner(newOwner);
            _wizardView?.Entity?.RebindOwner(newOwner);
        }

        private CompanionView CreateCompanion(CompanionType type)
        {
            var go = new GameObject($"Companion_{type}");
            go.transform.SetParent(transform, false);
            go.transform.position = _playerView != null ? _playerView.transform.position : Vector3.zero;

            var entity = new CompanionEntity(
                type,
                _playerView?.Entity,
                new Vector2D(go.transform.position.x, go.transform.position.y),
                _eventBus);

            var view = go.AddComponent<CompanionView>();
            view.Initialize(entity, _playerView, _spawnerView, _projManager, _eventBus);
            view.SetCompanionManager(this);
            view.SetSideScrollPlatformManager(_sideScrollPlatformManager);
            return view;
        }
    }
}

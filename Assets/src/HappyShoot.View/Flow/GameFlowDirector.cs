using System;
using UnityEngine;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.LevelDesign;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Bootstrap;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Flow
{
    /// <summary>
    /// Single-source-of-truth mode orchestration director managing all 9 IGameModeController lifecycles
    /// through an atomic Exit -> SharedCleanup -> SessionSync -> BiomeSync -> Enter pipeline.
    /// Drives ONLY the single currently active mode via O(1) 0-GC array dispatch and supports zero-reload ReturnToHub.
    /// Strictly non-singleton (injected via GameRuntimeContext).
    /// </summary>
    public sealed class GameFlowDirector : MonoBehaviour
    {
        private const int ModeSlotCount = 10;

        private readonly IGameModeController[] _modesById = new IGameModeController[ModeSlotCount];
        private GameRuntimeContext _ctx;
        private Func<int, CompanionType, Vector2D?> _companionPosResolver;
        private bool _isTransitioning;

        public IGameModeController CurrentMode { get; private set; }
        public GamePlayMode CurrentModeId { get; private set; } = GamePlayMode.None;
        public GameAct CurrentAct { get; private set; } = GameAct.Act1;
        public int TransitionCount { get; private set; }
        public bool IsTransitioning => _isTransitioning;
        public GameRuntimeContext RuntimeContext => _ctx;

        public void Initialize(GameRuntimeContext ctx)
        {
            _ctx = ctx;
            _companionPosResolver = ResolveCompanionPosition;
            if (_ctx != null)
            {
                _ctx.FlowDirector = this;
            }
        }

        private void OnDestroy()
        {
            _ctx?.SkillFieldSimulation?.Dispose();
        }

        private Vector2D? ResolveCompanionPosition(int casterId, CompanionType companionType)
        {
            if (_ctx?.CompanionManager != null && _ctx.CompanionManager.TryGetCompanionPosition(companionType, out var pos))
            {
                return pos;
            }
            return null;
        }

        public void RegisterMode(IGameModeController mode)
        {
            if (mode == null) return;
            int idx = (int)mode.ModeId;
            if (idx <= 0 || idx >= ModeSlotCount) return;
            _modesById[idx] = mode;
        }

        public IGameModeController GetMode(GamePlayMode mode)
        {
            int idx = (int)mode;
            if (idx <= 0 || idx >= ModeSlotCount) return null;
            return _modesById[idx];
        }

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        /// <summary>
        /// Deterministically ticks only the single active mode controller (0-GC).
        /// Callable directly in EditMode integration tests.
        /// </summary>
        public void Tick(float dt)
        {
            if (_isTransitioning || CurrentMode == null || !CurrentMode.IsModeActive) return;
            if (dt > 0f && CurrentModeId != GamePlayMode.HubSanctuary && _ctx?.SkillFieldSimulation != null)
            {
                bool isSideScroll = _ctx.GameSession != null && _ctx.GameSession.IsSideScrollMode;
                _ctx.SkillFieldSimulation.Tick(
                    dt,
                    _ctx.PlayerView?.Entity,
                    _ctx.SpawnerView?.MonsterGrid,
                    isSideScroll,
                    _companionPosResolver);
            }
            CurrentMode.Tick(dt);
        }

        public bool TransitionTo(GameAct act, GamePlayMode mode, bool clearSharedEntities = true)
        {
            var ctx = new ModeTransitionContext(act, mode);
            return TransitionTo(act, mode, in ctx, clearSharedEntities);
        }

        public bool TransitionTo(
            GameAct act,
            GamePlayMode mode,
            in ModeTransitionContext transitionCtx,
            bool clearSharedEntities = true)
        {
            if (_isTransitioning) return false;
            var nextMode = GetMode(mode);

            _isTransitioning = true;
            try
            {
                if (CurrentMode != null && CurrentMode.IsModeActive)
                {
                    CurrentMode.Exit();
                }

                if (clearSharedEntities)
                {
                    ClearSharedArenaState();
                }

                SyncDomainSession(act, mode, transitionCtx.IsCarryOver);
                SyncBackgroundForMode(act, mode);
                _ctx?.Phase19Coordinator?.SyncGemDistribution(act, mode);

                CurrentMode = nextMode;
                CurrentModeId = mode;
                CurrentAct = act;
                TransitionCount++;

                nextMode?.Enter(in transitionCtx);
                return true;
            }
            finally
            {
                _isTransitioning = false;
            }
        }

        public void EnterHub()
        {
            var ctx = new ModeTransitionContext(GameAct.Act1, GamePlayMode.HubSanctuary);
            TransitionTo(GameAct.Act1, GamePlayMode.HubSanctuary, in ctx, clearSharedEntities: true);
        }

        /// <summary>
        /// Launches a new expedition from the Hub Sanctuary or tests using a type-safe ExpeditionLaunchRequest.
        /// </summary>
        public void LaunchExpedition(ExpeditionLaunchRequest request)
        {
            if (_ctx == null) return;

            // 1. Cleanly exit Hub (or any active mode) BEFORE party binding so Hub restores Combat HUD,
            //    AimReticle, Camera ortho size, player scale/rotation, and GodMode/SuppressSkills.
            if (CurrentMode != null && CurrentMode.IsModeActive)
            {
                CurrentMode.Exit();
                CurrentMode = null;
            }

            string leaderStartSkill = request.ResolveStartSkillFor(request.StartingLeader);
            _ctx.UnifiedSaveManager?.SetStartingPreferences(request.StartingLeader, leaderStartSkill);

            var party = ExpeditionPartyBuilder.BuildParty(
                Vector2D.Zero,
                _ctx.EventBus,
                _ctx.SkillTreeManager,
                _ctx.MetaShopManager,
                _ctx.RuneManager,
                startingLeader: request.StartingLeader,
                wizardStartSkillId: request.WizardStartSkillId,
                unlockAllForAct2: request.UnlockAllHeroes,
                leaderStartSkillId: leaderStartSkill,
                codexBonuses: _ctx.Phase19Coordinator?.GetCodexBonuses());

            _ctx.GameSession?.ResetRunCounters();
            _ctx.DamageMeter?.Reset();
            _ctx.AchievementManager?.ResetRunCounters();
            _ctx.RewardManager?.ResetPityCounter();
            _ctx.LevelSystem?.Reset();
            _ctx.GemCounterView?.ResetRun();
            _ctx.VictoryView?.ResetSettlementFlag();
            _ctx.GameOverView?.ResetSettlementFlag();

            if (_ctx.RewardManager != null)
            {
                _ctx.RewardManager.OnPassiveApplied = (pId, pDef) => party.SyncSharedPassiveToAll(pId, pDef);
                _ctx.RewardManager.OnPartyHealRequested = ratio => party.HealAllMembers(ratio);
            }

            _ctx.PlayerView?.BindPartyEntity(party.ActiveLeader, isGameStarted: true);
            _ctx.PartySwitchCtrl?.BindParty(party);
            ResetAllRegisteredModes();

            _ctx.EventManagerView?.BeginNewRun(request.AscensionTier);
            if (!request.IsSandboxMode)
            {
                _ctx.TutorialView?.BeginIfNeeded();
            }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (request.IsDevMode) _ctx.DevConsoleView?.Show();
            else _ctx.DevConsoleView?.Hide();
#endif

            Debug.Log($"[GameFlowDirector] Launching Expedition! Leader: {party.ActiveLeaderClass}, Act: {request.TargetAct}, Mode: {request.TargetMode}, Phase: {request.Act1StartPhase}, Sandbox: {request.IsSandboxMode}");

            var transitionCtx = new ModeTransitionContext(
                request.TargetAct,
                request.TargetMode,
                isCarryOver: false,
                launchRequest: request,
                act1StartPhase: request.Act1StartPhase,
                isDevMode: request.IsDevMode);

            TransitionTo(request.TargetAct, request.TargetMode, in transitionCtx, clearSharedEntities: true);
            _ctx.Phase19Coordinator?.OnExpeditionLaunched(request, party);
            ApplyStandaloneStarterBoostIfNeeded(request, party);
        }

        private void ApplyStandaloneStarterBoostIfNeeded(ExpeditionLaunchRequest request, ExpeditionParty party)
        {
            var boostResult = ExpeditionStarterBoost.ApplyStandaloneBoost(
                request.TargetAct,
                request.TargetMode,
                isCarryOver: false,
                isSandbox: request.IsSandboxMode,
                _ctx.LevelSystem,
                party,
                _ctx.EventManagerView?.RelicManager,
                _ctx.EventManagerView?.FeverSystem,
                _ctx.GameSession,
                _ctx.RewardManager?.SkillLevelHook);

            if (!boostResult.Applied) return;

            string relicNote = boostResult.RelicsEquipped > 0 ? $" · 성물 +{boostResult.RelicsEquipped}" : string.Empty;
            _ctx.EventBus?.Publish(new BattleBannerEvent(
                "선발 원정대 보급 완료!",
                $"Lv.{boostResult.Profile.StartingLevel} 시작 · 카드 {boostResult.BonusRewardPicks}회 드래프트{relicNote}",
                "star",
                3.2f,
                colorTheme: 4));

            if (_ctx.LevelUpView != null && boostResult.BonusRewardPicks > 0)
            {
                for (int i = 0; i < boostResult.BonusRewardPicks; i++)
                {
                    _ctx.LevelUpView.ShowLevelUpPopup(boostResult.Profile.StartingLevel);
                }
            }
        }

        /// <summary>
        /// Seamless Act 1 -> 2 -> 3 -> 4 continuous campaign handoff preserving build stats, level, and settlement watermarks.
        /// Opens the 15s Campfire Intermission when wired in live gameplay (auto-proceeds immediately in tests where CampfireView is null).
        /// </summary>
        public void ContinueToNextAct(GameAct nextAct)
        {
            if (_ctx == null) return;

            if (_ctx.CampfireView != null)
            {
                _ctx.CampfireView.OpenForNextAct(nextAct, () => ProceedToNextActImmediate(nextAct));
                return;
            }

            ProceedToNextActImmediate(nextAct);
        }

        public void ProceedToNextActImmediate(GameAct nextAct)
        {
            if (_ctx == null) return;

            _ctx.PartySwitchCtrl?.Party?.UnlockAllAndFullHealForNextAct();
            _ctx.PartySwitchCtrl?.SyncAfterPartyStateChanged();

            GamePlayMode nextMode = nextAct switch
            {
                GameAct.Act2 => GamePlayMode.BastionDefense,
                GameAct.Act3 => GamePlayMode.Act3Volcano,
                GameAct.Act4 => GamePlayMode.Act4VoidCitadel,
                _ => GamePlayMode.TopDownSurvival
            };

            var carryOverCtx = new ModeTransitionContext(nextAct, nextMode, isCarryOver: true);
            TransitionTo(nextAct, nextMode, in carryOverCtx, clearSharedEntities: true);

            var leader = _ctx.PlayerView?.Entity;
            if (leader != null && leader.HasCampfireWarmth)
            {
                var briefing = CampfireIntermissionDirector.GetBriefingForAct(nextAct);
                _ctx.EventBus?.Publish(new BattleBannerEvent(
                    $"모닥불의 온기 발동 — {briefing.ActNameKo}",
                    $"\"{briefing.LeaderBattleCryKo}\" (20초 이속 +15% · 피버 +25%)",
                    "fire", 3.0f, colorTheme: 4));
            }
            else if (nextAct == GameAct.Act2)
            {
                _ctx.EventBus?.Publish(new BattleBannerEvent(
                    "연속 출격: Act 2 요새 수호!",
                    "모든 빌드와 3영웅 원정대가 그대로 이어집니다!",
                    "bastion",
                    3.0f,
                    colorTheme: 4));
            }
        }

        public void TransitionToSideScroll()
        {
            GameAct act = _ctx?.GameSession != null ? _ctx.GameSession.CurrentAct : CurrentAct;
            var ctx = new ModeTransitionContext(act, GamePlayMode.SideScrollDimension);
            TransitionTo(act, GamePlayMode.SideScrollDimension, in ctx, clearSharedEntities: true);
        }

        public void TransitionBastionToEscape()
        {
            var ctx = new ModeTransitionContext(GameAct.Act2, GamePlayMode.CarriageEscape);
            // Keep clearSharedEntities false so Bastion's Supernova visual wave completes smoothly;
            // RailShooterEscapeController clears enemy projectiles and mounts the carriage on Enter.
            TransitionTo(GameAct.Act2, GamePlayMode.CarriageEscape, in ctx, clearSharedEntities: false);
        }

        /// <summary>
        /// Zero-reload instant return to Hub Sanctuary reusing prewarmed pools, atlases, and UI canvases.
        /// </summary>
        public void ReturnToHub()
        {
            if (_isTransitioning || _ctx == null) return;

            _isTransitioning = true;
            try
            {
                if (CurrentMode != null && CurrentMode.IsModeActive)
                {
                    CurrentMode.Exit();
                }
                CurrentMode = null;

                ResetAllRegisteredModes();
                ClearSharedArenaState();

                _ctx.GemManagerView?.ClearAll();
                _ctx.ChestView?.ClearAll();
                _ctx.EventManagerView?.ClearActiveRunVisuals();
                _ctx.StrategicEventWorldView?.ClearAll();

                _ctx.PauseView?.ResetAndHide();
                _ctx.VictoryView?.ResetAndHide();
                _ctx.GameOverView?.ResetAndHide();
                _ctx.LevelUpView?.ResetAndHide();
                _ctx.StrategicEventUiView?.ResetAndHide();
                _ctx.EndlessMutatorDraftView?.ResetAndHide();
                _ctx.CampfireView?.ResetAndHide();
                _ctx.Phase19Coordinator?.OnReturnToHub();
                HitStopManager.Instance?.CancelHitStop();
                TimeScaleManager.ResetAll();

#if UNITY_EDITOR || DEVELOPMENT_BUILD
                _ctx.DevConsoleView?.Hide();
                _ctx.SkillTuningView?.Hide();
#endif

                _ctx.GemCounterView?.ResetRun();
                _ctx.LevelSystem?.Reset();
                _ctx.DamageMeter?.Reset();
                _ctx.AchievementManager?.ResetRunCounters();
                _ctx.RewardManager?.ResetPityCounter();
                _ctx.PartySwitchCtrl?.ClearParty();
                _ctx.CompanionManager?.HideAllForHub();
                _ctx.GameSession?.ResetForHubReturn();

                var hub = GetMode(GamePlayMode.HubSanctuary);
                var hubCtx = new ModeTransitionContext(GameAct.Act1, GamePlayMode.HubSanctuary);
                CurrentMode = hub;
                CurrentModeId = GamePlayMode.HubSanctuary;
                CurrentAct = GameAct.Act1;
                TransitionCount++;
                hub?.Enter(in hubCtx);
            }
            finally
            {
                _isTransitioning = false;
            }
        }

        private void ResetAllRegisteredModes()
        {
            for (int i = 1; i < ModeSlotCount; i++)
            {
                _modesById[i]?.ResetForNewRun();
            }
        }

        private void ClearSharedArenaState()
        {
            _ctx?.BossPatternDispatcher?.ClearAll();
            _ctx?.SpawnerView?.ClearAllMonstersAndBosses();
            _ctx?.EnemyProjManagerView?.ClearAll();
            _ctx?.ProjManagerView?.ClearAll();
            _ctx?.SkillFieldSimulation?.ClearAll();
            _ctx?.CometExplosionVfx?.ClearAll();
            _ctx?.PersistentZoneVfx?.ClearAll();
            _ctx?.RadialSlashWaveVfx?.ClearAll();
            _ctx?.ChainBoomerangVfx?.ClearAll();
            _ctx?.FieldObjectView?.ClearAll();
            _ctx?.StrategicEventWorldView?.ClearAll();
            _ctx?.BackgroundManager?.SetAutoScrollVelocity(Vector2.zero);
            HitStopManager.Instance?.CancelHitStop();
            TimeScaleManager.PopPause("title_menu");
            TimeScaleManager.PopPause("stage_victory");
            TimeScaleManager.PopPause("game_over");
        }

        private void SyncDomainSession(GameAct act, GamePlayMode mode, bool isCarryOver)
        {
            var session = _ctx?.GameSession;
            if (session == null) return;

            if (isCarryOver)
            {
                session.ResumeForNextAct(act, mode);
            }
            else if (mode == GamePlayMode.HubSanctuary)
            {
                session.EnterHubSanctuary();
            }
            else
            {
                session.StartGame(act, mode);
            }
        }

        private void SyncBackgroundForMode(GameAct act, GamePlayMode mode)
        {
            // Never call SetBiomeTheme when entering HubSanctuary or SideScrollDimension
            // so HubSanctuary ambience is never overwritten by a spurious Act1 BiomeThemeChangedEvent.
            if (mode == GamePlayMode.HubSanctuary || mode == GamePlayMode.SideScrollDimension) return;
            var bg = _ctx?.BackgroundManager;
            if (bg == null) return;

            if (!bg.gameObject.activeSelf) bg.gameObject.SetActive(true);
            bg.SetTilesVisible(true);
            bg.SetBiomeTheme(act);
        }
    }
}

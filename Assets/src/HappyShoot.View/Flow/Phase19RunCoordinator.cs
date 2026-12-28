using HappyShoot.Domain.Codex;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.LevelDesign;
using HappyShoot.Domain.Progression;
using HappyShoot.Domain.Session;

namespace HappyShoot.View.Flow
{
    /// <summary>
    /// Non-singleton SRP coordinator extracted from GameFlowDirector (keeping it <= 500 lines)
    /// that orchestrates Phase 19 run lifecycle hooks:
    /// - GemManager Act-targeted & Endless Gem Blessing synchronization
    /// - Codex milestone bonus lookup & end-of-run save flushing
    /// - Seeded Challenge deterministic mutator application & S/A/B/C score/reward settlement
    /// - Ascension clear persistence on Victory.
    /// </summary>
    public sealed class Phase19RunCoordinator
    {
        private readonly GameRuntimeContext _ctx;
        private readonly EndlessMutatorSystem _challengeMutators = new EndlessMutatorSystem();
        private bool _hasActiveChallenge;
        private SeededChallengeDescriptor _activeChallenge;
        private int _activeAscensionTier;
        private bool _settledThisRun;

        public bool HasActiveChallenge => _hasActiveChallenge;
        public SeededChallengeDescriptor ActiveChallenge => _activeChallenge;

        public Phase19RunCoordinator(GameRuntimeContext ctx)
        {
            _ctx = ctx;
        }

        public CodexMilestoneBonuses GetCodexBonuses()
        {
            return _ctx?.CodexTracker != null
                ? _ctx.CodexTracker.ComputeMilestoneBonuses()
                : CodexMilestoneBonuses.Empty;
        }

        public void SyncGemDistribution(GameAct act, GamePlayMode mode)
        {
            var gemMgr = _ctx?.GemManagerView?.DomainManager;
            if (gemMgr == null) return;

            gemMgr.ActiveAct = act;
            gemMgr.ActiveMode = mode;

            int rawBlessing = _ctx.UnifiedSaveManager != null
                ? _ctx.UnifiedSaveManager.Data.SelectedEndlessGemBlessing
                : -1;
            gemMgr.EndlessGemBlessing = (rawBlessing >= 0 && rawBlessing <= 2) ? (GemType?)rawBlessing : null;
        }

        public void OnExpeditionLaunched(ExpeditionLaunchRequest request, ExpeditionParty party)
        {
            _settledThisRun = false;
            _activeAscensionTier = request.AscensionTier;
            _challengeMutators.Reset();
            _hasActiveChallenge = request.IsSeededChallenge;

            SyncGemDistribution(request.TargetAct, request.TargetMode);

            if (!request.IsSeededChallenge) return;

            _activeChallenge = new SeededChallengeDescriptor(
                request.ChallengeId,
                request.ChallengeCadence,
                request.DeterministicSeed ?? 1337,
                request.TargetAct,
                request.StartingLeader,
                request.ChallengeMutator1,
                request.ChallengeMutator2,
                firstClearBonusGold: request.ChallengeCadence == ChallengeCadence.Weekly
                    ? DefaultSeededChallengePolicy.WeeklyFirstClearGold
                    : (request.ChallengeCadence == ChallengeCadence.Daily ? DefaultSeededChallengePolicy.DailyFirstClearGold : 0),
                firstClearBonusGems: request.ChallengeCadence == ChallengeCadence.Weekly
                    ? DefaultSeededChallengePolicy.WeeklyFirstClearGems
                    : (request.ChallengeCadence == ChallengeCadence.Daily ? DefaultSeededChallengePolicy.DailyFirstClearGems : 0));

            _challengeMutators.TrySelectMutator(request.ChallengeMutator1);
            _challengeMutators.TrySelectMutator(request.ChallengeMutator2);
            if (party != null)
            {
                for (int i = 0; i < party.Slots.Count; i++)
                {
                    var hero = party.Slots[i]?.Hero;
                    if (hero != null)
                    {
                        hero.SetRandomSeed(_activeChallenge.DeterministicSeed + i);
                        _challengeMutators.ApplyToPlayer(hero);
                    }
                }
            }

            ref readonly var m1 = ref EndlessMutatorSystem.GetDefinition(request.ChallengeMutator1);
            ref readonly var m2 = ref EndlessMutatorSystem.GetDefinition(request.ChallengeMutator2);
            _ctx?.EventBus?.Publish(new BattleBannerEvent(
                $"차원 균열 개시 — {_activeChallenge.SeedCodeDisplay}",
                $"고정 변이: {m1.TitleKo} + {m2.TitleKo}",
                "portal", 3.2f, colorTheme: 2));
        }

        public void OnRunSettled(bool isVictory)
        {
            if (_settledThisRun || _ctx == null) return;
            _settledThisRun = true;

            var saveMgr = _ctx.UnifiedSaveManager;
            if (saveMgr != null)
            {
                if (_ctx.CodexTracker != null)
                {
                    _ctx.CodexTracker.FlushToSave(saveMgr.Data);
                }

                if (isVictory && _activeAscensionTier >= 0)
                {
                    saveMgr.RecordAscensionClear(_activeAscensionTier);
                }

                if (_hasActiveChallenge && _ctx.GameSession != null)
                {
                    var session = _ctx.GameSession;
                    int reactions = _ctx.DamageMeter != null ? _ctx.DamageMeter.TotalReactionCount : 0;
                    int bosses = isVictory ? 1 : 0;
                    var score = SeededChallengeDirector.EvaluateScore(
                        session.KillCount, bosses, reactions, session.ElapsedTime, isVictory);

                    bool eligible = isVictory || session.ElapsedTime >= 60f;
                    SeededChallengeDirector.RecordResultToSave(
                        saveMgr.Data, in _activeChallenge, score.TotalScore, eligible,
                        out bool isNewBest, out bool grantedReward);

                    if (grantedReward && _ctx.SkillTreeManager != null)
                    {
                        if (_activeChallenge.FirstClearBonusGold > 0)
                            _ctx.SkillTreeManager.AddGold(_activeChallenge.FirstClearBonusGold);
                        int perColor = _activeChallenge.FirstClearBonusGems / 3;
                        if (perColor > 0)
                        {
                            _ctx.SkillTreeManager.AddGems(GemType.Ruby, perColor);
                            _ctx.SkillTreeManager.AddGems(GemType.Emerald, perColor);
                            _ctx.SkillTreeManager.AddGems(GemType.Amethyst, perColor);
                        }
                    }

                    string rank = ChallengeRunScoreBreakdown.GetRankLabel(score.Rank);
                    string bestTag = isNewBest ? " (신기록!)" : string.Empty;
                    _ctx.EventBus?.Publish(new BattleBannerEvent(
                        $"시드 챌린지 정산 — 랭크 {rank}{bestTag}",
                        $"최종 점수 {score.TotalScore:N0} pts" + (grantedReward ? $" · 첫 보상 +{_activeChallenge.FirstClearBonusGold}G!" : string.Empty),
                        "star", 3.4f, colorTheme: 4));
                }

                saveMgr.Save();
            }
        }

        public void OnReturnToHub()
        {
            if (_ctx?.CodexTracker != null && _ctx.UnifiedSaveManager != null && _ctx.CodexTracker.IsDirty)
            {
                _ctx.CodexTracker.FlushToSave(_ctx.UnifiedSaveManager.Data);
                _ctx.UnifiedSaveManager.Save();
            }
            _hasActiveChallenge = false;
            _settledThisRun = false;
            _challengeMutators.Reset();
            _ctx?.CodexView?.Hide();
            _ctx?.SeededChallengeView?.Hide();
        }
    }
}

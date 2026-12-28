using HappyShoot.Domain.Events;
using HappyShoot.Domain.Session;

namespace HappyShoot.View.Flow
{
    /// <summary>
    /// Zero-GC value-type context delivered by GameFlowDirector into IGameModeController.Enter.
    /// </summary>
    public readonly struct ModeTransitionContext
    {
        public GameAct Act { get; }
        public GamePlayMode Mode { get; }
        public bool IsCarryOver { get; }
        public ExpeditionLaunchRequest? LaunchRequest { get; }
        public Act1StartPhase Act1StartPhase { get; }
        public bool IsDevMode { get; }

        public ModeTransitionContext(
            GameAct act,
            GamePlayMode mode,
            bool isCarryOver = false,
            ExpeditionLaunchRequest? launchRequest = null,
            Act1StartPhase act1StartPhase = Act1StartPhase.Phase1,
            bool isDevMode = false)
        {
            Act = act;
            Mode = mode;
            IsCarryOver = isCarryOver;
            LaunchRequest = launchRequest;
            Act1StartPhase = act1StartPhase;
            IsDevMode = isDevMode;
        }
    }

    /// <summary>
    /// Unified lifecycle contract for all 9 HappyShoot gameplay modes orchestrated by GameFlowDirector.
    /// Only the single active mode receives Tick(dt) each frame.
    /// </summary>
    public interface IGameModeController
    {
        GamePlayMode ModeId { get; }
        GameAct DefaultAct { get; }
        bool IsModeActive { get; }

        void Enter(in ModeTransitionContext ctx);
        void Tick(float dt);
        void Exit();
        void ResetForNewRun();
    }
}

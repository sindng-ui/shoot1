using System;

namespace HappyShoot.Domain.Progression
{
    public enum TutorialStep
    {
        Move = 0,
        Dash = 1,
        CollectExp = 2,
        SwitchAndTactics = 3,
        Completed = 4
    }

    /// <summary>
    /// Non-blocking 30-second interactive 4-step onboarding tutorial state machine.
    /// Advances immediately on player actions or after 7.5s per step, freezing timers during pauses.
    /// </summary>
    public class OnboardingTutorialTracker
    {
        public const int StepCount = 4;
        public const float DefaultStepDuration = 7.5f; // 4 * 7.5s = 30.0s total
        public const float MoveDistanceRequired = 2.5f;

        private float _accumulatedMoveDistance;

        public bool IsActive { get; private set; }
        public bool IsCompleted { get; private set; }
        public bool WasSkipped { get; private set; }
        public TutorialStep CurrentStep { get; private set; } = TutorialStep.Move;
        public int StepIndex => CurrentStep == TutorialStep.Completed ? StepCount : (int)CurrentStep;
        public int TotalSteps => StepCount;
        public float StepDuration { get; }
        public float StepElapsed { get; private set; }
        public float TotalElapsed { get; private set; }
        public float StepProgressNormalized => StepDuration > 0f
            ? Math.Max(0f, Math.Min(1f, StepElapsed / StepDuration))
            : 1f;

        public event Action<TutorialStep> OnStepChanged;
        public event Action<bool> OnCompleted;

        public OnboardingTutorialTracker(float stepDurationSeconds = DefaultStepDuration)
        {
            StepDuration = stepDurationSeconds > 0.5f ? stepDurationSeconds : DefaultStepDuration;
        }

        public void Start()
        {
            if (IsCompleted) return;
            IsActive = true;
            WasSkipped = false;
            CurrentStep = TutorialStep.Move;
            StepElapsed = 0f;
            TotalElapsed = 0f;
            _accumulatedMoveDistance = 0f;
            OnStepChanged?.Invoke(CurrentStep);
        }

        public void Reset()
        {
            IsActive = false;
            IsCompleted = false;
            WasSkipped = false;
            CurrentStep = TutorialStep.Move;
            StepElapsed = 0f;
            TotalElapsed = 0f;
            _accumulatedMoveDistance = 0f;
        }

        public void Update(float unscaledDeltaTime, bool isPaused)
        {
            if (!IsActive || IsCompleted || isPaused || unscaledDeltaTime <= 0f)
                return;

            StepElapsed += unscaledDeltaTime;
            TotalElapsed += unscaledDeltaTime;

            if (StepElapsed >= StepDuration)
            {
                AdvanceStep();
            }
        }

        public void NotifyMovedDistance(float deltaMeters)
        {
            if (!IsActive || IsCompleted || CurrentStep != TutorialStep.Move || deltaMeters <= 0f)
                return;

            _accumulatedMoveDistance += deltaMeters;
            if (_accumulatedMoveDistance >= MoveDistanceRequired)
            {
                AdvanceStep();
            }
        }

        public void NotifyDashed()
        {
            if (!IsActive || IsCompleted || CurrentStep != TutorialStep.Dash)
                return;

            AdvanceStep();
        }

        public void NotifyExpOrLevelGained()
        {
            if (!IsActive || IsCompleted || CurrentStep != TutorialStep.CollectExp)
                return;

            AdvanceStep();
        }

        public void NotifyLeaderSwitchedOrTacticsChanged()
        {
            if (!IsActive || IsCompleted || CurrentStep != TutorialStep.SwitchAndTactics)
                return;

            AdvanceStep();
        }

        public void Skip()
        {
            if (IsCompleted) return;
            IsActive = false;
            IsCompleted = true;
            WasSkipped = true;
            CurrentStep = TutorialStep.Completed;
            OnStepChanged?.Invoke(CurrentStep);
            OnCompleted?.Invoke(true);
        }

        private void AdvanceStep()
        {
            if (IsCompleted) return;

            int next = (int)CurrentStep + 1;
            if (next >= StepCount)
            {
                IsActive = false;
                IsCompleted = true;
                WasSkipped = false;
                CurrentStep = TutorialStep.Completed;
                StepElapsed = StepDuration;
                OnStepChanged?.Invoke(CurrentStep);
                OnCompleted?.Invoke(false);
            }
            else
            {
                CurrentStep = (TutorialStep)next;
                StepElapsed = 0f;
                OnStepChanged?.Invoke(CurrentStep);
            }
        }
    }
}

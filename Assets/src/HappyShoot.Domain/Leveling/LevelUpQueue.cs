using System.Collections.Generic;

namespace HappyShoot.Domain.Leveling
{
    /// <summary>
    /// Lossless FIFO multi-level-up queue preventing simultaneous EXP bursts
    /// (e.g., Vacuum Orb or Boss kills) from overwriting or dropping reward selections.
    /// Pre-allocated for zero-GC steady state.
    /// </summary>
    public class LevelUpQueue
    {
        private readonly Queue<int> _pendingLevels = new Queue<int>(8);

        public bool IsActive { get; private set; }
        public int ActiveLevel { get; private set; }
        public int PendingCount => _pendingLevels.Count;
        public int TotalRemainingCount => (IsActive ? 1 : 0) + _pendingLevels.Count;
        public bool HasPending => _pendingLevels.Count > 0;

        public void Enqueue(int newLevel)
        {
            if (newLevel <= 0) return;
            _pendingLevels.Enqueue(newLevel);
        }

        /// <summary>
        /// Begins processing the next queued level-up if none is currently active.
        /// </summary>
        public bool TryBeginNext(out int level)
        {
            if (IsActive || _pendingLevels.Count == 0)
            {
                level = ActiveLevel;
                return false;
            }

            ActiveLevel = _pendingLevels.Dequeue();
            IsActive = true;
            level = ActiveLevel;
            return true;
        }

        /// <summary>
        /// Marks the active level-up choice complete and immediately dequeues the next pending level if available.
        /// Returns true when another queued level-up should be shown seamlessly without unpausing.
        /// </summary>
        public bool CompleteCurrentAndTryNext(out int nextLevel)
        {
            if (_pendingLevels.Count > 0)
            {
                ActiveLevel = _pendingLevels.Dequeue();
                IsActive = true;
                nextLevel = ActiveLevel;
                return true;
            }

            IsActive = false;
            ActiveLevel = 0;
            nextLevel = 0;
            return false;
        }

        public void Clear()
        {
            _pendingLevels.Clear();
            IsActive = false;
            ActiveLevel = 0;
        }
    }
}

using System;
using HappyShoot.Domain.Events;

namespace HappyShoot.Domain.Session
{
    /// <summary>
    /// Pure C# domain entity that manages the lifecycle, Act/Mode state machine, stats, and states of a single gameplay session run.
    /// </summary>
    public class GameSessionEntity
    {
        public GameState CurrentState { get; private set; } = GameState.None;
        public GameAct CurrentAct { get; private set; } = GameAct.Act1;
        public GamePlayMode CurrentMode { get; private set; } = GamePlayMode.None;

        public float ElapsedTime { get; private set; }
        public int Minutes => (int)(ElapsedTime / 60f);
        public int Seconds => (int)(ElapsedTime % 60f);
        public int KillCount { get; private set; }
        public int GoldEarned { get; private set; }
        public int PlayerLevel { get; private set; } = 1;

        public bool IsPlaying => CurrentState == GameState.Playing;
        public bool IsPaused => CurrentState == GameState.Paused;
        public bool IsGameOver => CurrentState == GameState.GameOver;
        public bool IsVictory => CurrentState == GameState.Victory;

        public bool IsTopDownSurvival => CurrentMode == GamePlayMode.TopDownSurvival;
        public bool IsSideScrollMode => CurrentMode == GamePlayMode.SideScrollDimension;
        public bool IsBastionDefense => CurrentMode == GamePlayMode.BastionDefense;
        public bool IsCarriageEscape => CurrentMode == GamePlayMode.CarriageEscape;
        public bool IsAct2Mode => CurrentAct == GameAct.Act2 || IsBastionDefense || IsCarriageEscape;
        public bool IsAct3Mode => CurrentAct == GameAct.Act3 || CurrentMode == GamePlayMode.Act3Volcano;
        public bool IsAct4Mode => CurrentAct == GameAct.Act4 || CurrentMode == GamePlayMode.Act4VoidCitadel;
        public bool IsEndlessMode => CurrentMode == GamePlayMode.EndlessSurvival;
        public bool IsSandboxMode => CurrentMode == GamePlayMode.Sandbox;
        public bool IsHubSanctuary => CurrentMode == GamePlayMode.HubSanctuary;
        public bool AllowPartySwitching => IsPlaying && !IsSideScrollMode && !IsCarriageEscape;
        public bool AllowStandardSpawning => IsPlaying && CurrentMode == GamePlayMode.TopDownSurvival;
        public bool AllowFieldObjects => IsPlaying &&
            (CurrentMode == GamePlayMode.TopDownSurvival ||
             CurrentMode == GamePlayMode.Act3Volcano ||
             CurrentMode == GamePlayMode.Act4VoidCitadel ||
             CurrentMode == GamePlayMode.EndlessSurvival);

        private int _settledGold;
        private int _settledRuby;
        private int _settledEmerald;
        private int _settledAmethyst;
        private bool _hasIncrementedClearCount;

        private readonly EventBus _eventBus;
        private float _timeSyncTimer;
        private int _cachedFormattedSeconds = -1;
        private string _cachedFormattedTime = "00:00";
        private const float TimeSyncInterval = 0.5f; // Sync event every 0.5s for performance

        public GameSessionEntity(EventBus eventBus = null)
        {
            _eventBus = eventBus;
            SubscribeEvents();
        }

        private void SubscribeEvents()
        {
            if (_eventBus == null) return;

            _eventBus.Subscribe<PlayerDiedEvent>(OnPlayerDied);
            _eventBus.Subscribe<MonsterDiedEvent>(OnMonsterDied);
            _eventBus.Subscribe<PlayerLevelUpEvent>(OnLevelUp);
        }

        public void StartGame()
        {
            if (CurrentMode == GamePlayMode.None || CurrentMode == GamePlayMode.HubSanctuary)
            {
                SetMode(GameAct.Act1, GamePlayMode.TopDownSurvival);
            }
            SetState(GameState.Playing);
        }

        public void StartGame(GameAct act, GamePlayMode mode)
        {
            SetMode(act, mode);
            SetState(GameState.Playing);
        }

        public void SetMode(GameAct act, GamePlayMode mode)
        {
            if (CurrentAct == act && CurrentMode == mode) return;

            GameAct prevAct = CurrentAct;
            GamePlayMode prevMode = CurrentMode;
            CurrentAct = act;
            CurrentMode = mode;
            _eventBus?.Publish(new GameModeChangedEvent(prevAct, act, prevMode, mode));
        }

        public void EnterSideScrollMode() => SetMode(CurrentAct, GamePlayMode.SideScrollDimension);
        public void ExitSideScrollMode() => SetMode(CurrentAct, GamePlayMode.TopDownSurvival);
        public void StartBastionDefense() => SetMode(GameAct.Act2, GamePlayMode.BastionDefense);
        public void StartCarriageEscape() => SetMode(GameAct.Act2, GamePlayMode.CarriageEscape);
        public void StartAct3Volcano() => SetMode(GameAct.Act3, GamePlayMode.Act3Volcano);
        public void StartAct4VoidCitadel() => SetMode(GameAct.Act4, GamePlayMode.Act4VoidCitadel);
        public void StartEndlessSurvival() => SetMode(GameAct.Act1, GamePlayMode.EndlessSurvival);
        public void EnterSandboxMode() => SetMode(GameAct.Act1, GamePlayMode.Sandbox);
        public void EnterHubSanctuary() => SetMode(GameAct.Act1, GamePlayMode.HubSanctuary);

        /// <summary>
        /// Seamlessly resumes an active run from Victory into the next campaign Act while preserving build stats, kills, gold, and level.
        /// </summary>
        public void ResumeForNextAct(GameAct nextAct, GamePlayMode nextMode)
        {
            SetMode(nextAct, nextMode);
            SetState(GameState.Playing);
        }

        public void Pause()
        {
            if (CurrentState == GameState.Playing)
            {
                SetState(GameState.Paused);
            }
        }

        public void Resume()
        {
            if (CurrentState == GameState.Paused)
            {
                SetState(GameState.Playing);
            }
        }

        public void TogglePause()
        {
            if (CurrentState == GameState.Playing)
            {
                Pause();
            }
            else if (CurrentState == GameState.Paused)
            {
                Resume();
            }
        }

        public void SetGameOver()
        {
            if (CurrentState != GameState.GameOver)
            {
                SetState(GameState.GameOver);
            }
        }

        public void SetVictory()
        {
            if (CurrentState != GameState.Victory && CurrentState != GameState.GameOver)
            {
                SetState(GameState.Victory);
            }
        }

        public void Update(float deltaTime)
        {
            if (CurrentState != GameState.Playing || deltaTime <= 0f)
                return;

            ElapsedTime += deltaTime;
            _timeSyncTimer += deltaTime;

            if (_timeSyncTimer >= TimeSyncInterval)
            {
                _timeSyncTimer = 0f;
                _eventBus?.Publish(new SurvivalTimeUpdatedEvent(ElapsedTime));
            }
        }

        public void AddKill(int count = 1)
        {
            if (count <= 0 || !IsPlaying) return;

            KillCount += count;
            _eventBus?.Publish(new KillCountUpdatedEvent(KillCount, count));
        }

        public void AddGold(int amount)
        {
            if (amount <= 0) return;

            GoldEarned += amount;
            _eventBus?.Publish(new GoldGainedEvent(GoldEarned, amount));
        }

        /// <summary>
        /// Spends in-run session gold (e.g. Level-Up card rerolls) and updates HUD via GoldGainedEvent.
        /// </summary>
        public bool TrySpendGold(int amount)
        {
            if (amount <= 0) return true;
            if (GoldEarned < amount) return false;

            GoldEarned -= amount;
            if (_settledGold > GoldEarned) _settledGold = GoldEarned;
            _eventBus?.Publish(new GoldGainedEvent(GoldEarned, -amount));
            return true;
        }

        public int ConsumeUnsettledGold()
        {
            int delta = Math.Max(0, GoldEarned - _settledGold);
            if (delta > 0) _settledGold = GoldEarned;
            return delta;
        }

        public void ConsumeUnsettledGems(int totalRuby, int totalEmerald, int totalAmethyst, out int deltaRuby, out int deltaEmerald, out int deltaAmethyst)
        {
            deltaRuby = Math.Max(0, totalRuby - _settledRuby);
            deltaEmerald = Math.Max(0, totalEmerald - _settledEmerald);
            deltaAmethyst = Math.Max(0, totalAmethyst - _settledAmethyst);
            _settledRuby += deltaRuby;
            _settledEmerald += deltaEmerald;
            _settledAmethyst += deltaAmethyst;
        }

        public bool TryConsumeRunClearCountIncrement()
        {
            if (_hasIncrementedClearCount) return false;
            _hasIncrementedClearCount = true;
            return true;
        }

        public void ResetGold()
        {
            int oldGold = GoldEarned;
            GoldEarned = 0;
            _settledGold = 0;
            _eventBus?.Publish(new GoldGainedEvent(0, -oldGold));
        }

        public void ResetSession()
        {
            ElapsedTime = 0f;
            _timeSyncTimer = 0f;
            _cachedFormattedSeconds = 0;
            _cachedFormattedTime = "00:00";
            KillCount = 0;
            GoldEarned = 0;
            _settledGold = 0;
            _settledRuby = 0;
            _settledEmerald = 0;
            _settledAmethyst = 0;
            _hasIncrementedClearCount = false;
            PlayerLevel = 1;
            SetMode(GameAct.Act1, GamePlayMode.TopDownSurvival);
            SetState(GameState.Playing);
        }

        /// <summary>
        /// Resets run-scoped telemetry and settlement watermarks without mutating mode or state.
        /// Invoked at the start of any non-carry-over expedition launch.
        /// </summary>
        public void ResetRunCounters()
        {
            ElapsedTime = 0f;
            _timeSyncTimer = 0f;
            _cachedFormattedSeconds = 0;
            _cachedFormattedTime = "00:00";
            KillCount = 0;
            GoldEarned = 0;
            _settledGold = 0;
            _settledRuby = 0;
            _settledEmerald = 0;
            _settledAmethyst = 0;
            _hasIncrementedClearCount = false;
            PlayerLevel = 1;
        }

        /// <summary>
        /// Resets all run counters, settlement watermarks, and returns the session cleanly to Hub Sanctuary
        /// with GameState.None for zero-reload instant Hub return.
        /// </summary>
        public void ResetForHubReturn()
        {
            ResetRunCounters();
            SetMode(GameAct.Act1, GamePlayMode.HubSanctuary);
            SetState(GameState.None);
        }

        private void SetState(GameState newState)
        {
            if (CurrentState == newState) return;

            GameState oldState = CurrentState;
            CurrentState = newState;
            _eventBus?.Publish(new GameStateChangedEvent(oldState, newState));
        }

        private void OnPlayerDied(PlayerDiedEvent evt)
        {
            SetGameOver();
        }

        private void OnMonsterDied(MonsterDiedEvent evt)
        {
            AddKill(1);
            if (evt.GoldValue > 0)
            {
                AddGold(evt.GoldValue);
            }
        }

        private void OnLevelUp(PlayerLevelUpEvent evt)
        {
            PlayerLevel = evt.NewLevel;
        }

        /// <summary>
        /// Formats elapsed time as MM:SS with zero allocation when queried within the same second.
        /// </summary>
        public string GetFormattedTime()
        {
            int totalSeconds = (int)ElapsedTime;
            if (totalSeconds != _cachedFormattedSeconds)
            {
                _cachedFormattedSeconds = totalSeconds;
                int m = totalSeconds / 60;
                int s = totalSeconds % 60;
                _cachedFormattedTime = $"{m:D2}:{s:D2}";
            }
            return _cachedFormattedTime;
        }
    }
}

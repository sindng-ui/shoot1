using System;

namespace HappyShoot.Domain.Events
{
    public enum GameState
    {
        None = 0,
        Playing = 1,
        Paused = 2,
        GameOver = 3,
        Victory = 4
    }

    /// <summary>
    /// Published when the overall game session state transitions.
    /// </summary>
    public readonly struct GameStateChangedEvent : IDomainEvent
    {
        public GameState PreviousState { get; }
        public GameState NewState { get; }

        public GameStateChangedEvent(GameState previousState, GameState newState)
        {
            PreviousState = previousState;
            NewState = newState;
        }
    }

    /// <summary>
    /// Published when elapsed survival time updates.
    /// </summary>
    public readonly struct SurvivalTimeUpdatedEvent : IDomainEvent
    {
        public float TotalSeconds { get; }
        public int Minutes { get; }
        public int Seconds { get; }

        public SurvivalTimeUpdatedEvent(float totalSeconds)
        {
            TotalSeconds = Math.Max(0f, totalSeconds);
            Minutes = (int)(TotalSeconds / 60f);
            Seconds = (int)(TotalSeconds % 60f);
        }
    }

    /// <summary>
    /// Published when monster kill count is updated.
    /// </summary>
    public readonly struct KillCountUpdatedEvent : IDomainEvent
    {
        public int TotalKills { get; }
        public int AddedKills { get; }

        public KillCountUpdatedEvent(int totalKills, int addedKills)
        {
            TotalKills = totalKills;
            AddedKills = addedKills;
        }
    }

    /// <summary>
    /// Published when player obtains gold during the run.
    /// </summary>
    public readonly struct GoldGainedEvent : IDomainEvent
    {
        public int TotalGold { get; }
        public int AddedGold { get; }

        public GoldGainedEvent(int totalGold, int addedGold)
        {
            TotalGold = totalGold;
            AddedGold = addedGold;
        }
    }

    public enum GameAct
    {
        Act1 = 1,
        Act2 = 2,
        Act3 = 3,
        Act4 = 4
    }

    public enum GamePlayMode
    {
        None = 0,
        TopDownSurvival = 1,
        SideScrollDimension = 2,
        BastionDefense = 3,
        CarriageEscape = 4,
        Sandbox = 5,
        Act3Volcano = 6,
        Act4VoidCitadel = 7,
        EndlessSurvival = 8,
        HubSanctuary = 9
    }

    /// <summary>
    /// Published when the session transitions between Acts or gameplay modes.
    /// </summary>
    public readonly struct GameModeChangedEvent : IDomainEvent
    {
        public GameAct PreviousAct { get; }
        public GameAct NewAct { get; }
        public GamePlayMode PreviousMode { get; }
        public GamePlayMode NewMode { get; }

        public GameModeChangedEvent(GameAct previousAct, GameAct newAct, GamePlayMode previousMode, GamePlayMode newMode)
        {
            PreviousAct = previousAct;
            NewAct = newAct;
            PreviousMode = previousMode;
            NewMode = newMode;
        }
    }

    /// <summary>
    /// Published when the battlefield visual biome theme changes (including Endless biome rotation),
    /// decoupling Background rendering from Audio ambience and VFX listeners.
    /// </summary>
    public readonly struct BiomeThemeChangedEvent : IDomainEvent
    {
        public GameAct Act { get; }

        public BiomeThemeChangedEvent(GameAct act)
        {
            Act = act;
        }
    }

    /// <summary>
    /// Published whenever a player's equipped skills or passives change so HUD updates event-driven (0-GC).
    /// </summary>
    public readonly struct PlayerLoadoutChangedEvent : IDomainEvent
    {
        public int PlayerId { get; }

        public PlayerLoadoutChangedEvent(int playerId)
        {
            PlayerId = playerId;
        }
    }

    /// <summary>
    /// Published for non-blocking top-center cinematic battlefield announcements
    /// (Act 3 magma eruptions, Act 4 void rifts, Endless boss rushes, act transitions).
    /// </summary>
    public readonly struct BattleBannerEvent : IDomainEvent
    {
        public string Title { get; }
        public string Subtitle { get; }
        public string IconKey { get; }
        public float Duration { get; }
        public int ColorTheme { get; }

        public BattleBannerEvent(
            string title,
            string subtitle = "",
            string iconKey = "warning",
            float duration = 2.6f,
            int colorTheme = 0)
        {
            Title = title ?? string.Empty;
            Subtitle = subtitle ?? string.Empty;
            IconKey = iconKey ?? string.Empty;
            Duration = duration > 0.2f ? duration : 2.6f;
            ColorTheme = colorTheme;
        }
    }
}

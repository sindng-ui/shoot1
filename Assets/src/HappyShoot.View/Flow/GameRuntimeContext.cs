using UnityEngine;
using HappyShoot.Domain.Achievements;
using HappyShoot.Domain.Codex;
using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Forge;
using HappyShoot.Domain.Leveling;
using HappyShoot.Domain.Meta;
using HappyShoot.Domain.Progression;
using HappyShoot.Domain.Save;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Stats;
using HappyShoot.View.Audio;
using HappyShoot.View.Background;
using HappyShoot.View.Bastion;
using HappyShoot.View.Cameras;
using HappyShoot.View.Chests;
using HappyShoot.View.Companion;
using HappyShoot.View.Forge;
using HappyShoot.View.Gems;
using HappyShoot.View.Hub;
using HappyShoot.View.LevelDesign;
using HappyShoot.View.Modes;
using HappyShoot.View.Monsters;
using HappyShoot.View.Player;
using HappyShoot.View.Projectiles;
using HappyShoot.View.Shop;
using HappyShoot.View.SideScroll;
using HappyShoot.View.SkillTree;
using HappyShoot.View.UI;
using HappyShoot.View.World;

namespace HappyShoot.View.Flow
{
    /// <summary>
    /// Lightweight non-singleton dependency injection container assembled once during GameBootstrap.
    /// Replaces global static .Instance lookups across mode controllers, UIs, and dev tools.
    /// </summary>
    public sealed class GameRuntimeContext
    {
        // Core Scene & Presentation Systems
        public Camera MainCamera;
        public CameraFollowView CamFollow;
        public BackgroundManager BackgroundManager;
        public PlayerView PlayerView;
        public PlayerDashController DashController;
        public MonsterSpawnerView SpawnerView;
        public ProjectileManagerView ProjManagerView;
        public EnemyProjectileManagerView EnemyProjManagerView;
        public SkillFieldSimulation SkillFieldSimulation;
        public CometExplosionVfxView CometExplosionVfx;
        public PersistentZoneVfxView PersistentZoneVfx;
        public RadialSlashWaveVfxView RadialSlashWaveVfx;
        public ChainBoomerangVfxView ChainBoomerangVfx;
        public GemManagerView GemManagerView;
        public SoundManagerView SoundView;
        public EventBus EventBus;

        // Pure C# Domain Managers
        public GameSessionEntity GameSession;
        public LevelSystem LevelSystem;
        public SkillRewardManager RewardManager;
        public SkillTreeManager SkillTreeManager;
        public MetaShopManager MetaShopManager;
        public RuneManager RuneManager;
        public UnifiedSaveManager UnifiedSaveManager;
        public AchievementManager AchievementManager;
        public DamageMeterTracker DamageMeter;
        public CodexProgressTracker CodexTracker;

        // UI, Party & World Coordinators
        public InGameHudView HudView;
        public SettingsDialogUiView SettingsDialogView;
        public MetaShopUiView MetaShopUiView;
        public SkillTreeUiView SkillTreeUiView;
        public MagicForgeUiView MagicForgeView;
        public InGameGemCounterHudView GemCounterView;
        public LevelUpUiView LevelUpView;
        public TreasureChestManagerView ChestView;
        public PauseMenuUiView PauseView;
        public StageVictoryUiView VictoryView;
        public GameOverResultUiView GameOverView;
        public CompanionManagerView CompanionManager;
        public PartySwitchController PartySwitchCtrl;
        public OnboardingTutorialUiView TutorialView;
        public FieldObjectManagerView FieldObjectView;
        public BattleEventManagerView EventManagerView;
        public StrategicEventWorldView StrategicEventWorldView;
        public StrategicEventUiView StrategicEventUiView;
        public EndlessHudView EndlessHudView;
        public EndlessMutatorDraftUiView EndlessMutatorDraftView;
        public CampfireIntermissionUiView CampfireView;
        public CodexUiView CodexView;
        public SeededChallengeUiView SeededChallengeView;
        public Phase19RunCoordinator Phase19Coordinator;
        public CarriageEscapeProgressBarView CarriageProgressBarView;
        public PerformanceDiagnosticsHudView PerfHudView;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public DevSkillSelectorUiView DevConsoleView;
        public SkillTuningUiView SkillTuningView;
#endif

        // Flow Orchestration & All 9 Registered Mode Controllers
        public GameFlowDirector FlowDirector;
        public BossPatternDispatcher BossPatternDispatcher;
        public HubSanctuaryController HubController;
        public Act1SurvivalModeController Act1ModeCtrl;
        public SideScrollModeController SideScrollCtrl;
        public BastionDefenseController BastionCtrl;
        public RailShooterEscapeController RailShooterCtrl;
        public Act3VolcanoModeController Act3Ctrl;
        public Act4VoidCitadelModeController Act4Ctrl;
        public EndlessModeController EndlessCtrl;
        public SandboxModeController SandboxCtrl;
    }
}

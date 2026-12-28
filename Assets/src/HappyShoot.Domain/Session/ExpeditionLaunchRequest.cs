using HappyShoot.Domain.Combat;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.LevelDesign;

namespace HappyShoot.Domain.Session
{
    /// <summary>
    /// Typed Act 1 starting wave phase for Editor/Dev jump overrides, replacing legacy int magic numbers (1~7).
    /// </summary>
    public enum Act1StartPhase
    {
        Phase1 = 1,
        Phase2 = 2,
        Phase3 = 3
    }

    /// <summary>
    /// Pure C# immutable, type-safe launch descriptor for starting any expedition from the Hub Sanctuary or tests.
    /// Eliminates legacy int startPhase magic numbers across Bootstrap, Hub, and Dev tools.
    /// </summary>
    public readonly struct ExpeditionLaunchRequest
    {
        public const string DefaultWizardStartSkillId = "fireball";

        public GameAct TargetAct { get; }
        public GamePlayMode TargetMode { get; }
        public Act1StartPhase Act1StartPhase { get; }
        public CharacterClassType StartingLeader { get; }
        public string WizardStartSkillId { get; }
        public string LeaderStartSkillId { get; }
        public int AscensionTier { get; }
        public bool IsDevMode { get; }
        public bool IsSandboxMode { get; }
        public int? DeterministicSeed { get; }
        public string ChallengeId { get; }
        public ChallengeCadence ChallengeCadence { get; }
        public EndlessMutatorId ChallengeMutator1 { get; }
        public EndlessMutatorId ChallengeMutator2 { get; }
        public bool IsSeededChallenge => DeterministicSeed.HasValue && !string.IsNullOrEmpty(ChallengeId);

        /// <summary>
        /// Act 2+, Act 3, Act 4, and EndlessSurvival deploy the full 3-hero expedition party.
        /// </summary>
        public bool UnlockAllHeroes =>
            TargetMode == GamePlayMode.BastionDefense
            || TargetMode == GamePlayMode.Act3Volcano
            || TargetMode == GamePlayMode.Act4VoidCitadel
            || TargetMode == GamePlayMode.EndlessSurvival;

        public ExpeditionLaunchRequest(
            GameAct targetAct,
            GamePlayMode targetMode,
            CharacterClassType startingLeader,
            string wizardStartSkillId = DefaultWizardStartSkillId,
            int ascensionTier = 0,
            Act1StartPhase act1StartPhase = Act1StartPhase.Phase1,
            bool isDevMode = false,
            bool isSandboxMode = false,
            string leaderStartSkillId = null,
            int? deterministicSeed = null,
            string challengeId = null,
            ChallengeCadence challengeCadence = ChallengeCadence.Daily,
            EndlessMutatorId challengeMutator1 = EndlessMutatorId.GlassCannon,
            EndlessMutatorId challengeMutator2 = EndlessMutatorId.SwarmProtocol)
        {
            if (isSandboxMode)
            {
                TargetAct = GameAct.Act1;
                TargetMode = GamePlayMode.Sandbox;
                Act1StartPhase = Act1StartPhase.Phase1;
                IsSandboxMode = true;
            }
            else
            {
                TargetAct = targetAct;
                TargetMode = targetMode == GamePlayMode.None ? GamePlayMode.TopDownSurvival : targetMode;
                IsSandboxMode = TargetMode == GamePlayMode.Sandbox;
                bool validPhase = (int)act1StartPhase >= (int)Act1StartPhase.Phase1
                    && (int)act1StartPhase <= (int)Act1StartPhase.Phase3;
                Act1StartPhase = (TargetMode == GamePlayMode.TopDownSurvival && validPhase)
                    ? act1StartPhase
                    : Act1StartPhase.Phase1;
            }

            StartingLeader = startingLeader;
            WizardStartSkillId = string.IsNullOrWhiteSpace(wizardStartSkillId)
                ? DefaultWizardStartSkillId
                : wizardStartSkillId;
            if (!string.IsNullOrWhiteSpace(leaderStartSkillId)
                && HeroClassCatalog.IsValidStartSkillForClass(startingLeader, leaderStartSkillId))
            {
                LeaderStartSkillId = leaderStartSkillId;
            }
            else if (HeroClassCatalog.IsValidStartSkillForClass(startingLeader, WizardStartSkillId))
            {
                LeaderStartSkillId = WizardStartSkillId;
            }
            else
            {
                LeaderStartSkillId = HeroClassCatalog.Get(startingLeader).DefaultStartSkillId;
            }
            AscensionTier = ascensionTier < 0 ? 0 : ascensionTier;
            IsDevMode = isDevMode;
            DeterministicSeed = deterministicSeed;
            ChallengeId = challengeId ?? string.Empty;
            ChallengeCadence = challengeCadence;
            ChallengeMutator1 = challengeMutator1;
            ChallengeMutator2 = challengeMutator2;
        }

        public string ResolveStartSkillFor(CharacterClassType classType)
        {
            if (classType == StartingLeader && HeroClassCatalog.IsValidStartSkillForClass(classType, LeaderStartSkillId))
                return LeaderStartSkillId;
            if (classType == CharacterClassType.Wizard && HeroClassCatalog.IsValidStartSkillForClass(CharacterClassType.Wizard, WizardStartSkillId))
                return WizardStartSkillId;
            return HeroClassCatalog.Get(classType).DefaultStartSkillId;
        }

        public static ExpeditionLaunchRequest CreateForAct1(
            CharacterClassType startingLeader,
            string wizardStartSkillId = DefaultWizardStartSkillId,
            int ascensionTier = 0,
            Act1StartPhase act1StartPhase = Act1StartPhase.Phase1,
            bool isDevMode = false,
            bool isSandboxMode = false,
            string leaderStartSkillId = null,
            int? deterministicSeed = null,
            string challengeId = null,
            ChallengeCadence challengeCadence = ChallengeCadence.Daily,
            EndlessMutatorId challengeMutator1 = EndlessMutatorId.GlassCannon,
            EndlessMutatorId challengeMutator2 = EndlessMutatorId.SwarmProtocol)
        {
            return new ExpeditionLaunchRequest(
                GameAct.Act1,
                GamePlayMode.TopDownSurvival,
                startingLeader,
                wizardStartSkillId,
                ascensionTier,
                act1StartPhase,
                isDevMode,
                isSandboxMode,
                leaderStartSkillId);
        }

        public static ExpeditionLaunchRequest CreateForAct2(
            CharacterClassType startingLeader,
            string wizardStartSkillId = DefaultWizardStartSkillId,
            int ascensionTier = 0,
            bool isDevMode = false,
            bool isSandboxMode = false,
            string leaderStartSkillId = null,
            int? deterministicSeed = null,
            string challengeId = null,
            ChallengeCadence challengeCadence = ChallengeCadence.Daily,
            EndlessMutatorId challengeMutator1 = EndlessMutatorId.GlassCannon,
            EndlessMutatorId challengeMutator2 = EndlessMutatorId.SwarmProtocol)
        {
            return new ExpeditionLaunchRequest(
                GameAct.Act2,
                GamePlayMode.BastionDefense,
                startingLeader,
                wizardStartSkillId,
                ascensionTier,
                Act1StartPhase.Phase1,
                isDevMode,
                isSandboxMode,
                leaderStartSkillId);
        }

        public static ExpeditionLaunchRequest CreateForAct3(
            CharacterClassType startingLeader,
            string wizardStartSkillId = DefaultWizardStartSkillId,
            int ascensionTier = 0,
            bool isDevMode = false,
            bool isSandboxMode = false,
            string leaderStartSkillId = null,
            int? deterministicSeed = null,
            string challengeId = null,
            ChallengeCadence challengeCadence = ChallengeCadence.Daily,
            EndlessMutatorId challengeMutator1 = EndlessMutatorId.GlassCannon,
            EndlessMutatorId challengeMutator2 = EndlessMutatorId.SwarmProtocol)
        {
            return new ExpeditionLaunchRequest(
                GameAct.Act3,
                GamePlayMode.Act3Volcano,
                startingLeader,
                wizardStartSkillId,
                ascensionTier,
                Act1StartPhase.Phase1,
                isDevMode,
                isSandboxMode,
                leaderStartSkillId);
        }

        public static ExpeditionLaunchRequest CreateForAct4(
            CharacterClassType startingLeader,
            string wizardStartSkillId = DefaultWizardStartSkillId,
            int ascensionTier = 0,
            bool isDevMode = false,
            bool isSandboxMode = false,
            string leaderStartSkillId = null,
            int? deterministicSeed = null,
            string challengeId = null,
            ChallengeCadence challengeCadence = ChallengeCadence.Daily,
            EndlessMutatorId challengeMutator1 = EndlessMutatorId.GlassCannon,
            EndlessMutatorId challengeMutator2 = EndlessMutatorId.SwarmProtocol)
        {
            return new ExpeditionLaunchRequest(
                GameAct.Act4,
                GamePlayMode.Act4VoidCitadel,
                startingLeader,
                wizardStartSkillId,
                ascensionTier,
                Act1StartPhase.Phase1,
                isDevMode,
                isSandboxMode,
                leaderStartSkillId);
        }

        public static ExpeditionLaunchRequest CreateForEndless(
            CharacterClassType startingLeader,
            string wizardStartSkillId = DefaultWizardStartSkillId,
            int ascensionTier = 0,
            bool isDevMode = false,
            bool isSandboxMode = false,
            string leaderStartSkillId = null,
            int? deterministicSeed = null,
            string challengeId = null,
            ChallengeCadence challengeCadence = ChallengeCadence.Daily,
            EndlessMutatorId challengeMutator1 = EndlessMutatorId.GlassCannon,
            EndlessMutatorId challengeMutator2 = EndlessMutatorId.SwarmProtocol)
        {
            return new ExpeditionLaunchRequest(
                GameAct.Act1,
                GamePlayMode.EndlessSurvival,
                startingLeader,
                wizardStartSkillId,
                ascensionTier,
                Act1StartPhase.Phase1,
                isDevMode,
                isSandboxMode,
                leaderStartSkillId);
        }

        public static ExpeditionLaunchRequest CreateForSideScroll(
            CharacterClassType startingLeader,
            string wizardStartSkillId = DefaultWizardStartSkillId,
            int ascensionTier = 0,
            bool isDevMode = false,
            string leaderStartSkillId = null)
        {
            return new ExpeditionLaunchRequest(
                GameAct.Act1,
                GamePlayMode.SideScrollDimension,
                startingLeader,
                wizardStartSkillId,
                ascensionTier,
                Act1StartPhase.Phase1,
                isDevMode,
                isSandboxMode: false,
                leaderStartSkillId: leaderStartSkillId);
        }

        public static ExpeditionLaunchRequest CreateForSandbox(
            CharacterClassType startingLeader,
            string wizardStartSkillId = DefaultWizardStartSkillId,
            int ascensionTier = 0,
            bool isDevMode = false,
            string leaderStartSkillId = null)
        {
            return new ExpeditionLaunchRequest(
                GameAct.Act1,
                GamePlayMode.Sandbox,
                startingLeader,
                wizardStartSkillId,
                ascensionTier,
                Act1StartPhase.Phase1,
                isDevMode,
                isSandboxMode: true,
                leaderStartSkillId: leaderStartSkillId);
        }

        public static ExpeditionLaunchRequest CreateForSeededChallenge(
            in SeededChallengeDescriptor descriptor,
            CharacterClassType startingLeader,
            string wizardStartSkillId = DefaultWizardStartSkillId,
            string leaderStartSkillId = null)
        {
            GamePlayMode mode = descriptor.TargetAct switch
            {
                GameAct.Act2 => GamePlayMode.BastionDefense,
                GameAct.Act3 => GamePlayMode.Act3Volcano,
                GameAct.Act4 => GamePlayMode.Act4VoidCitadel,
                _ => GamePlayMode.TopDownSurvival
            };
            return new ExpeditionLaunchRequest(
                descriptor.TargetAct,
                mode,
                startingLeader,
                wizardStartSkillId,
                ascensionTier: 0,
                act1StartPhase: Act1StartPhase.Phase1,
                isDevMode: false,
                isSandboxMode: false,
                leaderStartSkillId: leaderStartSkillId,
                deterministicSeed: descriptor.DeterministicSeed,
                challengeId: descriptor.ChallengeId,
                challengeCadence: descriptor.Cadence,
                challengeMutator1: descriptor.Mutator1,
                challengeMutator2: descriptor.Mutator2);
        }

        public static ExpeditionLaunchRequest Create(
            GameAct targetAct,
            GamePlayMode targetMode,
            CharacterClassType startingLeader,
            string wizardStartSkillId = DefaultWizardStartSkillId,
            int ascensionTier = 0,
            Act1StartPhase act1StartPhase = Act1StartPhase.Phase1,
            bool isDevMode = false,
            bool isSandboxMode = false,
            string leaderStartSkillId = null,
            int? deterministicSeed = null,
            string challengeId = null,
            ChallengeCadence challengeCadence = ChallengeCadence.Daily,
            EndlessMutatorId challengeMutator1 = EndlessMutatorId.GlassCannon,
            EndlessMutatorId challengeMutator2 = EndlessMutatorId.SwarmProtocol)
        {
            return new ExpeditionLaunchRequest(
                targetAct,
                targetMode,
                startingLeader,
                wizardStartSkillId,
                ascensionTier,
                act1StartPhase,
                isDevMode,
                isSandboxMode,
                leaderStartSkillId);
        }
    }
}

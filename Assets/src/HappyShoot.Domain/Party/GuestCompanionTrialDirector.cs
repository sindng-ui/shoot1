using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;

namespace HappyShoot.Domain.Party
{
    /// <summary>
    /// OCP policy interface deciding when a run-scoped guest companion joins the expedition party.
    /// </summary>
    public interface IGuestCompanionPolicy
    {
        bool ShouldGrantGuest(
            int permanentClearCount,
            int defeatedBossIndex,
            ExpeditionParty party,
            out CharacterClassType guestClass);
    }

    /// <summary>
    /// Default first-run policy: grants a run-only Warrior guest immediately after defeating
    /// Act 1 Boss 1 (Goblin King) when the player has 0 permanent clears and Warrior is still locked.
    /// </summary>
    public sealed class DefaultGuestCompanionPolicy : IGuestCompanionPolicy
    {
        public bool ShouldGrantGuest(
            int permanentClearCount,
            int defeatedBossIndex,
            ExpeditionParty party,
            out CharacterClassType guestClass)
        {
            guestClass = CharacterClassType.Warrior;
            if (permanentClearCount != 0 || defeatedBossIndex != 1 || party == null)
            {
                return false;
            }
            return !party.IsUnlocked(CharacterClassType.Warrior);
        }
    }

    /// <summary>
    /// Orchestrates the first-run Guest Companion Trial (SOLID SRP/OCP/DIP, 0-GC).
    /// Temporarily unlocks the guest hero on the active ExpeditionParty instance ONLY,
    /// strictly never mutating permanent SkillTree/UnifiedSaveData progression.
    /// </summary>
    public sealed class GuestCompanionTrialDirector
    {
        private readonly IGuestCompanionPolicy _policy;
        private readonly EventBus _eventBus;

        public bool HasGrantedGuestThisRun { get; private set; }
        public CharacterClassType LastGrantedGuestClass { get; private set; }

        public GuestCompanionTrialDirector(IGuestCompanionPolicy policy = null, EventBus eventBus = null)
        {
            _policy = policy ?? new DefaultGuestCompanionPolicy();
            _eventBus = eventBus;
        }

        public void ResetForNewRun()
        {
            HasGrantedGuestThisRun = false;
        }

        public bool TryTriggerOnBossDefeated(int defeatedBossIndex, int permanentClearCount, ExpeditionParty party)
        {
            if (HasGrantedGuestThisRun || party == null) return false;
            if (!_policy.ShouldGrantGuest(permanentClearCount, defeatedBossIndex, party, out CharacterClassType guestClass))
            {
                return false;
            }

            // Temporarily unlock on the live party instance only (zero permanent save mutation!)
            party.SetUnlocked(guestClass, true);
            var guestHero = party.GetHero(guestClass);
            if (guestHero != null)
            {
                if (guestHero.IsDead) guestHero.Revive(1.0f);
                else guestHero.Heal(guestHero.Stats.MaxHealth);
            }
            party.ReduceSwitchCooldown(ExpeditionParty.SwitchCooldownDuration);
            party.ResetAllTagInCooldowns();

            HasGrantedGuestThisRun = true;
            LastGrantedGuestClass = guestClass;

            string title = guestClass switch
            {
                CharacterClassType.Ranger => "임시 동료 합류! [궁수]",
                CharacterClassType.Wizard => "임시 동료 합류! [마법사]",
                _ => "임시 동료 합류! [전사]"
            };

            _eventBus?.Publish(new GuestCompanionJoinedEvent(guestClass, defeatedBossIndex, title));
            _eventBus?.Publish(new BattleBannerEvent(
                title,
                "이번 원정 한정! [2]키 또는 Tab으로 태그-인 & 원소 공명을 체험하세요!",
                "sword",
                duration: 3.2f,
                colorTheme: 2));
            _eventBus?.Publish(new PlaySoundEvent(SoundEffectType.WeaponEvolve, volume: 0.95f));
            return true;
        }
    }
}

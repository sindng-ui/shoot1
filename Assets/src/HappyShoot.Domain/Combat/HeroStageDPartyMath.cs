using System;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Skills;

namespace HappyShoot.Domain.Combat
{
    public enum WeaponInfusionElement
    {
        None = 0,
        Fire = 1,
        Frost = 2,
        Lightning = 3,
        Arcane = 4
    }

    public enum ForgeRuneGlowTheme
    {
        None = 0,
        RubyCrimson = 1,
        EmeraldVerdant = 2,
        AmethystArcane = 3,
        LegendaryGold = 4
    }

    public enum HeroCeremonyPoseType
    {
        None = 0,
        TacticsAssault = 1,
        TacticsDefend = 2,
        TagInWarriorMeteor = 3,
        TagInWizardPortal = 4,
        TagInRangerVolley = 5,
        TagOutBackstep = 6,
        BossVictoryCeremony = 7
    }

    /// <summary>
    /// Zero-GC visual evolution snapshot representing a hero's in-run weapon tier,
    /// Forge rune glow theme, orbiting floating rune count (0..3), and aura state.
    /// </summary>
    public readonly struct HeroEvolutionVisualSnapshot
    {
        public readonly HeroWeaponTier Tier;
        public readonly WizardStaffElement StaffElement;
        public readonly ForgeRuneGlowTheme RuneGlow;
        public readonly int MaxRuneLevel;
        public readonly int FloatingRuneCount;
        public readonly bool HasEvolutionAura;

        public HeroEvolutionVisualSnapshot(
            HeroWeaponTier tier,
            WizardStaffElement staffElement,
            ForgeRuneGlowTheme runeGlow,
            int maxRuneLevel,
            int floatingRuneCount,
            bool hasEvolutionAura)
        {
            Tier = tier;
            StaffElement = staffElement;
            RuneGlow = runeGlow;
            MaxRuneLevel = maxRuneLevel;
            FloatingRuneCount = floatingRuneCount;
            HasEvolutionAura = hasEvolutionAura;
        }

        public static HeroEvolutionVisualSnapshot Default => new HeroEvolutionVisualSnapshot(
            HeroWeaponTier.Tier1Base, WizardStaffElement.Arcane, ForgeRuneGlowTheme.None, 0, 0, false);

        public bool Equals(HeroEvolutionVisualSnapshot other)
        {
            return Tier == other.Tier
                && StaffElement == other.StaffElement
                && RuneGlow == other.RuneGlow
                && MaxRuneLevel == other.MaxRuneLevel
                && FloatingRuneCount == other.FloatingRuneCount
                && HasEvolutionAura == other.HasEvolutionAura;
        }
    }

    /// <summary>
    /// Pure C# zero-GC resolver for Phase 7 Stage D party choreography, visual evolution,
    /// Forge rune glow classification, and cooperative elemental weapon infusions.
    /// </summary>
    public static class HeroStageDResolver
    {
        public static HeroEvolutionVisualSnapshot ResolveEvolutionForPlayer(PlayerEntity player)
        {
            if (player == null) return HeroEvolutionVisualSnapshot.Default;

            var weaponState = HeroWeaponTierResolver.ResolveForPlayer(player);
            ForgeRuneGlowTheme bestGlow = ForgeRuneGlowTheme.None;
            int maxRuneLv = 0;

            var skills = player.Skills;
            if (skills != null)
            {
                for (int i = 0; i < skills.Count; i++)
                {
                    if (skills[i] is CompositeSkill cs && cs.Rune.IsActive)
                    {
                        int lv = Math.Max(1, cs.Rune.RuneLevel);
                        ForgeRuneGlowTheme glow = ClassifyForgeRuneGlow(cs.Rune.RuneId);
                        if (lv > maxRuneLv || (lv == maxRuneLv && glow > bestGlow))
                        {
                            maxRuneLv = lv;
                            bestGlow = glow;
                        }
                    }
                }
            }

            int floatingRunes = ComputeFloatingRuneCount(weaponState.Tier, maxRuneLv);
            bool hasAura = weaponState.Tier >= HeroWeaponTier.Tier2Master || maxRuneLv >= 5;

            return new HeroEvolutionVisualSnapshot(
                weaponState.Tier,
                weaponState.StaffElement,
                bestGlow,
                maxRuneLv,
                floatingRunes,
                hasAura);
        }

        public static HeroEvolutionVisualSnapshot ResolveEvolutionForCompanion(CompanionEntity companion)
        {
            if (companion == null) return HeroEvolutionVisualSnapshot.Default;
            var weaponState = HeroWeaponTierResolver.ResolveForCompanion(companion);
            bool hasMaster = weaponState.Tier >= HeroWeaponTier.Tier2Master;
            return new HeroEvolutionVisualSnapshot(
                weaponState.Tier,
                weaponState.StaffElement,
                ForgeRuneGlowTheme.None,
                0,
                hasMaster ? 1 : 0,
                hasMaster);
        }

        public static ForgeRuneGlowTheme ClassifyForgeRuneGlow(string runeId)
        {
            if (string.IsNullOrEmpty(runeId)) return ForgeRuneGlowTheme.None;
            return runeId switch
            {
                "rune_detonate" or "rune_tempo" or "rune_resonance" or "rune_chaos" => ForgeRuneGlowTheme.LegendaryGold,
                "rune_rapid" or "rune_focus" or "rune_leech" => ForgeRuneGlowTheme.RubyCrimson,
                "rune_power" or "rune_split" => ForgeRuneGlowTheme.EmeraldVerdant,
                "rune_spread" or "rune_pierce" or "rune_chain" => ForgeRuneGlowTheme.AmethystArcane,
                _ => ForgeRuneGlowTheme.AmethystArcane
            };
        }

        public static int ComputeFloatingRuneCount(HeroWeaponTier tier, int maxRuneLevel)
        {
            if (tier >= HeroWeaponTier.Tier3Evolved)
            {
                return maxRuneLevel >= 7 ? 3 : 2;
            }
            if (tier >= HeroWeaponTier.Tier2Master || maxRuneLevel >= 5)
            {
                return 1;
            }
            return 0;
        }

        public static WeaponInfusionElement ResolveInfusionFromReaction(ElementalReactionType reaction) => reaction switch
        {
            ElementalReactionType.Melt => WeaponInfusionElement.Fire,
            ElementalReactionType.Overload => WeaponInfusionElement.Lightning,
            ElementalReactionType.Superconduct => WeaponInfusionElement.Frost,
            _ => WeaponInfusionElement.Arcane
        };

        public static WeaponInfusionElement ResolveInfusionFromTagIn(
            CharacterClassType newLeader,
            CharacterClassType previousLeader)
        {
            if (newLeader == previousLeader) return WeaponInfusionElement.Arcane;
            return previousLeader switch
            {
                CharacterClassType.Wizard => WeaponInfusionElement.Frost,
                CharacterClassType.Warrior => WeaponInfusionElement.Fire,
                CharacterClassType.Ranger => WeaponInfusionElement.Lightning,
                _ => WeaponInfusionElement.Arcane
            };
        }

        public static HeroCeremonyPoseType ResolveTagInPose(CharacterClassType newLeader) => newLeader switch
        {
            CharacterClassType.Warrior => HeroCeremonyPoseType.TagInWarriorMeteor,
            CharacterClassType.Wizard => HeroCeremonyPoseType.TagInWizardPortal,
            _ => HeroCeremonyPoseType.TagInRangerVolley
        };
    }
}

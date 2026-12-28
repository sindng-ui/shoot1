using System;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Forge;
using HappyShoot.Domain.LevelDesign;
using HappyShoot.Domain.Skills;
using HappyShoot.Domain.Skills.Effects;
using HappyShoot.Domain.Skills.Evolution;
using HappyShoot.Domain.Skills.Targeters;
using HappyShoot.Domain.Skills.Triggers;

namespace HappyShoot.Domain.Simulation
{
    public interface IBalanceBuildPolicy
    {
        string[] GetCoreSkillPool(CharacterClassType classType);
        ISkill CreateSkill(string skillId, SkillConfigData config);
        SkillEvolutionManager CreateEvolutionManager(SkillConfigData config, EventBus eventBus);
        void ApplyDeterministicLevelUp(
            PlayerEntity leader,
            ExpeditionParty party,
            SkillEvolutionManager evoMgr,
            int currentLevel,
            bool enableEvolutions,
            SkillConfigData config,
            ref int cursor);
        void PrepareBossArenaBuild(
            PlayerEntity player,
            ExpeditionParty party,
            SkillEvolutionManager evoMgr,
            int targetLevel,
            int targetEvolutions,
            SkillConfigData config);
        void ApplyMetaProfile(
            PlayerEntity player,
            BalanceMetaTier metaTier,
            RelicManager relics,
            FeverGaugeSystem fever,
            int ascensionTier);
    }

    /// <summary>
    /// SSOT-driven Pure C# build catalog mirroring SkillRegistryHelper for all 11 base skills,
    /// 11 ultimate evolutions, 9 passives, and NoMeta/MidMeta/EndgameMeta progression profiles.
    /// </summary>
    public sealed class DefaultBalanceBuildPolicy : IBalanceBuildPolicy
    {
        public static readonly DefaultBalanceBuildPolicy Instance = new DefaultBalanceBuildPolicy();

        private static readonly string[] WarriorCore = { SkillIds.Slash, SkillIds.GroundStomp, SkillIds.Whirlwind, SkillIds.Orbital };
        private static readonly string[] RangerCore = { SkillIds.Bow, SkillIds.Glaive, SkillIds.ArrowRain, SkillIds.Orbital };
        private static readonly string[] WizardCore = { SkillIds.Fireball, SkillIds.Blizzard, SkillIds.FrostNova, SkillIds.ChainLightning };

        private static readonly string[] WarriorPassives = { SkillIds.PassiveFang, SkillIds.PassiveArmor, SkillIds.PassiveFeather, SkillIds.PassiveIgnition };
        private static readonly string[] RangerPassives = { SkillIds.PassiveFeather, SkillIds.PassiveCrit, SkillIds.PassiveRing, SkillIds.PassiveIgnition };
        private static readonly string[] WizardPassives = { SkillIds.PassiveRune, SkillIds.PassiveHeart, SkillIds.PassiveOvercharge, SkillIds.PassiveIgnition };

        public string[] GetCoreSkillPool(CharacterClassType classType) => classType switch
        {
            CharacterClassType.Warrior => WarriorCore,
            CharacterClassType.Ranger => RangerCore,
            _ => WizardCore
        };

        public ISkill CreateSkill(string skillId, SkillConfigData cfg)
        {
            cfg ??= new SkillConfigData();
            ISkill skill = skillId switch
            {
                SkillIds.Slash => new CompositeSkill(SkillIds.Slash, "Greatsword Slash", new CooldownTrigger(cfg.Slash.Cooldown), new ClosestEnemyTargeter(), new GreatswordSlashEffect(cfg.Slash.Damage, cfg.Slash.Radius, cfg.Slash.ArcAngle), range: cfg.Slash.Radius + 0.3f),
                SkillIds.GroundStomp => new CompositeSkill(SkillIds.GroundStomp, "Ground Stomp", new CooldownTrigger(cfg.GroundStomp.Cooldown), new ClosestEnemyTargeter(), new GroundStompEffect(cfg.GroundStomp.Damage, cfg.GroundStomp.Length, cfg.GroundStomp.Radius, cfg.GroundStomp.LineCount), range: cfg.GroundStomp.Length),
                SkillIds.Whirlwind => new CompositeSkill(SkillIds.Whirlwind, "Whirlwind", new CooldownTrigger(cfg.Whirlwind.Cooldown), new ClosestEnemyTargeter(), new WhirlwindEffect(cfg.Whirlwind.Damage, cfg.Whirlwind.Radius), range: cfg.Whirlwind.Radius + 0.3f),
                SkillIds.Bow => new CompositeSkill(SkillIds.Bow, "Piercing Arrow", new CooldownTrigger(cfg.Bow.Cooldown), new ClosestEnemyTargeter(), new PiercingArrowEffect(cfg.Bow.Damage, cfg.Bow.Speed, cfg.Bow.ArrowCount, 999, cfg.Bow.SpreadAngle), range: 12.0f),
                SkillIds.Glaive => new CompositeSkill(SkillIds.Glaive, "Wind Glaive", new CooldownTrigger(cfg.Glaive.Cooldown), new ClosestEnemyTargeter(), new WindGlaiveEffect(cfg.Glaive.Damage, cfg.Glaive.Distance, cfg.Glaive.Speed, cfg.Glaive.GlaiveCount), range: cfg.Glaive.Distance),
                SkillIds.ArrowRain => new CompositeSkill(SkillIds.ArrowRain, "Arrow Rain", new CooldownTrigger(cfg.ArrowRain.Cooldown), new ClosestEnemyTargeter(), new ArrowRainEffect(cfg.ArrowRain.Damage, cfg.ArrowRain.Radius, cfg.ArrowRain.Duration, cfg.ArrowRain.ArrowCount), range: 8.0f),
                SkillIds.Fireball => new CompositeSkill(SkillIds.Fireball, "Fireball", new CooldownTrigger(cfg.Fireball.Cooldown), new ClosestEnemyTargeter(), new FireballEffect(cfg.Fireball.Damage, cfg.Fireball.Radius, cfg.Fireball.Speed, cfg.Fireball.FireballCount), range: 9.0f),
                SkillIds.FrostNova => new CompositeSkill(SkillIds.FrostNova, "Frost Nova", new CooldownTrigger(cfg.FrostNova.Cooldown), new ClosestEnemyTargeter(), new FrostNovaEffect(cfg.FrostNova.Damage, cfg.FrostNova.Radius, cfg.FrostNova.ChillDuration), range: cfg.FrostNova.Radius),
                SkillIds.Blizzard => new CompositeSkill(SkillIds.Blizzard, "Blizzard", new CooldownTrigger(cfg.Blizzard.Cooldown), new ClosestEnemyTargeter(), new BlizzardEffect(cfg.Blizzard.Damage, cfg.Blizzard.Radius, cfg.Blizzard.Duration, cfg.Blizzard.TickInterval, cfg.Blizzard.SlowFactor, cfg.Blizzard.ChillDuration, cfg.Blizzard.EnableVortex), range: 8.0f),
                SkillIds.ChainLightning => new CompositeSkill(SkillIds.ChainLightning, "Chain Lightning", new CooldownTrigger(cfg.ChainLightning.Cooldown), new ClosestEnemyTargeter(), new ChainLightningEffect(cfg.ChainLightning.Damage, cfg.ChainLightning.ChainCount, cfg.ChainLightning.JumpRadius), range: 8.0f),
                SkillIds.Orbital => new CompositeSkill(SkillIds.Orbital, "Orbiting Blades", new CooldownTrigger(cfg.Orbital.Cooldown), new SelfTargeter(), new OrbitingBladesEffect(cfg.Orbital.Damage, cfg.Orbital.Radius, cfg.Orbital.RotationSpeed, cfg.Orbital.BladeCount), range: 0f),
                SkillIds.BloodEater => new CompositeSkill(SkillIds.BloodEater, "Blood Eater", new CooldownTrigger(cfg.BloodEater.Cooldown), new ClosestEnemyTargeter(), new BloodEaterEffect(cfg.BloodEater.Damage, cfg.BloodEater.Radius, cfg.BloodEater.HealAmount, cfg.BloodEater.ArcAngle), range: cfg.BloodEater.Radius + 0.3f),
                SkillIds.TempestWhirlwind => new CompositeSkill(SkillIds.TempestWhirlwind, "Tempest Whirlwind", new CooldownTrigger(cfg.TempestWhirlwind.Cooldown), new ClosestEnemyTargeter(), new TempestWhirlwindEffect(cfg.TempestWhirlwind.Damage, cfg.TempestWhirlwind.Radius, cfg.TempestWhirlwind.SlashWaveCount), range: cfg.TempestWhirlwind.Radius + 0.3f),
                SkillIds.Earthshaker => new CompositeSkill(SkillIds.Earthshaker, "Earthshaker", new CooldownTrigger(cfg.Earthshaker.Cooldown), new ClosestEnemyTargeter(), new EarthshakerEffect(cfg.Earthshaker.Damage, cfg.Earthshaker.Radius, cfg.Earthshaker.FissureCount), range: 7.5f),
                SkillIds.StormBow => new CompositeSkill(SkillIds.StormBow, "Storm Bow", new CooldownTrigger(cfg.StormBow.Cooldown), new ClosestEnemyTargeter(), new StormArrowEffect(cfg.StormBow.ArrowDamage, cfg.StormBow.ExplosionDamage, cfg.StormBow.ExplosionRadius, cfg.StormBow.Speed, cfg.StormBow.ArrowCount, cfg.StormBow.SpreadAngle), range: 13.0f),
                SkillIds.PhantomGlaive => new CompositeSkill(SkillIds.PhantomGlaive, "Phantom Glaive", new CooldownTrigger(cfg.PhantomGlaive.Cooldown), new ClosestEnemyTargeter(), new PhantomGlaiveEffect(cfg.PhantomGlaive.Damage, cfg.PhantomGlaive.Distance, cfg.PhantomGlaive.Speed, cfg.PhantomGlaive.PhantomCount, cfg.PhantomGlaive.BladeScale), range: cfg.PhantomGlaive.Distance),
                SkillIds.StellarRain => new CompositeSkill(SkillIds.StellarRain, "Stellar Rain", new CooldownTrigger(cfg.StellarRain.Cooldown), new ClosestEnemyTargeter(), new StellarRainEffect(cfg.StellarRain.Damage, cfg.StellarRain.Radius, cfg.StellarRain.ArrowCount, cfg.StellarRain.Duration), range: 8.5f),
                SkillIds.MeteorStrike => new CompositeSkill(SkillIds.MeteorStrike, "Meteor Strike", new CooldownTrigger(cfg.MeteorStrike.Cooldown), new ClosestEnemyTargeter(), new MeteorStrikeEffect(cfg.MeteorStrike.Damage, cfg.MeteorStrike.Radius, cfg.MeteorStrike.Speed, cfg.MeteorStrike.FireballCount, cfg.MeteorStrike.PierceCount), range: 9.5f),
                SkillIds.GigastormLightning => new CompositeSkill(SkillIds.GigastormLightning, "Gigastorm Chain", new CooldownTrigger(cfg.GigastormLightning.Cooldown), new ClosestEnemyTargeter(), new GigastormLightningEffect(cfg.GigastormLightning.Damage, cfg.GigastormLightning.ChainCount, cfg.GigastormLightning.JumpRadius, cfg.GigastormLightning.SparkRadius, cfg.GigastormLightning.StreamCount), range: 8.5f),
                SkillIds.GlacialCataclysm => new CompositeSkill(SkillIds.GlacialCataclysm, "Glacial Cataclysm", new CooldownTrigger(cfg.GlacialCataclysm.Cooldown), new ClosestEnemyTargeter(), new GlacialCataclysmEffect(cfg.GlacialCataclysm.Damage, cfg.GlacialCataclysm.Radius, cfg.GlacialCataclysm.Duration, cfg.GlacialCataclysm.TickInterval, cfg.GlacialCataclysm.SlowFactor, cfg.GlacialCataclysm.ChillDuration, cfg.GlacialCataclysm.PullForce, cfg.GlacialCataclysm.GiantSpikeDamage, cfg.GlacialCataclysm.GiantSpikeInterval, cfg.GlacialCataclysm.ShatterDamage, cfg.GlacialCataclysm.EnableVortex), range: cfg.GlacialCataclysm.Radius),
                SkillIds.BlizzardNova => new CompositeSkill(SkillIds.BlizzardNova, "Blizzard Nova", new CooldownTrigger(cfg.BlizzardNova.Cooldown), new ClosestEnemyTargeter(), new BlizzardNovaEffect(cfg.BlizzardNova.Damage, cfg.BlizzardNova.Radius, cfg.BlizzardNova.ShardCount), range: cfg.BlizzardNova.Radius),
                SkillIds.SolarWheel => new CompositeSkill(SkillIds.SolarWheel, "Solar Wheel", new CooldownTrigger(0.20f), new SelfTargeter(), new SolarWheelEffect(48f, 2.6f, 5.6f, 6), range: 0f),
                _ => null
            };
            if (skill != null) SkillBalanceJsonReader.ApplyLevelTuning(skill, 1, cfg);
            return skill;
        }

        public SkillEvolutionManager CreateEvolutionManager(SkillConfigData cfg, EventBus eventBus)
        {
            var evo = new SkillEvolutionManager(eventBus);
            evo.RegisterRecipe(new SkillEvolutionRecipe(SkillIds.Slash, SkillIds.PassiveFang, SkillIds.BloodEater, "Blood Eater", () => CreateSkill(SkillIds.BloodEater, cfg)));
            evo.RegisterRecipe(new SkillEvolutionRecipe(SkillIds.Whirlwind, SkillIds.PassiveFeather, SkillIds.TempestWhirlwind, "Tempest Whirlwind", () => CreateSkill(SkillIds.TempestWhirlwind, cfg)));
            evo.RegisterRecipe(new SkillEvolutionRecipe(SkillIds.GroundStomp, SkillIds.PassiveArmor, SkillIds.Earthshaker, "Earthshaker", () => CreateSkill(SkillIds.Earthshaker, cfg)));
            evo.RegisterRecipe(new SkillEvolutionRecipe(SkillIds.Bow, SkillIds.PassiveFeather, SkillIds.StormBow, "Storm Bow", () => CreateSkill(SkillIds.StormBow, cfg)));
            evo.RegisterRecipe(new SkillEvolutionRecipe(SkillIds.Glaive, SkillIds.PassiveCrit, SkillIds.PhantomGlaive, "Phantom Glaive", () => CreateSkill(SkillIds.PhantomGlaive, cfg)));
            evo.RegisterRecipe(new SkillEvolutionRecipe(SkillIds.ArrowRain, SkillIds.PassiveRing, SkillIds.StellarRain, "Stellar Rain", () => CreateSkill(SkillIds.StellarRain, cfg)));
            evo.RegisterRecipe(new SkillEvolutionRecipe(SkillIds.Fireball, SkillIds.PassiveRune, SkillIds.MeteorStrike, "Meteor Strike", () => CreateSkill(SkillIds.MeteorStrike, cfg)));
            evo.RegisterRecipe(new SkillEvolutionRecipe(SkillIds.ChainLightning, SkillIds.PassiveOvercharge, SkillIds.GigastormLightning, "Gigastorm Chain", () => CreateSkill(SkillIds.GigastormLightning, cfg)));
            evo.RegisterRecipe(new SkillEvolutionRecipe(SkillIds.Blizzard, SkillIds.PassiveHeart, SkillIds.GlacialCataclysm, "Glacial Cataclysm", () => CreateSkill(SkillIds.GlacialCataclysm, cfg)));
            evo.RegisterRecipe(new SkillEvolutionRecipe(SkillIds.FrostNova, SkillIds.PassiveHeart, SkillIds.BlizzardNova, "Blizzard Nova", () => CreateSkill(SkillIds.BlizzardNova, cfg)));
            evo.RegisterRecipe(new SkillEvolutionRecipe(SkillIds.Orbital, SkillIds.PassiveIgnition, SkillIds.SolarWheel, "Solar Wheel", () => CreateSkill(SkillIds.SolarWheel, cfg)));
            return evo;
        }

        public void ApplyDeterministicLevelUp(
            PlayerEntity leader,
            ExpeditionParty party,
            SkillEvolutionManager evoMgr,
            int currentLevel,
            bool enableEvolutions,
            SkillConfigData config,
            ref int cursor)
        {
            if (leader == null) return;

            // 1. Evolution priority once Lv.12 gate reached
            if (enableEvolutions && evoMgr != null && currentLevel >= 12)
            {
                var ready = evoMgr.GetAvailableEvolutions(leader);
                if (ready.Count > 0 && evoMgr.EvolveSkill(leader, ready[0]))
                {
                    var evolved = leader.GetSkill(ready[0].EvolvedSkillId);
                    if (evolved != null) SkillBalanceJsonReader.ApplyLevelTuning(evolved, evolved.Level, config);
                    return;
                }
            }

            string[] corePool = GetCoreSkillPool(leader.ClassType);

            // 2. Acquire all 4 core active skills first so no core skill is starved
            for (int i = 0; i < corePool.Length; i++)
            {
                string id = corePool[i];
                if (!HasBaseOrEvolved(leader, id, evoMgr))
                {
                    var created = CreateSkill(id, config);
                    if (created != null) leader.AddSkill(created);
                    return;
                }
            }

            // 3. Alternate upgrading core skills & synergy passives (3:1 cadence)
            string[] passives = GetClassPassives(leader.ClassType);
            if ((cursor % 4) == 3)
            {
                int pIdx = (cursor / 4) % passives.Length;
                cursor++;
                if (TryGrantPassive(leader, party, passives[pIdx], config)) return;
            }

            // Pick lowest-level non-max core skill for balanced scaling
            ISkill lowest = null;
            for (int i = 0; i < corePool.Length; i++)
            {
                var s = leader.GetSkill(corePool[(cursor + i) % corePool.Length]);
                if (s != null && !s.IsMaxLevel && (lowest == null || s.Level < lowest.Level))
                {
                    lowest = s;
                }
            }
            cursor++;
            if (lowest != null)
            {
                lowest.LevelUp();
                SkillBalanceJsonReader.ApplyLevelTuning(lowest, lowest.Level, config);
                return;
            }

            // 4. All core skills maxed -> grab passives to unlock evolutions & boost stats
            for (int i = 0; i < passives.Length; i++)
            {
                if (TryGrantPassive(leader, party, passives[i], config)) return;
            }

            // 5. Fallback: +3% Might
            var st = leader.Stats;
            leader.Stats = new CharacterStats(st.MaxHealth, st.HealthRegen, st.MoveSpeed, st.AttackPowerMultiplier + 0.03f,
                st.Armor, st.CritChance, st.CritDamageMultiplier, st.CooldownReduction, st.AreaMultiplier,
                st.ProjectileSpeedMultiplier, st.ExtraProjectiles, st.PickupRadius);
        }

        public void PrepareBossArenaBuild(
            PlayerEntity player,
            ExpeditionParty party,
            SkillEvolutionManager evoMgr,
            int targetLevel,
            int targetEvolutions,
            SkillConfigData config)
        {
            if (player == null) return;
            int cursor = 0;
            int upgrades = Math.Max(0, targetLevel - 1);
            for (int lv = 2; lv <= 1 + upgrades; lv++)
            {
                ApplyDeterministicLevelUp(player, party, evoMgr, lv, targetEvolutions > 0, config, ref cursor);
            }

            if (targetEvolutions > 0 && evoMgr != null)
            {
                string[] corePool = GetCoreSkillPool(player.ClassType);
                string[] passives = GetClassPassives(player.ClassType);
                int evolvedSoFar = CountEvolvedSkills(player);
                for (int i = 0; i < corePool.Length && evolvedSoFar < targetEvolutions; i++)
                {
                    var s = player.GetSkill(corePool[i]);
                    if (s == null) continue;
                    while (!s.IsMaxLevel)
                    {
                        s.LevelUp();
                        SkillBalanceJsonReader.ApplyLevelTuning(s, s.Level, config);
                    }
                    if (i < passives.Length && !player.HasPassive(passives[i]))
                    {
                        TryGrantPassive(player, party, passives[i], config);
                    }
                    var ready = evoMgr.GetAvailableEvolutions(player);
                    if (ready.Count > 0 && evoMgr.EvolveSkill(player, ready[0]))
                    {
                        var ev = player.GetSkill(ready[0].EvolvedSkillId);
                        if (ev != null) SkillBalanceJsonReader.ApplyLevelTuning(ev, ev.Level, config);
                        evolvedSoFar++;
                    }
                }
            }
        }

        public void ApplyMetaProfile(
            PlayerEntity player,
            BalanceMetaTier metaTier,
            RelicManager relics,
            FeverGaugeSystem fever,
            int ascensionTier)
        {
            if (player == null) return;

            if (metaTier == BalanceMetaTier.MidMeta)
            {
                var s = player.Stats;
                player.Stats = new CharacterStats(
                    s.MaxHealth * 1.25f, s.HealthRegen + 1.0f, s.MoveSpeed * 1.06f,
                    s.AttackPowerMultiplier * 1.18f, s.Armor + 6f, s.CritChance + 0.05f,
                    s.CritDamageMultiplier + 0.15f, Math.Min(0.65f, s.CooldownReduction + 0.06f),
                    s.AreaMultiplier * 1.08f, s.ProjectileSpeedMultiplier, s.ExtraProjectiles, s.PickupRadius);
                player.Heal(player.Stats.MaxHealth);
                ApplyRuneToAllSkills(player, new RuneModifiers
                {
                    RuneId = "sim_mid_rune",
                    RuneLevel = 3,
                    DamageMultiplier = 1.20f,
                    CooldownMultiplier = 0.92f,
                    AreaMultiplier = 1.08f,
                    LifeStealPercent = 0.02f
                });
                relics?.TryEquipRelic(RelicIds.TitanSlayerSigil, player, fever);
            }
            else if (metaTier == BalanceMetaTier.EndgameMeta)
            {
                var s = player.Stats;
                player.Stats = new CharacterStats(
                    s.MaxHealth * 1.65f, s.HealthRegen + 3.0f, s.MoveSpeed * 1.14f,
                    s.AttackPowerMultiplier * 1.48f, s.Armor + 18f, s.CritChance + 0.14f,
                    s.CritDamageMultiplier + 0.35f, Math.Min(0.70f, s.CooldownReduction + 0.14f),
                    s.AreaMultiplier * 1.16f, s.ProjectileSpeedMultiplier * 1.10f, s.ExtraProjectiles + 1, s.PickupRadius + 1.0f);
                player.Heal(player.Stats.MaxHealth);
                ApplyRuneToAllSkills(player, new RuneModifiers
                {
                    RuneId = "sim_endgame_rune",
                    RuneLevel = 10,
                    DamageMultiplier = 1.65f,
                    CooldownMultiplier = 0.78f,
                    AreaMultiplier = 1.20f,
                    ExtraProjectiles = 1,
                    ExtraPierceCount = 1,
                    LifeStealPercent = 0.06f,
                    ChainChance = 0.25f,
                    DeathExplosionPercent = 0.20f,
                    FreecastEveryN = 5
                });
                relics?.TryEquipRelic(RelicIds.CalamitySovereignCrown, player, fever);
                relics?.TryEquipRelic(RelicIds.PhoenixEmberFeather, player, fever);
                relics?.TryEquipRelic(RelicIds.TitanSlayerSigil, player, fever);
            }

            if (metaTier != BalanceMetaTier.NoMeta && ascensionTier >= 10 && relics != null && relics.HasFreeSlot)
            {
                relics.TryEquipLegendaryRelic(player, fever);
            }
        }

        private static string[] GetClassPassives(CharacterClassType cls) => cls switch
        {
            CharacterClassType.Warrior => WarriorPassives,
            CharacterClassType.Ranger => RangerPassives,
            _ => WizardPassives
        };

        private static bool HasBaseOrEvolved(PlayerEntity player, string baseId, SkillEvolutionManager evoMgr)
        {
            if (player.HasSkill(baseId)) return true;
            return evoMgr != null && evoMgr.IsBaseSkillEvolved(player, baseId);
        }

        private static int CountEvolvedSkills(PlayerEntity player)
        {
            int count = 0;
            for (int i = 0; i < player.Skills.Count; i++)
            {
                if (SkillIds.IsEvolvedSkill(player.Skills[i].Id)) count++;
            }
            return count;
        }

        private static void ApplyRuneToAllSkills(PlayerEntity player, RuneModifiers mods)
        {
            for (int i = 0; i < player.Skills.Count; i++)
            {
                if (player.Skills[i] is CompositeSkill cs) cs.Rune = mods;
            }
        }

        private static bool TryGrantPassive(PlayerEntity leader, ExpeditionParty party, string passiveId, SkillConfigData cfg)
        {
            int cur = leader.GetPassiveLevel(passiveId);
            if (cur >= 5) return false;
            int newLv = leader.AddOrUpgradePassive(passiveId, 5);
            ApplyPassiveBonus(leader, passiveId, cfg?.Passives);
            if (party != null)
            {
                var slots = party.Slots;
                for (int i = 0; i < slots.Count; i++)
                {
                    var hero = slots[i].Hero;
                    if (hero != null && !ReferenceEquals(hero, leader))
                    {
                        hero.AddOrUpgradePassive(passiveId, 5);
                        ApplyPassiveBonus(hero, passiveId, cfg?.Passives);
                    }
                }
            }
            return newLv > cur;
        }

        private static void ApplyPassiveBonus(PlayerEntity p, string passiveId, PassiveConfigData cfg)
        {
            cfg ??= new PassiveConfigData();
            var s = p.Stats;
            switch (passiveId)
            {
                case SkillIds.PassiveFang:
                    p.Stats = new CharacterStats(s.MaxHealth, s.HealthRegen, s.MoveSpeed, s.AttackPowerMultiplier + cfg.FangAttackPowerPercent / 100f, s.Armor, s.CritChance, s.CritDamageMultiplier, s.CooldownReduction, s.AreaMultiplier, s.ProjectileSpeedMultiplier, s.ExtraProjectiles, s.PickupRadius);
                    break;
                case SkillIds.PassiveFeather:
                    p.Stats = new CharacterStats(s.MaxHealth, s.HealthRegen, s.MoveSpeed + cfg.FeatherMoveSpeed, s.AttackPowerMultiplier, s.Armor, s.CritChance, s.CritDamageMultiplier, s.CooldownReduction, s.AreaMultiplier, s.ProjectileSpeedMultiplier + cfg.FeatherProjSpeedPercent / 100f, s.ExtraProjectiles, s.PickupRadius);
                    break;
                case SkillIds.PassiveRune:
                    p.Stats = new CharacterStats(s.MaxHealth, s.HealthRegen, s.MoveSpeed, s.AttackPowerMultiplier, s.Armor, s.CritChance, s.CritDamageMultiplier, s.CooldownReduction + cfg.RuneCooldownReductionPercent / 100f, s.AreaMultiplier + cfg.RuneAreaMultiplierPercent / 100f, s.ProjectileSpeedMultiplier, s.ExtraProjectiles, s.PickupRadius);
                    break;
                case SkillIds.PassiveArmor:
                    p.Stats = new CharacterStats(s.MaxHealth, s.HealthRegen, s.MoveSpeed, s.AttackPowerMultiplier, s.Armor + cfg.ArmorAmount, s.CritChance, s.CritDamageMultiplier, s.CooldownReduction, s.AreaMultiplier, s.ProjectileSpeedMultiplier, s.ExtraProjectiles, s.PickupRadius);
                    break;
                case SkillIds.PassiveRing:
                    p.Stats = new CharacterStats(s.MaxHealth, s.HealthRegen, s.MoveSpeed, s.AttackPowerMultiplier, s.Armor, s.CritChance, s.CritDamageMultiplier, s.CooldownReduction, s.AreaMultiplier, s.ProjectileSpeedMultiplier, s.ExtraProjectiles, s.PickupRadius + cfg.RingPickupRadius);
                    break;
                case SkillIds.PassiveHeart:
                    p.Stats = new CharacterStats(s.MaxHealth + cfg.HeartMaxHp, s.HealthRegen + cfg.HeartHpRegen, s.MoveSpeed, s.AttackPowerMultiplier, s.Armor, s.CritChance, s.CritDamageMultiplier, s.CooldownReduction, s.AreaMultiplier, s.ProjectileSpeedMultiplier, s.ExtraProjectiles, s.PickupRadius);
                    p.Heal(cfg.HeartMaxHp);
                    break;
                case SkillIds.PassiveIgnition:
                    p.Stats = new CharacterStats(s.MaxHealth, s.HealthRegen, s.MoveSpeed, s.AttackPowerMultiplier + cfg.IgnitionAttackPowerPercent / 100f, s.Armor, s.CritChance, s.CritDamageMultiplier, s.CooldownReduction, s.AreaMultiplier, s.ProjectileSpeedMultiplier, s.ExtraProjectiles, s.PickupRadius);
                    break;
                case SkillIds.PassiveOvercharge:
                    p.Stats = new CharacterStats(s.MaxHealth, s.HealthRegen, s.MoveSpeed, s.AttackPowerMultiplier, s.Armor, s.CritChance, s.CritDamageMultiplier, s.CooldownReduction + cfg.OverchargeCooldownReductionPercent / 100f, s.AreaMultiplier, s.ProjectileSpeedMultiplier, s.ExtraProjectiles, s.PickupRadius);
                    break;
                case SkillIds.PassiveCrit:
                    p.Stats = new CharacterStats(s.MaxHealth, s.HealthRegen, s.MoveSpeed, s.AttackPowerMultiplier, s.Armor, s.CritChance + cfg.CritEyeChancePercent / 100f, s.CritDamageMultiplier + cfg.CritEyeDamageMultiplierPercent / 100f, s.CooldownReduction, s.AreaMultiplier, s.ProjectileSpeedMultiplier, s.ExtraProjectiles, s.PickupRadius);
                    break;
            }
        }
    }
}

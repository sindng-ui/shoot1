using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using HappyShoot.Domain.Simulation;
using HappyShoot.Domain.Skills;
using HappyShoot.View.Config;

namespace HappyShoot.View.Tests
{
    [TestFixture]
    public class Phase20ConfigParityAndGuardViewTests
    {
        private static string GetSsotJsonPath()
        {
            return Path.Combine(Application.dataPath, "Resources", "Config", "skill_configs.json");
        }

        [Test]
        public void SkillBalanceJsonReader_MatchesUnityJsonUtility_FieldByField()
        {
            string jsonPath = GetSsotJsonPath();
            Assert.That(File.Exists(jsonPath), Is.True, $"Missing SSOT file: {jsonPath}");
            string json = File.ReadAllText(jsonPath);

            SkillConfigData unityCfg = JsonUtility.FromJson<SkillConfigData>(json);
            SkillConfigData pureCfg = SkillBalanceJsonReader.Parse(json);

            Assert.That(unityCfg, Is.Not.Null);
            Assert.That(pureCfg, Is.Not.Null);

            // Base 11 skills
            Assert.That(pureCfg.Slash.Damage, Is.EqualTo(unityCfg.Slash.Damage).Within(0.001f));
            Assert.That(pureCfg.Slash.Radius, Is.EqualTo(unityCfg.Slash.Radius).Within(0.001f));
            Assert.That(pureCfg.Slash.ArcAngle, Is.EqualTo(unityCfg.Slash.ArcAngle).Within(0.001f));
            Assert.That(pureCfg.Slash.Cooldown, Is.EqualTo(unityCfg.Slash.Cooldown).Within(0.001f));

            Assert.That(pureCfg.GroundStomp.Damage, Is.EqualTo(unityCfg.GroundStomp.Damage).Within(0.001f));
            Assert.That(pureCfg.GroundStomp.Cooldown, Is.EqualTo(unityCfg.GroundStomp.Cooldown).Within(0.001f));
            Assert.That(pureCfg.Whirlwind.Damage, Is.EqualTo(unityCfg.Whirlwind.Damage).Within(0.001f));
            Assert.That(pureCfg.Whirlwind.Radius, Is.EqualTo(unityCfg.Whirlwind.Radius).Within(0.001f));

            Assert.That(pureCfg.Bow.Damage, Is.EqualTo(unityCfg.Bow.Damage).Within(0.001f));
            Assert.That(pureCfg.Bow.Cooldown, Is.EqualTo(unityCfg.Bow.Cooldown).Within(0.001f));
            Assert.That(pureCfg.Glaive.Damage, Is.EqualTo(unityCfg.Glaive.Damage).Within(0.001f));
            Assert.That(pureCfg.Glaive.GlaiveCount, Is.EqualTo(unityCfg.Glaive.GlaiveCount));
            Assert.That(pureCfg.ArrowRain.Damage, Is.EqualTo(unityCfg.ArrowRain.Damage).Within(0.001f));
            Assert.That(pureCfg.ArrowRain.ArrowCount, Is.EqualTo(unityCfg.ArrowRain.ArrowCount));

            Assert.That(pureCfg.Fireball.Damage, Is.EqualTo(unityCfg.Fireball.Damage).Within(0.001f));
            Assert.That(pureCfg.FrostNova.Damage, Is.EqualTo(unityCfg.FrostNova.Damage).Within(0.001f));
            Assert.That(pureCfg.FrostNova.ChillDuration, Is.EqualTo(unityCfg.FrostNova.ChillDuration).Within(0.001f));
            Assert.That(pureCfg.ChainLightning.Damage, Is.EqualTo(unityCfg.ChainLightning.Damage).Within(0.001f));
            Assert.That(pureCfg.Blizzard.Damage, Is.EqualTo(unityCfg.Blizzard.Damage).Within(0.001f));
            Assert.That(pureCfg.Blizzard.Cooldown, Is.EqualTo(unityCfg.Blizzard.Cooldown).Within(0.001f));
            Assert.That(pureCfg.Orbital.Damage, Is.EqualTo(unityCfg.Orbital.Damage).Within(0.001f));
            Assert.That(pureCfg.Orbital.Radius, Is.EqualTo(unityCfg.Orbital.Radius).Within(0.001f));
            Assert.That(pureCfg.Orbital.BladeCount, Is.EqualTo(unityCfg.Orbital.BladeCount));

            // Evolved skills
            Assert.That(pureCfg.BloodEater.Damage, Is.EqualTo(unityCfg.BloodEater.Damage).Within(0.001f));
            Assert.That(pureCfg.TempestWhirlwind.Damage, Is.EqualTo(unityCfg.TempestWhirlwind.Damage).Within(0.001f));
            Assert.That(pureCfg.Earthshaker.Damage, Is.EqualTo(unityCfg.Earthshaker.Damage).Within(0.001f));
            Assert.That(pureCfg.StormBow.ArrowDamage, Is.EqualTo(unityCfg.StormBow.ArrowDamage).Within(0.001f));
            Assert.That(pureCfg.PhantomGlaive.Damage, Is.EqualTo(unityCfg.PhantomGlaive.Damage).Within(0.001f));
            Assert.That(pureCfg.StellarRain.Damage, Is.EqualTo(unityCfg.StellarRain.Damage).Within(0.001f));
            Assert.That(pureCfg.MeteorStrike.Damage, Is.EqualTo(unityCfg.MeteorStrike.Damage).Within(0.001f));
            Assert.That(pureCfg.GigastormLightning.Damage, Is.EqualTo(unityCfg.GigastormLightning.Damage).Within(0.001f));
            Assert.That(pureCfg.BlizzardNova.Damage, Is.EqualTo(unityCfg.BlizzardNova.Damage).Within(0.001f));
            Assert.That(pureCfg.GlacialCataclysm.Damage, Is.EqualTo(unityCfg.GlacialCataclysm.Damage).Within(0.001f));

            // Auxiliary configs & Monsters
            Assert.That(pureCfg.Exp.BaseRequiredExp, Is.EqualTo(unityCfg.Exp.BaseRequiredExp));
            Assert.That(pureCfg.Exp.VacuumDropChanceDenominator, Is.EqualTo(unityCfg.Exp.VacuumDropChanceDenominator));
            Assert.That(pureCfg.Exp.MaxMonsterCapLimit, Is.EqualTo(unityCfg.Exp.MaxMonsterCapLimit));
            Assert.That(pureCfg.Dash.MaxCharges, Is.EqualTo(unityCfg.Dash.MaxCharges));
            Assert.That(pureCfg.Dash.Cooldown, Is.EqualTo(unityCfg.Dash.Cooldown).Within(0.001f));
            Assert.That(pureCfg.Dash.InvincibleDuration, Is.EqualTo(unityCfg.Dash.InvincibleDuration).Within(0.001f));
            Assert.That(pureCfg.Companion.FinalDamageScale, Is.EqualTo(unityCfg.Companion.FinalDamageScale).Within(0.001f));
            Assert.That(pureCfg.CritStat.AttackPowerMultiplier, Is.EqualTo(unityCfg.CritStat.AttackPowerMultiplier).Within(0.001f));

            Assert.That(pureCfg.Monsters.Boss.MaxHealth, Is.EqualTo(unityCfg.Monsters.Boss.MaxHealth).Within(0.01f));
            Assert.That(pureCfg.Monsters.Boss2.MaxHealth, Is.EqualTo(unityCfg.Monsters.Boss2.MaxHealth).Within(0.01f));
            Assert.That(pureCfg.Monsters.Boss3.MaxHealth, Is.EqualTo(unityCfg.Monsters.Boss3.MaxHealth).Within(0.01f));
            Assert.That(pureCfg.Monsters.Skeleton.ProjectileDamage, Is.EqualTo(unityCfg.Monsters.Skeleton.ProjectileDamage).Within(0.001f));
            Assert.That(pureCfg.Monsters.DarkKnight.ProjectileDamage, Is.EqualTo(unityCfg.Monsters.DarkKnight.ProjectileDamage).Within(0.001f));

            // LevelTunings 1:1 parity
            Assert.That(pureCfg.LevelTunings.Count, Is.EqualTo(unityCfg.LevelTunings.Count));
            for (int i = 0; i < unityCfg.LevelTunings.Count; i++)
            {
                var u = unityCfg.LevelTunings[i];
                var p = pureCfg.LevelTunings[i];
                Assert.That(p.SkillId, Is.EqualTo(u.SkillId), $"LevelTunings[{i}].SkillId mismatch");
                Assert.That(p.Level, Is.EqualTo(u.Level), $"LevelTunings[{i}].Level mismatch");
                Assert.That(p.Damage, Is.EqualTo(u.Damage).Within(0.001f), $"LevelTunings[{i}].Damage mismatch");
                Assert.That(p.Radius, Is.EqualTo(u.Radius).Within(0.001f), $"LevelTunings[{i}].Radius mismatch");
                Assert.That(p.Cooldown, Is.EqualTo(u.Cooldown).Within(0.001f), $"LevelTunings[{i}].Cooldown mismatch");
                Assert.That(p.Count, Is.EqualTo(u.Count), $"LevelTunings[{i}].Count mismatch");
                Assert.That(p.Duration, Is.EqualTo(u.Duration).Within(0.001f), $"LevelTunings[{i}].Duration mismatch");
            }
        }

        [Test]
        public void SkillConfigRepository_AfterPhase20Polish_PreservesCoreContractsAndCleanNumbers()
        {
            SkillConfigData loaded = new SkillConfigRepository().Load();
            Assert.That(loaded, Is.Not.Null);
            Assert.That(loaded.Exp.BaseRequiredExp, Is.EqualTo(5));
            Assert.That(loaded.Exp.VacuumDropChanceDenominator, Is.EqualTo(900));
            Assert.That(loaded.Exp.MaxMonsterCapLimit, Is.EqualTo(1200));
            Assert.That(loaded.Dash.MaxCharges, Is.EqualTo(2));
            Assert.That(loaded.Dash.Cooldown, Is.EqualTo(3.2f).Within(0.001f));
            Assert.That(loaded.Dash.InvincibleDuration, Is.EqualTo(0.3f).Within(0.001f));
            Assert.That(loaded.Monsters.Boss.MaxHealth, Is.InRange(2000f, 3500f));
            Assert.That(loaded.Monsters.Boss2.MaxHealth, Is.InRange(5500f, 8000f));
            Assert.That(loaded.Monsters.Boss3.MaxHealth, Is.InRange(9000f, 15000f));
        }

        [Test]
        public void Phase20ArchitectureGuards_ViewSingletonsAtMost8_AndZeroBlur()
        {
            string viewRoot = Path.Combine(Application.dataPath, "src", "HappyShoot.View");
            Assert.That(Directory.Exists(viewRoot), Is.True);

            var csFiles = Directory.GetFiles(viewRoot, "*.cs", SearchOption.AllDirectories);
            int singletonCount = 0;
            int blurCount = 0;
            var singletonRegex = new Regex(@"\bpublic\s+static\s+\w+\s+Instance\b", RegexOptions.Compiled);
            var blurRegex = new Regex(@"\b(GaussianBlur|BackdropBlur|UIBlur|BlurEffect)\b", RegexOptions.Compiled);

            foreach (string file in csFiles)
            {
                string text = File.ReadAllText(file);
                if (singletonRegex.IsMatch(text)) singletonCount++;
                if (blurRegex.IsMatch(text)) blurCount++;
            }

            Assert.That(singletonCount, Is.LessThanOrEqualTo(8), $"View singleton ratchet violated: {singletonCount} > 8.");
            Assert.That(blurCount, Is.EqualTo(0), "Zero UI Blur guardrail violated.");
        }
    }
}

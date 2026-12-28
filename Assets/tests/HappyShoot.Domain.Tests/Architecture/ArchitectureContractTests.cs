using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using HappyShoot.Domain.Background;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Spatial;

namespace HappyShoot.Domain.Tests.Architecture
{
    [TestFixture]
    public class ArchitectureContractTests
    {
        private readonly struct MonsterStatSnapshot
        {
            public readonly MonsterType Type;
            public readonly string Name;
            public readonly float NullHp;
            public readonly float NullSpeed;
            public readonly float NullDamage;
            public readonly int NullExp;
            public readonly int NullGold;
            public readonly float CfgHp;
            public readonly float CfgSpeed;
            public readonly float CfgDamage;
            public readonly int CfgExp;
            public readonly int CfgGold;
            public readonly float Radius;
            public readonly bool IsRanged;
            public readonly float PreferredDistance;
            public readonly float AttackInterval;
            public readonly MonsterTargetType TargetType;

            public MonsterStatSnapshot(
                MonsterType type, string name,
                float hp, float speed, float damage, float radius, int exp, int gold,
                bool isRanged = false, float preferredDistance = 0f, float attackInterval = 1.5f,
                MonsterTargetType targetType = MonsterTargetType.Player)
                : this(type, name, hp, speed, damage, exp, gold, hp, speed, damage, exp, gold,
                    radius, isRanged, preferredDistance, attackInterval, targetType)
            {
            }

            public MonsterStatSnapshot(
                MonsterType type, string name,
                float nullHp, float nullSpeed, float nullDamage, int nullExp, int nullGold,
                float cfgHp, float cfgSpeed, float cfgDamage, int cfgExp, int cfgGold,
                float radius, bool isRanged = false, float preferredDistance = 0f, float attackInterval = 1.5f,
                MonsterTargetType targetType = MonsterTargetType.Player)
            {
                Type = type;
                Name = name;
                NullHp = nullHp;
                NullSpeed = nullSpeed;
                NullDamage = nullDamage;
                NullExp = nullExp;
                NullGold = nullGold;
                CfgHp = cfgHp;
                CfgSpeed = cfgSpeed;
                CfgDamage = cfgDamage;
                CfgExp = cfgExp;
                CfgGold = cfgGold;
                Radius = radius;
                IsRanged = isRanged;
                PreferredDistance = preferredDistance;
                AttackInterval = attackInterval;
                TargetType = targetType;
            }
        }

        private static readonly MonsterStatSnapshot[] MonsterGoldenSnapshots =
        {
            new MonsterStatSnapshot(MonsterType.Slime, "Slime", 30f, 2.5f, 8f, 0.4f, 1, 1),
            new MonsterStatSnapshot(MonsterType.Bat, "Bat", 15f, 3.2f, 8f, 1, 1, 15f, 4.05f, 5f, 1, 1, 0.3f),
            new MonsterStatSnapshot(MonsterType.Skeleton, "Skeleton", 35f, 1.4f, 12f, 2, 2, 45f, 1.8f, 12f, 2, 2, 0.45f, true, 4.5f, 2.0f),
            new MonsterStatSnapshot(MonsterType.Golem, "Golem", 120f, 0.9f, 20f, 5, 5, 160f, 1.2f, 22f, 4, 5, 0.7f),
            new MonsterStatSnapshot(MonsterType.Boss, "Goblin King", 1200f, 2.0f, 25f, 40, 100, 800f, 2.2f, 25f, 30, 100, 1.0f, false, 0f, 1.2f),
            new MonsterStatSnapshot(MonsterType.FireImp, "Fire Imp", 50f, 2.4f, 15f, 3, 3, 150f, 3.8f, 18f, 5, 6, 0.38f),
            new MonsterStatSnapshot(MonsterType.ToxicSpider, "Toxic Spider", 90f, 1.8f, 18f, 4, 4, 280f, 2.2f, 20f, 8, 9, 0.52f),
            new MonsterStatSnapshot(MonsterType.DarkKnight, "Dark Knight", 220f, 1.2f, 30f, 8, 8, 600f, 1.5f, 35f, 14, 18, 0.75f, true, 4.8f, 3.4f),
            new MonsterStatSnapshot(MonsterType.Wraith, "Wraith", 450f, 3.6f, 25f, 0.42f, 18, 20),
            new MonsterStatSnapshot(MonsterType.Necromancer, "Necromancer", 700f, 1.8f, 30f, 0.50f, 25, 30, true, 5.0f, 3.2f),
            new MonsterStatSnapshot(MonsterType.Abomination, "Abomination", 1500f, 1.3f, 55f, 0.85f, 40, 50),
            new MonsterStatSnapshot(MonsterType.Reaper, "Reaper", 950f, 3.8f, 60f, 0.55f, 45, 55),
            new MonsterStatSnapshot(MonsterType.Boss3, "Arch-Lich Malakar", 45000f, 2.8f, 80f, 1.25f, 800, 3000, true, 5.5f, 1.8f),
            new MonsterStatSnapshot(MonsterType.Boss2, "Dragon Fiend", 7500f, 2.6f, 50f, 1.1f, 200, 800, false, 0f, 1.0f),
            new MonsterStatSnapshot(MonsterType.BatteringRamGolem, "Battering Ram Golem", 3500f, 1.1f, 50f, 0.85f, 60, 80, false, 0f, 1.5f, MonsterTargetType.Core),
            new MonsterStatSnapshot(MonsterType.BomberGoblin, "Bomber Goblin", 450f, 4.0f, 0f, 0.45f, 20, 30, false, 0f, 1.5f, MonsterTargetType.Core),
            new MonsterStatSnapshot(MonsterType.IroncladPhalanx, "Ironclad Phalanx", 1800f, 1.6f, 25f, 0.65f, 40, 50, false, 0f, 1.5f, MonsterTargetType.HybridClosest),
            new MonsterStatSnapshot(MonsterType.BoneMortar, "Bone Mortar", 800f, 0.9f, 35f, 0.50f, 35, 45, true, 10.0f, 3.5f, MonsterTargetType.Core),
            new MonsterStatSnapshot(MonsterType.BossDreadJuggernaut, "Dread Juggernaut", 65000f, 1.4f, 55f, 1.6f, 1500, 5000, true, 6.0f, 2.5f, MonsterTargetType.Core),
            new MonsterStatSnapshot(MonsterType.BossBerserkBalthazar, "Iron Warlord Balthazar", 40000f, 3.8f, 70f, 1.1f, 2500, 10000, false, 0f, 0.8f, MonsterTargetType.HybridClosest),
            new MonsterStatSnapshot(MonsterType.PursuitGargoyle, "Pursuit Gargoyle", 450f, 5.0f, 25f, 0.45f, 25, 35, false, 0f, 1.5f, MonsterTargetType.HybridClosest),
            new MonsterStatSnapshot(MonsterType.MagmaSlime, "Magma Slime", 550f, 2.7f, 26f, 0.45f, 20, 24),
            new MonsterStatSnapshot(MonsterType.ObsidianGolem, "Obsidian Golem", 2200f, 1.2f, 44f, 0.78f, 45, 60),
            new MonsterStatSnapshot(MonsterType.CinderWyvern, "Cinder Wyvern", 900f, 3.3f, 34f, 0.52f, 35, 45, true, 6.2f, 2.3f),
            new MonsterStatSnapshot(MonsterType.BossIgnisLord, "Volcanic Lord Ignis", 85000f, 2.3f, 72f, 1.45f, 2200, 6000, true, 5.5f, 2.0f),
            new MonsterStatSnapshot(MonsterType.VoidStalker, "Void Stalker", 1100f, 4.3f, 38f, 0.44f, 40, 55),
            new MonsterStatSnapshot(MonsterType.RiftWeaver, "Rift Weaver", 1350f, 2.0f, 42f, 0.50f, 50, 65, true, 6.5f, 2.1f),
            new MonsterStatSnapshot(MonsterType.AbyssalKnight, "Abyssal Knight", 3200f, 1.7f, 58f, 0.80f, 70, 90),
            new MonsterStatSnapshot(MonsterType.BossOblivionEmperor, "Void Emperor Oblivion", 130000f, 2.5f, 85f, 1.55f, 4000, 12000, true, 6.0f, 1.8f)
        };

        [Test]
        public void MonsterType_All29Species_HaveValidDefinitions_AndMatchGoldenSnapshots()
        {
            Array allTypes = Enum.GetValues(typeof(MonsterType));
            Assert.That(allTypes.Length, Is.EqualTo(29), "Expected 29 MonsterType enum members.");
            Assert.That(MonsterGoldenSnapshots.Length, Is.EqualTo(allTypes.Length), "Golden table must cover all MonsterType values.");

            var defaultCfg = new MonsterTuningConfigData();
            var covered = new HashSet<MonsterType>();

            for (int i = 0; i < MonsterGoldenSnapshots.Length; i++)
            {
                var snap = MonsterGoldenSnapshots[i];
                Assert.That(covered.Add(snap.Type), Is.True, $"Duplicate golden snapshot for {snap.Type}.");

                MonsterDefinition nullDef = MonsterDefinition.GetDefinition(snap.Type);
                MonsterDefinition cfgDef = MonsterDefinition.FromConfig(snap.Type, defaultCfg);

                AssertDefinitionSnapshot(nullDef, snap, snap.NullHp, snap.NullSpeed, snap.NullDamage, snap.NullExp, snap.NullGold, "GetDefinition(null)");
                AssertDefinitionSnapshot(cfgDef, snap, snap.CfgHp, snap.CfgSpeed, snap.CfgDamage, snap.CfgExp, snap.CfgGold, "FromConfig(default)");
            }

            foreach (MonsterType t in allTypes)
            {
                Assert.That(covered.Contains(t), Is.True, $"MonsterType.{t} is missing from golden snapshot table.");
            }

            // Warmup complete above -> repeated cached lookups across all 29 species must allocate 0 bytes
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int loop = 0; loop < 10; loop++)
            {
                for (int i = 0; i < MonsterGoldenSnapshots.Length; i++)
                {
                    MonsterType t = MonsterGoldenSnapshots[i].Type;
                    var a = MonsterDefinition.GetDefinition(t);
                    var b = MonsterDefinition.FromConfig(t, defaultCfg);
                    if (a == null || b == null) Assert.Fail("Unexpected null definition during 0-GC check.");
                }
            }
            long alloc = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.That(alloc, Is.EqualTo(0L), "Cached MonsterDefinition lookups must allocate 0 bytes.");
        }

        [Test]
        public void GameAct_AndCharacterClassType_HaveCompleteCatalogAndFactoryContracts()
        {
            Array allActs = Enum.GetValues(typeof(GameAct));
            Assert.That(allActs.Length, Is.EqualTo(4), "Expected 4 GameAct values.");

            foreach (GameAct act in allActs)
            {
                BiomeThemeProfile profile = BiomeThemeCatalog.GetProfile(act);
                Assert.That(profile, Is.Not.Null, $"BiomeThemeProfile null for {act}.");
                Assert.That(profile.Act, Is.EqualTo(act));
                Assert.That(string.IsNullOrWhiteSpace(profile.ThemeNameKo), Is.False, $"ThemeNameKo empty for {act}.");
                Assert.That(profile.AtmosphereShaderMode, Is.EqualTo((int)act - 1), $"Shader mode mismatch for {act}.");
                Assert.That(profile.AtmosphereIntensity, Is.GreaterThan(0f));
            }

            GameAct[] expectedEndlessCycle =
            {
                GameAct.Act1, GameAct.Act1,
                GameAct.Act2, GameAct.Act2,
                GameAct.Act3, GameAct.Act3,
                GameAct.Act4, GameAct.Act4,
                GameAct.Act1, GameAct.Act1
            };
            for (int wave = 1; wave <= expectedEndlessCycle.Length; wave++)
            {
                Assert.That(BiomeThemeCatalog.ResolveEndlessBiome(wave), Is.EqualTo(expectedEndlessCycle[wave - 1]), $"Endless biome cycle mismatch at wave {wave}.");
            }

            Array allClasses = Enum.GetValues(typeof(CharacterClassType));
            Assert.That(allClasses.Length, Is.EqualTo(3), "Expected 3 CharacterClassType values.");

            foreach (CharacterClassType cls in allClasses)
            {
                PlayerEntity player = PlayerClassFactory.CreatePlayer(1, cls, Vector2D.Zero);
                Assert.That(player, Is.Not.Null);
                Assert.That(player.ClassType, Is.EqualTo(cls));
                Assert.That(player.Stats.MaxHealth, Is.GreaterThan(0f));
                Assert.That(player.CurrentHealth, Is.EqualTo(player.Stats.MaxHealth).Within(0.001f));
                Assert.That(player.Skills.Count, Is.EqualTo(1), $"Expected 1 starting skill for {cls}.");
            }

            var warrior = PlayerClassFactory.CreatePlayer(1, CharacterClassType.Warrior, Vector2D.Zero);
            Assert.That(warrior.Stats.MaxHealth, Is.EqualTo(125f).Within(0.001f));
            Assert.That(warrior.Skills[0].Id, Is.EqualTo("slash"));

            var ranger = PlayerClassFactory.CreatePlayer(2, CharacterClassType.Ranger, Vector2D.Zero);
            Assert.That(ranger.Stats.MaxHealth, Is.EqualTo(90f).Within(0.001f));
            Assert.That(ranger.Skills[0].Id, Is.EqualTo("bow"));

            string[] wizardStartSkills = { "fireball", "blizzard", "frost_nova", "chain_lightning" };
            for (int i = 0; i < wizardStartSkills.Length; i++)
            {
                var wiz = PlayerClassFactory.CreatePlayer(3 + i, CharacterClassType.Wizard, Vector2D.Zero, startSkillId: wizardStartSkills[i]);
                Assert.That(wiz.Stats.MaxHealth, Is.EqualTo(85f).Within(0.001f));
                Assert.That(wiz.Skills.Count, Is.EqualTo(1));
                Assert.That(wiz.Skills[0].Id, Is.EqualTo(wizardStartSkills[i]));
            }
        }

        [Test]
        public void GameSessionEntity_Full9ModeCycle_EnforcesInvariantsEventsAndWatermarks()
        {
            var bus = new EventBus();
            var events = new List<GameModeChangedEvent>();
            bus.Subscribe<GameModeChangedEvent>(evt => events.Add(evt));

            var session = new GameSessionEntity(bus);
            session.StartGame(GameAct.Act1, GamePlayMode.HubSanctuary);
            Assert.That(events.Count, Is.EqualTo(1));
            AssertModeInvariants(session, GameAct.Act1, GamePlayMode.HubSanctuary);

            var transitions = new (GameAct Act, GamePlayMode Mode, Action Apply)[]
            {
                (GameAct.Act1, GamePlayMode.TopDownSurvival, () => session.SetMode(GameAct.Act1, GamePlayMode.TopDownSurvival)),
                (GameAct.Act1, GamePlayMode.SideScrollDimension, () => session.EnterSideScrollMode()),
                (GameAct.Act2, GamePlayMode.BastionDefense, () => session.StartBastionDefense()),
                (GameAct.Act2, GamePlayMode.CarriageEscape, () => session.StartCarriageEscape()),
                (GameAct.Act3, GamePlayMode.Act3Volcano, () => session.StartAct3Volcano()),
                (GameAct.Act4, GamePlayMode.Act4VoidCitadel, () => session.StartAct4VoidCitadel()),
                (GameAct.Act1, GamePlayMode.EndlessSurvival, () => session.StartEndlessSurvival()),
                (GameAct.Act1, GamePlayMode.Sandbox, () => session.EnterSandboxMode()),
                (GameAct.Act1, GamePlayMode.HubSanctuary, () => session.EnterHubSanctuary())
            };

            GameAct prevAct = GameAct.Act1;
            GamePlayMode prevMode = GamePlayMode.HubSanctuary;
            for (int i = 0; i < transitions.Length; i++)
            {
                var step = transitions[i];
                int beforeCount = events.Count;
                step.Apply();

                Assert.That(events.Count, Is.EqualTo(beforeCount + 1), $"Missing GameModeChangedEvent for {step.Mode}.");
                GameModeChangedEvent evt = events[events.Count - 1];
                Assert.That(evt.PreviousAct, Is.EqualTo(prevAct));
                Assert.That(evt.NewAct, Is.EqualTo(step.Act));
                Assert.That(evt.PreviousMode, Is.EqualTo(prevMode));
                Assert.That(evt.NewMode, Is.EqualTo(step.Mode));

                AssertModeInvariants(session, step.Act, step.Mode);
                prevAct = step.Act;
                prevMode = step.Mode;
            }

            // Settlement watermarks (idempotent gold/gem delta + single clear increment)
            session.AddGold(120);
            Assert.That(session.ConsumeUnsettledGold(), Is.EqualTo(120));
            Assert.That(session.ConsumeUnsettledGold(), Is.EqualTo(0));
            session.AddGold(50);
            Assert.That(session.ConsumeUnsettledGold(), Is.EqualTo(50));

            session.ConsumeUnsettledGems(3, 2, 1, out int dR1, out int dE1, out int dA1);
            Assert.That((dR1, dE1, dA1), Is.EqualTo((3, 2, 1)));
            session.ConsumeUnsettledGems(5, 2, 4, out int dR2, out int dE2, out int dA2);
            Assert.That((dR2, dE2, dA2), Is.EqualTo((2, 0, 3)));

            Assert.That(session.TryConsumeRunClearCountIncrement(), Is.True);
            Assert.That(session.TryConsumeRunClearCountIncrement(), Is.False);

            // Reset restores state, mode, and watermarks
            session.ResetSession();
            Assert.That(session.CurrentAct, Is.EqualTo(GameAct.Act1));
            Assert.That(session.CurrentMode, Is.EqualTo(GamePlayMode.TopDownSurvival));
            Assert.That(session.IsPlaying, Is.True);
            Assert.That(session.GoldEarned, Is.EqualTo(0));
            Assert.That(session.KillCount, Is.EqualTo(0));
            Assert.That(session.ElapsedTime, Is.EqualTo(0f));
            Assert.That(session.TryConsumeRunClearCountIncrement(), Is.True);

            // GetFormattedTime() accuracy + 0-GC within same second
            session.Update(65f);
            string formatted = session.GetFormattedTime();
            Assert.That(formatted, Is.EqualTo("01:05"));

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 100; i++)
            {
                string s = session.GetFormattedTime();
                if (s.Length != 5) Assert.Fail("Unexpected formatted time.");
            }
            long alloc = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.That(alloc, Is.EqualTo(0L), "GameSessionEntity.GetFormattedTime() must allocate 0 bytes within the same second.");
        }

        [Test]
        public void SkillConfigsJson_ResourcesConfig_HasValidStructureAndCoreBalanceFields()
        {
            string jsonPath = ResolveResourcesSkillConfigPath();
            Assert.That(File.Exists(jsonPath), Is.True, $"Could not locate Resources/Config/skill_configs.json (checked: {jsonPath}).");

            string json = File.ReadAllText(jsonPath);
            Assert.That(string.IsNullOrWhiteSpace(json), Is.False, "skill_configs.json must not be empty.");

            string trimmed = json.Trim();
            Assert.That(trimmed[0], Is.EqualTo('{'), "skill_configs.json must start with '{'.");
            Assert.That(trimmed[trimmed.Length - 1], Is.EqualTo('}'), "skill_configs.json must end with '}'.");
            AssertBalancedJsonDelimiters(trimmed);

            string[] requiredSections =
            {
                "Slash", "GroundStomp", "Whirlwind", "Bow", "Glaive", "ArrowRain",
                "Fireball", "FrostNova", "ChainLightning", "Blizzard", "Orbital",
                "Passives", "Exp", "Monsters", "LevelTunings", "Companion",
                "Dash", "CharacterScale", "UiScale"
            };
            for (int i = 0; i < requiredSections.Length; i++)
            {
                Assert.That(
                    Regex.IsMatch(json, $"\"{requiredSections[i]}\"\\s*:"),
                    Is.True,
                    $"Missing required top-level section \"{requiredSections[i]}\" in skill_configs.json.");
            }

            Assert.That(ExtractJsonInt(json, "BaseRequiredExp"), Is.EqualTo(5), "Phase 10 BaseRequiredExp must remain 5.");
            Assert.That(ExtractJsonInt(json, "VacuumDropChanceDenominator"), Is.EqualTo(900), "Phase 10 VacuumDropChanceDenominator must remain 900.");
            Assert.That(ExtractJsonInt(json, "MaxMonsterCapLimit"), Is.EqualTo(1200), "MaxMonsterCapLimit must remain 1200.");

            Match dashMatch = Regex.Match(json, "\"Dash\"\\s*:\\s*\\{(?<body>[^\\}]+)\\}");
            Assert.That(dashMatch.Success, Is.True, "Dash block missing in skill_configs.json.");
            string dashBody = dashMatch.Groups["body"].Value;
            Assert.That(ExtractJsonInt(dashBody, "MaxCharges"), Is.EqualTo(2), "Phase 12 Dash.MaxCharges must remain 2.");
            Assert.That(ExtractJsonFloat(dashBody, "Cooldown"), Is.EqualTo(3.2f).Within(0.01f), "Phase 12 Dash.Cooldown must remain 3.2s.");
            Assert.That(ExtractJsonFloat(dashBody, "InvincibleDuration"), Is.EqualTo(0.3f).Within(0.01f), "Phase 12 Dash.InvincibleDuration must remain 0.3s.");
        }

        private static void AssertDefinitionSnapshot(
            MonsterDefinition def,
            MonsterStatSnapshot snap,
            float expectedHp,
            float expectedSpeed,
            float expectedDamage,
            int expectedExp,
            int expectedGold,
            string source)
        {
            Assert.That(def, Is.Not.Null, $"{source} returned null for {snap.Type}.");
            Assert.That(def.Type, Is.EqualTo(snap.Type), $"{source} Type mismatch.");
            Assert.That(string.IsNullOrWhiteSpace(def.Name), Is.False, $"{source} Name empty for {snap.Type}.");
            Assert.That(def.Name, Is.EqualTo(snap.Name), $"{source} Name mismatch for {snap.Type}.");
            Assert.That(def.BaseMaxHealth, Is.GreaterThan(0f));
            Assert.That(def.BaseMoveSpeed, Is.GreaterThan(0f));
            Assert.That(def.Radius, Is.GreaterThan(0f));
            Assert.That(def.ExpValue, Is.GreaterThan(0));
            Assert.That(def.GoldValue, Is.GreaterThan(0));
            Assert.That(def.AttackInterval, Is.GreaterThan(0f));

            if (snap.Type == MonsterType.BomberGoblin)
            {
                Assert.That(def.BaseDamage, Is.EqualTo(0f).Within(0.001f), $"{source} BomberGoblin contact damage must remain 0.");
            }
            else
            {
                Assert.That(def.BaseDamage, Is.GreaterThan(0f), $"{source} BaseDamage must be positive for {snap.Type}.");
            }

            Assert.That(def.BaseMaxHealth, Is.EqualTo(expectedHp).Within(0.001f), $"{source} HP mismatch for {snap.Type}.");
            Assert.That(def.BaseMoveSpeed, Is.EqualTo(expectedSpeed).Within(0.001f), $"{source} Speed mismatch for {snap.Type}.");
            Assert.That(def.BaseDamage, Is.EqualTo(expectedDamage).Within(0.001f), $"{source} Damage mismatch for {snap.Type}.");
            Assert.That(def.Radius, Is.EqualTo(snap.Radius).Within(0.001f), $"{source} Radius mismatch for {snap.Type}.");
            Assert.That(def.ExpValue, Is.EqualTo(expectedExp), $"{source} Exp mismatch for {snap.Type}.");
            Assert.That(def.GoldValue, Is.EqualTo(expectedGold), $"{source} Gold mismatch for {snap.Type}.");
            Assert.That(def.IsRanged, Is.EqualTo(snap.IsRanged), $"{source} IsRanged mismatch for {snap.Type}.");
            Assert.That(def.PreferredDistance, Is.EqualTo(snap.PreferredDistance).Within(0.001f), $"{source} PreferredDistance mismatch for {snap.Type}.");
            Assert.That(def.AttackInterval, Is.EqualTo(snap.AttackInterval).Within(0.001f), $"{source} AttackInterval mismatch for {snap.Type}.");
            Assert.That(def.DefaultTargetType, Is.EqualTo(snap.TargetType), $"{source} DefaultTargetType mismatch for {snap.Type}.");
        }

        private static void AssertModeInvariants(GameSessionEntity session, GameAct expectedAct, GamePlayMode expectedMode)
        {
            Assert.That(session.CurrentAct, Is.EqualTo(expectedAct));
            Assert.That(session.CurrentMode, Is.EqualTo(expectedMode));
            Assert.That(session.AllowStandardSpawning, Is.EqualTo(expectedMode == GamePlayMode.TopDownSurvival), $"AllowStandardSpawning mismatch in {expectedMode}.");
            Assert.That(session.AllowPartySwitching, Is.EqualTo(expectedMode != GamePlayMode.SideScrollDimension && expectedMode != GamePlayMode.CarriageEscape), $"AllowPartySwitching mismatch in {expectedMode}.");

            bool expectFieldObjects = expectedMode == GamePlayMode.TopDownSurvival
                || expectedMode == GamePlayMode.Act3Volcano
                || expectedMode == GamePlayMode.Act4VoidCitadel
                || expectedMode == GamePlayMode.EndlessSurvival;
            Assert.That(session.AllowFieldObjects, Is.EqualTo(expectFieldObjects), $"AllowFieldObjects mismatch in {expectedMode}.");
        }

        private static string ResolveResourcesSkillConfigPath()
        {
            string[] roots = { Directory.GetCurrentDirectory(), AppContext.BaseDirectory };
            for (int r = 0; r < roots.Length; r++)
            {
                string dir = roots[r];
                for (int depth = 0; depth <= 6 && !string.IsNullOrEmpty(dir); depth++)
                {
                    string candidate = Path.Combine(dir, "Assets", "Resources", "Config", "skill_configs.json");
                    if (File.Exists(candidate)) return candidate;
                    dir = Directory.GetParent(dir)?.FullName;
                }
            }
            return Path.Combine(Directory.GetCurrentDirectory(), "Assets", "Resources", "Config", "skill_configs.json");
        }

        private static void AssertBalancedJsonDelimiters(string json)
        {
            int braces = 0;
            int brackets = 0;
            bool inString = false;
            bool escaped = false;

            for (int i = 0; i < json.Length; i++)
            {
                char c = json[i];
                if (inString)
                {
                    if (escaped) { escaped = false; continue; }
                    if (c == '\\') { escaped = true; continue; }
                    if (c == '"') { inString = false; }
                    continue;
                }

                if (c == '"') { inString = true; continue; }
                if (c == '{') braces++;
                else if (c == '}') braces--;
                else if (c == '[') brackets++;
                else if (c == ']') brackets--;

                Assert.That(braces, Is.GreaterThanOrEqualTo(0), "Unbalanced '}' in skill_configs.json.");
                Assert.That(brackets, Is.GreaterThanOrEqualTo(0), "Unbalanced ']' in skill_configs.json.");
            }

            Assert.That(inString, Is.False, "Unterminated string literal in skill_configs.json.");
            Assert.That(braces, Is.EqualTo(0), "Unbalanced '{'/'}' in skill_configs.json.");
            Assert.That(brackets, Is.EqualTo(0), "Unbalanced '['/']' in skill_configs.json.");
        }

        private static int ExtractJsonInt(string json, string key)
        {
            Match m = Regex.Match(json, $"\"{key}\"\\s*:\\s*(-?\\d+)");
            Assert.That(m.Success, Is.True, $"Missing integer key \"{key}\" in skill_configs.json.");
            return int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
        }

        private static float ExtractJsonFloat(string json, string key)
        {
            Match m = Regex.Match(json, $"\"{key}\"\\s*:\\s*(-?\\d+(?:\\.\\d+)?)");
            Assert.That(m.Success, Is.True, $"Missing numeric key \"{key}\" in skill_configs.json.");
            return float.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
        }
    }
}

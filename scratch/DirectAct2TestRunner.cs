using System;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Spatial;

namespace DirectTestRunner
{
    class Program
    {
        static int _passed = 0;
        static int _failed = 0;

        static int Main(string[] args)
        {
            Console.WriteLine("=================================================");
            Console.WriteLine("  Act 2: Bastion Defense & Companion Tactics     ");
            Console.WriteLine("=================================================");

            // Step 2 tests
            RunTest("MonsterDefinition_SiegePresets_HaveCorrectTargetTypes", Test_PresetsTargetTypes);
            RunTest("Golem_PrioritizesCore_MovesTowardCore_AndDealsDoubleDamageToCore", Test_GolemPrioritizesCore);
            RunTest("BomberGoblin_PrimesExplosion_AndSelfDestructsWithAoe", Test_BomberGoblinExplosion);
            RunTest("IroncladPhalanx_FrontalGuard_Mitigates85PercentDamage_FromFrontOnly", Test_PhalanxFrontalGuard);
            RunTest("SiegeMonster_FallbacksToPlayer_WhenCoreIsNull", Test_FallbackWhenCoreNull);
            RunTest("SiegeMonster_FallbacksToPlayer_WhenCoreIsDead", Test_FallbackWhenCoreDead);
            RunTest("ArcaneCore_Constructor_InitializesWithDefaultValues", Test_CoreConstructor);
            RunTest("ArcaneCore_TakeDamage_WithArmorMitigation_CalculatesCorrectly", Test_CoreDamage);
            RunTest("ArcaneCore_TakeDamage_InvincibilityFrame_BlocksImmediateFollowUp", Test_CoreIFrame);
            RunTest("ArcaneCore_Heal_RepairsHealthUpToMax", Test_CoreHeal);
            RunTest("ArcaneCore_IsInsideAura_CalculatesWithinAuraRadius", Test_CoreAura);
            RunTest("ArcaneCore_Energy_AccumulatesAndClampsToMax", Test_CoreEnergyAccumulation);
            RunTest("ArcaneCore_AddEnergy_FiresEnergyChangedEvent", Test_CoreEnergyChangedEvent);
            RunTest("ArcaneCore_TryReleaseSupernova_FiresSupernovaEvent_AndResetsEnergy", Test_CoreSupernovaRelease);
            RunTest("ArcaneCore_ForceSupernova_FiresSupernovaEvent_EvenWhenNotFull", Test_CoreForceSupernova);

            // Step 3 tests
            RunTest("Companion_DefaultTacticsMode_IsAssault", Test_CompanionDefaultMode);
            RunTest("Companion_SetTacticsMode_SwitchesModeAndFiresEvent", Test_CompanionSetModeAndEvent);
            RunTest("Companion_ToggleTacticsMode_CyclesBetweenModes", Test_CompanionToggleMode);
            RunTest("Companion_TacticsMode_SameValue_DoesNotFireDuplicateEvent", Test_CompanionDuplicateModeCheck);

            // Step 4 tests (Balthazar Boss 2-Phase & Defense)
            RunTest("MonsterDefinition_BalthazarBossPresets_ConfiguredCorrectly", Test_BalthazarBossPresets);
            RunTest("BossDreadJuggernaut_AdvancesTowardsArcaneCore_IgnoresDistantPlayer", Test_BossDreadJuggernautTargetsCore);
            RunTest("BossBerserkBalthazar_HybridTargeting_TracksCloserTarget", Test_BossBerserkBalthazarHybrid);
            RunTest("BossDreadJuggernaut_TakesDamageAndDies_PublishesMonsterDiedEvent", Test_BossDreadJuggernautDeathEvent);

            // Step 5 tests (Dimensional Carriage Rail-Shooter Escape)
            RunTest("Carriage_Constructor_InitializesWithCorrectHpAndArmor", Test_CarriageConstructor);
            RunTest("Carriage_TakeDamage_AppliesArmorMitigationAndFiresEvent", Test_CarriageDamage);
            RunTest("Carriage_Repair_RestoresHealthUpToMax", Test_CarriageRepair);
            RunTest("Carriage_Update_AdvancesProgressTowardsCompletion", Test_CarriageProgress);
            RunTest("Carriage_Escaped_WhenProgressReachesOne", Test_CarriageEscaped);
            RunTest("MonsterDefinition_PursuitGargoyle_ConfiguredCorrectly", Test_PursuitGargoylePreset);

            Console.WriteLine("=================================================");
            Console.WriteLine($" Total Tests: {_passed + _failed} | Passed: {_passed} | Failed: {_failed}");
            Console.WriteLine("=================================================");

            return _failed == 0 ? 0 : 1;
        }

        static void RunTest(string testName, Action testMethod)
        {
            try
            {
                testMethod();
                _passed++;
                Console.WriteLine($"   [PASS] {testName}");
            }
            catch (Exception ex)
            {
                _failed++;
                Console.WriteLine($"   [FAIL] {testName}: {ex.Message}");
            }
        }

        static void AssertTrue(bool condition, string message = "")
        {
            if (!condition) throw new Exception(string.IsNullOrEmpty(message) ? "Assertion failed: expected true" : message);
        }

        static void AssertEqual<T>(T expected, T actual, string message = "")
        {
            if (!object.Equals(expected, actual))
                throw new Exception($"{message} Expected: {expected}, Actual: {actual}");
        }

        static void AssertFloatNear(float expected, float actual, float tolerance = 1e-3f, string message = "")
        {
            if (Math.Abs(expected - actual) > tolerance)
                throw new Exception($"{message} Expected ~{expected}, Actual: {actual}");
        }

        // Test Implementations
        static void Test_PresetsTargetTypes()
        {
            var golemDef = MonsterDefinition.GetDefinition(MonsterType.BatteringRamGolem);
            AssertEqual(MonsterTargetType.Core, golemDef.DefaultTargetType, "Golem target type");

            var bomberDef = MonsterDefinition.GetDefinition(MonsterType.BomberGoblin);
            AssertEqual(MonsterTargetType.Core, bomberDef.DefaultTargetType, "Bomber target type");

            var phalanxDef = MonsterDefinition.GetDefinition(MonsterType.IroncladPhalanx);
            AssertEqual(MonsterTargetType.HybridClosest, phalanxDef.DefaultTargetType, "Phalanx target type");

            var mortarDef = MonsterDefinition.GetDefinition(MonsterType.BoneMortar);
            AssertEqual(MonsterTargetType.Core, mortarDef.DefaultTargetType, "Mortar target type");
        }

        static void Test_GolemPrioritizesCore()
        {
            var bus = new EventBus();
            var player = new PlayerEntity(1, CharacterStats.Default, new Vector2D(20f, 0f), bus);
            var core = new ArcaneCoreEntity(Vector2D.Zero, maxHealth: 2500f, defenseArmor: 10f, auraRadius: 5.0f, eventBus: bus);

            var def = MonsterDefinition.GetDefinition(MonsterType.BatteringRamGolem);
            var golem = new MonsterEntity();
            golem.InitializeFromDefinition(101, def, new Vector2D(5.0f, 0f), bus);

            AssertEqual(MonsterTargetType.Core, golem.TargetMode, "Golem target mode");

            float initX = golem.Position.X;
            golem.UpdateAI(player, core, 0.1f);
            AssertTrue(golem.Position.X < initX, "Golem must march left towards Core at (0,0)");

            // Contact attack on core (2x damage to core)
            var contactGolem = new MonsterEntity();
            contactGolem.InitializeFromDefinition(102, def, new Vector2D(0.5f, 0f), bus);

            float initCoreHp = core.CurrentHealth;
            contactGolem.UpdateAI(player, core, 0.1f);

            // Battering Ram damage = 50 * 2 = 100 raw damage. Core armor = 10. Net damage = 90.
            AssertFloatNear(initCoreHp - 90f, core.CurrentHealth, 1e-2f, "Core HP after Golem 2x contact attack");
        }

        static void Test_BomberGoblinExplosion()
        {
            var bus = new EventBus();
            var player = new PlayerEntity(1, CharacterStats.Default, new Vector2D(20f, 0f), bus);
            var core = new ArcaneCoreEntity(Vector2D.Zero, maxHealth: 2500f, defenseArmor: 10f, auraRadius: 5.0f, eventBus: bus);

            var def = MonsterDefinition.GetDefinition(MonsterType.BomberGoblin);
            var bomber = new MonsterEntity();
            bomber.InitializeFromDefinition(201, def, new Vector2D(1.5f, 0f), bus);

            AssertTrue(!bomber.IsPrimingExplosion, "Bomber should not be priming initially");

            bomber.UpdateAI(player, core, 0.1f);
            AssertTrue(bomber.IsPrimingExplosion, "Bomber should enter priming state within 2m");
            AssertFloatNear(1.4f, bomber.ExplosionCountdown, 1e-2f, "Bomber countdown after 0.1s");

            float initCoreHp = core.CurrentHealth;
            bomber.UpdateAI(player, core, 1.45f);

            AssertTrue(bomber.IsDead, "Bomber must be dead after detonation");
            // 150 AoE damage - 10 armor = 140 damage
            AssertFloatNear(initCoreHp - 140f, core.CurrentHealth, 1e-2f, "Core HP after bomber detonation");
        }

        static void Test_PhalanxFrontalGuard()
        {
            var bus = new EventBus();
            var player = new PlayerEntity(1, CharacterStats.Default, new Vector2D(20f, 0f), bus);
            var core = new ArcaneCoreEntity(Vector2D.Zero, maxHealth: 2500f, defenseArmor: 10f, auraRadius: 5.0f, eventBus: bus);

            var def = MonsterDefinition.GetDefinition(MonsterType.IroncladPhalanx);
            var phalanx = new MonsterEntity();
            // Spawn at (8, 0): closer to Core (8m) than Player (12m), so hybrid AI targets Core
            phalanx.InitializeFromDefinition(301, def, new Vector2D(8.0f, 0f), bus);

            phalanx.UpdateAI(player, core, 0.1f);
            AssertTrue(phalanx.FacingDirection.X < 0f, "Phalanx should face left towards Core");

            float maxHp = phalanx.MaxHealth;

            // Attack 1: Frontal attack from x = 5 (facing direction is towards x = 0)
            phalanx.TakeDamage(100f, new Vector2D(5.0f, 0f));
            AssertFloatNear(maxHp - 15f, phalanx.CurrentHealth, 1e-2f, "Frontal guard should block 85% damage");

            // Attack 2: Flanking attack from rear (x = 15)
            phalanx.TakeDamage(100f, new Vector2D(15.0f, 0f));
            AssertFloatNear(maxHp - 15f - 100f, phalanx.CurrentHealth, 1e-2f, "Rear flank attack should deal full damage");
        }

        static void Test_FallbackWhenCoreNull()
        {
            var bus = new EventBus();
            var player = new PlayerEntity(1, CharacterStats.Default, new Vector2D(10f, 0f), bus);

            var def = MonsterDefinition.GetDefinition(MonsterType.BatteringRamGolem);
            var golem = new MonsterEntity();
            golem.InitializeFromDefinition(401, def, Vector2D.Zero, bus);

            golem.UpdateAI(player, null, 0.1f);
            AssertTrue(golem.Position.X > 0f, "Golem must chase player when core is null");
        }

        static void Test_FallbackWhenCoreDead()
        {
            var bus = new EventBus();
            var player = new PlayerEntity(1, CharacterStats.Default, new Vector2D(10f, 0f), bus);
            var core = new ArcaneCoreEntity(Vector2D.Zero, maxHealth: 100f, defenseArmor: 0f, auraRadius: 5.0f, eventBus: bus);
            core.TakeDamage(9999f);

            AssertTrue(core.IsDestroyed, "Core must be destroyed");

            var def = MonsterDefinition.GetDefinition(MonsterType.BatteringRamGolem);
            var golem = new MonsterEntity();
            golem.InitializeFromDefinition(402, def, Vector2D.Zero, bus);

            golem.UpdateAI(player, core, 0.1f);
            AssertTrue(golem.Position.X > 0f, "Golem must chase player when core is dead");
        }

        static void Test_CoreConstructor()
        {
            var bus = new EventBus();
            var core = new ArcaneCoreEntity(Vector2D.Zero, 2500f, 15f, 5.0f, bus);
            AssertEqual(ArcaneCoreEntity.CoreEntityId, core.Id, "Core ID");
            AssertFloatNear(2500f, core.MaxHealth, 1e-3f, "MaxHealth");
            AssertFloatNear(2500f, core.CurrentHealth, 1e-3f, "CurrentHealth");
            AssertFloatNear(15f, core.DefenseArmor, 1e-3f, "DefenseArmor");
            AssertFloatNear(5.0f, core.AuraRadius, 1e-3f, "AuraRadius");
            AssertTrue(!core.IsDestroyed, "IsDestroyed");
            AssertTrue(core.IsActive, "IsActive");
        }

        static void Test_CoreDamage()
        {
            var bus = new EventBus();
            var core = new ArcaneCoreEntity(Vector2D.Zero, 2500f, 15f, 5.0f, bus);
            core.TakeDamage(50f);
            AssertFloatNear(2465f, core.CurrentHealth, 1e-3f, "Core HP after 50 damage with 15 armor");
        }

        static void Test_CoreIFrame()
        {
            var bus = new EventBus();
            var core = new ArcaneCoreEntity(Vector2D.Zero, 2500f, 15f, 5.0f, bus);
            core.TakeDamage(50f);
            // Immediate follow-up within 0.15s i-frame
            core.TakeDamage(50f);
            AssertFloatNear(2465f, core.CurrentHealth, 1e-3f, "I-frame must block immediate second hit");
        }

        static void Test_CoreHeal()
        {
            var bus = new EventBus();
            var core = new ArcaneCoreEntity(Vector2D.Zero, 2500f, 15f, 5.0f, bus);
            core.TakeDamage(100f);
            core.Heal(30f);
            AssertFloatNear(2445f, core.CurrentHealth, 1e-3f, "Core HP after heal");
        }

        static void Test_CoreAura()
        {
            var bus = new EventBus();
            var core = new ArcaneCoreEntity(Vector2D.Zero, 2500f, 15f, 5.0f, bus);
            AssertTrue(core.IsInsideAura(new Vector2D(3f, 4f)), "(3,4) must be inside 5m aura");
            AssertTrue(!core.IsInsideAura(new Vector2D(4f, 4f)), "(4,4) must be outside 5m aura");
        }

        static void Test_CoreEnergyAccumulation()
        {
            var bus = new EventBus();
            var core = new ArcaneCoreEntity(Vector2D.Zero, 2500f, 15f, 5.0f, bus);
            AssertFloatNear(0f, core.CoreEnergy, 1e-3f, "Initial energy");
            AssertTrue(!core.IsSupernovaReady, "Supernova not ready initially");

            core.AddEnergy(0.5f);
            AssertFloatNear(0.5f, core.CoreEnergy, 1e-3f, "Energy after 0.5");
            AssertTrue(!core.IsSupernovaReady, "Supernova not ready at 0.5");

            core.AddEnergy(0.8f);
            AssertFloatNear(1.0f, core.CoreEnergy, 1e-3f, "Energy clamped to 1.0");
            AssertTrue(core.IsSupernovaReady, "Supernova ready at 1.0");
        }

        static void Test_CoreEnergyChangedEvent()
        {
            var bus = new EventBus();
            var core = new ArcaneCoreEntity(Vector2D.Zero, 2500f, 15f, 5.0f, bus);
            float receivedCurrent = -1f;
            float receivedMax = -1f;
            int eventCount = 0;

            bus.Subscribe<ArcaneCoreEnergyChangedEvent>(evt =>
            {
                eventCount++;
                receivedCurrent = evt.CurrentEnergy;
                receivedMax = evt.MaxEnergy;
            });

            core.AddEnergy(0.4f);
            AssertEqual(1, eventCount, "Event count after adding energy");
            AssertFloatNear(0.4f, receivedCurrent, 1e-3f, "Current energy in event");
            AssertFloatNear(1.0f, receivedMax, 1e-3f, "Max energy in event");
        }

        static void Test_CoreSupernovaRelease()
        {
            var bus = new EventBus();
            var core = new ArcaneCoreEntity(Vector2D.Zero, 2500f, 15f, 5.0f, bus);
            
            // Cannot release before 100%
            core.AddEnergy(0.8f);
            bool successBeforeFull = core.TryReleaseSupernova(10f, 1500f);
            AssertTrue(!successBeforeFull, "Cannot release supernova before 100%");

            core.AddEnergy(0.3f); // now 1.0f
            AssertTrue(core.IsSupernovaReady, "Supernova ready");

            bool eventFired = false;
            float radius = 0f;
            float damage = 0f;
            bus.Subscribe<ArcaneCoreSupernovaEvent>(evt =>
            {
                eventFired = true;
                radius = evt.Radius;
                damage = evt.Damage;
            });

            bool success = core.TryReleaseSupernova(10f, 1500f);
            AssertTrue(success, "Supernova release success");
            AssertTrue(eventFired, "Supernova event fired");
            AssertFloatNear(10f, radius, 1e-3f, "Supernova radius");
            AssertFloatNear(1500f, damage, 1e-3f, "Supernova damage");
            AssertFloatNear(0f, core.CoreEnergy, 1e-3f, "Core energy reset to 0");
        }

        static void Test_CoreForceSupernova()
        {
            var bus = new EventBus();
            var core = new ArcaneCoreEntity(Vector2D.Zero, 2500f, 15f, 5.0f, bus);
            core.AddEnergy(0.2f);

            bool eventFired = false;
            float damage = 0f;
            bus.Subscribe<ArcaneCoreSupernovaEvent>(evt =>
            {
                eventFired = true;
                damage = evt.Damage;
            });

            core.ForceSupernova(15f, 99999f);
            AssertTrue(eventFired, "Force supernova event fired");
            AssertFloatNear(99999f, damage, 1e-3f, "Supernova damage");
            AssertFloatNear(0f, core.CoreEnergy, 1e-3f, "Core energy reset");
        }

        static void Test_CompanionDefaultMode()
        {
            var bus = new EventBus();
            var player = new PlayerEntity(1, CharacterStats.Default, Vector2D.Zero, bus);
            var warrior = new CompanionEntity(CompanionType.Warrior, player, new Vector2D(1, 1), bus);
            var ranger = new CompanionEntity(CompanionType.Ranger, player, new Vector2D(-1, -1), bus);

            AssertEqual(CompanionTacticsMode.Assault, warrior.TacticsMode, "Warrior default mode must be Assault");
            AssertEqual(CompanionTacticsMode.Assault, ranger.TacticsMode, "Ranger default mode must be Assault");
        }

        static void Test_CompanionSetModeAndEvent()
        {
            var bus = new EventBus();
            var player = new PlayerEntity(1, CharacterStats.Default, Vector2D.Zero, bus);
            var warrior = new CompanionEntity(CompanionType.Warrior, player, Vector2D.Zero, bus);

            CompanionTacticsMode received = CompanionTacticsMode.Assault;
            int count = 0;
            bus.Subscribe<CompanionTacticsChangedEvent>(evt =>
            {
                received = evt.NewMode;
                count++;
            });

            warrior.SetTacticsMode(CompanionTacticsMode.DefendCore);

            AssertEqual(CompanionTacticsMode.DefendCore, warrior.TacticsMode, "Mode should be DefendCore");
            AssertEqual(1, count, "Event count must be 1");
            AssertEqual(CompanionTacticsMode.DefendCore, received, "Received event mode must be DefendCore");
        }

        static void Test_CompanionToggleMode()
        {
            var bus = new EventBus();
            var player = new PlayerEntity(1, CharacterStats.Default, Vector2D.Zero, bus);
            var ranger = new CompanionEntity(CompanionType.Ranger, player, Vector2D.Zero, bus);

            AssertEqual(CompanionTacticsMode.Assault, ranger.TacticsMode, "Initial mode must be Assault");

            ranger.ToggleTacticsMode();
            AssertEqual(CompanionTacticsMode.DefendCore, ranger.TacticsMode, "After first toggle must be DefendCore");

            ranger.ToggleTacticsMode();
            AssertEqual(CompanionTacticsMode.Assault, ranger.TacticsMode, "After second toggle must be Assault");
        }

        static void Test_CompanionDuplicateModeCheck()
        {
            var bus = new EventBus();
            var player = new PlayerEntity(1, CharacterStats.Default, Vector2D.Zero, bus);
            var warrior = new CompanionEntity(CompanionType.Warrior, player, Vector2D.Zero, bus);

            int count = 0;
            bus.Subscribe<CompanionTacticsChangedEvent>(_ => count++);

            warrior.SetTacticsMode(CompanionTacticsMode.Assault);
            AssertEqual(0, count, "Same mode should not fire event");

            warrior.SetTacticsMode(CompanionTacticsMode.DefendCore);
            AssertEqual(1, count, "New mode should fire event");

            warrior.SetTacticsMode(CompanionTacticsMode.DefendCore);
            AssertEqual(1, count, "Same mode should not fire duplicate event");
        }

        // Step 4 Test Implementations
        static void Test_BalthazarBossPresets()
        {
            var juggernautDef = MonsterDefinition.GetDefinition(MonsterType.BossDreadJuggernaut);
            AssertFloatNear(65000f, juggernautDef.BaseMaxHealth, 0.1f, "Juggernaut HP");
            AssertFloatNear(1.4f, juggernautDef.BaseMoveSpeed, 0.01f, "Juggernaut Speed");
            AssertFloatNear(55f, juggernautDef.BaseDamage, 0.1f, "Juggernaut Damage");
            AssertEqual(MonsterTargetType.Core, juggernautDef.DefaultTargetType, "Juggernaut TargetType");
            AssertEqual(1500, juggernautDef.ExpValue, "Juggernaut EXP");
            AssertEqual(5000, juggernautDef.GoldValue, "Juggernaut Gold");

            var balthazarDef = MonsterDefinition.GetDefinition(MonsterType.BossBerserkBalthazar);
            AssertFloatNear(40000f, balthazarDef.BaseMaxHealth, 0.1f, "Balthazar HP");
            AssertFloatNear(3.8f, balthazarDef.BaseMoveSpeed, 0.01f, "Balthazar Speed");
            AssertFloatNear(70f, balthazarDef.BaseDamage, 0.1f, "Balthazar Damage");
            AssertEqual(MonsterTargetType.HybridClosest, balthazarDef.DefaultTargetType, "Balthazar TargetType");
            AssertEqual(2500, balthazarDef.ExpValue, "Balthazar EXP");
            AssertEqual(10000, balthazarDef.GoldValue, "Balthazar Gold");
        }

        static void Test_BossDreadJuggernautTargetsCore()
        {
            var bus = new EventBus();
            var player = new PlayerEntity(1, CharacterStats.Default, new Vector2D(20f, 0f), bus);
            var core = new ArcaneCoreEntity(Vector2D.Zero, maxHealth: 2500f, defenseArmor: 10f, auraRadius: 5.0f, eventBus: bus);

            var def = MonsterDefinition.GetDefinition(MonsterType.BossDreadJuggernaut);
            var tank = new MonsterEntity();
            tank.InitializeFromDefinition(501, def, new Vector2D(15.0f, 0f), bus);

            AssertEqual(MonsterTargetType.Core, tank.TargetMode, "Tank target mode");

            float startX = tank.Position.X;
            tank.UpdateAI(player, core, 0.5f);

            AssertTrue(tank.Position.X < startX, "Tank should advance left towards Core at (0,0)");
        }

        static void Test_BossBerserkBalthazarHybrid()
        {
            var bus = new EventBus();
            var player = new PlayerEntity(1, CharacterStats.Default, new Vector2D(20f, 0f), bus);
            var core = new ArcaneCoreEntity(Vector2D.Zero, maxHealth: 2500f, defenseArmor: 10f, auraRadius: 5.0f, eventBus: bus);

            var def = MonsterDefinition.GetDefinition(MonsterType.BossBerserkBalthazar);
            var boss = new MonsterEntity();
            boss.InitializeFromDefinition(502, def, new Vector2D(18.0f, 0f), bus);

            AssertEqual(MonsterTargetType.HybridClosest, boss.TargetMode, "Balthazar target mode");

            float startX = boss.Position.X;
            boss.UpdateAI(player, core, 0.1f);

            // Player at 20 is dist 2, Core at 0 is dist 18 => advances to player (+X)
            AssertTrue(boss.Position.X > startX, "Berserk Balthazar should chase nearby Player");

            var bossNearCore = new MonsterEntity();
            bossNearCore.InitializeFromDefinition(503, def, new Vector2D(2.0f, 0f), bus);

            float startNearX = bossNearCore.Position.X;
            bossNearCore.UpdateAI(player, core, 0.1f);

            // Core at 0 is dist 2, Player at 20 is dist 18 => advances to core (-X)
            AssertTrue(bossNearCore.Position.X < startNearX, "Berserk Balthazar should target closer Core");
        }

        static void Test_BossDreadJuggernautDeathEvent()
        {
            var bus = new EventBus();
            var def = MonsterDefinition.GetDefinition(MonsterType.BossDreadJuggernaut);
            var tank = new MonsterEntity();
            tank.InitializeFromDefinition(504, def, new Vector2D(10f, 0f), bus);

            bool diedEventFired = false;
            bus.Subscribe<MonsterDiedEvent>(e =>
            {
                if (e.MonsterId == 504)
                {
                    diedEventFired = true;
                }
            });

            tank.TakeDamage(70000f);

            AssertTrue(tank.IsDead, "Tank must be dead");
            AssertTrue(diedEventFired, "MonsterDiedEvent must be published");
        }

        // Step 5 Test Implementations
        static void Test_CarriageConstructor()
        {
            var bus = new EventBus();
            var carriage = new DimensionalCarriageEntity(new Vector2D(0f, 0f), 3000f, 10f, 45f, bus);

            AssertFloatNear(3000f, carriage.MaxHealth, 0.1f, "Carriage MaxHealth");
            AssertFloatNear(3000f, carriage.CurrentHealth, 0.1f, "Carriage CurrentHealth");
            AssertFloatNear(10f, carriage.DefenseArmor, 0.1f, "Carriage Armor");
            AssertFloatNear(45f, carriage.TargetDuration, 0.1f, "Carriage Duration");
            AssertFloatNear(0f, carriage.Progress, 0.01f, "Carriage Progress");
            AssertTrue(!carriage.IsDestroyed, "Carriage must not be destroyed");
            AssertTrue(!carriage.IsEscaped, "Carriage must not be escaped initially");
        }

        static void Test_CarriageDamage()
        {
            var bus = new EventBus();
            var carriage = new DimensionalCarriageEntity(Vector2D.Zero, 3000f, 10f, 45f, bus);

            float damageReported = 0f;
            bus.Subscribe<CarriageDamagedEvent>(e => damageReported = e.Damage);

            carriage.TakeDamage(100f);

            AssertFloatNear(2910f, carriage.CurrentHealth, 0.1f, "Current HP after 90 damage");
            AssertFloatNear(90f, damageReported, 0.1f, "Damage reported in event");

            // Immediate follow-up should be blocked by i-frame
            carriage.TakeDamage(100f);
            AssertFloatNear(2910f, carriage.CurrentHealth, 0.1f, "Damage during i-frame mitigated");
        }

        static void Test_CarriageRepair()
        {
            var bus = new EventBus();
            var carriage = new DimensionalCarriageEntity(Vector2D.Zero, 3000f, 10f, 45f, bus);

            carriage.TakeDamage(500f);
            AssertTrue(carriage.CurrentHealth < 3000f, "HP reduced");

            carriage.Repair(1000f);
            AssertFloatNear(3000f, carriage.CurrentHealth, 0.1f, "Repaired up to MaxHealth");
        }

        static void Test_CarriageProgress()
        {
            var bus = new EventBus();
            var carriage = new DimensionalCarriageEntity(Vector2D.Zero, 3000f, 10f, 45f, bus);

            float reportedProgress = 0f;
            bus.Subscribe<CarriageProgressUpdatedEvent>(e => reportedProgress = e.Progress);

            carriage.Update(22.5f);

            AssertFloatNear(0.5f, carriage.Progress, 0.01f, "Progress 50%");
            AssertFloatNear(22.5f, carriage.RemainingTime, 0.01f, "Remaining 22.5s");
            AssertFloatNear(0.5f, reportedProgress, 0.01f, "Reported progress");
            AssertTrue(!carriage.IsEscaped, "Not escaped yet");
        }

        static void Test_CarriageEscaped()
        {
            var bus = new EventBus();
            var carriage = new DimensionalCarriageEntity(Vector2D.Zero, 3000f, 10f, 45f, bus);

            bool escapedEventFired = false;
            bus.Subscribe<CarriageEscapedEvent>(_ => escapedEventFired = true);

            carriage.Update(45f);

            AssertFloatNear(1.0f, carriage.Progress, 0.01f, "Progress 100%");
            AssertTrue(carriage.IsEscaped, "Must be escaped");
            AssertTrue(escapedEventFired, "CarriageEscapedEvent fired");
        }

        static void Test_PursuitGargoylePreset()
        {
            var gargoyleDef = MonsterDefinition.GetDefinition(MonsterType.PursuitGargoyle);

            AssertFloatNear(450f, gargoyleDef.BaseMaxHealth, 0.1f, "Gargoyle HP");
            AssertFloatNear(5.0f, gargoyleDef.BaseMoveSpeed, 0.1f, "Gargoyle Speed");
            AssertFloatNear(25f, gargoyleDef.BaseDamage, 0.1f, "Gargoyle Damage");
            AssertEqual(MonsterTargetType.HybridClosest, gargoyleDef.DefaultTargetType, "Gargoyle TargetMode");
        }
    }
}

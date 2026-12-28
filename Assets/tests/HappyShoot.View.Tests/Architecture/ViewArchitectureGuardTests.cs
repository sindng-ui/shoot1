using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Skills;
using HappyShoot.View.Background;
using HappyShoot.View.CharacterMotion;
using HappyShoot.View.Config;
using HappyShoot.View.Monsters;

namespace HappyShoot.View.Tests.Architecture
{
    [TestFixture]
    public class ViewArchitectureGuardTests
    {
        // Ratchet limit: Stage 0 <= 23 | Stage 3 <= 12 (actual 11) | Stage 5 <= 8 (actual 8)
        private const int MaxAllowedViewSingletons = 8;

        private readonly List<GameObject> _created = new List<GameObject>();

        private readonly struct MonsterVisualSnapshot
        {
            public readonly MonsterType Type;
            public readonly float BaseScale;
            public readonly float ShadowY;
            public readonly float ShadowScaleX;
            public readonly float ShadowScaleY;
            public readonly bool FacingRight;

            public MonsterVisualSnapshot(
                MonsterType type,
                float baseScale,
                float shadowY,
                float shadowScaleX,
                float shadowScaleY,
                bool facingRight)
            {
                Type = type;
                BaseScale = baseScale;
                ShadowY = shadowY;
                ShadowScaleX = shadowScaleX;
                ShadowScaleY = shadowScaleY;
                FacingRight = facingRight;
            }
        }

        private static readonly MonsterVisualSnapshot[] MonsterVisualSnapshots =
        {
            new MonsterVisualSnapshot(MonsterType.Slime, 1.4f, -0.32f, 1.2f, 0.6f, false),
            new MonsterVisualSnapshot(MonsterType.Bat, 1.2f, -0.45f, 0.9f, 0.45f, false),
            new MonsterVisualSnapshot(MonsterType.Skeleton, 1.4f, -0.36f, 1.2f, 0.6f, true),
            new MonsterVisualSnapshot(MonsterType.Golem, 2.0f, -0.55f, 2.0f, 0.95f, true),
            new MonsterVisualSnapshot(MonsterType.Boss, 3.2f, -0.85f, 3.2f, 1.4f, false),
            new MonsterVisualSnapshot(MonsterType.FireImp, 1.5f, -0.35f, 1.1f, 0.55f, true),
            new MonsterVisualSnapshot(MonsterType.ToxicSpider, 1.8f, -0.40f, 2.0f, 0.80f, false),
            new MonsterVisualSnapshot(MonsterType.DarkKnight, 2.4f, -0.60f, 2.2f, 1.0f, false),
            new MonsterVisualSnapshot(MonsterType.Wraith, 1.4f, -0.35f, 1.1f, 0.5f, false),
            new MonsterVisualSnapshot(MonsterType.Necromancer, 1.6f, -0.40f, 1.3f, 0.6f, false),
            new MonsterVisualSnapshot(MonsterType.Abomination, 2.3f, -0.60f, 2.2f, 1.0f, false),
            new MonsterVisualSnapshot(MonsterType.Reaper, 1.8f, -0.45f, 1.5f, 0.7f, false),
            new MonsterVisualSnapshot(MonsterType.Boss3, 3.6f, -0.90f, 3.6f, 1.5f, false),
            new MonsterVisualSnapshot(MonsterType.Boss2, 3.2f, -0.85f, 3.2f, 1.4f, false),
            new MonsterVisualSnapshot(MonsterType.BatteringRamGolem, 2.4f, -0.65f, 2.4f, 1.1f, true),
            new MonsterVisualSnapshot(MonsterType.BomberGoblin, 1.3f, -0.32f, 1.2f, 0.55f, true),
            new MonsterVisualSnapshot(MonsterType.IroncladPhalanx, 1.8f, -0.45f, 1.7f, 0.75f, true),
            new MonsterVisualSnapshot(MonsterType.BoneMortar, 1.6f, -0.40f, 1.5f, 0.65f, true),
            new MonsterVisualSnapshot(MonsterType.BossDreadJuggernaut, 4.0f, -0.95f, 4.2f, 1.8f, false),
            new MonsterVisualSnapshot(MonsterType.BossBerserkBalthazar, 3.2f, -0.75f, 3.2f, 1.4f, false),
            new MonsterVisualSnapshot(MonsterType.PursuitGargoyle, 1.65f, -0.45f, 1.5f, 0.7f, false),
            new MonsterVisualSnapshot(MonsterType.MagmaSlime, 1.6f, -0.35f, 1.3f, 0.65f, false),
            new MonsterVisualSnapshot(MonsterType.ObsidianGolem, 2.4f, -0.60f, 2.3f, 1.05f, false),
            new MonsterVisualSnapshot(MonsterType.CinderWyvern, 1.85f, -0.50f, 1.6f, 0.7f, false),
            new MonsterVisualSnapshot(MonsterType.BossIgnisLord, 3.9f, -0.95f, 3.8f, 1.6f, false),
            new MonsterVisualSnapshot(MonsterType.VoidStalker, 1.65f, -0.40f, 1.35f, 0.65f, false),
            new MonsterVisualSnapshot(MonsterType.RiftWeaver, 1.75f, -0.42f, 1.45f, 0.68f, false),
            new MonsterVisualSnapshot(MonsterType.AbyssalKnight, 2.45f, -0.62f, 2.3f, 1.05f, false),
            new MonsterVisualSnapshot(MonsterType.BossOblivionEmperor, 4.2f, -1.0f, 4.0f, 1.7f, false)
        };

        [TearDown]
        public void TearDown()
        {
            for (int i = _created.Count - 1; i >= 0; i--)
            {
                if (_created[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(_created[i]);
                }
            }
            _created.Clear();
        }

        private GameObject Track(GameObject go)
        {
            if (go != null) _created.Add(go);
            return go;
        }

        [Test]
        public void MonsterVisualPresetHelper_All29Types_ReturnValidSprites_AndMatchGoldenVisualSnapshots()
        {
            Array allTypes = Enum.GetValues(typeof(MonsterType));
            Assert.AreEqual(29, allTypes.Length, "Expected 29 MonsterType values.");
            Assert.AreEqual(allTypes.Length, MonsterVisualSnapshots.Length, "Golden visual snapshot count must cover every MonsterType.");

            var monsterGo = Track(new GameObject("ArchGuard_MonsterVisual"));
            var sr = monsterGo.AddComponent<SpriteRenderer>();
            var shadowGo = Track(new GameObject("ArchGuard_BlobShadow"));
            shadowGo.transform.SetParent(monsterGo.transform, false);

            var covered = new HashSet<MonsterType>();

            for (int i = 0; i < MonsterVisualSnapshots.Length; i++)
            {
                var snap = MonsterVisualSnapshots[i];
                Assert.IsTrue(covered.Add(snap.Type), $"Duplicate snapshot entry for {snap.Type}.");

                sr.sprite = null;
                float scale = MonsterVisualPresetHelper.ApplyMonsterSpriteAndShadow(snap.Type, sr, shadowGo);

                Assert.IsNotNull(sr.sprite, $"Sprite must not be null for {snap.Type}.");
                Assert.IsNotNull(sr.sprite.texture, $"Sprite texture must not be null for {snap.Type}.");
                Assert.Greater(sr.sprite.pixelsPerUnit, 0f, $"Sprite PPU must be positive for {snap.Type}.");
                Assert.That(sr.sprite.pivot.x, Is.InRange(0f, sr.sprite.rect.width), $"Sprite pivot.x out of bounds for {snap.Type}.");
                Assert.That(sr.sprite.pivot.y, Is.InRange(0f, sr.sprite.rect.height), $"Sprite pivot.y out of bounds for {snap.Type}.");
                Assert.AreEqual(Color.white, sr.color, $"SpriteRenderer color must reset to white for {snap.Type}.");

                Assert.That(scale, Is.EqualTo(snap.BaseScale).Within(0.001f), $"BaseScale mismatch for {snap.Type}.");
                Assert.That(shadowGo.transform.localPosition.x, Is.EqualTo(0f).Within(0.001f), $"Shadow X mismatch for {snap.Type}.");
                Assert.That(shadowGo.transform.localPosition.y, Is.EqualTo(snap.ShadowY).Within(0.001f), $"Shadow Y mismatch for {snap.Type}.");
                Assert.That(shadowGo.transform.localPosition.z, Is.EqualTo(0f).Within(0.001f), $"Shadow Z mismatch for {snap.Type}.");
                Assert.That(shadowGo.transform.localScale.x, Is.EqualTo(snap.ShadowScaleX).Within(0.001f), $"Shadow scale X mismatch for {snap.Type}.");
                Assert.That(shadowGo.transform.localScale.y, Is.EqualTo(snap.ShadowScaleY).Within(0.001f), $"Shadow scale Y mismatch for {snap.Type}.");
                Assert.That(shadowGo.transform.localScale.z, Is.EqualTo(1f).Within(0.001f), $"Shadow scale Z mismatch for {snap.Type}.");

                Assert.AreEqual(
                    snap.FacingRight,
                    MonsterVisualPresetHelper.IsOriginalArtFacingRight(snap.Type),
                    $"IsOriginalArtFacingRight mismatch for {snap.Type}.");
            }

            foreach (MonsterType t in allTypes)
            {
                Assert.IsTrue(covered.Contains(t), $"MonsterType.{t} is missing from golden visual snapshots.");
            }
        }

        [Test]
        public void BiomeArtLoader_All4ActsAndLandmarks_LoadValidGpuOnlySpritesSafely()
        {
            BiomeArtLoader.ClearCache();
            Array allActs = Enum.GetValues(typeof(GameAct));
            Assert.AreEqual(4, allActs.Length, "Expected 4 GameAct values.");

            foreach (GameAct act in allActs)
            {
                Assert.IsTrue(BiomeArtLoader.HasCustomGroundTile(act), $"Custom ground tile must exist for {act}.");

                Sprite baseTile = BiomeArtLoader.TryGetGroundTile(act, isAccent: false);
                Sprite accentTile = BiomeArtLoader.TryGetGroundTile(act, isAccent: true);

                Assert.IsNotNull(baseTile, $"Base ground tile null for {act}.");
                Assert.IsNotNull(baseTile.texture, $"Base ground tile texture null for {act}.");
                Assert.IsFalse(baseTile.texture.isReadable, $"Base ground tile for {act} must be GPU-only.");

                Assert.IsNotNull(accentTile, $"Accent ground tile null for {act}.");
                Assert.IsNotNull(accentTile.texture, $"Accent ground tile texture null for {act}.");
                Assert.IsFalse(accentTile.texture.isReadable, $"Accent ground tile for {act} must be GPU-only.");

                for (int p = 0; p < 4; p++)
                {
                    Sprite prop = BiomeArtLoader.TryGetBiomeProp(act, p);
                    Assert.IsNotNull(prop, $"Biome prop {p} null for {act}.");
                    Assert.IsNotNull(prop.texture, $"Biome prop {p} texture null for {act}.");
                    Assert.IsFalse(prop.texture.isReadable, $"Biome prop {p} for {act} must be GPU-only.");
                }
            }

            for (int i = 0; i < 4; i++)
            {
                Sprite landmark = BiomeArtLoader.TryGetSideScrollLandmark(i);
                Assert.IsNotNull(landmark, $"SideScroll landmark {i} must not be null.");
                Assert.IsNotNull(landmark.texture, $"SideScroll landmark {i} texture must not be null.");
                Assert.IsFalse(landmark.texture.isReadable, $"SideScroll landmark {i} must be GPU-only.");
            }
        }

        [Test]
        public void HeroCharacterRigView_All3Classes_PreserveInvariantChildHierarchyNames()
        {
            var go = Track(new GameObject("ArchGuard_HeroRig"));
            var rig = go.AddComponent<HeroCharacterRigView>();
            rig.Initialize(CharacterClassType.Warrior, isPlayer: true);

            CharacterClassType[] sequence =
            {
                CharacterClassType.Warrior,
                CharacterClassType.Ranger,
                CharacterClassType.Wizard,
                CharacterClassType.Warrior
            };

            for (int i = 0; i < sequence.Length; i++)
            {
                CharacterClassType cls = sequence[i];
                rig.SetClassType(cls);

                Transform bodyTf = go.transform.Find("BodyVisual");
                Transform shadowTf = go.transform.Find("BlobShadow");
                Transform pivotTf = go.transform.Find("WeaponPivot");
                Transform weaponTf = go.transform.Find("WeaponPivot/WeaponVisual");

                Assert.IsNotNull(bodyTf, $"BodyVisual missing for {cls}.");
                Assert.IsNotNull(shadowTf, $"BlobShadow missing for {cls}.");
                Assert.IsNotNull(pivotTf, $"WeaponPivot missing for {cls}.");
                Assert.IsNotNull(weaponTf, $"WeaponPivot/WeaponVisual missing for {cls}.");

                Assert.IsNotNull(rig.BodyRenderer, $"BodyRenderer null for {cls}.");
                Assert.AreSame(bodyTf.GetComponent<SpriteRenderer>(), rig.BodyRenderer, $"BodyRenderer mismatch for {cls}.");
                Assert.IsNotNull(rig.BodyRenderer.sprite, $"BodyRenderer.sprite null for {cls}.");

                var shadowSr = shadowTf.GetComponent<SpriteRenderer>();
                Assert.IsNotNull(shadowSr, $"BlobShadow SpriteRenderer missing for {cls}.");
                Assert.IsNotNull(shadowSr.sprite, $"BlobShadow sprite null for {cls}.");

                Assert.IsNotNull(rig.WeaponRenderer, $"WeaponRenderer null for {cls}.");
                Assert.AreSame(weaponTf.GetComponent<SpriteRenderer>(), rig.WeaponRenderer, $"WeaponRenderer mismatch for {cls}.");
                Assert.IsNotNull(rig.WeaponRenderer.sprite, $"WeaponRenderer.sprite null for {cls}.");

                Assert.IsNotNull(rig.GetCompositeGhostSprite(), $"Composite ghost sprite null for {cls}.");

                Assert.AreEqual(1, CountDirectChildrenNamed(go.transform, "BodyVisual"), $"Duplicate BodyVisual for {cls}.");
                Assert.AreEqual(1, CountDirectChildrenNamed(go.transform, "BlobShadow"), $"Duplicate BlobShadow for {cls}.");
                Assert.AreEqual(1, CountDirectChildrenNamed(go.transform, "WeaponPivot"), $"Duplicate WeaponPivot for {cls}.");
            }
        }

        [Test]
        public void HappyShootView_PublicStaticSingletonCount_DoesNotExceedRatchetLimit()
        {
            Assembly viewAsm = typeof(MonsterVisualPresetHelper).Assembly;
            Type[] types = viewAsm.GetTypes();
            var singletons = new List<string>();

            const BindingFlags flags = BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly;
            for (int i = 0; i < types.Length; i++)
            {
                Type t = types[i];
                bool hasInstanceProp = t.GetProperty("Instance", flags) != null;
                bool hasInstanceField = t.GetField("Instance", flags) != null;
                if (hasInstanceProp || hasInstanceField)
                {
                    singletons.Add(t.FullName);
                }
            }

            singletons.Sort(StringComparer.Ordinal);
            Assert.Greater(singletons.Count, 0, "Reflection scan must detect View singletons.");
            Assert.LessOrEqual(
                singletons.Count,
                MaxAllowedViewSingletons,
                $"HappyShoot.View singleton ratchet exceeded ({singletons.Count} > {MaxAllowedViewSingletons}). Detected:\n - " +
                string.Join("\n - ", singletons));
        }

        [Test]
        public void SkillConfigsJson_DeserializesCleanlyViaUnityJsonUtility_WithExpectedCoreValues()
        {
            TextAsset asset = Resources.Load<TextAsset>("Config/skill_configs");
            Assert.IsNotNull(asset, "Resources/Config/skill_configs.json TextAsset must load cleanly.");
            Assert.IsFalse(string.IsNullOrEmpty(asset.text), "skill_configs.json text must not be empty.");

            SkillConfigData cfg = JsonUtility.FromJson<SkillConfigData>(asset.text);
            Assert.IsNotNull(cfg, "JsonUtility.FromJson<SkillConfigData> returned null.");
            Assert.IsNotNull(cfg.Exp, "Exp section must deserialize.");
            Assert.IsNotNull(cfg.Dash, "Dash section must deserialize.");
            Assert.IsNotNull(cfg.Monsters, "Monsters section must deserialize.");
            Assert.IsNotNull(cfg.LevelTunings, "LevelTunings list must deserialize.");

            Assert.AreEqual(5, cfg.Exp.BaseRequiredExp, "Phase 10 BaseRequiredExp must remain 5.");
            Assert.AreEqual(900, cfg.Exp.VacuumDropChanceDenominator, "Phase 10 VacuumDropChanceDenominator must remain 900.");
            Assert.AreEqual(1200, cfg.Exp.MaxMonsterCapLimit, "MaxMonsterCapLimit must remain 1200.");
            Assert.AreEqual(2, cfg.Dash.MaxCharges, "Phase 12 Dash.MaxCharges must remain 2.");
            Assert.That(cfg.Dash.Cooldown, Is.EqualTo(3.2f).Within(0.01f), "Phase 12 Dash.Cooldown must remain 3.2s.");
            Assert.Greater(cfg.Monsters.Slime.MaxHealth, 0f, "Monsters.Slime.MaxHealth must be positive.");
            Assert.Greater(cfg.Monsters.Boss3.MaxHealth, 0f, "Monsters.Boss3.MaxHealth must be positive.");
            Assert.Greater(cfg.LevelTunings.Count, 0, "LevelTunings must contain entries.");
        }

        [Test]
        public void SkillConfigRepository_LoadsPhase10And12BalanceFromSingleResourcesSsot_WithNoDuplicateConfigFile()
        {
            Assert.IsTrue(SkillConfigRepository.Instance.HasSavedConfigFile(), "SkillConfigRepository must find the SSOT config file.");

            SkillConfigData loaded = SkillConfigRepository.Instance.ReloadFromFileOrDefaults();
            Assert.IsNotNull(loaded, "SkillConfigRepository.ReloadFromFileOrDefaults() returned null.");
            Assert.IsNotNull(loaded.Exp, "Loaded Exp config must not be null.");
            Assert.IsNotNull(loaded.Dash, "Loaded Dash config must not be null.");
            Assert.AreEqual(5, loaded.Exp.BaseRequiredExp, "SSOT config must load Phase 10 BaseRequiredExp == 5.");
            Assert.AreEqual(900, loaded.Exp.VacuumDropChanceDenominator, "SSOT config must load Phase 10 VacuumDropChanceDenominator == 900.");
            Assert.AreEqual(1200, loaded.Exp.MaxMonsterCapLimit, "SSOT config must load MaxMonsterCapLimit == 1200.");
            Assert.AreEqual(2, loaded.Dash.MaxCharges, "SSOT config must load Phase 12 Dash.MaxCharges == 2.");
            Assert.That(loaded.Dash.Cooldown, Is.EqualTo(3.2f).Within(0.01f), "SSOT config must load Phase 12 Dash.Cooldown == 3.2s.");

            const BindingFlags anyFlags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            Assert.IsNull(
                typeof(SkillConfigRepository).GetMethod("GetConfigFilePath", anyFlags),
                "Legacy dual-path GetConfigFilePath() must remain removed from SkillConfigRepository.");

            string repoRoot = ResolveRepoRootForSsotCheck();
            Assert.IsNotNull(repoRoot, "Could not resolve project root containing Assets/Resources/Config/skill_configs.json.");
            Assert.IsFalse(
                File.Exists(Path.Combine(repoRoot, "Assets", "Config", "skill_configs.json")),
                "Duplicate Assets/Config/skill_configs.json must not exist (SSOT is Assets/Resources/Config/skill_configs.json).");
        }

        private static string ResolveRepoRootForSsotCheck()
        {
            string dir = Directory.GetCurrentDirectory();
            for (int depth = 0; depth <= 6 && !string.IsNullOrEmpty(dir); depth++)
            {
                if (File.Exists(Path.Combine(dir, "Assets", "Resources", "Config", "skill_configs.json")))
                {
                    return dir;
                }
                dir = Directory.GetParent(dir)?.FullName;
            }
            return null;
        }

        private static int CountDirectChildrenNamed(Transform parent, string targetName)
        {
            int count = 0;
            for (int i = 0; i < parent.childCount; i++)
            {
                if (string.Equals(parent.GetChild(i).name, targetName, StringComparison.Ordinal))
                {
                    count++;
                }
            }
            return count;
        }
    }
}

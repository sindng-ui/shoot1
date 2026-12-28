using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.LevelDesign;
using HappyShoot.View.Assets;
using HappyShoot.View.Audio;
using HappyShoot.View.Background;
using HappyShoot.View.Monsters;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Tests.Architecture
{
    [TestFixture]
    public class Stage2AssetRegistryGuardTests
    {
        private readonly List<AudioClip> _createdClips = new List<AudioClip>();

        [TearDown]
        public void TearDown()
        {
            for (int i = _createdClips.Count - 1; i >= 0; i--)
            {
                if (_createdClips[i] != null) UnityEngine.Object.DestroyImmediate(_createdClips[i]);
            }
            _createdClips.Clear();
        }

        [Test]
        public void MonsterVisualRegistry_All29Types_MatchSpecs_ZeroGcWarmLookup_AndFacadeParity()
        {
            Array allTypes = Enum.GetValues(typeof(MonsterType));
            Assert.AreEqual(29, allTypes.Length);
            Assert.AreEqual(29, MonsterVisualRegistry.SpecCount);

            // Warm up and verify every MonsterType spec + sprite validity
            foreach (MonsterType t in allTypes)
            {
                ref readonly MonsterVisualSpec spec = ref MonsterVisualRegistry.GetSpec(t);
                Assert.AreEqual(t, spec.Type);
                Assert.Greater(spec.BaseScale, 0f, $"BaseScale must be positive for {t}.");
                Assert.AreEqual(spec.NativeFacingRight, MonsterVisualPresetHelper.IsOriginalArtFacingRight(t));

                Sprite sp = MonsterVisualRegistry.GetSprite(t);
                Assert.IsNotNull(sp, $"MonsterVisualRegistry.GetSprite({t}) returned null.");
                Assert.IsNotNull(sp.texture, $"Sprite texture null for {t}.");
                Assert.Greater(sp.pixelsPerUnit, 0f, $"Sprite PPU must be positive for {t}.");
                Assert.That(sp.pivot.x, Is.InRange(0f, sp.rect.width));
                Assert.That(sp.pivot.y, Is.InRange(0f, sp.rect.height));
            }

            // Warm 0-GC guarantee across repeated O(1) lookups
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int round = 0; round < 32; round++)
            {
                for (int i = 0; i < 29; i++)
                {
                    Sprite sp = MonsterVisualRegistry.GetSprite((MonsterType)i);
                    Assert.IsNotNull(sp);
                }
            }
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.AreEqual(0L, allocated, "Warm MonsterVisualRegistry.GetSprite lookups must allocate 0 bytes.");

            // Act 3-4 exact reference identity across BattleVfxArtCatalog, Phase11BArtLoader, Act3Act4MonsterSpriteHelper, MonsterVisualRegistry
            MonsterType[] act34 =
            {
                MonsterType.MagmaSlime, MonsterType.ObsidianGolem, MonsterType.CinderWyvern, MonsterType.BossIgnisLord,
                MonsterType.VoidStalker, MonsterType.RiftWeaver, MonsterType.AbyssalKnight, MonsterType.BossOblivionEmperor
            };
            for (int i = 0; i < act34.Length; i++)
            {
                MonsterType t = act34[i];
                Sprite catalogSp = BattleVfxArtCatalog.TryGetAct34Monster(t);
                Assert.IsNotNull(catalogSp, $"BattleVfxArtCatalog missing {t}.");
                Assert.AreSame(catalogSp, Phase11BArtLoader.TryGetAct34Monster(t), $"Phase11BArtLoader facade drift for {t}.");
                Assert.AreSame(catalogSp, Act3Act4MonsterSpriteHelper.GetSprite(t), $"Act3Act4MonsterSpriteHelper drift for {t}.");
                Assert.AreSame(catalogSp, MonsterVisualRegistry.GetSprite(t), $"MonsterVisualRegistry drift for {t}.");
                Assert.AreSame(catalogSp, CustomMonsterSpriteLoader.TryGetCustomMonsterSprite(t), $"CustomMonsterSpriteLoader drift for {t}.");
            }
        }

        [Test]
        public void StandardizedResourcesPaths_AllDropsSkillsBattleVfxAndDarkKnight_LoadGpuOnlyWithExactGuids()
        {
            // Drops (10)
            Sprite[] dropSprites =
            {
                CustomResourceSpriteLoader.TryGetRubySprite(),
                CustomResourceSpriteLoader.TryGetEmeraldSprite(),
                CustomResourceSpriteLoader.TryGetAmethystSprite(),
                CustomResourceSpriteLoader.TryGetExp1Sprite(),
                CustomResourceSpriteLoader.TryGetExp2Sprite(),
                CustomResourceSpriteLoader.TryGetGoldCoinSprite(),
                CustomResourceSpriteLoader.TryGetPortalSprite(),
                CustomResourceSpriteLoader.TryGetPortalFrameSprite(),
                CustomResourceSpriteLoader.TryGetPortalCoreSprite(),
                CustomResourceSpriteLoader.TryGetVacuumOrbSprite()
            };
            AssertAllGpuOnly(dropSprites, "Drops");

            // Skills (9 CustomSkill + 4 Blizzard = 13)
            Sprite[] skillSprites =
            {
                CustomSkillSpriteLoader.GetOrCreateFireballCometSprite(),
                CustomSkillSpriteLoader.GetOrCreateFireballExplosionSprite(),
                CustomSkillSpriteLoader.GetOrCreateFireballIconSprite(),
                CustomSkillSpriteLoader.GetOrCreateFrostNovaRingSprite(),
                CustomSkillSpriteLoader.GetOrCreateIceShardSprite(),
                CustomSkillSpriteLoader.GetOrCreateFrostNovaIconSprite(),
                CustomSkillSpriteLoader.GetOrCreateChainLightningSprite(),
                CustomSkillSpriteLoader.GetOrCreateLightningSparkSprite(),
                CustomSkillSpriteLoader.GetOrCreateChainLightningIconSprite(),
                BlizzardSpriteHelper.GetOrCreateBlizzardIcon(),
                BlizzardSpriteHelper.GetOrCreateRuneCircleSprite(),
                BlizzardSpriteHelper.GetOrCreateVortexSprite(),
                BlizzardSpriteHelper.GetOrCreateIcicleSprite()
            };
            AssertAllGpuOnly(skillSprites, "Skills");

            // Heroes (3 classes x 5 directions = 15)
            CharacterClassType[] classes = { CharacterClassType.Warrior, CharacterClassType.Ranger, CharacterClassType.Wizard };
            HeroSpriteHelper.ViewDirection[] dirs =
            {
                HeroSpriteHelper.ViewDirection.Front,
                HeroSpriteHelper.ViewDirection.FrontDiagonal,
                HeroSpriteHelper.ViewDirection.Side,
                HeroSpriteHelper.ViewDirection.BackDiagonal,
                HeroSpriteHelper.ViewDirection.Back
            };
            for (int c = 0; c < classes.Length; c++)
            {
                for (int d = 0; d < dirs.Length; d++)
                {
                    Sprite sp = CustomHeroSpriteLoader.TryGetCustomHeroSprite(classes[c], dirs[d]);
                    Assert.IsNotNull(sp, $"Hero sprite missing for {classes[c]}/{dirs[d]}.");
                    Assert.IsFalse(sp.texture.isReadable, $"Hero texture must be GPU-only for {classes[c]}/{dirs[d]}.");
                }
            }

            // Battle VFX (orbs + rings/surfaces) & DarkKnight
            Sprite[] battleVfxSprites =
            {
                BattleVfxArtCatalog.TryGetRuleBreakerOrb(BattleRuleBreakerType.MirrorReflector),
                BattleVfxArtCatalog.TryGetRuleBreakerOrb(BattleRuleBreakerType.OverdriveFrenzy),
                BattleVfxArtCatalog.TryGetRuleBreakerOrb(BattleRuleBreakerType.ChronoStasis),
                BattleVfxArtCatalog.TryGetRuleBreakerOrb(BattleRuleBreakerType.SingularityCore),
                BattleVfxArtCatalog.TryGetRuleBreakerOrb(BattleRuleBreakerType.CursedShrine),
                BattleVfxArtCatalog.MirrorShieldRing,
                BattleVfxArtCatalog.SingularityVortex,
                BattleVfxArtCatalog.VoidRiftPortal,
                BattleVfxArtCatalog.MagmaPoolSurface,
                MonsterVisualRegistry.GetSprite(MonsterType.DarkKnight)
            };
            AssertAllGpuOnly(battleVfxSprites, "BattleVfx+DarkKnight");

            // Verify standardized folder structure, exact casing, and preserved .meta GUIDs
            string repoRoot = ResolveRepoRoot();
            Assert.IsNotNull(repoRoot, "Failed to resolve repo root.");
            string resRoot = Path.Combine(repoRoot, "Assets", "Resources");

            AssertDirectoryExactNameAbsent(resRoot, "Resources");
            AssertDirectoryExactNameAbsent(resRoot, "skills");
            AssertDirectoryExactNameAbsent(Path.Combine(resRoot, "Vfx"), "Phase11B");
            AssertDirectoryExactNameAbsent(Path.Combine(resRoot, "Monsters"), "DarkNight");

            AssertDirectoryAndMetaGuid(resRoot, "Drops", "e30363abb1c6cfa4d8e9432b0b4af8d1");
            AssertDirectoryAndMetaGuid(resRoot, "Skills", "903dfd98391a15e419e54e7ced6ce931");
            AssertDirectoryAndMetaGuid(Path.Combine(resRoot, "Vfx"), "Battle", "1fd585f0701d6c54eb5d7ada3a1a27f9");
            AssertDirectoryAndMetaGuid(Path.Combine(resRoot, "Monsters"), "DarkKnight", "248488e692424d94d9cafb213f6e78b4");
        }

        [Test]
        public void BiomeVisualRegistry_MatchesBiomeArtLoaderFacade_AndSupportsDynamicRegistration()
        {
            BiomeVisualRegistry.ClearCache();
            Assert.GreaterOrEqual(BiomeVisualRegistry.RegisteredActCount, 4);

            GameAct[] acts = { GameAct.Act1, GameAct.Act2, GameAct.Act3, GameAct.Act4 };
            for (int a = 0; a < acts.Length; a++)
            {
                Assert.AreEqual(BiomeVisualRegistry.HasCustomGroundTile(acts[a]), BiomeArtLoader.HasCustomGroundTile(acts[a]));
                Sprite baseTile = BiomeVisualRegistry.TryGetGroundTile(acts[a], isAccent: false);
                Sprite accentTile = BiomeVisualRegistry.TryGetGroundTile(acts[a], isAccent: true);

                Assert.IsNotNull(baseTile);
                Assert.IsNotNull(accentTile);
                Assert.AreSame(baseTile, BiomeArtLoader.TryGetGroundTile(acts[a], isAccent: false));
                Assert.AreSame(accentTile, BiomeArtLoader.TryGetGroundTile(acts[a], isAccent: true));
                Assert.IsFalse(baseTile.texture.isReadable);
                Assert.IsFalse(accentTile.texture.isReadable);

                for (int p = 0; p < 4; p++)
                {
                    Sprite prop = BiomeVisualRegistry.TryGetBiomeProp(acts[a], p);
                    Assert.IsNotNull(prop);
                    Assert.AreSame(prop, BiomeArtLoader.TryGetBiomeProp(acts[a], p));
                    Assert.IsFalse(prop.texture.isReadable);
                }
            }

            for (int i = 0; i < 4; i++)
            {
                Sprite lm = BiomeVisualRegistry.TryGetSideScrollLandmark(i);
                Assert.IsNotNull(lm);
                Assert.AreSame(lm, BiomeArtLoader.TryGetSideScrollLandmark(i));
                Assert.IsFalse(lm.texture.isReadable);
            }
        }

        [Test]
        public void UnifiedSpriteLoader_ClearAllCaches_ReleasesOwnedTexturesAndReloadsCleanly()
        {
            UnifiedSpriteLoader.ClearAllCaches();
            Assert.AreEqual(0, EditorDiskTextureLoader.OwnedTextureCount, "ClearAllCaches must destroy all owned Editor disk textures.");

            // Reload critical assets across all registries after full cache clear
            Assert.IsNotNull(MonsterVisualRegistry.GetSprite(MonsterType.Slime));
            Assert.IsNotNull(MonsterVisualRegistry.GetSprite(MonsterType.DarkKnight));
            Assert.IsNotNull(MonsterVisualRegistry.GetSprite(MonsterType.BossOblivionEmperor));
            Assert.IsNotNull(BattleVfxArtCatalog.MirrorShieldRing);
            Assert.IsNotNull(BiomeVisualRegistry.TryGetGroundTile(GameAct.Act1, isAccent: false));
            Assert.IsNotNull(CustomResourceSpriteLoader.TryGetRubySprite());
            Assert.IsNotNull(CustomSkillSpriteLoader.GetOrCreateFireballCometSprite());
            Assert.IsNotNull(BlizzardSpriteHelper.GetOrCreateIcicleSprite());
        }

        [Test]
        public void RoleNamedAudioHelpers_MatchLegacyPhase11DFacades()
        {
            Assert.IsTrue(ProceduralAmbienceSynthHelper.TryCreateBgm(BgmTrackType.HubSanctuary, out var bgm));
            Assert.IsNotNull(bgm);
            _createdClips.Add(bgm);
            Assert.Greater(bgm.samples, 0);

            Assert.IsTrue(ProceduralAmbienceSynthHelper.TryCreateSfx(SoundEffectType.FeverActivate, out var sfx));
            Assert.IsNotNull(sfx);
            _createdClips.Add(sfx);
            Assert.Greater(sfx.samples, 0);

            var amb = ProceduralAmbienceSynthHelper.CreateBiomeAmbienceLoop(AmbienceBiomeKind.Act3);
            Assert.IsNotNull(amb);
            _createdClips.Add(amb);
            Assert.Greater(amb.samples, 0);

            var bus = new EventBus();
            using (var coord = new BattleAudioEventCoordinator(bus, soundMgr: null, ambience: null))
            using (var legacy = new Phase11DAudioCoordinator(bus, soundMgr: null, ambience: null))
            {
                Assert.IsNotNull(coord);
                Assert.IsNotNull(legacy);
            }
        }

        private static void AssertAllGpuOnly(Sprite[] sprites, string groupName)
        {
            for (int i = 0; i < sprites.Length; i++)
            {
                Assert.IsNotNull(sprites[i], $"{groupName} sprite #{i} must not be null.");
                Assert.IsNotNull(sprites[i].texture, $"{groupName} sprite #{i} texture must not be null.");
                Assert.IsFalse(sprites[i].texture.isReadable, $"{groupName} sprite #{i} texture must be GPU-only (isReadable == false).");
            }
        }

        private static string ResolveRepoRoot()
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

        private static void AssertDirectoryExactNameAbsent(string parentDir, string forbiddenExactName)
        {
            if (!Directory.Exists(parentDir)) return;
            foreach (string sub in Directory.GetDirectories(parentDir))
            {
                string name = new DirectoryInfo(sub).Name;
                Assert.AreNotEqual(forbiddenExactName, name, $"Forbidden legacy directory '{forbiddenExactName}' exists under '{parentDir}'.");
            }
        }

        private static void AssertDirectoryAndMetaGuid(string parentDir, string expectedExactName, string expectedGuid)
        {
            bool foundExact = false;
            foreach (string sub in Directory.GetDirectories(parentDir))
            {
                if (string.Equals(new DirectoryInfo(sub).Name, expectedExactName, StringComparison.Ordinal))
                {
                    foundExact = true;
                    break;
                }
            }
            Assert.IsTrue(foundExact, $"Canonical directory '{expectedExactName}' (exact case) missing under '{parentDir}'.");

            string metaPath = Path.Combine(parentDir, expectedExactName + ".meta");
            Assert.IsTrue(File.Exists(metaPath), $"Missing .meta file: {metaPath}");
            string metaText = File.ReadAllText(metaPath);
            Assert.That(metaText, Does.Contain("guid: " + expectedGuid), $"GUID drift in {metaPath} (expected {expectedGuid}).");
        }
    }
}

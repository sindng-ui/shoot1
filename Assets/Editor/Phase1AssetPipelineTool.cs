#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.U2D;
using HappyShoot.Domain.Events;
using HappyShoot.View.Audio;
using HappyShoot.View.Utils;

namespace HappyShoot.Editor
{
    /// <summary>
    /// One-click & CLI headless asset pipeline for HappyShoot Phase 1:
    /// 1) Normalizes SFX (ADPCM) & BGM (Vorbis Streaming) audio imports
    /// 2) Creates/updates HappyShootMixer.mixer (Master/BGM/SFX/UI + exposed dB params + Normal/Paused snapshots)
    /// 3) Builds AudioPackCatalog.asset (ScriptableObject)
    /// 4) Normalizes 2D sprite TextureImporters (exact PPU, Pivot, BC7/ASTC 6x6 compression)
    /// 5) Builds & packs 4 domain SpriteAtlas v2 assets (Characters, Monsters, SkillsVfx, WorldDrops)
    /// 6) Builds ArtPackCatalog.asset (ScriptableObject)
    /// CLI: -batchmode -nographics -quit -executeMethod HappyShoot.Editor.Phase1AssetPipelineTool.BuildAll
    /// </summary>
    public static class Phase1AssetPipelineTool
    {
        private const string MixerPath = "Assets/Resources/Audio/HappyShootMixer.mixer";
        private const string AudioCatalogPath = "Assets/Resources/Audio/AudioPackCatalog.asset";
        private const string ArtCatalogPath = "Assets/Resources/Art/ArtPackCatalog.asset";
        private const string AtlasFolder = "Assets/Resources/Art/Atlases";

        [MenuItem("HappyShoot/Assets/Build Phase 1 Audio & Art Packs", priority = 40)]
        public static void BuildAll()
        {
            Debug.Log("[Phase1AssetPipeline] === Starting Phase 1 Asset Bake ===");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            NormalizeAudioImporters();
            var mixer = CreateOrUpdateAudioMixer();
            BuildAudioCatalog(mixer);

            NormalizeSpriteImporters();
            var atlases = BuildSpriteAtlases();
            BuildArtCatalog(atlases);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log("[Phase1AssetPipeline] === Phase 1 Asset Bake COMPLETED SUCCESSFULLY ===");
        }

        private static void NormalizeAudioImporters()
        {
            ConfigureAudioFolder("Assets/Resources/Audio/SFX", AudioClipLoadType.DecompressOnLoad, AudioCompressionFormat.ADPCM, forceMono: true, quality: 0.7f);
            ConfigureAudioFolder("Assets/Resources/Audio/BGM", AudioClipLoadType.Streaming, AudioCompressionFormat.Vorbis, forceMono: false, quality: 0.65f);
        }

        private static void ConfigureAudioFolder(string folder, AudioClipLoadType loadType, AudioCompressionFormat format, bool forceMono, float quality)
        {
            if (!AssetDatabase.IsValidFolder(folder)) return;
            string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { folder });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as AudioImporter;
                if (importer == null) continue;

                var settings = importer.defaultSampleSettings;
                bool dirty = importer.forceToMono != forceMono
                    || settings.loadType != loadType
                    || settings.compressionFormat != format;

                if (dirty)
                {
                    importer.forceToMono = forceMono;
                    settings.loadType = loadType;
                    settings.compressionFormat = format;
                    settings.quality = quality;
                    importer.defaultSampleSettings = settings;
                    importer.SaveAndReimport();
                }
            }
            Debug.Log($"[Phase1AssetPipeline] Configured {guids.Length} audio clips in {folder}.");
        }

        private static AudioMixer CreateOrUpdateAudioMixer()
        {
            EnsureFolder("Assets/Resources/Audio");

            if (File.Exists(MixerPath))
            {
                AssetDatabase.DeleteAsset(MixerPath);
            }

            var editorAsm = typeof(UnityEditor.Editor).Assembly;
            var ctrlType = editorAsm.GetType("UnityEditor.Audio.AudioMixerController");
            if (ctrlType == null)
            {
                Debug.LogWarning("[Phase1AssetPipeline] AudioMixerController type not found; skipping mixer creation.");
                return null;
            }

            var createMethod = ctrlType.GetMethod("CreateMixerControllerAtPath", BindingFlags.Public | BindingFlags.Static);
            var controller = createMethod?.Invoke(null, new object[] { MixerPath }) as AudioMixer;
            if (controller == null)
            {
                Debug.LogError("[Phase1AssetPipeline] Failed to create AudioMixerController at " + MixerPath);
                return null;
            }

            var masterProp = ctrlType.GetProperty("masterGroup", BindingFlags.Public | BindingFlags.Instance);
            var masterGroup = masterProp?.GetValue(controller);

            var createGroupMethod = ctrlType.GetMethod("CreateNewGroup", BindingFlags.Public | BindingFlags.Instance);
            var addChildMethod = ctrlType.GetMethod("AddChildToParent", BindingFlags.Public | BindingFlags.Instance);

            object bgmGroup = CreateChildGroup(controller, createGroupMethod, addChildMethod, masterGroup, "BGM");
            object sfxGroup = CreateChildGroup(controller, createGroupMethod, addChildMethod, masterGroup, "SFX");
            object uiGroup = CreateChildGroup(controller, createGroupMethod, addChildMethod, masterGroup, "UI");

            ExposeGroupVolume(controller, ctrlType, masterGroup, "MasterVolumeDb");
            ExposeGroupVolume(controller, ctrlType, bgmGroup, "BgmVolumeDb");
            ExposeGroupVolume(controller, ctrlType, sfxGroup, "SfxVolumeDb");
            ExposeGroupVolume(controller, ctrlType, uiGroup, "UiVolumeDb");

            // Rename default snapshot to Normal and clone Paused snapshot (-10 dB on BGM)
            var snapshotsProp = ctrlType.GetProperty("snapshots", BindingFlags.Public | BindingFlags.Instance);
            var snapshots = snapshotsProp?.GetValue(controller) as Array;
            object normalSnap = (snapshots != null && snapshots.Length > 0) ? snapshots.GetValue(0) : null;
            if (normalSnap is UnityEngine.Object normalObj)
            {
                normalObj.name = "Normal";
                EditorUtility.SetDirty(normalObj);
            }

            var cloneSnapMethod = ctrlType.GetMethod("CloneNewSnapshotFromTarget", BindingFlags.Public | BindingFlags.Instance);
            if (cloneSnapMethod != null && normalSnap != null)
            {
                var parms = cloneSnapMethod.GetParameters();
                if (parms.Length == 1)
                {
                    cloneSnapMethod.Invoke(controller, new object[] { false });
                }
                else
                {
                    cloneSnapMethod.Invoke(controller, null);
                }

                snapshots = snapshotsProp?.GetValue(controller) as Array;
                if (snapshots != null && snapshots.Length >= 2)
                {
                    var pausedSnap = snapshots.GetValue(snapshots.Length - 1);
                    if (pausedSnap is UnityEngine.Object pausedObj)
                    {
                        pausedObj.name = "Paused";
                        TrySetSnapshotGroupVolume(pausedSnap, bgmGroup, -10.0f);
                        EditorUtility.SetDirty(pausedObj);
                    }
                }
            }

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();

            var reloaded = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            if (reloaded != null)
            {
                var groups = reloaded.FindMatchingGroups(string.Empty);
                bool hasParam = reloaded.GetFloat("BgmVolumeDb", out float val);
                Debug.Log($"[Phase1AssetPipeline] Built AudioMixer '{MixerPath}': Groups={groups?.Length ?? 0}, BgmVolumeDbExposed={hasParam} ({val:F1} dB)");
            }
            return reloaded;
        }

        private static object CreateChildGroup(object controller, MethodInfo createGroupMethod, MethodInfo addChildMethod, object parentGroup, string name)
        {
            if (createGroupMethod == null || addChildMethod == null || parentGroup == null) return null;
            object group = createGroupMethod.Invoke(controller, new object[] { name, false });
            if (group != null)
            {
                addChildMethod.Invoke(controller, new object[] { group, parentGroup });
            }
            return group;
        }

        private static void ExposeGroupVolume(object controller, Type ctrlType, object group, string exposedName)
        {
            if (group == null) return;
            var groupType = group.GetType();
            var getGuidMethod = groupType.GetMethod("GetGUIDForVolume", BindingFlags.Public | BindingFlags.Instance);
            if (getGuidMethod == null) return;

            var guid = getGuidMethod.Invoke(group, null);
            var addExposedMethod = ctrlType.GetMethod("AddExposedParameter", BindingFlags.Public | BindingFlags.Instance);
            bool addedViaMethod = false;

            if (addExposedMethod != null)
            {
                var paramType = addExposedMethod.GetParameters()[0].ParameterType;
                var editorAsm = typeof(UnityEditor.Editor).Assembly;
                var groupPathType = editorAsm.GetType("UnityEditor.Audio.AudioGroupParameterPath");
                object pathObj = null;

                if (groupPathType != null)
                {
                    foreach (var ctor in groupPathType.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
                    {
                        var cps = ctor.GetParameters();
                        if (cps.Length == 2 && cps[0].ParameterType.IsInstanceOfType(group) && cps[1].ParameterType.IsInstanceOfType(guid))
                        {
                            pathObj = ctor.Invoke(new[] { group, guid });
                            break;
                        }
                    }
                }

                if (pathObj != null && paramType.IsInstanceOfType(pathObj))
                {
                    addExposedMethod.Invoke(controller, new[] { pathObj });
                    addedViaMethod = true;
                }
            }

            var exposedProp = ctrlType.GetProperty("exposedParameters", BindingFlags.Public | BindingFlags.Instance);
            if (exposedProp == null) return;

            var existing = exposedProp.GetValue(controller) as Array;
            var elemType = exposedProp.PropertyType.GetElementType();

            if (addedViaMethod && existing != null && existing.Length > 0)
            {
                int lastIdx = existing.Length - 1;
                object boxed = existing.GetValue(lastIdx);
                var nameField = elemType.GetField("name", BindingFlags.Public | BindingFlags.Instance);
                if (nameField != null)
                {
                    nameField.SetValue(boxed, exposedName);
                    existing.SetValue(boxed, lastIdx);
                    exposedProp.SetValue(controller, existing);
                }
                return;
            }

            // Direct fallback: append ExposedAudioParameter struct { guid, name } to exposedParameters array
            if (elemType != null)
            {
                int oldLen = existing != null ? existing.Length : 0;
                var nextArr = Array.CreateInstance(elemType, oldLen + 1);
                if (existing != null && oldLen > 0) Array.Copy(existing, nextArr, oldLen);

                object entry = Activator.CreateInstance(elemType);
                var guidField = elemType.GetField("guid", BindingFlags.Public | BindingFlags.Instance);
                var nameField = elemType.GetField("name", BindingFlags.Public | BindingFlags.Instance);
                if (guidField != null) guidField.SetValue(entry, guid);
                if (nameField != null) nameField.SetValue(entry, exposedName);
                nextArr.SetValue(entry, oldLen);
                exposedProp.SetValue(controller, nextArr);
            }
        }

        private static void TrySetSnapshotGroupVolume(object snapshot, object group, float db)
        {
            if (snapshot == null || group == null) return;
            var getGuid = group.GetType().GetMethod("GetGUIDForVolume", BindingFlags.Public | BindingFlags.Instance);
            var setVal = snapshot.GetType().GetMethod("SetValue", BindingFlags.Public | BindingFlags.Instance);
            if (getGuid != null && setVal != null)
            {
                var guid = getGuid.Invoke(group, null);
                setVal.Invoke(snapshot, new object[] { guid, db });
            }
        }

        private static void BuildAudioCatalog(AudioMixer mixer)
        {
            EnsureFolder("Assets/Resources/Audio");
            var catalog = AssetDatabase.LoadAssetAtPath<AudioPackCatalogAsset>(AudioCatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<AudioPackCatalogAsset>();
                AssetDatabase.CreateAsset(catalog, AudioCatalogPath);
            }

            catalog.MasterMixer = mixer;
            if (mixer != null)
            {
                catalog.BgmGroup = FindGroup(mixer, "BGM");
                catalog.SfxGroup = FindGroup(mixer, "SFX");
                catalog.UiGroup = FindGroup(mixer, "UI");
                catalog.NormalSnapshot = mixer.FindSnapshot("Normal");
                catalog.PausedSnapshot = mixer.FindSnapshot("Paused");
            }

            var sfxList = new List<AudioPackCatalogAsset.SfxEntry>();
            foreach (SoundEffectType type in Enum.GetValues(typeof(SoundEffectType)))
            {
                string clipPath = $"Assets/Resources/Audio/SFX/sfx_{type.ToString().ToLowerInvariant()}.wav";
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(clipPath);
                bool isUi = type == SoundEffectType.UiClick || type == SoundEffectType.LevelUp
                    || type == SoundEffectType.WeaponEvolve || type == SoundEffectType.ChestOpen
                    || type == SoundEffectType.Victory || type == SoundEffectType.GameOver;

                sfxList.Add(new AudioPackCatalogAsset.SfxEntry
                {
                    Type = type,
                    Clip = clip,
                    Variations = Array.Empty<AudioClip>(),
                    BaseVolume = 1.0f,
                    PitchMin = 0.94f,
                    PitchMax = 1.06f,
                    IsUi = isUi
                });
            }
            catalog.SfxEntries = sfxList.ToArray();

            var bgmMappings = new (BgmTrackType track, string file, float vol)[]
            {
                (BgmTrackType.TitleMenu, "bgm_title", 0.90f),
                (BgmTrackType.Act1Battle, "bgm_act1_battle", 0.95f),
                (BgmTrackType.BossBattle, "bgm_boss_battle", 1.00f),
                (BgmTrackType.Act2Bastion, "bgm_act2_bastion", 0.98f),
                (BgmTrackType.Act2Escape, "bgm_act2_escape", 1.00f),
                (BgmTrackType.SideScrollRush, "bgm_sidescroll_rush", 0.98f),
                (BgmTrackType.Victory, "bgm_title", 0.70f),
                (BgmTrackType.GameOver, "bgm_title", 0.65f)
            };

            var bgmList = new List<AudioPackCatalogAsset.BgmEntry>();
            foreach (var (track, file, vol) in bgmMappings)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Resources/Audio/BGM/{file}.wav");
                bgmList.Add(new AudioPackCatalogAsset.BgmEntry { TrackType = track, Clip = clip, BaseVolume = vol });
            }
            catalog.BgmEntries = bgmList.ToArray();

            EditorUtility.SetDirty(catalog);
            Debug.Log($"[Phase1AssetPipeline] Built AudioPackCatalog with {sfxList.Count} SFX and {bgmList.Count} BGM entries.");
        }

        private static AudioMixerGroup FindGroup(AudioMixer mixer, string name)
        {
            var groups = mixer.FindMatchingGroups(name);
            return (groups != null && groups.Length > 0) ? groups[0] : null;
        }

        private static void NormalizeSpriteImporters()
        {
            // 1. DefaultFantasy 23 new art pack sprites
            ConfigureSpritesInFolder("Assets/Art/Packs/DefaultFantasy/Monsters", 256f, new Vector2(0.5f, 0.20f), FilterMode.Bilinear, 512);
            ConfigureSpritesInFolder("Assets/Art/Packs/DefaultFantasy/Vfx", 128f, new Vector2(0.5f, 0.50f), FilterMode.Bilinear, 256);

            // Specific World objects & 24m seamless tiles (256 / 24 = 10.666667 PPU!)
            ConfigureSingleSprite("Assets/Art/Packs/DefaultFantasy/World/tile_stone_classic.png", 256f / 24f, new Vector2(0.5f, 0.5f), FilterMode.Point, 256);
            ConfigureSingleSprite("Assets/Art/Packs/DefaultFantasy/World/tile_stone_cracked.png", 256f / 24f, new Vector2(0.5f, 0.5f), FilterMode.Point, 256);
            ConfigureSingleSprite("Assets/Art/Packs/DefaultFantasy/World/tile_stone_runic.png", 256f / 24f, new Vector2(0.5f, 0.5f), FilterMode.Point, 256);
            ConfigureSingleSprite("Assets/Art/Packs/DefaultFantasy/World/tile_stone_moss.png", 256f / 24f, new Vector2(0.5f, 0.5f), FilterMode.Point, 256);
            ConfigureSingleSprite("Assets/Art/Packs/DefaultFantasy/World/arcane_core_crystal.png", 128f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear, 256);
            ConfigureSingleSprite("Assets/Art/Packs/DefaultFantasy/World/arcane_core_aura_ring.png", 23.27f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear, 256);
            ConfigureSingleSprite("Assets/Art/Packs/DefaultFantasy/World/carriage_chassis.png", 128f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear, 256);
            ConfigureSingleSprite("Assets/Art/Packs/DefaultFantasy/World/carriage_wheel.png", 320f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear, 256);
            ConfigureSingleSprite("Assets/Art/Packs/DefaultFantasy/Vfx/telegraph_cone.png", 110f, new Vector2(12f / 128f, 0.5f), FilterMode.Bilinear, 256);
            ConfigureSingleSprite("Assets/Art/Packs/DefaultFantasy/Monsters/pursuit_gargoyle.png", 256f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear, 512);

            // 2. Existing Resources Heroes (exact PPU & Pivot matching CustomHeroSpriteLoader)
            ConfigureSpritesInFolder("Assets/Resources/Characters/Warrior", 420f, new Vector2(0.5f, 0.30f), FilterMode.Point, 512);
            ConfigureSpritesInFolder("Assets/Resources/Characters/Ranger", 320f, new Vector2(0.5f, 0.30f), FilterMode.Point, 512);
            ConfigureSpritesInFolder("Assets/Resources/Characters/Wizard", 360f, new Vector2(0.5f, 0.30f), FilterMode.Point, 512);

            // 3. Existing Resources Monsters (exact PPU & Pivot matching CustomMonsterSpriteLoader)
            ConfigureSingleSprite("Assets/Resources/Monsters/Slime/slime.png", 1400f, new Vector2(0.5f, 0.20f), FilterMode.Bilinear, 1024);
            ConfigureSingleSprite("Assets/Resources/Monsters/VampireBat/vampirebat.png", 650f, new Vector2(0.5f, 0.50f), FilterMode.Bilinear, 1024);
            ConfigureSingleSprite("Assets/Resources/Monsters/Skeleton/skeleton.png", 750f, new Vector2(0.5f, 0.15f), FilterMode.Bilinear, 1024);
            ConfigureSingleSprite("Assets/Resources/Monsters/FireImp/fireimp.png", 650f, new Vector2(0.5f, 0.20f), FilterMode.Bilinear, 1024);
            ConfigureSingleSprite("Assets/Resources/Monsters/ToxicSpider/toxicspider.png", 650f, new Vector2(0.5f, 0.20f), FilterMode.Bilinear, 1024);
            ConfigureSingleSprite("Assets/Resources/Monsters/DarkNight/darknight.png", 600f, new Vector2(0.5f, 0.22f), FilterMode.Bilinear, 1024);
            ConfigureSingleSprite("Assets/Resources/Monsters/AncientRockGolem/ancientrockgolem.png", 650f, new Vector2(0.5f, 0.12f), FilterMode.Bilinear, 1024);
            ConfigureSingleSprite("Assets/Resources/Monsters/Boss1/boss1.png", 550f, new Vector2(0.5f, 0.15f), FilterMode.Bilinear, 1024);
            ConfigureSingleSprite("Assets/Resources/Monsters/Boss2/boss2.png", 550f, new Vector2(0.5f, 0.15f), FilterMode.Bilinear, 1024);
            ConfigureSingleSprite("Assets/Resources/Monsters/LichKing/lichking.png", 650f, new Vector2(0.5f, 0.15f), FilterMode.Bilinear, 1024);

            // 4. Existing Resources Drops & Skills (exact PPU & Pivot matching CustomResourceSpriteLoader & CustomSkillSpriteLoader)
            ConfigureSingleSprite("Assets/Resources/Resources/Ruby/ruby.png", 500f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear, 512);
            ConfigureSingleSprite("Assets/Resources/Resources/Emerald/emerald.png", 500f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear, 512);
            ConfigureSingleSprite("Assets/Resources/Resources/Amethyst/amethyst.png", 500f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear, 512);
            ConfigureSingleSprite("Assets/Resources/Resources/Exp1/exp1.png", 650f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear, 512);
            ConfigureSingleSprite("Assets/Resources/Resources/Exp2/exp2.png", 617.5f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear, 512);
            ConfigureSingleSprite("Assets/Resources/Resources/goldcoin/goldcoin.png", 500f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear, 512);
            ConfigureSingleSprite("Assets/Resources/Resources/Portal/portal.png", 500f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear, 1024);
            ConfigureSingleSprite("Assets/Resources/Resources/Portal/portal_frame.png", 500f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear, 1024);
            ConfigureSingleSprite("Assets/Resources/Resources/Portal/portal_core.png", 500f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear, 1024);
            ConfigureSingleSprite("Assets/Resources/Resources/VacuumOrb/vacuum_orb.png", 580f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear, 512);

            ConfigureSingleSprite("Assets/Resources/skills/FireBall/fireball_comet_ready.png", 350f, new Vector2(0.7556f, 0.5f), FilterMode.Bilinear, 1024);
            ConfigureSingleSprite("Assets/Resources/skills/FireBall/fireball_explosion_ready.png", 350f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear, 1024);
            ConfigureSingleSprite("Assets/Resources/skills/FireBall/icon_fireball_ready.png", 100f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear, 512);
            ConfigureSingleSprite("Assets/Resources/skills/FrostNova/frost_ring_ready.png", 1024f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear, 1024);
            ConfigureSingleSprite("Assets/Resources/skills/FrostNova/ice_shard_ready.png", 1024f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear, 512);
            ConfigureSingleSprite("Assets/Resources/skills/FrostNova/icon_frost_nova_ready.png", 100f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear, 512);
            ConfigureSingleSprite("Assets/Resources/skills/ChainLightning/chainlightning_ready.png", 1584f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear, 1024);
            ConfigureSingleSprite("Assets/Resources/skills/ChainLightning/lightning_spark_ready.png", 1000f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear, 512);
            ConfigureSingleSprite("Assets/Resources/skills/ChainLightning/icon_chain_lightning_ready.png", 100f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear, 512);
            ConfigureSingleSprite("Assets/Resources/skills/Blizzard/blizzard_icicle_ready.png", 550f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear, 512);
            ConfigureSingleSprite("Assets/Resources/skills/Blizzard/blizzard_rune_circle_ready.png", 1024f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear, 1024);
            ConfigureSingleSprite("Assets/Resources/skills/Blizzard/blizzard_vortex_ready.png", 1024f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear, 1024);
            ConfigureSingleSprite("Assets/Resources/skills/Blizzard/icon_blizzard_ready.png", 100f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear, 512);
        }

        private static void ConfigureSpritesInFolder(string folder, float ppu, Vector2 pivot, FilterMode filterMode, int maxSize)
        {
            if (!AssetDatabase.IsValidFolder(folder)) return;
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder }))
            {
                ConfigureSingleSprite(AssetDatabase.GUIDToAssetPath(guid), ppu, pivot, filterMode, maxSize);
            }
        }

        private static void ConfigureSingleSprite(string assetPath, float ppu, Vector2 pivot, FilterMode filterMode, int maxSize)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = ppu;
            importer.mipmapEnabled = false;
            importer.filterMode = filterMode;
            importer.maxTextureSize = maxSize;
            importer.textureCompression = TextureImporterCompression.Compressed;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);

            var androidPlatform = new TextureImporterPlatformSettings
            {
                name = "Android",
                overridden = true,
                maxTextureSize = maxSize,
                format = TextureImporterFormat.ASTC_6x6
            };
            importer.SetPlatformTextureSettings(androidPlatform);

            var standalonePlatform = new TextureImporterPlatformSettings
            {
                name = "Standalone",
                overridden = true,
                maxTextureSize = maxSize,
                format = TextureImporterFormat.BC7
            };
            importer.SetPlatformTextureSettings(standalonePlatform);

            importer.SaveAndReimport();
        }

        private static Dictionary<string, SpriteAtlas> BuildSpriteAtlases()
        {
            EnsureFolder(AtlasFolder);
            var results = new Dictionary<string, SpriteAtlas>();

            results["Characters"] = CreateAtlas("Atlas_Characters", new[] { "Assets/Resources/Characters" }, FilterMode.Point);
            results["Monsters"] = CreateAtlas("Atlas_Monsters", new[] { "Assets/Resources/Monsters", "Assets/Art/Packs/DefaultFantasy/Monsters" }, FilterMode.Bilinear);
            results["SkillsVfx"] = CreateAtlas("Atlas_SkillsVfx", new[] { "Assets/Resources/skills", "Assets/Art/Packs/DefaultFantasy/Vfx" }, FilterMode.Bilinear);
            results["WorldDrops"] = CreateAtlas("Atlas_WorldDrops", new[] { "Assets/Resources/Resources", "Assets/Art/Packs/DefaultFantasy/World" }, FilterMode.Bilinear);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            SpriteAtlasUtility.PackAllAtlases(EditorUserBuildSettings.activeBuildTarget);
            Debug.Log("[Phase1AssetPipeline] Packed 4 domain SpriteAtlases (v2).");
            return results;
        }

        private static SpriteAtlas CreateAtlas(string atlasName, string[] folders, FilterMode filterMode)
        {
            string path = $"{AtlasFolder}/{atlasName}.spriteatlasv2";
            var atlasAsset = new SpriteAtlasAsset();

            var packables = new List<UnityEngine.Object>();
            foreach (string folder in folders)
            {
                if (!AssetDatabase.IsValidFolder(folder)) continue;
                var folderObj = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(folder);
                if (folderObj != null) packables.Add(folderObj);
            }
            if (packables.Count > 0)
            {
                atlasAsset.Add(packables.ToArray());
            }

            SpriteAtlasAsset.Save(atlasAsset, path);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);

            var importer = AssetImporter.GetAtPath(path) as SpriteAtlasImporter;
            if (importer != null)
            {
                importer.includeInBuild = true;
                importer.packingSettings = new SpriteAtlasPackingSettings
                {
                    enableRotation = false,
                    enableTightPacking = false,
                    padding = 4
                };
                importer.textureSettings = new SpriteAtlasTextureSettings
                {
                    readable = false,
                    generateMipMaps = false,
                    sRGB = true,
                    filterMode = filterMode
                };
                importer.SetPlatformSettings(new TextureImporterPlatformSettings
                {
                    name = "DefaultTexturePlatform",
                    maxTextureSize = 2048,
                    textureCompression = TextureImporterCompression.Compressed
                });
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<SpriteAtlas>(path);
        }

        private static void BuildArtCatalog(Dictionary<string, SpriteAtlas> atlases)
        {
            EnsureFolder("Assets/Resources/Art");
            var catalog = AssetDatabase.LoadAssetAtPath<ArtPackCatalogAsset>(ArtCatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<ArtPackCatalogAsset>();
                AssetDatabase.CreateAsset(catalog, ArtCatalogPath);
            }

            catalog.CharactersAtlas = atlases.TryGetValue("Characters", out var c) ? c : null;
            catalog.MonstersAtlas = atlases.TryGetValue("Monsters", out var m) ? m : null;
            catalog.SkillsVfxAtlas = atlases.TryGetValue("SkillsVfx", out var s) ? s : null;
            catalog.WorldDropsAtlas = atlases.TryGetValue("WorldDrops", out var w) ? w : null;

            catalog.HeroSprites = CollectSpritesFromFolders(new[] { "Assets/Resources/Characters" });
            catalog.MonsterSprites = CollectSpritesFromFolders(new[] { "Assets/Resources/Monsters", "Assets/Art/Packs/DefaultFantasy/Monsters" });
            catalog.ResourceSprites = CollectSpritesFromFolders(new[] { "Assets/Resources/Resources" });
            catalog.SkillSprites = CollectSpritesFromFolders(new[] { "Assets/Resources/skills" });
            catalog.WorldSprites = CollectSpritesFromFolders(new[] { "Assets/Art/Packs/DefaultFantasy/World" });
            catalog.VfxSprites = CollectSpritesFromFolders(new[] { "Assets/Art/Packs/DefaultFantasy/Vfx" });

            EditorUtility.SetDirty(catalog);
            Debug.Log($"[Phase1AssetPipeline] Built ArtPackCatalog: Heroes={catalog.HeroSprites.Length}, Monsters={catalog.MonsterSprites.Length}, Resources={catalog.ResourceSprites.Length}, Skills={catalog.SkillSprites.Length}, World={catalog.WorldSprites.Length}, Vfx={catalog.VfxSprites.Length}");
        }

        private static ArtPackCatalogAsset.SpriteEntry[] CollectSpritesFromFolders(string[] folders)
        {
            var list = new List<ArtPackCatalogAsset.SpriteEntry>();
            foreach (string folder in folders)
            {
                if (!AssetDatabase.IsValidFolder(folder)) continue;
                foreach (string guid in AssetDatabase.FindAssets("t:Sprite", new[] { folder }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    var sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                    if (sp == null) continue;
                    string key = Path.GetFileNameWithoutExtension(path);
                    list.Add(new ArtPackCatalogAsset.SpriteEntry { Key = key, Sprite = sp });
                }
            }
            return list.ToArray();
        }

        private static void EnsureFolder(string assetPath)
        {
            string[] parts = assetPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }
    }
}
#endif

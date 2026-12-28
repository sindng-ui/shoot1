#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using HappyShoot.Domain.Events;
using HappyShoot.View.Audio;

namespace HappyShoot.Editor
{
    /// <summary>
    /// Audio importer normalization, HappyShootMixer.mixer creation, and AudioPackCatalog.asset builder
    /// invoked by Phase1AssetPipelineTool.
    /// </summary>
    public static class Phase1AudioPipelineBuilder
    {
        private const string MixerPath = "Assets/Resources/Audio/HappyShootMixer.mixer";
        private const string AudioCatalogPath = "Assets/Resources/Audio/AudioPackCatalog.asset";

        public static void NormalizeAudioImporters()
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

        public static AudioMixer CreateOrUpdateAudioMixer(Action<string> ensureFolder)
        {
            ensureFolder?.Invoke("Assets/Resources/Audio");

            if (File.Exists(MixerPath)) AssetDatabase.DeleteAsset(MixerPath);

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

            var masterGroup = ctrlType.GetProperty("masterGroup", BindingFlags.Public | BindingFlags.Instance)?.GetValue(controller);
            var createGroupMethod = ctrlType.GetMethod("CreateNewGroup", BindingFlags.Public | BindingFlags.Instance);
            var addChildMethod = ctrlType.GetMethod("AddChildToParent", BindingFlags.Public | BindingFlags.Instance);

            object bgmGroup = CreateChildGroup(controller, createGroupMethod, addChildMethod, masterGroup, "BGM");
            object sfxGroup = CreateChildGroup(controller, createGroupMethod, addChildMethod, masterGroup, "SFX");
            object uiGroup = CreateChildGroup(controller, createGroupMethod, addChildMethod, masterGroup, "UI");

            ExposeGroupVolume(controller, ctrlType, masterGroup, "MasterVolumeDb");
            ExposeGroupVolume(controller, ctrlType, bgmGroup, "BgmVolumeDb");
            ExposeGroupVolume(controller, ctrlType, sfxGroup, "SfxVolumeDb");
            ExposeGroupVolume(controller, ctrlType, uiGroup, "UiVolumeDb");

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
                cloneSnapMethod.Invoke(controller, parms.Length == 1 ? new object[] { false } : null);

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
                bool hasMaster = reloaded.GetFloat("MasterVolumeDb", out float masterVal);
                bool hasBgm = reloaded.GetFloat("BgmVolumeDb", out float bgmVal);
                bool hasSfx = reloaded.GetFloat("SfxVolumeDb", out float sfxVal);
                bool hasUi = reloaded.GetFloat("UiVolumeDb", out float uiVal);
                Debug.Log($"[Phase1AssetPipeline] Built AudioMixer '{MixerPath}': Groups={groups?.Length ?? 0}, Master={hasMaster}({masterVal:F1}dB), BGM={hasBgm}({bgmVal:F1}dB), SFX={hasSfx}({sfxVal:F1}dB), UI={hasUi}({uiVal:F1}dB)");
            }
            return reloaded;
        }

        private static object CreateChildGroup(object controller, MethodInfo createGroupMethod, MethodInfo addChildMethod, object parentGroup, string name)
        {
            if (createGroupMethod == null || addChildMethod == null || parentGroup == null) return null;
            object group = createGroupMethod.Invoke(controller, new object[] { name, false });
            if (group != null) addChildMethod.Invoke(controller, new object[] { group, parentGroup });
            return group;
        }

        private static void ExposeGroupVolume(object controller, Type ctrlType, object group, string exposedName)
        {
            if (group == null) return;
            var getGuidMethod = group.GetType().GetMethod("GetGUIDForVolume", BindingFlags.Public | BindingFlags.Instance);
            if (getGuidMethod == null) return;

            var guid = getGuidMethod.Invoke(group, null);
            var exposedProp = ctrlType.GetProperty("exposedParameters", BindingFlags.Public | BindingFlags.Instance);
            if (exposedProp == null) return;

            var elemType = exposedProp.PropertyType.GetElementType();
            var guidField = elemType?.GetField("guid", BindingFlags.Public | BindingFlags.Instance);
            var nameField = elemType?.GetField("name", BindingFlags.Public | BindingFlags.Instance);

            var existing = exposedProp.GetValue(controller) as Array;
            if (TryRenameExposedParameterByGuid(controller, exposedProp, existing, guidField, nameField, guid, exposedName))
            {
                return;
            }

            var addExposedMethod = ctrlType.GetMethod("AddExposedParameter", BindingFlags.Public | BindingFlags.Instance);
            bool addedViaMethod = false;

            if (addExposedMethod != null)
            {
                var paramType = addExposedMethod.GetParameters()[0].ParameterType;
                var groupPathType = typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.Audio.AudioGroupParameterPath");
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

            existing = exposedProp.GetValue(controller) as Array;
            if (addedViaMethod && TryRenameExposedParameterByGuid(controller, exposedProp, existing, guidField, nameField, guid, exposedName))
            {
                return;
            }

            if (elemType != null)
            {
                int oldLen = existing != null ? existing.Length : 0;
                var nextArr = Array.CreateInstance(elemType, oldLen + 1);
                if (existing != null && oldLen > 0) Array.Copy(existing, nextArr, oldLen);

                object entry = Activator.CreateInstance(elemType);
                guidField?.SetValue(entry, guid);
                nameField?.SetValue(entry, exposedName);
                nextArr.SetValue(entry, oldLen);
                exposedProp.SetValue(controller, nextArr);
            }
        }

        private static bool TryRenameExposedParameterByGuid(
            object controller,
            PropertyInfo exposedProp,
            Array existing,
            FieldInfo guidField,
            FieldInfo nameField,
            object targetGuid,
            string exposedName)
        {
            if (existing == null || guidField == null || nameField == null || targetGuid == null) return false;

            for (int i = 0; i < existing.Length; i++)
            {
                object boxed = existing.GetValue(i);
                object entryGuid = guidField.GetValue(boxed);
                if (Equals(entryGuid, targetGuid))
                {
                    nameField.SetValue(boxed, exposedName);
                    existing.SetValue(boxed, i);
                    exposedProp.SetValue(controller, existing);
                    return true;
                }
            }

            return false;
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

        public static void BuildAudioCatalog(AudioMixer mixer, Action<string> ensureFolder)
        {
            ensureFolder?.Invoke("Assets/Resources/Audio");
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
    }
}
#endif

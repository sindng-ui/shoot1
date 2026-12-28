using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Audio;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Settings;
using HappyShoot.View.Audio;
using HappyShoot.View.CharacterMotion;

namespace HappyShoot.View.Tests
{
    [TestFixture]
    public class RuntimeConsoleFixGuardTests
    {
        private readonly List<GameObject> _createdObjects = new List<GameObject>();
        private bool _origMuted;
        private float _origBgmVolume;
        private float _origSfxVolume;

        [SetUp]
        public void SetUp()
        {
            _origMuted = GameSettings.IsMuted;
            _origBgmVolume = GameSettings.BgmVolume;
            _origSfxVolume = GameSettings.SfxVolume;
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = _createdObjects.Count - 1; i >= 0; i--)
            {
                if (_createdObjects[i] != null) UnityEngine.Object.DestroyImmediate(_createdObjects[i]);
            }
            _createdObjects.Clear();

            GameSettings.SetMuted(_origMuted);
            GameSettings.SetBgmVolume(_origBgmVolume);
            GameSettings.SetSfxVolume(_origSfxVolume);
        }

        private GameObject Track(GameObject go)
        {
            if (go != null) _createdObjects.Add(go);
            return go;
        }

        [Test]
        public void HappyShootMixer_ExposesAll4BusParameters_MappedToMatchingGroupVolumeGuids()
        {
            var captured = new List<string>();
            Application.LogCallback handler = (condition, stackTrace, type) =>
            {
                if (type == LogType.Warning || type == LogType.Error || type == LogType.Assert || type == LogType.Exception)
                {
                    captured.Add($"[{type}] {condition}");
                }
            };

            Application.logMessageReceived += handler;
            try
            {
                var mixer = Resources.Load<AudioMixer>("Audio/HappyShootMixer");
                Assert.IsNotNull(mixer, "Resources/Audio/HappyShootMixer.mixer must load cleanly.");

                var resolver = new SoundClipCatalogResolver();
                try
                {
                    resolver.LoadCatalogAndMixer();
                    Assert.IsNotNull(resolver.AudioMixer, "SoundClipCatalogResolver must resolve AudioMixer.");
                    Assert.IsNotNull(resolver.BgmGroup, "BGM AudioMixerGroup must resolve.");
                    Assert.IsNotNull(resolver.SfxGroup, "SFX AudioMixerGroup must resolve.");
                    Assert.IsNotNull(resolver.UiGroup, "UI AudioMixerGroup must resolve.");
                    Assert.IsNotNull(resolver.NormalSnapshot, "Normal snapshot must resolve.");
                    Assert.IsNotNull(resolver.PausedSnapshot, "Paused snapshot must resolve.");

                    Assert.IsTrue(resolver.HasMasterVolumeParam, "MasterVolumeDb must be exposed on HappyShootMixer.");
                    Assert.IsTrue(resolver.HasBgmVolumeParam, "BgmVolumeDb must be exposed on HappyShootMixer.");
                    Assert.IsTrue(resolver.HasSfxVolumeParam, "SfxVolumeDb must be exposed on HappyShootMixer.");
                    Assert.IsTrue(resolver.HasUiVolumeParam, "UiVolumeDb must be exposed on HappyShootMixer.");

                    Assert.IsTrue(mixer.SetFloat(SoundClipCatalogResolver.ParamMasterDb, 0f), "SetFloat(MasterVolumeDb) must succeed.");
                    Assert.IsTrue(mixer.SetFloat(SoundClipCatalogResolver.ParamBgmDb, -6f), "SetFloat(BgmVolumeDb) must succeed.");
                    Assert.IsTrue(mixer.SetFloat(SoundClipCatalogResolver.ParamSfxDb, -3f), "SetFloat(SfxVolumeDb) must succeed.");
                    Assert.IsTrue(mixer.SetFloat(SoundClipCatalogResolver.ParamUiDb, -3f), "SetFloat(UiVolumeDb) must succeed.");
                }
                finally
                {
                    resolver.DisposeProceduralClips();
                }

                string repoRoot = ResolveRepoRoot();
                Assert.IsNotNull(repoRoot, "Repository root containing Assets/Resources/Audio/HappyShootMixer.mixer must resolve.");
                string mixerYaml = File.ReadAllText(Path.Combine(repoRoot, "Assets", "Resources", "Audio", "HappyShootMixer.mixer"));

                var groupVolumeGuids = ParseGroupVolumeGuids(mixerYaml);
                var exposedByGuid = ParseExposedParameters(mixerYaml);

                Assert.IsTrue(groupVolumeGuids.TryGetValue("Master", out string masterGuid), "Master group m_Volume GUID missing.");
                Assert.IsTrue(groupVolumeGuids.TryGetValue("BGM", out string bgmGuid), "BGM group m_Volume GUID missing.");
                Assert.IsTrue(groupVolumeGuids.TryGetValue("SFX", out string sfxGuid), "SFX group m_Volume GUID missing.");
                Assert.IsTrue(groupVolumeGuids.TryGetValue("UI", out string uiGuid), "UI group m_Volume GUID missing.");

                Assert.AreEqual(SoundClipCatalogResolver.ParamMasterDb, exposedByGuid[masterGuid], "Master volume GUID must map to MasterVolumeDb.");
                Assert.AreEqual(SoundClipCatalogResolver.ParamBgmDb, exposedByGuid[bgmGuid], "BGM volume GUID must map to BgmVolumeDb.");
                Assert.AreEqual(SoundClipCatalogResolver.ParamSfxDb, exposedByGuid[sfxGuid], "SFX volume GUID must map to SfxVolumeDb.");
                Assert.AreEqual(SoundClipCatalogResolver.ParamUiDb, exposedByGuid[uiGuid], "UI volume GUID must map to UiVolumeDb.");
                Assert.IsFalse(exposedByGuid.ContainsValue("MyExposedParam"), "Unrenamed MyExposedParam must not remain in HappyShootMixer.mixer.");
            }
            finally
            {
                Application.logMessageReceived -= handler;
            }

            Assert.AreEqual(0, captured.Count, "Unexpected Unity console logs:\n" + string.Join("\n", captured));
        }

        [Test]
        public void SoundManagerView_InitializeAndDucking_EmitsZeroConsoleWarnings()
        {
            var captured = new List<string>();
            Application.LogCallback handler = (condition, stackTrace, type) =>
            {
                if (type == LogType.Warning || type == LogType.Error || type == LogType.Assert || type == LogType.Exception)
                {
                    captured.Add($"[{type}] {condition}");
                }
            };

            Application.logMessageReceived += handler;
            try
            {
                var go = Track(new GameObject("TestSoundManagerView"));
                var soundManager = go.AddComponent<SoundManagerView>();
                var eventBus = new EventBus();
                soundManager.Initialize(eventBus);

                GameSettings.SetMuted(true);
                GameSettings.SetMuted(false);
                GameSettings.SetBgmVolume(0.6f);
                GameSettings.SetSfxVolume(0.8f);
                soundManager.TriggerDucking(0.5f, 0.45f);

                UnityEngine.Object.DestroyImmediate(go);
                _createdObjects.Remove(go);
            }
            finally
            {
                Application.logMessageReceived -= handler;
            }

            Assert.AreEqual(0, captured.Count, "SoundManagerView emitted unexpected console logs:\n" + string.Join("\n", captured));
        }

        [Test]
        public void ProceduralSlashRibbonMesh_ConsecutiveSlashesAndWhirlwind_EmitsZeroMeshErrors_AndPreventsGhostFlash()
        {
            const int expectedFixedVertices = 44;
            var captured = new List<string>();
            Application.LogCallback handler = (condition, stackTrace, type) =>
            {
                if (type == LogType.Warning || type == LogType.Error || type == LogType.Assert || type == LogType.Exception)
                {
                    captured.Add($"[{type}] {condition}");
                }
            };

            Application.logMessageReceived += handler;
            try
            {
                var go = Track(new GameObject("TestSlashRibbonMesh"));
                var ribbon = go.AddComponent<ProceduralSlashRibbonMesh>();
                ribbon.EnsureInitialized();

                var meshFilter = go.GetComponent<MeshFilter>();
                var meshRenderer = go.GetComponent<MeshRenderer>();
                Assert.IsNotNull(meshFilter.sharedMesh, "ProceduralSlashRibbonMesh must initialize sharedMesh.");
                Assert.AreEqual(expectedFixedVertices, meshFilter.sharedMesh.vertexCount, "Vertex buffer must be preallocated to MaxVertices(44).");
                Assert.AreEqual(0u, meshFilter.sharedMesh.GetIndexCount(0), "Initial index count must be 0.");
                Assert.IsFalse(meshRenderer.enabled, "Renderer must start disabled.");

                // Slash 1: grow to MaxSamples (22) + ring-buffer shift (3 extra samples)
                ribbon.BeginSlash(0.5f, 2.4f, Color.yellow, Color.white);
                Assert.IsFalse(meshRenderer.enabled, "BeginSlash must keep renderer disabled until >= 2 samples prevent ghost flash.");
                ribbon.PushAngleSample(0f);
                Assert.IsFalse(meshRenderer.enabled, "Single sample must not enable renderer.");

                for (int i = 1; i < 22; i++)
                {
                    ribbon.PushAngleSample(i * 12f);
                }
                Assert.IsTrue(meshRenderer.enabled, "Renderer must enable once >= 2 samples exist.");
                Assert.AreEqual(expectedFixedVertices, meshFilter.sharedMesh.vertexCount);
                Assert.AreEqual(126u, meshFilter.sharedMesh.GetIndexCount(0), "22 samples must produce 21*6 = 126 indices.");

                for (int i = 22; i < 25; i++)
                {
                    ribbon.PushAngleSample(i * 12f);
                }
                Assert.AreEqual(expectedFixedVertices, meshFilter.sharedMesh.vertexCount);
                Assert.AreEqual(126u, meshFilter.sharedMesh.GetIndexCount(0), "Ring-buffer shift must maintain 126 indices.");

                // Mid-fade interrupt -> Slash 2 shrinking from 22 samples down to 2 samples (exact previous crash scenario)
                ribbon.EndSlash(0.10f);
                ribbon.TickFade(0.05f);
                Assert.IsTrue(meshRenderer.enabled);
                Assert.AreEqual(expectedFixedVertices, meshFilter.sharedMesh.vertexCount);
                Assert.AreEqual(126u, meshFilter.sharedMesh.GetIndexCount(0));

                ribbon.BeginSlash(0.5f, 2.4f, Color.red, Color.white);
                Assert.IsFalse(meshRenderer.enabled, "Interrupted BeginSlash must hide stale slash immediately.");
                Assert.AreEqual(0u, meshFilter.sharedMesh.GetIndexCount(0), "Interrupted BeginSlash must clear stale indices.");

                ribbon.PushAngleSample(10f);
                ribbon.PushAngleSample(30f);
                Assert.IsTrue(meshRenderer.enabled);
                Assert.AreEqual(expectedFixedVertices, meshFilter.sharedMesh.vertexCount);
                Assert.AreEqual(6u, meshFilter.sharedMesh.GetIndexCount(0), "2 samples must safely shrink index count to 6 without Mesh errors.");

                // Complete fade -> auto ClearImmediate
                ribbon.EndSlash(0.05f);
                ribbon.TickFade(0.06f);
                Assert.IsFalse(meshRenderer.enabled, "Completed fade must disable renderer.");
                Assert.AreEqual(0u, meshFilter.sharedMesh.GetIndexCount(0), "Completed fade must clear active indices.");

                // Slash 3 after ClearImmediate
                ribbon.BeginSlash(0.45f, 2.8f, Color.cyan, Color.white);
                for (int i = 0; i < 5; i++)
                {
                    ribbon.PushAngleSample(i * 20f);
                }
                Assert.IsTrue(meshRenderer.enabled);
                Assert.AreEqual(expectedFixedVertices, meshFilter.sharedMesh.vertexCount);
                Assert.AreEqual(24u, meshFilter.sharedMesh.GetIndexCount(0), "5 samples must produce 4*6 = 24 indices.");

                UnityEngine.Object.DestroyImmediate(go);
                _createdObjects.Remove(go);
            }
            finally
            {
                Application.logMessageReceived -= handler;
            }

            Assert.AreEqual(0, captured.Count, "ProceduralSlashRibbonMesh emitted unexpected Unity logs:\n" + string.Join("\n", captured));
        }

        private static string ResolveRepoRoot()
        {
            string dir = Directory.GetCurrentDirectory();
            for (int depth = 0; depth <= 6 && !string.IsNullOrEmpty(dir); depth++)
            {
                if (File.Exists(Path.Combine(dir, "Assets", "Resources", "Audio", "HappyShootMixer.mixer")))
                {
                    return dir;
                }
                dir = Directory.GetParent(dir)?.FullName;
            }
            return null;
        }

        private static Dictionary<string, string> ParseGroupVolumeGuids(string yaml)
        {
            var map = new Dictionary<string, string>(StringComparer.Ordinal);
            var matches = Regex.Matches(
                yaml,
                @"AudioMixerGroupController:[\s\S]*?m_Name:\s*(\S+)[\s\S]*?m_Volume:\s*([0-9a-fA-F]{32})",
                RegexOptions.Multiline);
            foreach (Match m in matches)
            {
                map[m.Groups[1].Value.Trim()] = m.Groups[2].Value.Trim();
            }
            return map;
        }

        private static Dictionary<string, string> ParseExposedParameters(string yaml)
        {
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            int startIdx = yaml.IndexOf("m_ExposedParameters:", StringComparison.Ordinal);
            if (startIdx < 0) return map;
            int endIdx = yaml.IndexOf("m_AudioMixerGroupViews:", startIdx, StringComparison.Ordinal);
            string section = endIdx > startIdx ? yaml.Substring(startIdx, endIdx - startIdx) : yaml.Substring(startIdx);

            var matches = Regex.Matches(
                section,
                @"-\s*guid:\s*([0-9a-fA-F]{32})\s*\r?\n\s*name:\s*(\S+)",
                RegexOptions.Multiline);
            foreach (Match m in matches)
            {
                map[m.Groups[1].Value.Trim()] = m.Groups[2].Value.Trim();
            }
            return map;
        }
    }
}

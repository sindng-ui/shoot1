using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Party;
using HappyShoot.Domain.Session;
using HappyShoot.Domain.Settings;
using HappyShoot.Domain.Spatial;
using HappyShoot.View.Audio;
using HappyShoot.View.Companion;
using HappyShoot.View.Player;
using HappyShoot.View.UI;
using HappyShoot.View.UI.Core;
using HappyShoot.View.Utils;

namespace HappyShoot.View.Tests
{
    [TestFixture]
    public class Phase11DAudioVfxAndBanterViewTests
    {
        private readonly List<GameObject> _createdObjects = new List<GameObject>();
        private readonly List<AudioClip> _createdClips = new List<AudioClip>();

        [TearDown]
        public void TearDown()
        {
            GameSettings.SetMuted(false);
            GameSettings.SetAmbienceVolume(0.55f);
            GameSettings.SetSkillVfxOpacity(1.0f);
            GameSettings.SetCombatBanterEnabled(true);

            for (int i = _createdObjects.Count - 1; i >= 0; i--)
            {
                if (_createdObjects[i] != null) Object.DestroyImmediate(_createdObjects[i]);
            }
            _createdObjects.Clear();

            for (int i = _createdClips.Count - 1; i >= 0; i--)
            {
                if (_createdClips[i] != null) Object.DestroyImmediate(_createdClips[i]);
            }
            _createdClips.Clear();

            var cm = Object.FindFirstObjectByType<UiCanvasManager>();
            if (cm != null) Object.DestroyImmediate(cm.gameObject);
        }

        private GameObject Track(GameObject go)
        {
            if (go != null) _createdObjects.Add(go);
            return go;
        }

        private static float PeakAmplitude(AudioClip clip)
        {
            int sampleCount = Mathf.Min(clip.samples, 4096);
            var buf = new float[sampleCount];
            clip.GetData(buf, 0);
            float peak = 0f;
            for (int i = 0; i < buf.Length; i++)
            {
                float a = Mathf.Abs(buf[i]);
                if (a > peak) peak = a;
            }
            return peak;
        }

        [Test]
        public void Phase11DAudioSynthHelper_SynthesizesBgmSfxAndAmbience_WithNonZeroSamples()
        {
            BgmTrackType[] bgms = { BgmTrackType.HubSanctuary, BgmTrackType.Act3Volcano, BgmTrackType.Act4Void };
            foreach (var b in bgms)
            {
                Assert.IsTrue(Phase11DAudioSynthHelper.TryCreateBgm(b, out var clip), $"BGM synth must produce {b}.");
                Assert.IsNotNull(clip);
                _createdClips.Add(clip);
                Assert.Greater(clip.samples, 0);
                Assert.Greater(PeakAmplitude(clip), 0.01f, $"BGM {b} must contain audible samples.");
            }

            SoundEffectType[] sfxs =
            {
                SoundEffectType.FeverActivate,
                SoundEffectType.RelicPickup,
                SoundEffectType.RuleBreakerTrigger,
                SoundEffectType.JackpotFanfare,
                SoundEffectType.ReactionBlast,
                SoundEffectType.UiPopupOpen
            };
            foreach (var s in sfxs)
            {
                Assert.IsTrue(Phase11DAudioSynthHelper.TryCreateSfx(s, out var clip), $"SFX synth must produce {s}.");
                Assert.IsNotNull(clip);
                _createdClips.Add(clip);
                Assert.Greater(PeakAmplitude(clip), 0.01f, $"SFX {s} must contain audible samples.");
            }

            AmbienceBiomeKind[] ambiences =
            {
                AmbienceBiomeKind.HubSanctuary,
                AmbienceBiomeKind.Act1,
                AmbienceBiomeKind.Act2,
                AmbienceBiomeKind.Act3,
                AmbienceBiomeKind.Act4
            };
            foreach (var a in ambiences)
            {
                var clip = Phase11DAudioSynthHelper.CreateBiomeAmbienceLoop(a);
                Assert.IsNotNull(clip);
                _createdClips.Add(clip);
                Assert.Greater(PeakAmplitude(clip), 0.005f, $"Ambience {a} must contain audible samples.");
            }
        }

        [Test]
        public void SoundClipCatalogResolver_HubAct3Act4Bgm_ResolveUniqueNonFallbackTracks()
        {
            var resolver = new SoundClipCatalogResolver();
            try
            {
                var act1 = resolver.GetOrResolveBgm(BgmTrackType.Act1Battle);
                var hub = resolver.GetOrResolveBgm(BgmTrackType.HubSanctuary);
                var act3 = resolver.GetOrResolveBgm(BgmTrackType.Act3Volcano);
                var act4 = resolver.GetOrResolveBgm(BgmTrackType.Act4Void);

                Assert.IsNotNull(hub);
                Assert.IsNotNull(act3);
                Assert.IsNotNull(act4);
                Assert.AreNotSame(act1, hub, "HubSanctuary BGM must not fallback to Act1Battle.");
                Assert.AreNotSame(act1, act3, "Act3Volcano BGM must not fallback to Act1Battle.");
                Assert.AreNotSame(act1, act4, "Act4Void BGM must not fallback to Act1Battle.");
                Assert.AreNotSame(act3, act4, "Act3Volcano and Act4Void must resolve distinct BGM clips.");
            }
            finally
            {
                resolver.DisposeProceduralClips();
            }
        }

        [Test]
        public void BiomeAmbiencePlayer_CrossfadesAcrossHubAndActs_AndRespectsMuteAndVolume()
        {
            var go = Track(new GameObject("TestBiomeAmbience"));
            var player = go.AddComponent<BiomeAmbiencePlayer>();
            player.Initialize(null);

            GameSettings.SetAmbienceVolume(0.80f);
            GameSettings.SetMuted(false);
            player.SetBiome(AmbienceBiomeKind.HubSanctuary, fadeSeconds: 0.2f);
            Assert.AreEqual(AmbienceBiomeKind.HubSanctuary, player.CurrentBiome);
            Assert.Greater(player.EffectiveVolume, 0.10f);

            player.SetBiome(GameAct.Act3, fadeSeconds: 0.4f);
            Assert.AreEqual(AmbienceBiomeKind.Act3, player.CurrentBiome);
            player.Tick(0.25f);
            player.Tick(0.25f);

            GameSettings.SetMuted(true);
            player.SetVolumeMultiplier(1.0f);
            Assert.AreEqual(0f, player.EffectiveVolume, 0.0001f, "Muted state must silence biome ambience.");
        }

        [Test]
        public void SettingsDialogUiView_ShowsNineSliceSkin_AndExposesNewPhase11DControls()
        {
            var go = Track(new GameObject("TestSettingsDialog"));
            var dialog = go.AddComponent<SettingsDialogUiView>();
            dialog.Initialize();

            GameSettings.SetAmbienceVolume(0.70f);
            GameSettings.SetSkillVfxOpacity(0.60f);
            GameSettings.SetCombatBanterEnabled(true);
            dialog.Show();

            Assert.IsTrue(dialog.IsVisible);
            Assert.IsNotNull(dialog.PanelImage);
            Assert.AreEqual(Image.Type.Sliced, dialog.PanelImage.type, "Settings panel must use 9-Slice Fantasy UI skin.");
            Assert.AreEqual("70%", dialog.AmbienceValueDisplay);
            Assert.AreEqual("60%", dialog.SkillVfxOpacityDisplay);
            Assert.That(dialog.CombatBanterDisplay, Does.Contain("ON"));
        }

        [Test]
        public void SkillVfxOpacityHelper_AppliesClampedGameSettingsOpacity()
        {
            GameSettings.SetSkillVfxOpacity(0.50f);
            Assert.AreEqual(0.50f, SkillVfxOpacityHelper.Opacity, 0.001f);
            Assert.AreEqual(0.40f, SkillVfxOpacityHelper.Apply(0.80f), 0.001f);

            Color tinted = SkillVfxOpacityHelper.Apply(new Color(0.2f, 0.8f, 1.0f, 0.60f));
            Assert.AreEqual(0.30f, tinted.a, 0.001f);

            GameSettings.SetSkillVfxOpacity(0.0f); // clamps to 0.20
            Assert.AreEqual(0.20f, SkillVfxOpacityHelper.Apply(1.0f), 0.001f);
        }

        [Test]
        public void HeroCombatBanterController_FiresOnBossAndFever_AndSuppressesOutsideCombat()
        {
            var eventBus = new EventBus();
            var session = new GameSessionEntity(eventBus);

            var playerGo = Track(new GameObject("TestPlayerView"));
            var playerView = playerGo.AddComponent<PlayerView>();

            var banterGo = Track(new GameObject("TestBanterCtrl"));
            var banterCtrl = banterGo.AddComponent<HeroCombatBanterController>();
            banterCtrl.Initialize(playerView, null, session, eventBus);

            // In Hub (not playing) -> suppressed
            session.EnterHubSanctuary();
            eventBus.Publish(new BossSpawnedEvent(1, "HUB_TEST", 1000f, Vector2D.Zero));
            Assert.AreEqual(0, banterCtrl.SpokenCount, "Banter must be suppressed in Hub Sanctuary.");

            // In active battle -> BossSpawn fires immediately
            session.StartGame();
            eventBus.Publish(new BossSpawnedEvent(2, "IGNIS LORD", 5000f, Vector2D.Zero));
            Assert.AreEqual(1, banterCtrl.SpokenCount, "BossSpawnedEvent must trigger combat banter during battle.");
            Assert.AreEqual(HeroBanterTrigger.BossSpawn, banterCtrl.LastSpokenLine.Trigger);
            Assert.IsNotEmpty(banterCtrl.LastSpokenLine.Text);

            // Reset cooldowns & verify Fever triggers banter
            banterCtrl.Director.ResetCooldowns();
            eventBus.Publish(new FeverStateChangedEvent(true, 1.0f, 8.0f));
            Assert.AreEqual(2, banterCtrl.SpokenCount, "Fever activation must trigger combat banter.");
            Assert.AreEqual(HeroBanterTrigger.FeverStart, banterCtrl.LastSpokenLine.Trigger);
        }
    }
}

using System.Collections.Generic;
using NUnit.Framework;
using HappyShoot.Domain.Common;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Settings;

namespace HappyShoot.Domain.Tests
{
    [TestFixture]
    public class Phase1GameFeelAndAudioTests
    {
        private class MemorySettingsStorage : ISettingsStorage
        {
            private readonly Dictionary<string, int> _ints = new Dictionary<string, int>();
            private readonly Dictionary<string, float> _floats = new Dictionary<string, float>();

            public int GetInt(string key, int defaultValue) => _ints.TryGetValue(key, out int v) ? v : defaultValue;
            public void SetInt(string key, int value) => _ints[key] = value;
            public float GetFloat(string key, float defaultValue) => _floats.TryGetValue(key, out float v) ? v : defaultValue;
            public void SetFloat(string key, float value) => _floats[key] = value;
            public void Save() { }
        }

        [Test]
        public void PlayBgmEvent_BgmTrackTypeOverload_SetsTrackTypeFadeAndName()
        {
            var bus = new EventBus();
            PlayBgmEvent received = default;
            bool called = false;
            bus.Subscribe<PlayBgmEvent>(e => { received = e; called = true; });

            bus.Publish(new PlayBgmEvent(BgmTrackType.Act2Escape, 0.95f, 0.65f));

            Assert.That(called, Is.True);
            Assert.That(received.TrackType, Is.EqualTo(BgmTrackType.Act2Escape));
            Assert.That(received.BgmTrackName, Is.EqualTo("Act2Escape"));
            Assert.That(received.Volume, Is.EqualTo(0.95f).Within(1e-4f));
            Assert.That(received.FadeDuration, Is.EqualTo(0.65f).Within(1e-4f));
        }

        [Test]
        public void PlayBgmEvent_LegacyStringOverload_RemainsBackwardCompatible()
        {
            var evt = new PlayBgmEvent("Battle_Retro_Loop", 0.6f);

            Assert.That(evt.BgmTrackName, Is.EqualTo("Battle_Retro_Loop"));
            Assert.That(evt.Volume, Is.EqualTo(0.6f).Within(1e-4f));
            Assert.That(evt.TrackType, Is.Null);
            Assert.That(evt.FadeDuration, Is.GreaterThan(0f));
        }

        [Test]
        public void SetBgmTensionEvent_PublishesHighTensionAndReset()
        {
            var bus = new EventBus();
            var states = new List<bool>();
            var levels = new List<float>();
            bus.Subscribe<SetBgmTensionEvent>(e =>
            {
                states.Add(e.IsHighTension);
                levels.Add(e.TensionLevel);
            });

            bus.Publish(new SetBgmTensionEvent(true, 1.0f));
            bus.Publish(new SetBgmTensionEvent(false, 0.0f));

            Assert.That(states.Count, Is.EqualTo(2));
            Assert.That(states[0], Is.True);
            Assert.That(levels[0], Is.EqualTo(1.0f).Within(1e-4f));
            Assert.That(states[1], Is.False);
            Assert.That(levels[1], Is.EqualTo(0.0f).Within(1e-4f));
        }

        [Test]
        public void SoundEffectType_NewPhase1Types_PublishViaEventBus()
        {
            var bus = new EventBus();
            var received = new List<SoundEffectType>();
            bus.Subscribe<PlaySoundEvent>(e => received.Add(e.SoundType));

            SoundEffectType[] expected =
            {
                SoundEffectType.DashWhoosh,
                SoundEffectType.UiClick,
                SoundEffectType.TelegraphWarning,
                SoundEffectType.CritHit,
                SoundEffectType.BossRoar,
                SoundEffectType.SupernovaBlast,
                SoundEffectType.ShieldBlock,
                SoundEffectType.CarriageImpact,
                SoundEffectType.HeartbeatLowHp
            };

            foreach (var t in expected)
            {
                bus.Publish(new PlaySoundEvent(t, 0.85f));
            }

            Assert.That(received, Is.EqualTo(expected));
        }

        [Test]
        public void GameSettings_HitStopEnabled_PersistsAndFiresSettingsChanged()
        {
            var storage = new MemorySettingsStorage();
            GameSettings.InitializeStorage(storage);
            Assert.That(GameSettings.HitStopEnabled, Is.True);

            int eventCount = 0;
            System.Action handler = () => eventCount++;
            GameSettings.OnSettingsChanged += handler;
            try
            {
                GameSettings.SetHitStopEnabled(false);
                Assert.That(GameSettings.HitStopEnabled, Is.False);
                Assert.That(eventCount, Is.EqualTo(1));

                // Reload from storage verifies persistence
                GameSettings.Load();
                Assert.That(GameSettings.HitStopEnabled, Is.False);

                GameSettings.SetHitStopEnabled(true);
                Assert.That(GameSettings.HitStopEnabled, Is.True);
                Assert.That(eventCount, Is.EqualTo(2));
            }
            finally
            {
                GameSettings.OnSettingsChanged -= handler;
            }
        }

        [Test]
        public void AppVersion_UpdatedToV050()
        {
            var ver = System.Version.Parse(AppVersion.Current.TrimStart('v'));
            Assert.That(ver, Is.GreaterThanOrEqualTo(new System.Version(0, 5, 0)));
            Assert.That(AppVersion.VersionText, Does.Contain(AppVersion.Current));
        }
    }
}

using System;
using System.Collections.Generic;
using NUnit.Framework;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Party;
using HappyShoot.Domain.Settings;

namespace HappyShoot.Domain.Tests
{
    [TestFixture]
    public class Phase11DAudioSettingsAndBanterTests
    {
        private sealed class MemorySettingsStorage : ISettingsStorage
        {
            private readonly Dictionary<string, int> _ints = new Dictionary<string, int>();
            private readonly Dictionary<string, float> _floats = new Dictionary<string, float>();

            public int GetInt(string key, int defaultValue) => _ints.TryGetValue(key, out int v) ? v : defaultValue;
            public void SetInt(string key, int value) => _ints[key] = value;
            public float GetFloat(string key, float defaultValue) => _floats.TryGetValue(key, out float v) ? v : defaultValue;
            public void SetFloat(string key, float value) => _floats[key] = value;
            public void Save() { }
        }

        [TearDown]
        public void TearDown()
        {
            GameSettings.InitializeStorage(new MemorySettingsStorage());
            GameSettings.SetAmbienceVolume(0.55f);
            GameSettings.SetSkillVfxOpacity(1.0f);
            GameSettings.SetCombatBanterEnabled(true);
        }

        [Test]
        public void AudioEvents_Phase11DTracksAndSfx_HaveValidPayloads()
        {
            var bus = new EventBus();
            var bgms = new List<BgmTrackType>();
            var sfxs = new List<SoundEffectType>();
            bus.Subscribe<PlayBgmEvent>(e => { if (e.TrackType.HasValue) bgms.Add(e.TrackType.Value); });
            bus.Subscribe<PlaySoundEvent>(e => sfxs.Add(e.SoundType));

            BgmTrackType[] newBgms = { BgmTrackType.HubSanctuary, BgmTrackType.Act3Volcano, BgmTrackType.Act4Void };
            foreach (var b in newBgms) bus.Publish(new PlayBgmEvent(b, 0.9f, 0.8f));

            SoundEffectType[] newSfx =
            {
                SoundEffectType.FeverActivate,
                SoundEffectType.RelicPickup,
                SoundEffectType.RuleBreakerTrigger,
                SoundEffectType.JackpotFanfare,
                SoundEffectType.ReactionBlast,
                SoundEffectType.UiPopupOpen
            };
            foreach (var s in newSfx) bus.Publish(new PlaySoundEvent(s, 0.85f));

            Assert.That(bgms, Is.EqualTo(newBgms));
            Assert.That(sfxs, Is.EqualTo(newSfx));
        }

        [Test]
        public void GameSettings_AmbienceOpacityAndBanter_ClampPersistAndNotify()
        {
            var storage = new MemorySettingsStorage();
            GameSettings.InitializeStorage(storage);

            int changeCount = 0;
            Action handler = () => changeCount++;
            GameSettings.OnSettingsChanged += handler;
            try
            {
                GameSettings.SetAmbienceVolume(1.5f);
                Assert.That(GameSettings.AmbienceVolume, Is.EqualTo(1.0f).Within(1e-4f));
                GameSettings.SetAmbienceVolume(-0.2f);
                Assert.That(GameSettings.AmbienceVolume, Is.EqualTo(0.0f).Within(1e-4f));
                GameSettings.SetAmbienceVolume(0.45f);

                GameSettings.SetSkillVfxOpacity(0.05f);
                Assert.That(GameSettings.SkillVfxOpacity, Is.EqualTo(0.20f).Within(1e-4f), "SkillVfxOpacity must clamp to >= 0.20.");
                GameSettings.SetSkillVfxOpacity(2.5f);
                Assert.That(GameSettings.SkillVfxOpacity, Is.EqualTo(1.0f).Within(1e-4f));
                GameSettings.SetSkillVfxOpacity(0.60f);

                GameSettings.SetCombatBanterEnabled(false);
                Assert.That(GameSettings.CombatBanterEnabled, Is.False);
                Assert.That(changeCount, Is.EqualTo(7));

                // Reload verifies persistence
                GameSettings.Load();
                Assert.That(GameSettings.AmbienceVolume, Is.EqualTo(0.45f).Within(1e-4f));
                Assert.That(GameSettings.SkillVfxOpacity, Is.EqualTo(0.60f).Within(1e-4f));
                Assert.That(GameSettings.CombatBanterEnabled, Is.False);
            }
            finally
            {
                GameSettings.OnSettingsChanged -= handler;
            }
        }

        [Test]
        public void HeroBanterDirector_AllThreeClassesAndTriggers_ReturnDistinctNonRepeatingLines()
        {
            var director = new HeroBanterDirector(globalCooldownSeconds: 1.0f);
            CharacterClassType[] classes = { CharacterClassType.Wizard, CharacterClassType.Warrior, CharacterClassType.Ranger };

            float now = 100f;
            foreach (var cls in classes)
            {
                foreach (HeroBanterTrigger trigger in Enum.GetValues(typeof(HeroBanterTrigger)))
                {
                    director.ResetCooldowns();
                    bool ok1 = director.TryPickLine(trigger, cls, now, false, false, false, out var line1);
                    now += 30f;
                    bool ok2 = director.TryPickLine(trigger, cls, now, false, false, false, out var line2);
                    now += 30f;

                    Assert.That(ok1, Is.True, $"First banter line failed for {cls}/{trigger}");
                    Assert.That(ok2, Is.True, $"Second banter line failed for {cls}/{trigger}");
                    Assert.That(line1.Text, Is.Not.Empty);
                    Assert.That(line2.Text, Is.Not.Empty);
                    Assert.That(line2.Text, Is.Not.EqualTo(line1.Text), $"Consecutive lines should rotate for {cls}/{trigger}");
                }
            }
        }

        [Test]
        public void HeroBanterDirector_GlobalAndCategoryCooldowns_PreventSpam_WhileBossBypassWorks()
        {
            var director = new HeroBanterDirector(globalCooldownSeconds: 7.5f);

            Assert.That(director.TryPickLine(HeroBanterTrigger.TagIn, CharacterClassType.Wizard, 10f, false, false, false, out _), Is.True);
            // Within 7.5s global cooldown -> regular trigger blocked
            Assert.That(director.TryPickLine(HeroBanterTrigger.FeverStart, CharacterClassType.Wizard, 13f, false, false, false, out _), Is.False);
            // BossSpawn bypasses global cooldown
            Assert.That(director.TryPickLine(HeroBanterTrigger.BossSpawn, CharacterClassType.Wizard, 13f, false, false, false, out var bossLine), Is.True);
            Assert.That(bossLine.Trigger, Is.EqualTo(HeroBanterTrigger.BossSpawn));
            // BossSpawn still obeys its own 4s cooldown
            Assert.That(director.TryPickLine(HeroBanterTrigger.BossSpawn, CharacterClassType.Wizard, 15f, false, false, false, out _), Is.False);
            // After global cooldown passes, FeverStart fires
            Assert.That(director.TryPickLine(HeroBanterTrigger.FeverStart, CharacterClassType.Wizard, 22f, false, false, false, out _), Is.True);
        }

        [Test]
        public void HeroBanterDirector_DisabledInSettings_SuppressesAllBanter()
        {
            GameSettings.SetCombatBanterEnabled(false);
            var director = new HeroBanterDirector();

            bool spoke = director.TryPickLine(HeroBanterTrigger.BossSpawn, CharacterClassType.Warrior, 50f, true, true, true, out _);
            Assert.That(spoke, Is.False);
        }

        [Test]
        public void HeroBanterDirector_LowHpWarning_PrefersTeammateCompanionOverLeader()
        {
            var director = new HeroBanterDirector();

            bool ok = director.TryPickLine(
                HeroBanterTrigger.LowHpWarning,
                CharacterClassType.Wizard,
                nowSeconds: 30f,
                hasWarriorCompanion: true,
                hasRangerCompanion: true,
                hasWizardCompanion: false,
                out var line);

            Assert.That(ok, Is.True);
            Assert.That(line.Speaker, Is.Not.EqualTo(CharacterClassType.Wizard), "An active companion should warn the low-HP leader.");
            Assert.That(line.Speaker, Is.EqualTo(CharacterClassType.Warrior));
        }
    }
}

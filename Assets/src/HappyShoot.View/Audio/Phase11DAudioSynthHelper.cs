using UnityEngine;
using HappyShoot.Domain.Events;

namespace HappyShoot.View.Audio
{
    public enum AmbienceBiomeKind
    {
        HubSanctuary = 0,
        Act1 = 1,
        Act2 = 2,
        Act3 = 3,
        Act4 = 4
    }

    /// <summary>
    /// Procedural multi-voice synthesizer for Phase 11D:
    /// - 3 dedicated BGM loops (HubSanctuary, Act3Volcano, Act4Void)
    /// - 6 Phase 10 / UI sound effects (FeverActivate, RelicPickup, RuleBreakerTrigger, JackpotFanfare, ReactionBlast, UiPopupOpen)
    /// - 5 seamless fade-wrapped biome ambience soundscape loops (Hub + Acts 1-4)
    /// Deterministic PRNG, 0-GC during playback, and cleanly owned/disposed by callers.
    /// </summary>
    public static class Phase11DAudioSynthHelper
    {
        private const int BgmSampleRate = 22050;
        private const int SfxSampleRate = 44100;
        private const int AmbienceSampleRate = 22050;

        public static bool TryCreateBgm(BgmTrackType track, out AudioClip clip)
        {
            switch (track)
            {
                case BgmTrackType.HubSanctuary:
                    clip = CreateHubSanctuaryBgm();
                    return true;
                case BgmTrackType.Act3Volcano:
                    clip = CreateAct3VolcanoBgm();
                    return true;
                case BgmTrackType.Act4Void:
                    clip = CreateAct4VoidBgm();
                    return true;
                default:
                    clip = null;
                    return false;
            }
        }

        public static bool TryCreateSfx(SoundEffectType type, out AudioClip clip)
        {
            switch (type)
            {
                case SoundEffectType.FeverActivate:
                    clip = CreateRisingChordSfx("Sfx_FeverActivate", 0.42f, 330f, 495f, 660f, 990f);
                    return true;
                case SoundEffectType.RelicPickup:
                    clip = CreateCrystalTriadSfx("Sfx_RelicPickup", 0.36f, 587.33f, 880f, 1174.66f);
                    return true;
                case SoundEffectType.RuleBreakerTrigger:
                    clip = CreateArcaneWarpSfx("Sfx_RuleBreaker", 0.30f);
                    return true;
                case SoundEffectType.JackpotFanfare:
                    clip = CreateJackpotFanfareSfx("Sfx_JackpotFanfare", 0.58f);
                    return true;
                case SoundEffectType.ReactionBlast:
                    clip = CreateReactionBlastSfx("Sfx_ReactionBlast", 0.22f);
                    return true;
                case SoundEffectType.UiPopupOpen:
                    clip = CreateUiPopupSfx("Sfx_UiPopupOpen", 0.11f);
                    return true;
                default:
                    clip = null;
                    return false;
            }
        }

        public static AudioClip CreateBiomeAmbienceLoop(AmbienceBiomeKind kind)
        {
            const float duration = 6.0f;
            int count = (int)(AmbienceSampleRate * duration);
            float[] raw = new float[count];
            uint rng = (uint)(0x51A7F00Du + (uint)kind * 977u);

            float lp1 = 0f;
            float lp2 = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)AmbienceSampleRate;
                float white = NextSignedFloat(ref rng);

                float sample;
                switch (kind)
                {
                    case AmbienceBiomeKind.HubSanctuary:
                    {
                        // Airy high-altitude breeze + soft pentatonic wind chimes
                        lp1 += 0.018f * (white - lp1);
                        float breezeMod = 0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * (t / 6.0f));
                        float chime1 = Mathf.Sin(2f * Mathf.PI * 1046.5f * t) * Mathf.Exp(-Mathf.Repeat(t, 3.0f) * 3.8f) * 0.12f;
                        float chime2 = Mathf.Sin(2f * Mathf.PI * 1318.5f * t) * Mathf.Exp(-Mathf.Repeat(t + 1.5f, 3.0f) * 4.2f) * 0.09f;
                        float pad = Mathf.Sin(2f * Mathf.PI * 196.0f * t) * 0.06f + Mathf.Sin(2f * Mathf.PI * 293.66f * t) * 0.04f;
                        sample = lp1 * 0.45f * breezeMod + chime1 + chime2 + pad;
                        break;
                    }
                    case AmbienceBiomeKind.Act1:
                    {
                        // Forest canopy wind rustle + deep gentle woodland breath
                        lp1 += 0.032f * (white - lp1);
                        lp2 += 0.008f * (lp1 - lp2);
                        float gust = 0.50f + 0.50f * Mathf.Sin(2f * Mathf.PI * (t / 3.0f));
                        float leafRustle = (lp1 - lp2) * 0.72f * gust;
                        float lowAir = lp2 * 0.40f;
                        sample = leafRustle + lowAir;
                        break;
                    }
                    case AmbienceBiomeKind.Act2:
                    {
                        // Fortress canyon draft + warm crackling torch embers
                        lp1 += 0.024f * (white - lp1);
                        float draft = lp1 * (0.45f + 0.35f * Mathf.Sin(2f * Mathf.PI * (t / 2.0f)));
                        float drone = Mathf.Sin(2f * Mathf.PI * 82.41f * t) * 0.09f;
                        float crackle = (Mathf.Abs(white) > 0.985f) ? white * 0.30f : 0f;
                        sample = draft + drone + crackle;
                        break;
                    }
                    case AmbienceBiomeKind.Act3:
                    {
                        // Deep volcanic magma simmer + low sub-rumble + soft ember pops
                        lp1 += 0.012f * (white - lp1);
                        float rumble = Mathf.Sin(2f * Mathf.PI * 52f * t) * 0.16f
                                     + Mathf.Sin(2f * Mathf.PI * 73.5f * t) * 0.10f * (0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * (t / 2.0f)));
                        float lavaBubble = lp1 * 0.65f;
                        float emberPop = (Mathf.Abs(white) > 0.992f) ? white * 0.35f : 0f;
                        sample = rumble + lavaBubble + emberPop;
                        break;
                    }
                    default:
                    {
                        // Act 4 Void Citadel: ethereal dimensional hum + shimmering harmonic pulse
                        lp1 += 0.015f * (white - lp1);
                        float pulse = 0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * (t / 3.0f));
                        float sub = Mathf.Sin(2f * Mathf.PI * 65.41f * t) * 0.14f;
                        float shimmer = Mathf.Sin(2f * Mathf.PI * 523.25f * t + Mathf.Sin(2f * Mathf.PI * 0.5f * t) * 2.0f) * 0.07f * pulse;
                        float halo = Mathf.Sin(2f * Mathf.PI * 739.99f * t) * 0.04f * (1f - pulse * 0.4f);
                        sample = sub + shimmer + halo + lp1 * 0.25f;
                        break;
                    }
                }

                raw[i] = Mathf.Clamp(sample, -0.95f, 0.95f);
            }

            // Crossfade loop seam (last 0.18s blended into first 0.18s) for click-free looping
            int seam = Mathf.Min(count / 6, (int)(AmbienceSampleRate * 0.18f));
            for (int i = 0; i < seam; i++)
            {
                float w = i / (float)seam;
                int tailIdx = count - seam + i;
                raw[i] = raw[i] * w + raw[tailIdx] * (1f - w);
            }

            var clip = AudioClip.Create($"Ambience_{kind}", count, 1, AmbienceSampleRate, false);
            clip.SetData(raw, 0);
            return clip;
        }

        private static AudioClip CreateHubSanctuaryBgm()
        {
            const float duration = 8.0f;
            int count = (int)(BgmSampleRate * duration);
            float[] samples = new float[count];

            // Serene World-Tree pentatonic progression: Cmaj7 - Am7 - Fmaj7 - G6
            float[] roots = { 130.81f, 110.00f, 87.31f, 98.00f };
            float[] harpMul = { 2.0f, 2.5f, 3.0f, 4.0f, 5.0f, 4.0f, 3.0f, 2.5f };

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)BgmSampleRate;
                int bar = (int)(t * 0.5f) & 3;
                float root = roots[bar];

                // Warm ethereal pad
                float pad = Mathf.Sin(2f * Mathf.PI * root * t) * 0.22f
                          + Mathf.Sin(2f * Mathf.PI * (root * 1.5f) * t) * 0.14f
                          + Mathf.Sin(2f * Mathf.PI * (root * 2.0f) * t) * 0.08f;

                // Gentle plucked harp arpeggio (4 notes/sec)
                float stepTime = Mathf.Repeat(t, 0.25f);
                int stepIdx = (int)(t * 4f) & 7;
                float harpFreq = root * harpMul[stepIdx];
                float harpEnv = Mathf.Exp(-stepTime * 9.5f);
                float harp = (Mathf.Sin(2f * Mathf.PI * harpFreq * t) + 0.28f * Mathf.Sin(4f * Mathf.PI * harpFreq * t)) * harpEnv * 0.22f;

                samples[i] = Mathf.Clamp((pad + harp) * 0.72f, -0.95f, 0.95f);
            }

            var clip = AudioClip.Create("Bgm_HubSanctuary", count, 1, BgmSampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip CreateAct3VolcanoBgm()
        {
            const float duration = 8.0f;
            int count = (int)(BgmSampleRate * duration);
            float[] samples = new float[count];

            // Phrygian dominant volcanic march: E - F - G - F (intense molten tension)
            float[] bassRoots = { 82.41f, 87.31f, 98.00f, 87.31f };
            float[] leadScale = { 329.63f, 349.23f, 415.30f, 440.00f, 493.88f, 440.00f, 415.30f, 349.23f };

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)BgmSampleRate;
                int bar = (int)(t * 0.5f) & 3;
                float bassFreq = bassRoots[bar];

                // Driving saw-like heavy bass pulse (4 beats/sec)
                float beatT = Mathf.Repeat(t, 0.25f);
                float bassEnv = Mathf.Exp(-beatT * 5.2f);
                float bassPhase = Mathf.Repeat(t * bassFreq, 1f);
                float sawBass = (2f * bassPhase - 1f) * 0.24f * bassEnv;

                // Taiko-style volcanic kick on half-beat
                float kickT = Mathf.Repeat(t, 0.5f);
                float kickFreq = Mathf.Lerp(140f, 46f, Mathf.Clamp01(kickT * 10f));
                float kick = Mathf.Sin(2f * Mathf.PI * kickFreq * kickT) * Mathf.Exp(-kickT * 14f) * 0.34f;

                // Syncopated molten brass lead
                int leadStep = (int)(t * 4f) & 7;
                float leadFreq = leadScale[leadStep];
                float leadEnv = ((leadStep & 1) == 0 || leadStep == 5) ? Mathf.Exp(-beatT * 6.5f) : 0.25f * Mathf.Exp(-beatT * 10f);
                float lead = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * leadFreq * t)) * 0.14f * leadEnv;

                samples[i] = Mathf.Clamp((sawBass + kick + lead) * 0.80f, -0.95f, 0.95f);
            }

            var clip = AudioClip.Create("Bgm_Act3Volcano", count, 1, BgmSampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip CreateAct4VoidBgm()
        {
            const float duration = 8.0f;
            int count = (int)(BgmSampleRate * duration);
            float[] samples = new float[count];

            // Cosmic Lydian void citadel: C#m - A - F#m - G#
            float[] roots = { 69.30f, 55.00f, 92.50f, 103.83f };
            float[] arpMul = { 4.0f, 6.0f, 7.5f, 9.0f, 8.0f, 6.0f, 5.0f, 7.5f };

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)BgmSampleRate;
                int bar = (int)(t * 0.5f) & 3;
                float root = roots[bar];

                // Deep pulsing cosmic sub-bass
                float pulse = 0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * 2.0f * t);
                float sub = Mathf.Sin(2f * Mathf.PI * root * t) * 0.30f * pulse;

                // Ethereal FM-like dimensional arp (6 notes/sec -> 48 steps in 8s)
                float stepT = Mathf.Repeat(t, 1f / 6f);
                int step = (int)(t * 6f) & 7;
                float freq = root * arpMul[step];
                float env = Mathf.Exp(-stepT * 11f);
                float fm = Mathf.Sin(2f * Mathf.PI * freq * t + Mathf.Sin(2f * Mathf.PI * freq * 2f * t) * 0.65f) * env * 0.22f;

                // High crystalline shimmer
                float crystal = Mathf.Sin(2f * Mathf.PI * (root * 12f) * t) * 0.06f * (0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 0.5f * t));

                samples[i] = Mathf.Clamp((sub + fm + crystal) * 0.78f, -0.95f, 0.95f);
            }

            var clip = AudioClip.Create("Bgm_Act4Void", count, 1, BgmSampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip CreateRisingChordSfx(string name, float duration, float f1, float f2, float f3, float f4)
        {
            int count = (int)(SfxSampleRate * duration);
            float[] samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SfxSampleRate;
                float norm = i / (float)count;
                float env = Mathf.Sin(Mathf.Clamp01(norm * 6f) * Mathf.PI * 0.5f) * Mathf.Pow(1f - norm, 0.85f);
                float sweep = 1f + norm * 0.14f;
                float s = (Mathf.Sin(2f * Mathf.PI * f1 * sweep * t) * 0.32f
                         + Mathf.Sin(2f * Mathf.PI * f2 * sweep * t) * 0.28f
                         + Mathf.Sin(2f * Mathf.PI * f3 * sweep * t) * 0.24f
                         + Mathf.Sin(2f * Mathf.PI * f4 * sweep * t) * 0.16f) * env;
                samples[i] = Mathf.Clamp(s, -0.95f, 0.95f);
            }
            var clip = AudioClip.Create(name, count, 1, SfxSampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip CreateCrystalTriadSfx(string name, float duration, float f1, float f2, float f3)
        {
            int count = (int)(SfxSampleRate * duration);
            float[] samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SfxSampleRate;
                float s = 0f;
                s += Mathf.Sin(2f * Mathf.PI * f1 * t) * Mathf.Exp(-t * 10f) * 0.38f;
                if (t >= 0.055f) s += Mathf.Sin(2f * Mathf.PI * f2 * (t - 0.055f)) * Mathf.Exp(-(t - 0.055f) * 10f) * 0.38f;
                if (t >= 0.110f) s += Mathf.Sin(2f * Mathf.PI * f3 * (t - 0.110f)) * Mathf.Exp(-(t - 0.110f) * 9f) * 0.42f;
                samples[i] = Mathf.Clamp(s, -0.95f, 0.95f);
            }
            var clip = AudioClip.Create(name, count, 1, SfxSampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip CreateArcaneWarpSfx(string name, float duration)
        {
            int count = (int)(SfxSampleRate * duration);
            float[] samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SfxSampleRate;
                float norm = i / (float)count;
                float env = Mathf.Sin(Mathf.Clamp01(norm * 8f) * Mathf.PI * 0.5f) * (1f - norm);
                float freq = Mathf.Lerp(420f, 1580f, norm * norm);
                float s = (Mathf.Sin(2f * Mathf.PI * freq * t) * 0.55f
                         + Mathf.Sin(2f * Mathf.PI * freq * 1.5f * t) * 0.30f) * env;
                samples[i] = Mathf.Clamp(s, -0.95f, 0.95f);
            }
            var clip = AudioClip.Create(name, count, 1, SfxSampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip CreateJackpotFanfareSfx(string name, float duration)
        {
            int count = (int)(SfxSampleRate * duration);
            float[] samples = new float[count];
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.50f, 1318.51f };
            float stepDur = 0.085f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SfxSampleRate;
                float s = 0f;
                for (int n = 0; n < notes.Length; n++)
                {
                    float dt = t - n * stepDur;
                    if (dt >= 0f)
                    {
                        float decay = (n == notes.Length - 1) ? 5.5f : 12.0f;
                        float env = Mathf.Exp(-dt * decay);
                        s += (Mathf.Sin(2f * Mathf.PI * notes[n] * dt) * 0.30f
                            + Mathf.Sin(4f * Mathf.PI * notes[n] * dt) * 0.12f) * env;
                    }
                }
                samples[i] = Mathf.Clamp(s, -0.95f, 0.95f);
            }
            var clip = AudioClip.Create(name, count, 1, SfxSampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip CreateReactionBlastSfx(string name, float duration)
        {
            int count = (int)(SfxSampleRate * duration);
            float[] samples = new float[count];
            uint rng = 0x7A21C35Du;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SfxSampleRate;
                float norm = i / (float)count;
                float pop = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(920f, 220f, norm) * t) * Mathf.Exp(-t * 16f);
                float sparkle = Mathf.Sin(2f * Mathf.PI * 1680f * t) * Mathf.Exp(-t * 20f) * 0.40f;
                float noise = NextSignedFloat(ref rng) * Mathf.Exp(-t * 24f) * 0.30f;
                samples[i] = Mathf.Clamp((pop * 0.65f + sparkle + noise) * 0.90f, -0.95f, 0.95f);
            }
            var clip = AudioClip.Create(name, count, 1, SfxSampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip CreateUiPopupSfx(string name, float duration)
        {
            int count = (int)(SfxSampleRate * duration);
            float[] samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SfxSampleRate;
                float norm = i / (float)count;
                float freq = Mathf.Lerp(740f, 1180f, norm);
                float env = Mathf.Sin(Mathf.Clamp01(norm * 5f) * Mathf.PI * 0.5f) * (1f - norm);
                samples[i] = Mathf.Clamp(Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.55f, -0.95f, 0.95f);
            }
            var clip = AudioClip.Create(name, count, 1, SfxSampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static float NextSignedFloat(ref uint state)
        {
            state = state * 1664525u + 1013904223u;
            return ((state >> 8) / 8388608.0f) - 1.0f;
        }
    }
}

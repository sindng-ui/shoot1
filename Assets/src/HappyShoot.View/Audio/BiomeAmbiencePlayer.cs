using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Settings;

namespace HappyShoot.View.Audio
{
    /// <summary>
    /// Dedicated Biome Ambience Soundscape Bus using dual looping AudioSources with 0-GC equal-power crossfade.
    /// Automatically switches atmospheric loops across Hub Sanctuary and Acts 1-4 (including Endless biome rotation),
    /// scales by GameSettings.AmbienceVolume and mute state, and disposes owned procedural clips cleanly on destroy.
    /// </summary>
    public sealed class BiomeAmbiencePlayer : MonoBehaviour
    {
        private const float BaseAmbienceMixGain = 0.28f;

        public static BiomeAmbiencePlayer Instance { get; private set; }

        private AudioSource _sourceA;
        private AudioSource _sourceB;
        private bool _usingA = true;
        private bool _isCrossfading;
        private float _fadeTimer;
        private float _fadeDuration = 1.4f;
        private float _stateMultiplier = 1.0f;
        private float _effectiveVolume;
        private AmbienceBiomeKind _currentBiome = AmbienceBiomeKind.HubSanctuary;
        private bool _hasStarted;

        private readonly Dictionary<AmbienceBiomeKind, AudioClip> _clips = new Dictionary<AmbienceBiomeKind, AudioClip>(5);
        private readonly HashSet<AudioClip> _ownedProcedural = new HashSet<AudioClip>();

        public AmbienceBiomeKind CurrentBiome => _currentBiome;
        public float EffectiveVolume => _effectiveVolume;
        public bool IsPlaying => ActiveSource != null && ActiveSource.isPlaying;

        private AudioSource ActiveSource => _usingA ? _sourceA : _sourceB;
        private AudioSource InactiveSource => _usingA ? _sourceB : _sourceA;

        private void Awake()
        {
            if (Instance == null) Instance = this;
        }

        public void Initialize(AudioMixerGroup mixerGroup)
        {
            if (_sourceA == null) _sourceA = CreateSource("AmbienceSource_A", mixerGroup);
            if (_sourceB == null) _sourceB = CreateSource("AmbienceSource_B", mixerGroup);
            RecalculateEffectiveVolume();
        }

        private AudioSource CreateSource(string goName, AudioMixerGroup mixerGroup)
        {
            var go = new GameObject(goName);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.loop = true;
            src.playOnAwake = false;
            src.priority = 8;
            src.volume = 0f;
            if (mixerGroup != null) src.outputAudioMixerGroup = mixerGroup;
            return src;
        }

        public void SetBiome(GameAct act, float fadeSeconds = 1.4f)
        {
            AmbienceBiomeKind kind = act switch
            {
                GameAct.Act2 => AmbienceBiomeKind.Act2,
                GameAct.Act3 => AmbienceBiomeKind.Act3,
                GameAct.Act4 => AmbienceBiomeKind.Act4,
                _ => AmbienceBiomeKind.Act1
            };
            SetBiome(kind, fadeSeconds);
        }

        public void SetBiome(AmbienceBiomeKind kind, float fadeSeconds = 1.4f)
        {
            if (_sourceA == null || _sourceB == null) Initialize(null);

            if (_hasStarted && _currentBiome == kind && ActiveSource != null && ActiveSource.isPlaying)
            {
                RecalculateEffectiveVolume();
                ApplyVolumes(1f, 0f);
                return;
            }

            _currentBiome = kind;
            _hasStarted = true;
            AudioClip nextClip = GetOrCreateClip(kind);
            if (nextClip == null) return;

            RecalculateEffectiveVolume();

            var current = ActiveSource;
            if (!current.isPlaying || fadeSeconds <= 0.02f)
            {
                _isCrossfading = false;
                InactiveSource.Stop();
                InactiveSource.volume = 0f;
                current.clip = nextClip;
                current.Play();
                ApplyVolumes(1f, 0f);
                return;
            }

            var incoming = InactiveSource;
            incoming.clip = nextClip;
            incoming.volume = 0f;
            incoming.Play();

            _usingA = !_usingA;
            _fadeDuration = Mathf.Max(0.05f, fadeSeconds);
            _fadeTimer = 0f;
            _isCrossfading = true;
        }

        public void SetVolumeMultiplier(float stateMultiplier)
        {
            _stateMultiplier = Mathf.Clamp(stateMultiplier, 0f, 1.5f);
            RecalculateEffectiveVolume();
            if (!_isCrossfading)
            {
                ApplyVolumes(1f, 0f);
            }
        }

        public void Tick(float unscaledDt)
        {
            if (!_isCrossfading || unscaledDt <= 0f) return;

            _fadeTimer += unscaledDt;
            float t = Mathf.Clamp01(_fadeTimer / _fadeDuration);
            float inGain = Mathf.Sin(t * Mathf.PI * 0.5f);
            float outGain = Mathf.Cos(t * Mathf.PI * 0.5f);
            ApplyVolumes(inGain, outGain);

            if (t >= 1f)
            {
                _isCrossfading = false;
                var outgoing = InactiveSource;
                if (outgoing != null)
                {
                    outgoing.Stop();
                    outgoing.volume = 0f;
                }
                ApplyVolumes(1f, 0f);
            }
        }

        private void Update()
        {
            Tick(Time.unscaledDeltaTime);
        }

        private void RecalculateEffectiveVolume()
        {
            _effectiveVolume = GameSettings.IsMuted
                ? 0f
                : Mathf.Clamp01(GameSettings.AmbienceVolume * _stateMultiplier * BaseAmbienceMixGain);
        }

        private void ApplyVolumes(float inGain, float outGain)
        {
            if (ActiveSource != null) ActiveSource.volume = Mathf.Clamp01(inGain * _effectiveVolume);
            if (InactiveSource != null) InactiveSource.volume = Mathf.Clamp01(outGain * _effectiveVolume);
        }

        private AudioClip GetOrCreateClip(AmbienceBiomeKind kind)
        {
            if (_clips.TryGetValue(kind, out var cached) && cached != null) return cached;

            string resKey = $"Audio/Ambience/amb_{kind.ToString().ToLowerInvariant()}";
            var loaded = Resources.Load<AudioClip>(resKey);
            if (loaded != null)
            {
                _clips[kind] = loaded;
                return loaded;
            }

            var procedural = Phase11DAudioSynthHelper.CreateBiomeAmbienceLoop(kind);
            if (procedural != null)
            {
                _clips[kind] = procedural;
                _ownedProcedural.Add(procedural);
            }
            return procedural;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            foreach (var clip in _ownedProcedural)
            {
                if (clip != null)
                {
                    if (Application.isPlaying) Destroy(clip);
                    else DestroyImmediate(clip);
                }
            }
            _ownedProcedural.Clear();
            _clips.Clear();
        }
    }
}

using UnityEngine;
using UnityEngine.Audio;

namespace HappyShoot.View.Audio
{
    /// <summary>
    /// Dual-AudioSource equal-power BGM crossfade player driven by Time.unscaledDeltaTime (0-GC).
    /// Supports smooth pitch modulation (pause / tension) and AudioMixer or direct-volume routing.
    /// </summary>
    public class BgmCrossfadePlayer : MonoBehaviour
    {
        private AudioSource _sourceA;
        private AudioSource _sourceB;
        private bool _usingA = true;

        private float _fadeTimer = 0f;
        private float _fadeDuration = 0f;
        private bool _isCrossfading = false;

        private float _activeTrackBaseVol = 1.0f;
        private float _outgoingTrackBaseVol = 1.0f;
        private float _volumeMultiplier = 0.35f;
        private float _targetPitch = 1.0f;
        private float _currentPitch = 1.0f;

        public AudioClip ActiveClip => ActiveSource != null ? ActiveSource.clip : null;
        public bool IsPlaying => ActiveSource != null && ActiveSource.isPlaying;

        private AudioSource ActiveSource => _usingA ? _sourceA : _sourceB;
        private AudioSource InactiveSource => _usingA ? _sourceB : _sourceA;

        public void Initialize(AudioMixerGroup bgmGroup)
        {
            if (_sourceA == null)
            {
                _sourceA = CreateSource("BgmSource_A", bgmGroup);
            }
            if (_sourceB == null)
            {
                _sourceB = CreateSource("BgmSource_B", bgmGroup);
            }
        }

        public void SetMixerGroup(AudioMixerGroup bgmGroup)
        {
            if (_sourceA != null) _sourceA.outputAudioMixerGroup = bgmGroup;
            if (_sourceB != null) _sourceB.outputAudioMixerGroup = bgmGroup;
        }

        private AudioSource CreateSource(string goName, AudioMixerGroup bgmGroup)
        {
            var go = new GameObject(goName);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.loop = true;
            src.playOnAwake = false;
            src.priority = 0; // Highest priority so 32 SFX channels never steal BGM voice
            src.volume = 0f;
            if (bgmGroup != null) src.outputAudioMixerGroup = bgmGroup;
            return src;
        }

        public void CrossfadeTo(AudioClip nextClip, float trackBaseVolume = 1.0f, float fadeDuration = 0.8f)
        {
            if (nextClip == null || _sourceA == null || _sourceB == null) return;

            var current = ActiveSource;
            if (current.clip == nextClip && current.isPlaying)
            {
                _activeTrackBaseVol = Mathf.Clamp(trackBaseVolume, 0f, 1.5f);
                ApplyVolumes(1f, 0f);
                return;
            }

            if (!current.isPlaying || fadeDuration <= 0.02f)
            {
                _isCrossfading = false;
                InactiveSource.Stop();
                InactiveSource.volume = 0f;

                current.clip = nextClip;
                current.pitch = _currentPitch;
                _activeTrackBaseVol = Mathf.Clamp(trackBaseVolume, 0f, 1.5f);
                ApplyVolumes(1f, 0f);
                current.Play();
                return;
            }

            // Swap incoming source to the inactive slot and crossfade smoothly
            _outgoingTrackBaseVol = _activeTrackBaseVol;
            _activeTrackBaseVol = Mathf.Clamp(trackBaseVolume, 0f, 1.5f);

            var incoming = InactiveSource;
            incoming.clip = nextClip;
            incoming.pitch = _currentPitch;
            incoming.volume = 0f;
            incoming.Play();

            _usingA = !_usingA;
            _fadeDuration = fadeDuration;
            _fadeTimer = 0f;
            _isCrossfading = true;
        }

        public void StopAll()
        {
            _isCrossfading = false;
            if (_sourceA != null) { _sourceA.Stop(); _sourceA.volume = 0f; }
            if (_sourceB != null) { _sourceB.Stop(); _sourceB.volume = 0f; }
        }

        public void SetVolumeMultiplier(float multiplier)
        {
            _volumeMultiplier = Mathf.Clamp(multiplier, 0f, 1.5f);
            if (!_isCrossfading)
            {
                ApplyVolumes(1f, 0f);
            }
        }

        public void SetTargetPitch(float pitch)
        {
            _targetPitch = Mathf.Clamp(pitch, 0.5f, 1.35f);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            if (Mathf.Abs(_currentPitch - _targetPitch) > 0.001f)
            {
                _currentPitch = Mathf.MoveTowards(_currentPitch, _targetPitch, dt * 1.4f);
                if (_sourceA != null) _sourceA.pitch = _currentPitch;
                if (_sourceB != null) _sourceB.pitch = _currentPitch;
            }

            if (!_isCrossfading) return;

            _fadeTimer += dt;
            float t = Mathf.Clamp01(_fadeTimer / Mathf.Max(0.01f, _fadeDuration));
            // Equal-power fade curves keep perceived loudness constant during transition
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

        private void ApplyVolumes(float inGain, float outGain)
        {
            var active = ActiveSource;
            var inactive = InactiveSource;
            if (active != null)
            {
                active.volume = Mathf.Clamp01(inGain * _activeTrackBaseVol * _volumeMultiplier);
            }
            if (inactive != null)
            {
                inactive.volume = Mathf.Clamp01(outGain * _outgoingTrackBaseVol * _volumeMultiplier);
            }
        }
    }
}

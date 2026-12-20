using System;
using System.Collections.Generic;
using UnityEngine;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Session;

namespace HappyShoot.View.Audio
{
    /// <summary>
    /// Master Zero-GC Sound Manager with 16-channel AudioSource pooling, procedural audio clips,
    /// BGM loop playback, and smart sound debouncing for high-frequency combat events.
    /// </summary>
    public class SoundManagerView : MonoBehaviour
    {
        private const int SfxPoolSize = 32; // Expanded for mass-piercing simultaneous multi-hits
        private const int MaxHitsPerFrame = 4; // 한 프레임당 최대 피격음 개수 캡핑 (100마리 피격 시 과밀/소리 찢어짐 원천 차단)
        private const float DefaultDebounceTime = 0.02f;

        private readonly AudioSource[] _sfxSources = new AudioSource[SfxPoolSize];
        private int _currentSourceIndex = 0;
        private int _lastHitFrame = -1;
        private int _currentFrameHitCount = 0;

        private AudioSource _bgmSource;
        private AudioClip _bgmClip;
        private float _bgmStateMultiplier = 1.0f;
        private EventBus _eventBus;

        private readonly Dictionary<SoundEffectType, AudioClip> _clipCache = new Dictionary<SoundEffectType, AudioClip>();
        private readonly Dictionary<SoundEffectType, float> _lastPlayTimes = new Dictionary<SoundEffectType, float>();

        public void Initialize(EventBus eventBus)
        {
            EnsureAudioSources();
            PreloadProceduralClips();
            BindEventBus(eventBus);
            PlayBgm();
        }

        private void EnsureAudioSources()
        {
            // Create BGM source (priority 0 prevents voice stealing by 32 SFX channels)
            if (_bgmSource == null)
            {
                var bgmGo = new GameObject("BgmSource");
                bgmGo.transform.SetParent(transform, false);
                _bgmSource = bgmGo.AddComponent<AudioSource>();
                _bgmSource.loop = true;
                _bgmSource.playOnAwake = false;
                _bgmSource.priority = 0;
                _bgmSource.volume = 0.35f;
            }

            // Create SFX pool (32 channels)
            var sfxRoot = new GameObject("SfxPool");
            sfxRoot.transform.SetParent(transform, false);
            for (int i = 0; i < SfxPoolSize; i++)
            {
                var srcGo = new GameObject($"SfxSource_{i}");
                srcGo.transform.SetParent(sfxRoot.transform, false);
                var src = srcGo.AddComponent<AudioSource>();
                src.playOnAwake = false;
                _sfxSources[i] = src;
            }
        }

        private void PreloadProceduralClips()
        {
            foreach (SoundEffectType type in Enum.GetValues(typeof(SoundEffectType)))
            {
                if (!_clipCache.ContainsKey(type))
                {
                    _clipCache[type] = ProceduralAudioHelper.CreateSoundEffect(type);
                }
            }
        }

        public void BindEventBus(EventBus eventBus)
        {
            _eventBus = eventBus;
            if (_eventBus == null) return;

            _eventBus.Subscribe<PlaySoundEvent>(OnPlaySound);
            _eventBus.Subscribe<PlayBgmEvent>(OnPlayBgm);
            _eventBus.Subscribe<StopBgmEvent>(OnStopBgm);

            // Gameplay reactive audio hooks (named handlers so OnDestroy unsubscribes cleanly with 0 leaks)
            _eventBus.Subscribe<MonsterDamagedEvent>(OnMonsterDamaged);
            _eventBus.Subscribe<MonsterDiedEvent>(OnMonsterDied);
            _eventBus.Subscribe<ExpGainedEvent>(OnExpGained);
            _eventBus.Subscribe<PlayerLevelUpEvent>(OnPlayerLevelUp);
            _eventBus.Subscribe<SkillEvolvedEvent>(OnSkillEvolved);
            _eventBus.Subscribe<BossSpawnedEvent>(OnBossSpawned);
            _eventBus.Subscribe<GroundStompExecutedEvent>(OnGroundStompExecuted);
            _eventBus.Subscribe<EarthshakerExecutedEvent>(OnEarthshakerExecuted);
            _eventBus.Subscribe<TreasureChestOpenedEvent>(OnTreasureChestOpened);
            _eventBus.Subscribe<PlayerDamagedEvent>(OnPlayerDamaged);
            _eventBus.Subscribe<PlayerDiedEvent>(OnPlayerDied);
            _eventBus.Subscribe<GameStateChangedEvent>(OnGameStateChanged);

            Domain.Settings.GameSettings.OnSettingsChanged += ApplySettingsVolume;
        }

        private void OnMonsterDamaged(MonsterDamagedEvent evt) => HandleMonsterDamagedAudio(evt.IsCritical, evt.DamageType);
        private void OnMonsterDied(MonsterDiedEvent evt) => PlaySfx(SoundEffectType.MonsterDeath, 0.50f, 0.03f);
        private void OnExpGained(ExpGainedEvent evt) => PlaySfx(SoundEffectType.GemCollect, 0.35f, 0.02f);
        private void OnPlayerLevelUp(PlayerLevelUpEvent evt) => PlaySfx(SoundEffectType.LevelUp, 0.9f, 0.2f);
        private void OnSkillEvolved(SkillEvolvedEvent evt) => PlaySfx(SoundEffectType.WeaponEvolve, 1.0f, 0.3f);
        private void OnBossSpawned(BossSpawnedEvent evt) => PlaySfx(SoundEffectType.BossSpawn, 1.0f, 0.5f);
        private void OnGroundStompExecuted(GroundStompExecutedEvent evt) => PlaySfx(SoundEffectType.GroundStomp, 0.95f, 0.08f);
        private void OnEarthshakerExecuted(EarthshakerExecutedEvent evt) => PlaySfx(SoundEffectType.GroundStomp, 1.0f, 0.08f);
        private void OnTreasureChestOpened(TreasureChestOpenedEvent evt) => PlaySfx(SoundEffectType.ChestOpen, 0.85f, 0.2f);
        private void OnPlayerDamaged(PlayerDamagedEvent evt) => PlaySfx(SoundEffectType.PlayerHurt, 0.8f, 0.1f);
        private void OnPlayerDied(PlayerDiedEvent evt)
        {
            PlaySfx(SoundEffectType.GameOver, 1.0f, 0.5f);
            _bgmStateMultiplier = 0.28f;
            ApplySettingsVolume();
        }

        private int _lastBurnDotFrame = -1;
        private int _lastShockDotFrame = -1;

        private void HandleMonsterDamagedAudio(bool isCritical, DamageType damageType)
        {
            int currentFrame = Time.frameCount;

            // 1. Elemental DoT Damage Handling (Dedicated audio throttled to max 1 per frame)
            if (damageType == DamageType.BurnDot)
            {
                if (_lastBurnDotFrame != currentFrame)
                {
                    _lastBurnDotFrame = currentFrame;
                    PlaySfx(SoundEffectType.BurnTick, 0.40f, 0.06f);
                }
                return;
            }
            if (damageType == DamageType.ShockDot)
            {
                if (_lastShockDotFrame != currentFrame)
                {
                    _lastShockDotFrame = currentFrame;
                    PlaySfx(SoundEffectType.ShockTick, 0.45f, 0.07f);
                }
                return;
            }

            // 2. Direct Hit Damage Handling
            if (_lastHitFrame != currentFrame)
            {
                _lastHitFrame = currentFrame;
                _currentFrameHitCount = 0;
            }

            // Frame-level cap: max 4 hits per frame to prevent audio clutter when hitting 50-100 mobs
            if (_currentFrameHitCount >= MaxHitsPerFrame)
            {
                return;
            }

            _currentFrameHitCount++;

            float baseVol = isCritical ? 1.0f : 0.85f;
            float volume = baseVol * (1.0f - (_currentFrameHitCount - 1) * 0.04f);

            // Play distinctive sound based on damage source!
            switch (damageType)
            {
                case DamageType.Arrow:
                    PlaySfx(SoundEffectType.ArrowHit, volume, 0.09f); // Sharp piercing thwip snap!
                    break;
                case DamageType.WindGlaive:
                    PlaySfx(SoundEffectType.WindGlaiveHit, volume * 0.95f, 0.07f); // Razor whirlwind slice
                    break;
                case DamageType.StellarRain:
                    PlaySfx(SoundEffectType.StellarRainHit, volume * 0.90f, 0.07f); // Sparkling crystal chime
                    break;
                case DamageType.Fireball:
                    PlaySfx(SoundEffectType.FireballHit, volume, 0.05f); // Fiery magma explosion boom
                    break;
                default:
                    PlaySfx(SoundEffectType.MonsterHit, volume, 0.04f); // Solid melee punch/slash
                    break;
            }
        }

        private void OnDestroy()
        {
            Domain.Settings.GameSettings.OnSettingsChanged -= ApplySettingsVolume;

            if (_eventBus != null)
            {
                _eventBus.Unsubscribe<PlaySoundEvent>(OnPlaySound);
                _eventBus.Unsubscribe<PlayBgmEvent>(OnPlayBgm);
                _eventBus.Unsubscribe<StopBgmEvent>(OnStopBgm);
                _eventBus.Unsubscribe<MonsterDamagedEvent>(OnMonsterDamaged);
                _eventBus.Unsubscribe<MonsterDiedEvent>(OnMonsterDied);
                _eventBus.Unsubscribe<ExpGainedEvent>(OnExpGained);
                _eventBus.Unsubscribe<PlayerLevelUpEvent>(OnPlayerLevelUp);
                _eventBus.Unsubscribe<SkillEvolvedEvent>(OnSkillEvolved);
                _eventBus.Unsubscribe<BossSpawnedEvent>(OnBossSpawned);
                _eventBus.Unsubscribe<GroundStompExecutedEvent>(OnGroundStompExecuted);
                _eventBus.Unsubscribe<EarthshakerExecutedEvent>(OnEarthshakerExecuted);
                _eventBus.Unsubscribe<TreasureChestOpenedEvent>(OnTreasureChestOpened);
                _eventBus.Unsubscribe<PlayerDamagedEvent>(OnPlayerDamaged);
                _eventBus.Unsubscribe<PlayerDiedEvent>(OnPlayerDied);
                _eventBus.Unsubscribe<GameStateChangedEvent>(OnGameStateChanged);
            }

            foreach (var kvp in _clipCache)
            {
                if (kvp.Value != null) Destroy(kvp.Value);
            }
            _clipCache.Clear();

            if (_bgmClip != null)
            {
                Destroy(_bgmClip);
                _bgmClip = null;
            }
        }

        private void ApplySettingsVolume()
        {
            if (_bgmSource != null)
            {
                _bgmSource.volume = Domain.Settings.GameSettings.IsMuted
                    ? 0f
                    : (Domain.Settings.GameSettings.BgmVolume * 0.35f * _bgmStateMultiplier);
            }
        }

        public void PlaySfx(SoundEffectType type, float volume = 1.0f, float debounceSeconds = DefaultDebounceTime)
        {
            if (Domain.Settings.GameSettings.IsMuted || Domain.Settings.GameSettings.SfxVolume <= 0.001f)
            {
                return;
            }

            float now = Time.unscaledTime;
            if (_lastPlayTimes.TryGetValue(type, out float lastTime) && (now - lastTime < debounceSeconds))
            {
                return; // Debounce rapid triggers
            }
            _lastPlayTimes[type] = now;

            if (_clipCache.TryGetValue(type, out var clip) && clip != null)
            {
                var src = _sfxSources[_currentSourceIndex];
                _currentSourceIndex = (_currentSourceIndex + 1) % SfxPoolSize;

                src.clip = clip;
                src.volume = Mathf.Clamp01(volume * Domain.Settings.GameSettings.SfxVolume);

                // Add subtle pitch variation for high-frequency hit juice (eliminates robotic sound)
                if (type == SoundEffectType.MonsterHit || type == SoundEffectType.MonsterDeath)
                {
                    src.pitch = UnityEngine.Random.Range(0.90f, 1.15f);
                }
                else
                {
                    src.pitch = 1.0f;
                }

                src.Play();
            }
        }

        public void PlayBgm()
        {
            if (_bgmSource == null) return;

            if (_bgmClip == null)
            {
                _bgmClip = ProceduralAudioHelper.CreateRetroBgmTrack();
            }
            _bgmSource.clip = _bgmClip;
            _bgmStateMultiplier = 1.0f;
            ApplySettingsVolume();
            _bgmSource.Play();
        }

        private void OnPlaySound(PlaySoundEvent evt)
        {
            PlaySfx(evt.SoundType, evt.Volume);
        }

        private void OnPlayBgm(PlayBgmEvent evt)
        {
            if (_bgmSource != null)
            {
                _bgmStateMultiplier = Mathf.Clamp(evt.Volume, 0f, 1.5f);
                ApplySettingsVolume();
                if (!_bgmSource.isPlaying) _bgmSource.Play();
            }
        }

        private void OnStopBgm(StopBgmEvent evt)
        {
            if (_bgmSource != null)
            {
                _bgmSource.Stop();
            }
        }

        private void OnGameStateChanged(GameStateChangedEvent evt)
        {
            if (_bgmSource == null) return;

            if (evt.NewState == GameState.Paused)
            {
                _bgmSource.pitch = 0.8f;
                _bgmStateMultiplier = 0.45f;
                ApplySettingsVolume();
            }
            else if (evt.NewState == GameState.Playing)
            {
                _bgmSource.pitch = 1.0f;
                _bgmStateMultiplier = 1.0f;
                ApplySettingsVolume();
            }
            else if (evt.NewState == GameState.Victory)
            {
                PlaySfx(SoundEffectType.Victory, 1.0f, 0.5f);
            }
        }
    }
}

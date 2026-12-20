using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Session;

namespace HappyShoot.View.Audio
{
    /// <summary>
    /// Master Zero-GC Sound Manager with 32-channel SFX pool + 4-channel UI pool,
    /// Unity AudioMixer bus routing (Master/BGM/SFX/UI), dual-source BGM crossfading,
    /// ScriptableObject AudioPackCatalog swap support, and Low-HP / Rush tension audio.
    /// </summary>
    public class SoundManagerView : MonoBehaviour
    {
        private const int SfxPoolSize = 32;
        private const int UiSfxPoolSize = 4;
        private const int MaxHitsPerFrame = 4;
        private const float DefaultDebounceTime = 0.02f;

        private const string ParamMasterDb = "MasterVolumeDb";
        private const string ParamBgmDb = "BgmVolumeDb";
        private const string ParamSfxDb = "SfxVolumeDb";
        private const string ParamUiDb = "UiVolumeDb";

        private readonly AudioSource[] _sfxSources = new AudioSource[SfxPoolSize];
        private readonly AudioSource[] _uiSources = new AudioSource[UiSfxPoolSize];
        private int _currentSourceIndex = 0;
        private int _currentUiSourceIndex = 0;
        private int _lastHitFrame = -1;
        private int _currentFrameHitCount = 0;
        private int _lastBurnDotFrame = -1;
        private int _lastShockDotFrame = -1;

        private AudioPackCatalogAsset _catalog;
        private AudioMixer _audioMixer;
        private AudioMixerGroup _bgmGroup;
        private AudioMixerGroup _sfxGroup;
        private AudioMixerGroup _uiGroup;
        private AudioMixerSnapshot _normalSnapshot;
        private AudioMixerSnapshot _pausedSnapshot;

        private BgmCrossfadePlayer _bgmPlayer;
        private BgmTrackType _currentBgmTrack = BgmTrackType.TitleMenu;
        private bool _hasExplicitModeBgm = false;
        private float _bgmStateMultiplier = 1.0f;
        private GameState _currentGameState = GameState.None;

        // Bonus 2: Tension Dynamic Audio (Low-HP < 25% heartbeat + Rush BGM pitch boost)
        private PlayerEntity _trackedPlayer;
        private bool _eventHighTension = false;
        private bool _lowHpTension = false;
        private float _heartbeatTimer = 0f;

        private EventBus _eventBus;

        private readonly Dictionary<SoundEffectType, AudioClip> _clipCache = new Dictionary<SoundEffectType, AudioClip>(32);
        private readonly Dictionary<BgmTrackType, AudioClip> _bgmCache = new Dictionary<BgmTrackType, AudioClip>(8);
        private readonly Dictionary<SoundEffectType, float> _lastPlayTimes = new Dictionary<SoundEffectType, float>(32);
        private readonly HashSet<AudioClip> _ownedProceduralClips = new HashSet<AudioClip>();

        public static SoundManagerView Instance { get; private set; }

        private void Awake()
        {
            if (Instance == null) Instance = this;
        }

        public void Initialize(EventBus eventBus)
        {
            LoadCatalogAndMixer();
            EnsureAudioSources();
            PreloadAudioClips();
            BindEventBus(eventBus);
            ApplySettingsVolume();
            PlayBgm(BgmTrackType.TitleMenu, 0.85f, 0.35f);
        }

        public void BindPlayer(PlayerEntity player)
        {
            _trackedPlayer = player;
            _lowHpTension = false;
            _heartbeatTimer = 0f;
            RefreshBgmPitch();
        }

        private void LoadCatalogAndMixer()
        {
            _catalog = Resources.Load<AudioPackCatalogAsset>("Audio/AudioPackCatalog");
            if (_catalog != null)
            {
                _catalog.RebuildLookup();
                _audioMixer = _catalog.MasterMixer;
                _bgmGroup = _catalog.BgmGroup;
                _sfxGroup = _catalog.SfxGroup;
                _uiGroup = _catalog.UiGroup;
                _normalSnapshot = _catalog.NormalSnapshot;
                _pausedSnapshot = _catalog.PausedSnapshot;
            }

            if (_audioMixer == null)
            {
                _audioMixer = Resources.Load<AudioMixer>("Audio/HappyShootMixer");
            }

            if (_audioMixer != null)
            {
                if (_bgmGroup == null) _bgmGroup = FindFirstGroup(_audioMixer, "BGM");
                if (_sfxGroup == null) _sfxGroup = FindFirstGroup(_audioMixer, "SFX");
                if (_uiGroup == null) _uiGroup = FindFirstGroup(_audioMixer, "UI");
                if (_normalSnapshot == null) _normalSnapshot = _audioMixer.FindSnapshot("Normal");
                if (_pausedSnapshot == null) _pausedSnapshot = _audioMixer.FindSnapshot("Paused");
            }
        }

        private static AudioMixerGroup FindFirstGroup(AudioMixer mixer, string name)
        {
            var groups = mixer.FindMatchingGroups(name);
            return (groups != null && groups.Length > 0) ? groups[0] : null;
        }

        private void EnsureAudioSources()
        {
            if (_bgmPlayer == null)
            {
                var bgmGo = new GameObject("BgmCrossfadePlayer");
                bgmGo.transform.SetParent(transform, false);
                _bgmPlayer = bgmGo.AddComponent<BgmCrossfadePlayer>();
                _bgmPlayer.Initialize(_bgmGroup);
            }

            var sfxRoot = new GameObject("SfxPool");
            sfxRoot.transform.SetParent(transform, false);
            for (int i = 0; i < SfxPoolSize; i++)
            {
                var srcGo = new GameObject($"SfxSource_{i}");
                srcGo.transform.SetParent(sfxRoot.transform, false);
                var src = srcGo.AddComponent<AudioSource>();
                src.playOnAwake = false;
                if (_sfxGroup != null) src.outputAudioMixerGroup = _sfxGroup;
                _sfxSources[i] = src;
            }

            var uiRoot = new GameObject("UiSfxPool");
            uiRoot.transform.SetParent(transform, false);
            for (int i = 0; i < UiSfxPoolSize; i++)
            {
                var srcGo = new GameObject($"UiSfxSource_{i}");
                srcGo.transform.SetParent(uiRoot.transform, false);
                var src = srcGo.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.priority = 16;
                if (_uiGroup != null) src.outputAudioMixerGroup = _uiGroup;
                _uiSources[i] = src;
            }
        }

        private void PreloadAudioClips()
        {
            foreach (SoundEffectType type in Enum.GetValues(typeof(SoundEffectType)))
            {
                if (_clipCache.ContainsKey(type)) continue;
                AudioClip clip = ResolveSfxClip(type);
                if (clip != null) _clipCache[type] = clip;
            }

            foreach (BgmTrackType track in Enum.GetValues(typeof(BgmTrackType)))
            {
                if (_bgmCache.ContainsKey(track)) continue;
                AudioClip clip = ResolveBgmClip(track);
                if (clip != null) _bgmCache[track] = clip;
            }
        }

        private AudioClip ResolveSfxClip(SoundEffectType type)
        {
            if (_catalog != null && _catalog.TryGetSfxEntry(type, out var entry) && entry.Clip != null)
            {
                return entry.Clip;
            }

            string resPath = $"Audio/SFX/sfx_{type.ToString().ToLowerInvariant()}";
            var loaded = Resources.Load<AudioClip>(resPath);
            if (loaded != null) return loaded;

            var procedural = ProceduralAudioHelper.CreateSoundEffect(type);
            if (procedural != null) _ownedProceduralClips.Add(procedural);
            return procedural;
        }

        private AudioClip ResolveBgmClip(BgmTrackType track)
        {
            if (_catalog != null && _catalog.TryGetBgmEntry(track, out var entry) && entry.Clip != null)
            {
                return entry.Clip;
            }

            string resKey = GetBgmResourceKey(track);
            if (!string.IsNullOrEmpty(resKey))
            {
                var loaded = Resources.Load<AudioClip>($"Audio/BGM/{resKey}");
                if (loaded != null) return loaded;
            }

            // Fallback to Act1Battle asset or procedural retro track
            if (track != BgmTrackType.Act1Battle)
            {
                var fallbackBattle = Resources.Load<AudioClip>("Audio/BGM/bgm_act1_battle");
                if (fallbackBattle != null) return fallbackBattle;
            }

            var procedural = ProceduralAudioHelper.CreateRetroBgmTrack();
            if (procedural != null) _ownedProceduralClips.Add(procedural);
            return procedural;
        }

        private static string GetBgmResourceKey(BgmTrackType track)
        {
            switch (track)
            {
                case BgmTrackType.TitleMenu: return "bgm_title";
                case BgmTrackType.Act1Battle: return "bgm_act1_battle";
                case BgmTrackType.BossBattle: return "bgm_boss_battle";
                case BgmTrackType.Act2Bastion: return "bgm_act2_bastion";
                case BgmTrackType.Act2Escape: return "bgm_act2_escape";
                case BgmTrackType.SideScrollRush: return "bgm_sidescroll_rush";
                case BgmTrackType.Victory: return "bgm_title";
                case BgmTrackType.GameOver: return "bgm_title";
                default: return "bgm_act1_battle";
            }
        }

        public void BindEventBus(EventBus eventBus)
        {
            _eventBus = eventBus;
            if (_eventBus == null) return;

            _eventBus.Subscribe<PlaySoundEvent>(OnPlaySound);
            _eventBus.Subscribe<PlayBgmEvent>(OnPlayBgm);
            _eventBus.Subscribe<StopBgmEvent>(OnStopBgm);
            _eventBus.Subscribe<SetBgmTensionEvent>(OnSetBgmTension);

            _eventBus.Subscribe<MonsterDamagedEvent>(OnMonsterDamaged);
            _eventBus.Subscribe<MonsterDiedEvent>(OnMonsterDied);
            _eventBus.Subscribe<ExpGainedEvent>(OnExpGained);
            _eventBus.Subscribe<PlayerLevelUpEvent>(OnPlayerLevelUp);
            _eventBus.Subscribe<SkillEvolvedEvent>(OnSkillEvolved);
            _eventBus.Subscribe<BossSpawnedEvent>(OnBossSpawned);
            _eventBus.Subscribe<BossDiedEvent>(OnBossDied);
            _eventBus.Subscribe<GroundStompExecutedEvent>(OnGroundStompExecuted);
            _eventBus.Subscribe<EarthshakerExecutedEvent>(OnEarthshakerExecuted);
            _eventBus.Subscribe<TreasureChestOpenedEvent>(OnTreasureChestOpened);
            _eventBus.Subscribe<PlayerDamagedEvent>(OnPlayerDamaged);
            _eventBus.Subscribe<PlayerDiedEvent>(OnPlayerDied);
            _eventBus.Subscribe<GameStateChangedEvent>(OnGameStateChanged);

            Domain.Settings.GameSettings.OnSettingsChanged += ApplySettingsVolume;
        }

        private void Update()
        {
            if (_currentGameState != GameState.Playing || _trackedPlayer == null || _trackedPlayer.IsDead)
            {
                if (_lowHpTension)
                {
                    _lowHpTension = false;
                    RefreshBgmPitch();
                }
                return;
            }

            float maxHp = Mathf.Max(1f, _trackedPlayer.Stats.MaxHealth);
            float hpRatio = _trackedPlayer.CurrentHealth / maxHp;
            bool shouldBeLowHp = hpRatio > 0f && hpRatio < 0.25f;

            if (shouldBeLowHp != _lowHpTension)
            {
                _lowHpTension = shouldBeLowHp;
                _heartbeatTimer = 0.05f;
                RefreshBgmPitch();
            }

            if (_lowHpTension)
            {
                _heartbeatTimer -= Time.unscaledDeltaTime;
                if (_heartbeatTimer <= 0f)
                {
                    float urgency = Mathf.Clamp01(1f - (hpRatio / 0.25f));
                    _heartbeatTimer = Mathf.Lerp(0.95f, 0.62f, urgency);
                    PlaySfx(SoundEffectType.HeartbeatLowHp, Mathf.Lerp(0.45f, 0.78f, urgency), 0.35f);
                }
            }
        }

        private void OnMonsterDamaged(MonsterDamagedEvent evt) => HandleMonsterDamagedAudio(evt.IsCritical, evt.DamageType);
        private void OnMonsterDied(MonsterDiedEvent evt) => PlaySfx(SoundEffectType.MonsterDeath, 0.48f, 0.03f);
        private void OnExpGained(ExpGainedEvent evt) => PlaySfx(SoundEffectType.GemCollect, 0.35f, 0.025f);
        private void OnPlayerLevelUp(PlayerLevelUpEvent evt) => PlaySfx(SoundEffectType.LevelUp, 0.9f, 0.2f);
        private void OnSkillEvolved(SkillEvolvedEvent evt) => PlaySfx(SoundEffectType.WeaponEvolve, 1.0f, 0.3f);
        private void OnGroundStompExecuted(GroundStompExecutedEvent evt) => PlaySfx(SoundEffectType.GroundStomp, 0.95f, 0.08f);
        private void OnEarthshakerExecuted(EarthshakerExecutedEvent evt) => PlaySfx(SoundEffectType.GroundStomp, 1.0f, 0.08f);
        private void OnTreasureChestOpened(TreasureChestOpenedEvent evt) => PlaySfx(SoundEffectType.ChestOpen, 0.85f, 0.2f);
        private void OnPlayerDamaged(PlayerDamagedEvent evt) => PlaySfx(SoundEffectType.PlayerHurt, 0.82f, 0.1f);

        private void OnBossSpawned(BossSpawnedEvent evt)
        {
            PlaySfx(SoundEffectType.BossRoar, 1.0f, 0.5f);
            PlaySfx(SoundEffectType.BossSpawn, 0.85f, 0.5f);
            if (_currentBgmTrack != BgmTrackType.Act2Bastion && _currentBgmTrack != BgmTrackType.Act2Escape && _currentBgmTrack != BgmTrackType.SideScrollRush)
            {
                PlayBgm(BgmTrackType.BossBattle, 1.0f, 0.9f);
            }
        }

        private void OnBossDied(BossDiedEvent evt)
        {
            if (_currentGameState == GameState.Playing && _currentBgmTrack == BgmTrackType.BossBattle)
            {
                PlayBgm(BgmTrackType.Act1Battle, 0.95f, 1.1f);
            }
        }

        private void OnPlayerDied(PlayerDiedEvent evt)
        {
            _eventHighTension = false;
            _lowHpTension = false;
            PlaySfx(SoundEffectType.GameOver, 1.0f, 0.5f);
            _bgmStateMultiplier = 0.28f;
            RefreshBgmPitch();
            ApplySettingsVolume();
        }

        private void OnSetBgmTension(SetBgmTensionEvent evt)
        {
            _eventHighTension = evt.IsHighTension;
            RefreshBgmPitch();
        }

        private void HandleMonsterDamagedAudio(bool isCritical, DamageType damageType)
        {
            int currentFrame = Time.frameCount;

            if (damageType == DamageType.BurnDot)
            {
                if (_lastBurnDotFrame != currentFrame)
                {
                    _lastBurnDotFrame = currentFrame;
                    PlaySfx(SoundEffectType.BurnTick, 0.38f, 0.06f);
                }
                return;
            }
            if (damageType == DamageType.ShockDot)
            {
                if (_lastShockDotFrame != currentFrame)
                {
                    _lastShockDotFrame = currentFrame;
                    PlaySfx(SoundEffectType.ShockTick, 0.42f, 0.07f);
                }
                return;
            }

            if (_lastHitFrame != currentFrame)
            {
                _lastHitFrame = currentFrame;
                _currentFrameHitCount = 0;
            }

            if (_currentFrameHitCount >= MaxHitsPerFrame) return;
            _currentFrameHitCount++;

            float baseVol = isCritical ? 0.95f : 0.80f;
            float volume = baseVol * (1.0f - (_currentFrameHitCount - 1) * 0.05f);

            switch (damageType)
            {
                case DamageType.Arrow:
                    PlaySfx(SoundEffectType.ArrowHit, volume, 0.08f);
                    break;
                case DamageType.WindGlaive:
                    PlaySfx(SoundEffectType.WindGlaiveHit, volume * 0.92f, 0.07f);
                    break;
                case DamageType.StellarRain:
                    PlaySfx(SoundEffectType.StellarRainHit, volume * 0.88f, 0.07f);
                    break;
                case DamageType.Fireball:
                    PlaySfx(SoundEffectType.FireballHit, volume, 0.05f);
                    break;
                default:
                    PlaySfx(SoundEffectType.MonsterHit, volume, 0.04f);
                    break;
            }

            if (isCritical)
            {
                PlaySfx(SoundEffectType.CritHit, 0.72f, 0.06f);
            }
        }

        private void ApplySettingsVolume()
        {
            bool muted = Domain.Settings.GameSettings.IsMuted;
            float bgmSetting = muted ? 0f : Domain.Settings.GameSettings.BgmVolume;
            float sfxSetting = muted ? 0f : Domain.Settings.GameSettings.SfxVolume;

            if (_audioMixer != null)
            {
                _audioMixer.SetFloat(ParamMasterDb, muted ? -80f : 0f);
                _audioMixer.SetFloat(ParamBgmDb, LinearToDb(bgmSetting * _bgmStateMultiplier));
                _audioMixer.SetFloat(ParamSfxDb, LinearToDb(sfxSetting));
                _audioMixer.SetFloat(ParamUiDb, LinearToDb(sfxSetting));

                // When routed through AudioMixer, keep source gain clean (0.42 baseline headroom)
                _bgmPlayer?.SetVolumeMultiplier(muted ? 0f : 0.42f);
            }
            else
            {
                _bgmPlayer?.SetVolumeMultiplier(bgmSetting * 0.38f * _bgmStateMultiplier);
            }
        }

        private static float LinearToDb(float linear)
        {
            if (linear <= 0.0001f) return -80f;
            return Mathf.Clamp(20f * Mathf.Log10(linear), -80f, 0f);
        }

        private void RefreshBgmPitch()
        {
            if (_bgmPlayer == null) return;
            if (_currentGameState == GameState.Paused)
            {
                _bgmPlayer.SetTargetPitch(0.84f);
                return;
            }

            bool highTension = _eventHighTension || _lowHpTension;
            _bgmPlayer.SetTargetPitch(highTension ? 1.045f : 1.0f);
        }

        private static bool IsUiSound(SoundEffectType type)
        {
            return type == SoundEffectType.UiClick
                || type == SoundEffectType.LevelUp
                || type == SoundEffectType.WeaponEvolve
                || type == SoundEffectType.ChestOpen
                || type == SoundEffectType.Victory
                || type == SoundEffectType.GameOver;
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
                return;
            }
            _lastPlayTimes[type] = now;

            AudioClip clip = null;
            float entryVol = 1.0f;
            float pitchMin = 0.94f;
            float pitchMax = 1.06f;
            bool isUi = IsUiSound(type);

            if (_catalog != null && _catalog.TryGetSfxEntry(type, out var entry))
            {
                clip = _catalog.PickSfxClip(entry);
                entryVol = entry.BaseVolume > 0f ? entry.BaseVolume : 1.0f;
                pitchMin = entry.PitchMin;
                pitchMax = entry.PitchMax;
                isUi = entry.IsUi || isUi;
            }

            if (clip == null)
            {
                _clipCache.TryGetValue(type, out clip);
            }
            if (clip == null) return;

            AudioSource src;
            if (isUi)
            {
                src = _uiSources[_currentUiSourceIndex];
                _currentUiSourceIndex = (_currentUiSourceIndex + 1) % UiSfxPoolSize;
            }
            else
            {
                src = _sfxSources[_currentSourceIndex];
                _currentSourceIndex = (_currentSourceIndex + 1) % SfxPoolSize;
            }

            if (src == null) return;

            float gainScale = _audioMixer != null ? 1.0f : Domain.Settings.GameSettings.SfxVolume;
            src.clip = clip;
            src.volume = Mathf.Clamp01(volume * entryVol * gainScale);

            if (!isUi && (type == SoundEffectType.MonsterHit || type == SoundEffectType.MonsterDeath || type == SoundEffectType.CritHit || type == SoundEffectType.ArrowHit || type == SoundEffectType.FireballHit || type == SoundEffectType.SlashAttack))
            {
                src.pitch = UnityEngine.Random.Range(pitchMin, pitchMax);
            }
            else
            {
                src.pitch = 1.0f;
            }

            src.Play();
        }

        public void PlayBgm(BgmTrackType track = BgmTrackType.Act1Battle, float volume = 1.0f, float fadeDuration = 0.8f)
        {
            if (_bgmPlayer == null) return;

            _currentBgmTrack = track;
            if (!_bgmCache.TryGetValue(track, out var clip) || clip == null)
            {
                clip = ResolveBgmClip(track);
                if (clip != null) _bgmCache[track] = clip;
            }

            float trackBaseVol = volume;
            if (_catalog != null && _catalog.TryGetBgmEntry(track, out var entry) && entry.BaseVolume > 0f)
            {
                trackBaseVol *= entry.BaseVolume;
            }

            _bgmStateMultiplier = 1.0f;
            ApplySettingsVolume();
            RefreshBgmPitch();
            _bgmPlayer.CrossfadeTo(clip, trackBaseVol, fadeDuration);
        }

        private void OnPlaySound(PlaySoundEvent evt)
        {
            PlaySfx(evt.SoundType, evt.Volume);
        }

        private void OnPlayBgm(PlayBgmEvent evt)
        {
            if (evt.TrackType.HasValue)
            {
                _hasExplicitModeBgm = evt.TrackType.Value == BgmTrackType.Act2Bastion
                    || evt.TrackType.Value == BgmTrackType.Act2Escape
                    || evt.TrackType.Value == BgmTrackType.SideScrollRush;
                PlayBgm(evt.TrackType.Value, evt.Volume, evt.FadeDuration);
                return;
            }

            if (!string.IsNullOrEmpty(evt.BgmTrackName) && Enum.TryParse(evt.BgmTrackName, true, out BgmTrackType parsed))
            {
                PlayBgm(parsed, evt.Volume, evt.FadeDuration);
                return;
            }

            _bgmStateMultiplier = Mathf.Clamp(evt.Volume, 0f, 1.5f);
            ApplySettingsVolume();
            if (_bgmPlayer != null && !_bgmPlayer.IsPlaying)
            {
                PlayBgm(_currentBgmTrack, 1.0f, 0.5f);
            }
        }

        private void OnStopBgm(StopBgmEvent evt)
        {
            _bgmPlayer?.StopAll();
        }

        private void OnGameStateChanged(GameStateChangedEvent evt)
        {
            _currentGameState = evt.NewState;

            if (evt.NewState == GameState.Paused)
            {
                _bgmStateMultiplier = 0.45f;
                _pausedSnapshot?.TransitionTo(0.20f);
                RefreshBgmPitch();
                ApplySettingsVolume();
            }
            else if (evt.NewState == GameState.Playing)
            {
                _bgmStateMultiplier = 1.0f;
                _normalSnapshot?.TransitionTo(0.20f);
                if (_currentBgmTrack == BgmTrackType.TitleMenu && !_hasExplicitModeBgm)
                {
                    PlayBgm(BgmTrackType.Act1Battle, 0.95f, 0.9f);
                }
                else
                {
                    RefreshBgmPitch();
                    ApplySettingsVolume();
                }
            }
            else if (evt.NewState == GameState.Victory)
            {
                _eventHighTension = false;
                _lowHpTension = false;
                _hasExplicitModeBgm = false;
                _normalSnapshot?.TransitionTo(0.25f);
                PlaySfx(SoundEffectType.Victory, 1.0f, 0.5f);
                _bgmStateMultiplier = 0.40f;
                RefreshBgmPitch();
                ApplySettingsVolume();
            }
            else if (evt.NewState == GameState.GameOver)
            {
                _eventHighTension = false;
                _lowHpTension = false;
                _hasExplicitModeBgm = false;
                _normalSnapshot?.TransitionTo(0.25f);
                RefreshBgmPitch();
                ApplySettingsVolume();
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Domain.Settings.GameSettings.OnSettingsChanged -= ApplySettingsVolume;

            if (_eventBus != null)
            {
                _eventBus.Unsubscribe<PlaySoundEvent>(OnPlaySound);
                _eventBus.Unsubscribe<PlayBgmEvent>(OnPlayBgm);
                _eventBus.Unsubscribe<StopBgmEvent>(OnStopBgm);
                _eventBus.Unsubscribe<SetBgmTensionEvent>(OnSetBgmTension);
                _eventBus.Unsubscribe<MonsterDamagedEvent>(OnMonsterDamaged);
                _eventBus.Unsubscribe<MonsterDiedEvent>(OnMonsterDied);
                _eventBus.Unsubscribe<ExpGainedEvent>(OnExpGained);
                _eventBus.Unsubscribe<PlayerLevelUpEvent>(OnPlayerLevelUp);
                _eventBus.Unsubscribe<SkillEvolvedEvent>(OnSkillEvolved);
                _eventBus.Unsubscribe<BossSpawnedEvent>(OnBossSpawned);
                _eventBus.Unsubscribe<BossDiedEvent>(OnBossDied);
                _eventBus.Unsubscribe<GroundStompExecutedEvent>(OnGroundStompExecuted);
                _eventBus.Unsubscribe<EarthshakerExecutedEvent>(OnEarthshakerExecuted);
                _eventBus.Unsubscribe<TreasureChestOpenedEvent>(OnTreasureChestOpened);
                _eventBus.Unsubscribe<PlayerDamagedEvent>(OnPlayerDamaged);
                _eventBus.Unsubscribe<PlayerDiedEvent>(OnPlayerDied);
                _eventBus.Unsubscribe<GameStateChangedEvent>(OnGameStateChanged);
            }

            // Only destroy procedurally generated runtime AudioClips; NEVER destroy loaded asset AudioClips
            foreach (var clip in _ownedProceduralClips)
            {
                if (clip != null) Destroy(clip);
            }
            _ownedProceduralClips.Clear();
            _clipCache.Clear();
            _bgmCache.Clear();
        }
    }
}

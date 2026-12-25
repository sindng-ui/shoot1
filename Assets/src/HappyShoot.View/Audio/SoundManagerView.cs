using System;
using System.Collections.Generic;
using UnityEngine;
using HappyShoot.Domain.Entities;
using HappyShoot.Domain.Events;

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
        private const float DefaultDebounceTime = 0.02f;

        private const string ParamMasterDb = "MasterVolumeDb";
        private const string ParamBgmDb = "BgmVolumeDb";
        private const string ParamSfxDb = "SfxVolumeDb";
        private const string ParamUiDb = "UiVolumeDb";

        private readonly AudioSource[] _sfxSources = new AudioSource[SfxPoolSize];
        private readonly AudioSource[] _uiSources = new AudioSource[UiSfxPoolSize];
        private readonly Dictionary<SoundEffectType, float> _lastPlayTimes = new Dictionary<SoundEffectType, float>(32);

        private readonly SoundClipCatalogResolver _resolver = new SoundClipCatalogResolver();
        private readonly SoundTensionController _tension = new SoundTensionController();

        private int _currentSourceIndex;
        private int _currentUiSourceIndex;

        private BgmCrossfadePlayer _bgmPlayer;
        private BiomeAmbiencePlayer _ambiencePlayer;
        private Phase11DAudioCoordinator _phase11dCoordinator;
        private BgmTrackType _currentBgmTrack = BgmTrackType.TitleMenu;
        private BgmTrackType _preBossBgmTrack = BgmTrackType.Act1Battle;
        private bool _hasExplicitModeBgm;
        private float _bgmStateMultiplier = 1.0f;
        private float _duckTimer;
        private float _duckTargetMultiplier = 1.0f;
        private float _currentDuckMultiplier = 1.0f;
        private GameState _currentGameState = GameState.None;
        private EventBus _eventBus;
        private Action _refreshBgmPitchAction;
        private Action<SoundEffectType, float, float> _playSfxAction;

        public static SoundManagerView Instance { get; private set; }

        private void Awake()
        {
            if (Instance == null) Instance = this;
            _refreshBgmPitchAction = RefreshBgmPitch;
            _playSfxAction = PlaySfx;
        }

        public void Initialize(EventBus eventBus)
        {
            _resolver.LoadCatalogAndMixer();
            EnsureAudioSources();
            _resolver.PreloadAll();
            BindEventBus(eventBus);
            ApplySettingsVolume();
            PlayBgm(BgmTrackType.TitleMenu, 0.85f, 0.35f);
        }

        public void BindPlayer(PlayerEntity player)
        {
            _tension.BindPlayer(player);
            RefreshBgmPitch();
        }

        private void EnsureAudioSources()
        {
            if (_bgmPlayer == null)
            {
                var bgmGo = new GameObject("BgmCrossfadePlayer");
                bgmGo.transform.SetParent(transform, false);
                _bgmPlayer = bgmGo.AddComponent<BgmCrossfadePlayer>();
                _bgmPlayer.Initialize(_resolver.BgmGroup);
            }

            if (_ambiencePlayer == null)
            {
                var ambGo = new GameObject("BiomeAmbiencePlayer");
                ambGo.transform.SetParent(transform, false);
                _ambiencePlayer = ambGo.AddComponent<BiomeAmbiencePlayer>();
                _ambiencePlayer.Initialize(_resolver.SfxGroup);
            }

            var sfxRoot = new GameObject("SfxPool");
            sfxRoot.transform.SetParent(transform, false);
            for (int i = 0; i < SfxPoolSize; i++)
            {
                var srcGo = new GameObject($"SfxSource_{i}");
                srcGo.transform.SetParent(sfxRoot.transform, false);
                var src = srcGo.AddComponent<AudioSource>();
                src.playOnAwake = false;
                if (_resolver.SfxGroup != null) src.outputAudioMixerGroup = _resolver.SfxGroup;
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
                if (_resolver.UiGroup != null) src.outputAudioMixerGroup = _resolver.UiGroup;
                _uiSources[i] = src;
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
            _phase11dCoordinator?.Dispose();
            _phase11dCoordinator = new Phase11DAudioCoordinator(_eventBus, this, _ambiencePlayer);

            Domain.Settings.GameSettings.OnSettingsChanged += ApplySettingsVolume;
        }

        public void TriggerDucking(float holdSeconds = 0.80f, float duckMultiplier = 0.45f)
        {
            _duckTimer = Mathf.Max(_duckTimer, holdSeconds);
            _duckTargetMultiplier = Mathf.Clamp(duckMultiplier, 0.25f, 1.0f);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _tension.Tick(_currentGameState, dt, _refreshBgmPitchAction, _playSfxAction);

            if (_duckTimer > 0f)
            {
                _duckTimer -= dt;
                if (_duckTimer <= 0f) _duckTargetMultiplier = 1.0f;
            }

            if (Mathf.Abs(_currentDuckMultiplier - _duckTargetMultiplier) > 0.004f)
            {
                float speed = _duckTargetMultiplier < _currentDuckMultiplier ? 8.0f : 2.4f;
                _currentDuckMultiplier = Mathf.MoveTowards(_currentDuckMultiplier, _duckTargetMultiplier, dt * speed);
                ApplySettingsVolume();
            }
        }

        private void OnMonsterDamaged(MonsterDamagedEvent evt) => _tension.HandleMonsterDamaged(Time.frameCount, evt.IsCritical, evt.DamageType, _playSfxAction, evt.WasBlockedByShield);
        private void OnMonsterDied(MonsterDiedEvent evt)
        {
            _tension.RecordKill();
            PlaySfx(SoundEffectType.MonsterDeath, 0.48f, 0.03f);
        }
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
                if (_currentBgmTrack != BgmTrackType.BossBattle) _preBossBgmTrack = _currentBgmTrack;
                PlayBgm(BgmTrackType.BossBattle, 1.0f, 0.9f);
            }
        }

        private void OnBossDied(BossDiedEvent evt)
        {
            if (_currentGameState == GameState.Playing && _currentBgmTrack == BgmTrackType.BossBattle)
            {
                BgmTrackType resume = (_preBossBgmTrack == BgmTrackType.Act3Volcano || _preBossBgmTrack == BgmTrackType.Act4Void)
                    ? _preBossBgmTrack
                    : BgmTrackType.Act1Battle;
                PlayBgm(resume, 0.95f, 1.1f);
            }
        }

        private void OnPlayerDied(PlayerDiedEvent evt)
        {
            _tension.ResetAllTension();
            PlaySfx(SoundEffectType.GameOver, 1.0f, 0.5f);
            _bgmStateMultiplier = 0.28f;
            RefreshBgmPitch();
            ApplySettingsVolume();
        }

        private void OnSetBgmTension(SetBgmTensionEvent evt)
        {
            _tension.SetEventHighTension(evt.IsHighTension);
            RefreshBgmPitch();
        }

        private void ApplySettingsVolume()
        {
            bool muted = Domain.Settings.GameSettings.IsMuted;
            float bgmSetting = muted ? 0f : Domain.Settings.GameSettings.BgmVolume;
            float sfxSetting = muted ? 0f : Domain.Settings.GameSettings.SfxVolume;

            float effectiveStateMul = _bgmStateMultiplier * _currentDuckMultiplier;
            var mixer = _resolver.AudioMixer;
            if (mixer != null)
            {
                mixer.SetFloat(ParamMasterDb, muted ? -80f : 0f);
                mixer.SetFloat(ParamBgmDb, LinearToDb(bgmSetting * effectiveStateMul));
                mixer.SetFloat(ParamSfxDb, LinearToDb(sfxSetting));
                mixer.SetFloat(ParamUiDb, LinearToDb(sfxSetting));
                _bgmPlayer?.SetVolumeMultiplier(muted ? 0f : 0.42f);
            }
            else
            {
                _bgmPlayer?.SetVolumeMultiplier(bgmSetting * 0.38f * effectiveStateMul);
            }

            _ambiencePlayer?.SetVolumeMultiplier(effectiveStateMul);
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

            _bgmPlayer.SetTargetPitch(_tension.IsHighTension ? 1.045f : 1.0f);
        }

        private static bool IsUiSound(SoundEffectType type)
        {
            return type == SoundEffectType.UiClick
                || type == SoundEffectType.UiPopupOpen
                || type == SoundEffectType.LevelUp
                || type == SoundEffectType.WeaponEvolve
                || type == SoundEffectType.ChestOpen
                || type == SoundEffectType.FeverActivate
                || type == SoundEffectType.RelicPickup
                || type == SoundEffectType.JackpotFanfare
                || type == SoundEffectType.Victory
                || type == SoundEffectType.GameOver;
        }

        public void PlaySfx(SoundEffectType type, float volume = 1.0f, float debounceSeconds = DefaultDebounceTime)
        {
            if (Domain.Settings.GameSettings.IsMuted || Domain.Settings.GameSettings.SfxVolume <= 0.001f) return;

            float now = Time.unscaledTime;
            if (_lastPlayTimes.TryGetValue(type, out float lastTime) && (now - lastTime < debounceSeconds)) return;
            _lastPlayTimes[type] = now;

            AudioClip clip = null;
            float entryVol = 1.0f;
            float pitchMin = 0.94f;
            float pitchMax = 1.06f;
            bool isUi = IsUiSound(type);

            var catalog = _resolver.Catalog;
            if (catalog != null && catalog.TryGetSfxEntry(type, out var entry))
            {
                clip = catalog.PickSfxClip(entry);
                entryVol = entry.BaseVolume > 0f ? entry.BaseVolume : 1.0f;
                pitchMin = entry.PitchMin;
                pitchMax = entry.PitchMax;
                isUi = entry.IsUi || isUi;
            }

            if (clip == null) _resolver.TryGetCachedSfx(type, out clip);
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

            float gainScale = _resolver.AudioMixer != null ? 1.0f : Domain.Settings.GameSettings.SfxVolume;
            src.clip = clip;
            src.volume = Mathf.Clamp01(volume * entryVol * gainScale);

            if (!isUi && IsCombatPitchVariedSfx(type))
            {
                float basePitch = Domain.Combat.GameJuiceRuntime.ActiveConfig.EnablePitchVariation
                    ? UnityEngine.Random.Range(pitchMin, pitchMax)
                    : 1.0f;
                float comboBonus = (type == SoundEffectType.MonsterHit || type == SoundEffectType.CritHit || type == SoundEffectType.MonsterDeath || type == SoundEffectType.ArrowHit || type == SoundEffectType.WindGlaiveHit)
                    ? _tension.GetComboPitchBonus()
                    : 0f;
                src.pitch = Mathf.Clamp(basePitch + comboBonus, 0.85f, 1.30f);
            }
            else
            {
                src.pitch = 1.0f;
            }

            src.Play();
        }

        private static bool IsCombatPitchVariedSfx(SoundEffectType type)
        {
            return type == SoundEffectType.MonsterHit
                || type == SoundEffectType.MonsterDeath
                || type == SoundEffectType.CritHit
                || type == SoundEffectType.ArrowHit
                || type == SoundEffectType.WindGlaiveHit
                || type == SoundEffectType.StellarRainHit
                || type == SoundEffectType.FireballHit
                || type == SoundEffectType.SlashAttack
                || type == SoundEffectType.GroundStomp
                || type == SoundEffectType.MagicExplosion
                || type == SoundEffectType.SupernovaBlast
                || type == SoundEffectType.ShieldBlock
                || type == SoundEffectType.BowShoot
                || type == SoundEffectType.Fireball;
        }

        public void PlayBgm(BgmTrackType track = BgmTrackType.Act1Battle, float volume = 1.0f, float fadeDuration = 0.8f)
        {
            if (_bgmPlayer == null) return;

            _currentBgmTrack = track;
            var clip = _resolver.GetOrResolveBgm(track);

            float trackBaseVol = volume;
            var catalog = _resolver.Catalog;
            if (catalog != null && catalog.TryGetBgmEntry(track, out var entry) && entry.BaseVolume > 0f)
            {
                trackBaseVol *= entry.BaseVolume;
            }

            _bgmStateMultiplier = 1.0f;
            ApplySettingsVolume();
            RefreshBgmPitch();
            _bgmPlayer.CrossfadeTo(clip, trackBaseVol, fadeDuration);
        }

        private void OnPlaySound(PlaySoundEvent evt) => PlaySfx(evt.SoundType, evt.Volume);

        private void OnPlayBgm(PlayBgmEvent evt)
        {
            if (evt.TrackType.HasValue)
            {
                _hasExplicitModeBgm = evt.TrackType.Value == BgmTrackType.Act2Bastion
                    || evt.TrackType.Value == BgmTrackType.Act2Escape
                    || evt.TrackType.Value == BgmTrackType.SideScrollRush
                    || evt.TrackType.Value == BgmTrackType.Act3Volcano
                    || evt.TrackType.Value == BgmTrackType.Act4Void;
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

        private void OnStopBgm(StopBgmEvent evt) => _bgmPlayer?.StopAll();

        private void OnGameStateChanged(GameStateChangedEvent evt)
        {
            _currentGameState = evt.NewState;

            if (evt.NewState == GameState.Paused)
            {
                _bgmStateMultiplier = 0.45f;
                _resolver.PausedSnapshot?.TransitionTo(0.20f);
                RefreshBgmPitch();
                ApplySettingsVolume();
            }
            else if (evt.NewState == GameState.Playing)
            {
                _bgmStateMultiplier = 1.0f;
                _resolver.NormalSnapshot?.TransitionTo(0.20f);
                if ((_currentBgmTrack == BgmTrackType.TitleMenu || _currentBgmTrack == BgmTrackType.HubSanctuary) && !_hasExplicitModeBgm)
                {
                    PlayBgm(BgmTrackType.Act1Battle, 0.95f, 0.9f);
                }
                else
                {
                    RefreshBgmPitch();
                    ApplySettingsVolume();
                }
            }
            else if (evt.NewState == GameState.Victory || evt.NewState == GameState.GameOver)
            {
                _tension.ResetAllTension();
                _hasExplicitModeBgm = false;
                _resolver.NormalSnapshot?.TransitionTo(0.25f);
                if (evt.NewState == GameState.Victory)
                {
                    PlaySfx(SoundEffectType.Victory, 1.0f, 0.5f);
                    _bgmStateMultiplier = 0.40f;
                }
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

            _phase11dCoordinator?.Dispose();
            _resolver.DisposeProceduralClips();
        }
    }
}

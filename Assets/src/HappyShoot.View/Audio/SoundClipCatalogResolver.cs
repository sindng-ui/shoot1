using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using HappyShoot.Domain.Events;

namespace HappyShoot.View.Audio
{
    /// <summary>
    /// Loads AudioPackCatalog / AudioMixer buses and resolves SFX/BGM AudioClips
    /// while tracking ownership of procedurally generated fallback clips for safe disposal.
    /// </summary>
    public sealed class SoundClipCatalogResolver
    {
        public AudioPackCatalogAsset Catalog { get; private set; }
        public AudioMixer AudioMixer { get; private set; }
        public AudioMixerGroup BgmGroup { get; private set; }
        public AudioMixerGroup SfxGroup { get; private set; }
        public AudioMixerGroup UiGroup { get; private set; }
        public AudioMixerSnapshot NormalSnapshot { get; private set; }
        public AudioMixerSnapshot PausedSnapshot { get; private set; }

        private readonly Dictionary<SoundEffectType, AudioClip> _clipCache = new Dictionary<SoundEffectType, AudioClip>(32);
        private readonly Dictionary<BgmTrackType, AudioClip> _bgmCache = new Dictionary<BgmTrackType, AudioClip>(8);
        private readonly HashSet<AudioClip> _ownedProceduralClips = new HashSet<AudioClip>();

        public void LoadCatalogAndMixer()
        {
            Catalog = Resources.Load<AudioPackCatalogAsset>("Audio/AudioPackCatalog");
            if (Catalog != null)
            {
                Catalog.RebuildLookup();
                AudioMixer = Catalog.MasterMixer;
                BgmGroup = Catalog.BgmGroup;
                SfxGroup = Catalog.SfxGroup;
                UiGroup = Catalog.UiGroup;
                NormalSnapshot = Catalog.NormalSnapshot;
                PausedSnapshot = Catalog.PausedSnapshot;
            }

            if (AudioMixer == null)
            {
                AudioMixer = Resources.Load<AudioMixer>("Audio/HappyShootMixer");
            }

            if (AudioMixer != null)
            {
                if (BgmGroup == null) BgmGroup = FindFirstGroup(AudioMixer, "BGM");
                if (SfxGroup == null) SfxGroup = FindFirstGroup(AudioMixer, "SFX");
                if (UiGroup == null) UiGroup = FindFirstGroup(AudioMixer, "UI");
                if (NormalSnapshot == null) NormalSnapshot = AudioMixer.FindSnapshot("Normal");
                if (PausedSnapshot == null) PausedSnapshot = AudioMixer.FindSnapshot("Paused");
            }
        }

        public void PreloadAll()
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

        public bool TryGetCachedSfx(SoundEffectType type, out AudioClip clip) => _clipCache.TryGetValue(type, out clip);

        public AudioClip GetOrResolveBgm(BgmTrackType track)
        {
            if (!_bgmCache.TryGetValue(track, out var clip) || clip == null)
            {
                clip = ResolveBgmClip(track);
                if (clip != null) _bgmCache[track] = clip;
            }
            return clip;
        }

        public void DisposeProceduralClips()
        {
            // Only destroy procedurally generated runtime AudioClips; NEVER destroy loaded asset AudioClips
            foreach (var clip in _ownedProceduralClips)
            {
                if (clip != null)
                {
                    if (Application.isPlaying) UnityEngine.Object.Destroy(clip);
                    else UnityEngine.Object.DestroyImmediate(clip);
                }
            }
            _ownedProceduralClips.Clear();
            _clipCache.Clear();
            _bgmCache.Clear();
        }

        private static AudioMixerGroup FindFirstGroup(AudioMixer mixer, string name)
        {
            var groups = mixer.FindMatchingGroups(name);
            return (groups != null && groups.Length > 0) ? groups[0] : null;
        }

        private AudioClip ResolveSfxClip(SoundEffectType type)
        {
            if (Catalog != null && Catalog.TryGetSfxEntry(type, out var entry) && entry.Clip != null)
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
            if (Catalog != null && Catalog.TryGetBgmEntry(track, out var entry) && entry.Clip != null)
            {
                return entry.Clip;
            }

            string resKey = GetBgmResourceKey(track);
            if (!string.IsNullOrEmpty(resKey))
            {
                var loaded = Resources.Load<AudioClip>($"Audio/BGM/{resKey}");
                if (loaded != null) return loaded;
            }

            if (Phase11DAudioSynthHelper.TryCreateBgm(track, out var phase11dBgm) && phase11dBgm != null)
            {
                _ownedProceduralClips.Add(phase11dBgm);
                return phase11dBgm;
            }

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
                case BgmTrackType.HubSanctuary: return "bgm_hub_sanctuary";
                case BgmTrackType.Act3Volcano: return "bgm_act3_volcano";
                case BgmTrackType.Act4Void: return "bgm_act4_void";
                case BgmTrackType.Victory: return "bgm_title";
                case BgmTrackType.GameOver: return "bgm_title";
                default: return "bgm_act1_battle";
            }
        }
    }
}

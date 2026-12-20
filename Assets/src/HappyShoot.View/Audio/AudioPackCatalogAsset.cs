using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using HappyShoot.Domain.Events;

namespace HappyShoot.View.Audio
{
    /// <summary>
    /// ScriptableObject catalog for one-click swapping of free/commercial SFX, BGM, and AudioMixer packs.
    /// Zero-GC runtime lookup via lazily built dictionaries.
    /// </summary>
    [CreateAssetMenu(fileName = "AudioPackCatalog", menuName = "HappyShoot/Audio Pack Catalog")]
    public class AudioPackCatalogAsset : ScriptableObject
    {
        [Serializable]
        public class SfxEntry
        {
            public SoundEffectType Type;
            public AudioClip Clip;
            public AudioClip[] Variations;
            public float BaseVolume = 1.0f;
            public float PitchMin = 0.94f;
            public float PitchMax = 1.06f;
            public bool IsUi;
        }

        [Serializable]
        public class BgmEntry
        {
            public BgmTrackType TrackType;
            public AudioClip Clip;
            public float BaseVolume = 1.0f;
        }

        [Header("Audio Mixer Routing")]
        public AudioMixer MasterMixer;
        public AudioMixerGroup BgmGroup;
        public AudioMixerGroup SfxGroup;
        public AudioMixerGroup UiGroup;
        public AudioMixerSnapshot NormalSnapshot;
        public AudioMixerSnapshot PausedSnapshot;

        [Header("Pack Entries")]
        public SfxEntry[] SfxEntries = Array.Empty<SfxEntry>();
        public BgmEntry[] BgmEntries = Array.Empty<BgmEntry>();

        private Dictionary<SoundEffectType, SfxEntry> _sfxMap;
        private Dictionary<BgmTrackType, BgmEntry> _bgmMap;

        public void RebuildLookup()
        {
            _sfxMap = new Dictionary<SoundEffectType, SfxEntry>(SfxEntries != null ? SfxEntries.Length : 32);
            if (SfxEntries != null)
            {
                for (int i = 0; i < SfxEntries.Length; i++)
                {
                    var e = SfxEntries[i];
                    if (e != null) _sfxMap[e.Type] = e;
                }
            }

            _bgmMap = new Dictionary<BgmTrackType, BgmEntry>(BgmEntries != null ? BgmEntries.Length : 8);
            if (BgmEntries != null)
            {
                for (int i = 0; i < BgmEntries.Length; i++)
                {
                    var e = BgmEntries[i];
                    if (e != null) _bgmMap[e.TrackType] = e;
                }
            }
        }

        public bool TryGetSfxEntry(SoundEffectType type, out SfxEntry entry)
        {
            if (_sfxMap == null) RebuildLookup();
            return _sfxMap.TryGetValue(type, out entry) && entry != null;
        }

        public AudioClip PickSfxClip(SfxEntry entry)
        {
            if (entry == null) return null;
            if (entry.Variations != null && entry.Variations.Length > 0)
            {
                int total = (entry.Clip != null ? 1 : 0) + entry.Variations.Length;
                int pick = UnityEngine.Random.Range(0, total);
                if (entry.Clip != null && pick == 0) return entry.Clip;
                int varIdx = entry.Clip != null ? pick - 1 : pick;
                if (varIdx >= 0 && varIdx < entry.Variations.Length && entry.Variations[varIdx] != null)
                {
                    return entry.Variations[varIdx];
                }
            }
            return entry.Clip;
        }

        public bool TryGetBgmEntry(BgmTrackType trackType, out BgmEntry entry)
        {
            if (_bgmMap == null) RebuildLookup();
            return _bgmMap.TryGetValue(trackType, out entry) && entry != null;
        }
    }
}

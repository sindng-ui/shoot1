using UnityEngine;
using HappyShoot.Domain.Events;

namespace HappyShoot.View.Audio
{
    /// <summary>
    /// Backward-compatible thin facade over ProceduralAmbienceSynthHelper.
    /// </summary>
    public static class Phase11DAudioSynthHelper
    {
        public static bool TryCreateBgm(BgmTrackType track, out AudioClip clip)
            => ProceduralAmbienceSynthHelper.TryCreateBgm(track, out clip);

        public static bool TryCreateSfx(SoundEffectType type, out AudioClip clip)
            => ProceduralAmbienceSynthHelper.TryCreateSfx(type, out clip);

        public static AudioClip CreateBiomeAmbienceLoop(AmbienceBiomeKind kind)
            => ProceduralAmbienceSynthHelper.CreateBiomeAmbienceLoop(kind);
    }
}

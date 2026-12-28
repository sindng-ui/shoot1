using System;
using HappyShoot.Domain.Events;
using HappyShoot.Domain.Progression;

namespace HappyShoot.Domain.Gems
{
    /// <summary>
    /// Zero-GC weighted 3-color gem drop probability distribution.
    /// </summary>
    public readonly struct GemDropWeights
    {
        public readonly float RubyWeight;
        public readonly float EmeraldWeight;
        public readonly float AmethystWeight;

        public GemDropWeights(float rubyWeight, float emeraldWeight, float amethystWeight)
        {
            RubyWeight = Math.Max(0f, rubyWeight);
            EmeraldWeight = Math.Max(0f, emeraldWeight);
            AmethystWeight = Math.Max(0f, amethystWeight);
        }

        public GemType Roll(float roll01)
        {
            float total = RubyWeight + EmeraldWeight + AmethystWeight;
            if (total <= 0.0001f)
            {
                int idx = Math.Clamp((int)(roll01 * 3f), 0, 2);
                return (GemType)idx;
            }

            float scaled = Math.Clamp(roll01, 0f, 0.999999f) * total;
            if (scaled < RubyWeight) return GemType.Ruby;
            if (scaled < RubyWeight + EmeraldWeight) return GemType.Emerald;
            return GemType.Amethyst;
        }
    }

    /// <summary>
    /// OCP/DIP policy resolving Act-targeted & Endless-blessed 3-color gem drop weights.
    /// </summary>
    public interface IGemDropPolicy
    {
        GemDropWeights GetWeights(GameAct act, GamePlayMode mode, GemType? endlessBlessing);
    }

    /// <summary>
    /// Master Blueprint Section 8 Act-targeted gem farming table:
    /// Act 1: Equal (34/33/33)
    /// Act 2: Ruby focus (60/20/20)
    /// Act 3: Ruby + Amethyst focus (45/10/45)
    /// Act 4: Emerald + Amethyst focus (10/45/45)
    /// Endless: Player-chosen Gem Blessing (65% target / 17.5% each other)
    /// </summary>
    public sealed class ActTargetedGemDropPolicy : IGemDropPolicy
    {
        public static readonly ActTargetedGemDropPolicy Instance = new ActTargetedGemDropPolicy();

        public GemDropWeights GetWeights(GameAct act, GamePlayMode mode, GemType? endlessBlessing)
        {
            if (mode == GamePlayMode.EndlessSurvival && endlessBlessing.HasValue)
            {
                switch (endlessBlessing.Value)
                {
                    case GemType.Ruby: return new GemDropWeights(0.65f, 0.175f, 0.175f);
                    case GemType.Emerald: return new GemDropWeights(0.175f, 0.65f, 0.175f);
                    default: return new GemDropWeights(0.175f, 0.175f, 0.65f);
                }
            }

            if (mode == GamePlayMode.BastionDefense || mode == GamePlayMode.CarriageEscape || act == GameAct.Act2)
            {
                return new GemDropWeights(0.60f, 0.20f, 0.20f);
            }

            if (mode == GamePlayMode.Act3Volcano || act == GameAct.Act3)
            {
                return new GemDropWeights(0.45f, 0.10f, 0.45f);
            }

            if (mode == GamePlayMode.Act4VoidCitadel || act == GameAct.Act4)
            {
                return new GemDropWeights(0.10f, 0.45f, 0.45f);
            }

            return new GemDropWeights(0.34f, 0.33f, 0.33f);
        }

        public static string GetFarmingBadgeKo(GameAct act, GamePlayMode mode, GemType? endlessBlessing = null)
        {
            if (mode == GamePlayMode.EndlessSurvival)
            {
                if (!endlessBlessing.HasValue) return "축복 미지정(균등)";
                return endlessBlessing.Value switch
                {
                    GemType.Ruby => "축복: 루비↑",
                    GemType.Emerald => "축복: 에메랄드↑",
                    _ => "축복: 자수정↑"
                };
            }

            if (mode == GamePlayMode.SideScrollDimension) return "코인·보석팩";
            if (mode == GamePlayMode.BastionDefense || mode == GamePlayMode.CarriageEscape || act == GameAct.Act2) return "루비↑";
            if (mode == GamePlayMode.Act3Volcano || act == GameAct.Act3) return "루비·자수정↑";
            if (mode == GamePlayMode.Act4VoidCitadel || act == GameAct.Act4) return "에메·자수정↑";
            return "3색 균등";
        }
    }
}

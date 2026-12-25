using System;
using HappyShoot.Domain.Events;

namespace HappyShoot.Domain.Background
{
    /// <summary>
    /// Deterministic placement descriptor for a single non-collidable battlefield scenery prop.
    /// </summary>
    public readonly struct BiomePropPlacement
    {
        public readonly int CellX;
        public readonly int CellY;
        public readonly int SlotInCell;
        public readonly int PropVariantIndex;
        public readonly float WorldX;
        public readonly float WorldY;
        public readonly float Scale;
        public readonly bool FlipX;
        public readonly bool IsGroundDecal;
        public readonly bool HasGlowPulse;
        public readonly bool HasFloatBob;
        public readonly float PhaseOffset;

        public BiomePropPlacement(
            int cellX,
            int cellY,
            int slotInCell,
            int propVariantIndex,
            float worldX,
            float worldY,
            float scale,
            bool flipX,
            bool isGroundDecal,
            bool hasGlowPulse,
            bool hasFloatBob,
            float phaseOffset)
        {
            CellX = cellX;
            CellY = cellY;
            SlotInCell = slotInCell;
            PropVariantIndex = propVariantIndex;
            WorldX = worldX;
            WorldY = worldY;
            Scale = scale;
            FlipX = flipX;
            IsGroundDecal = isGroundDecal;
            HasGlowPulse = hasGlowPulse;
            HasFloatBob = hasFloatBob;
            PhaseOffset = phaseOffset;
        }
    }

    /// <summary>
    /// Pure C# 0-GC deterministic coordinate-hash prop layout generator for infinite battlefields.
    /// Enforces Bastion Core center clearance, Carriage Escape road clearance + canyon border boost,
    /// and monotonic density scaling across PerformancePresets (0/1/2).
    /// </summary>
    public static class InfiniteBiomePropLayout
    {
        public const float CellSize = 8.0f;
        public const float BastionCoreSafeRadius = 4.6f;
        public const float CarriageLaneHalfHeight = 3.2f;
        public const float CarriageCanyonMinY = 3.6f;
        public const float CarriageCanyonMaxY = 10.5f;
        public const int MaxPropsPerCell = 2;

        public static float GetDensityThreshold(int performancePreset)
        {
            if (performancePreset <= 0) return 0.42f;
            if (performancePreset == 1) return 0.78f;
            return 1.00f;
        }

        public static int EvaluateCell(
            int cellX,
            int cellY,
            GameAct act,
            int performancePreset,
            bool isBastionCoreSafeZone,
            bool isCarriageLaneMode,
            BiomePropPlacement[] outBuffer,
            int maxWrite)
        {
            if (outBuffer == null || maxWrite <= 0) return 0;

            int cap = Math.Min(maxWrite, Math.Min(outBuffer.Length, MaxPropsPerCell));
            float density = GetDensityThreshold(performancePreset);
            float baseX = cellX * CellSize;
            float baseY = cellY * CellSize;
            int actSeed = (int)act * 265443576;
            int written = 0;

            for (int slot = 0; slot < MaxPropsPerCell && written < cap; slot++)
            {
                uint h = MixHash(cellX, cellY, actSeed, slot);
                float roll = HashToUnitFloat(h);

                float localX = (0.14f + HashToUnitFloat(h ^ 0x9E3779B9u) * 0.72f) * CellSize;
                float localY = (0.14f + HashToUnitFloat(h ^ 0x85EBCA6Bu) * 0.72f) * CellSize;
                float worldX = baseX + localX - (CellSize * 0.5f);
                float worldY = baseY + localY - (CellSize * 0.5f);

                bool isGroundDecal = slot == 1;
                int variantIndex;

                if (isGroundDecal)
                {
                    variantIndex = 3;
                    float decalChance = 0.56f * density;
                    if (roll > decalChance) continue;
                }
                else
                {
                    variantIndex = (int)((h >> 8) % 3u);
                    float absY = Math.Abs(worldY);

                    if (isCarriageLaneMode)
                    {
                        if (absY < CarriageLaneHalfHeight) continue;
                        bool inCanyonBorder = absY >= CarriageCanyonMinY && absY <= CarriageCanyonMaxY;
                        float standingChance = (inCanyonBorder ? 0.92f : 0.45f) * density;
                        if (roll > standingChance) continue;
                    }
                    else
                    {
                        float standingChance = 0.54f * density;
                        if (roll > standingChance) continue;
                    }

                    if (isBastionCoreSafeZone)
                    {
                        float distSq = (worldX * worldX) + (worldY * worldY);
                        if (distSq < BastionCoreSafeRadius * BastionCoreSafeRadius) continue;
                    }
                }

                float scale = isGroundDecal
                    ? (0.90f + HashToUnitFloat(h ^ 0xC2B2AE35u) * 0.45f)
                    : (0.82f + HashToUnitFloat(h ^ 0xC2B2AE35u) * 0.34f);

                bool flipX = ((h >> 15) & 1u) != 0u;
                bool hasGlow = ResolveHasGlowPulse(act, variantIndex, isGroundDecal);
                bool hasFloat = !isGroundDecal && act == GameAct.Act4 && (variantIndex == 0 || variantIndex == 2);
                float phase = HashToUnitFloat(h ^ 0x27D4EB2Du) * 6.2831853f;

                outBuffer[written++] = new BiomePropPlacement(
                    cellX,
                    cellY,
                    slot,
                    variantIndex,
                    worldX,
                    worldY,
                    scale,
                    flipX,
                    isGroundDecal,
                    hasGlow,
                    hasFloat,
                    phase);
            }

            return written;
        }

        private static bool ResolveHasGlowPulse(GameAct act, int variantIndex, bool isGroundDecal)
        {
            if (isGroundDecal)
            {
                return act == GameAct.Act2 || act == GameAct.Act3 || act == GameAct.Act4;
            }
            if (act == GameAct.Act2 && variantIndex == 0) return true; // Arcane brazier
            if (act == GameAct.Act3 && variantIndex == 1) return true; // Lava vent
            if (act == GameAct.Act4 && variantIndex == 0) return true; // Floating void crystal
            return false;
        }

        private static uint MixHash(int x, int y, int actSeed, int slot)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393);
                h ^= (uint)(y * 668265263);
                h ^= (uint)(actSeed + slot * 1442695041);
                h ^= h >> 13;
                h *= 1274126177u;
                h ^= h >> 16;
                return h;
            }
        }

        private static float HashToUnitFloat(uint h)
        {
            return (h & 0xFFFFu) / 65535.0f;
        }
    }
}

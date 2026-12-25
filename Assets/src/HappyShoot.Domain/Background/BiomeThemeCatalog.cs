using System;
using HappyShoot.Domain.Events;

namespace HappyShoot.Domain.Background
{
    public enum BiomeParticleMode
    {
        FireflyLeaf = 0,
        ArcaneSpark = 1,
        VolcanoEmber = 2,
        VoidWisp = 3
    }

    /// <summary>
    /// Pure C# RGBA color value decoupled from UnityEngine for Domain biome definitions.
    /// </summary>
    public readonly struct RgbaColor
    {
        public readonly float R;
        public readonly float G;
        public readonly float B;
        public readonly float A;

        public RgbaColor(float r, float g, float b, float a = 1.0f)
        {
            R = r;
            G = g;
            B = b;
            A = a;
        }
    }

    /// <summary>
    /// Immutable visual & atmospheric theme profile for each battlefield GameAct.
    /// Tuned for high combat figure-ground readability (low-to-mid ground luminance).
    /// </summary>
    public sealed class BiomeThemeProfile
    {
        public GameAct Act { get; }
        public string ThemeNameKo { get; }
        public RgbaColor CameraBackground { get; }
        public RgbaColor TileBaseTint { get; }
        public RgbaColor LegacyFallbackTint { get; }
        public RgbaColor AtmospherePrimary { get; }
        public RgbaColor AtmosphereSecondary { get; }
        public RgbaColor AtmosphereEdge { get; }
        public int AtmosphereShaderMode { get; }
        public float AtmosphereIntensity { get; }
        public RgbaColor ParticleColorA { get; }
        public RgbaColor ParticleColorB { get; }
        public float ParticleDriftX { get; }
        public float ParticleDriftY { get; }
        public BiomeParticleMode ParticleMode { get; }

        public BiomeThemeProfile(
            GameAct act,
            string themeNameKo,
            RgbaColor cameraBackground,
            RgbaColor tileBaseTint,
            RgbaColor legacyFallbackTint,
            RgbaColor atmospherePrimary,
            RgbaColor atmosphereSecondary,
            RgbaColor atmosphereEdge,
            int atmosphereShaderMode,
            float atmosphereIntensity,
            RgbaColor particleColorA,
            RgbaColor particleColorB,
            float particleDriftX,
            float particleDriftY,
            BiomeParticleMode particleMode)
        {
            Act = act;
            ThemeNameKo = themeNameKo;
            CameraBackground = cameraBackground;
            TileBaseTint = tileBaseTint;
            LegacyFallbackTint = legacyFallbackTint;
            AtmospherePrimary = atmospherePrimary;
            AtmosphereSecondary = atmosphereSecondary;
            AtmosphereEdge = atmosphereEdge;
            AtmosphereShaderMode = atmosphereShaderMode;
            AtmosphereIntensity = atmosphereIntensity;
            ParticleColorA = particleColorA;
            ParticleColorB = particleColorB;
            ParticleDriftX = particleDriftX;
            ParticleDriftY = particleDriftY;
            ParticleMode = particleMode;
        }
    }

    /// <summary>
    /// Zero-GC static catalog of battlefield biome themes across Acts 1-4 and Endless Mode cycling.
    /// </summary>
    public static class BiomeThemeCatalog
    {
        private static readonly BiomeThemeProfile Act1Profile = new BiomeThemeProfile(
            act: GameAct.Act1,
            themeNameKo: "황혼의 세계수 유적",
            cameraBackground: new RgbaColor(0.08f, 0.11f, 0.10f, 1.0f),
            tileBaseTint: new RgbaColor(0.95f, 0.98f, 0.94f, 1.0f),
            legacyFallbackTint: new RgbaColor(0.92f, 0.98f, 0.90f, 1.0f),
            atmospherePrimary: new RgbaColor(0.98f, 0.82f, 0.45f, 1.0f),
            atmosphereSecondary: new RgbaColor(0.28f, 0.68f, 0.48f, 1.0f),
            atmosphereEdge: new RgbaColor(0.04f, 0.10f, 0.08f, 1.0f),
            atmosphereShaderMode: 0,
            atmosphereIntensity: 0.16f,
            particleColorA: new RgbaColor(1.00f, 0.92f, 0.52f, 0.65f),
            particleColorB: new RgbaColor(0.62f, 0.92f, 0.64f, 0.48f),
            particleDriftX: 0.32f,
            particleDriftY: 0.20f,
            particleMode: BiomeParticleMode.FireflyLeaf);

        private static readonly BiomeThemeProfile Act2Profile = new BiomeThemeProfile(
            act: GameAct.Act2,
            themeNameKo: "비전 성채 요새",
            cameraBackground: new RgbaColor(0.06f, 0.13f, 0.15f, 1.0f),
            tileBaseTint: new RgbaColor(0.94f, 0.99f, 1.00f, 1.0f),
            legacyFallbackTint: new RgbaColor(0.84f, 0.98f, 0.92f, 1.0f),
            atmospherePrimary: new RgbaColor(0.30f, 0.92f, 0.96f, 1.0f),
            atmosphereSecondary: new RgbaColor(0.94f, 0.78f, 0.36f, 1.0f),
            atmosphereEdge: new RgbaColor(0.04f, 0.10f, 0.16f, 1.0f),
            atmosphereShaderMode: 1,
            atmosphereIntensity: 0.15f,
            particleColorA: new RgbaColor(0.42f, 0.96f, 1.00f, 0.60f),
            particleColorB: new RgbaColor(1.00f, 0.88f, 0.48f, 0.50f),
            particleDriftX: 0.14f,
            particleDriftY: 0.42f,
            particleMode: BiomeParticleMode.ArcaneSpark);

        private static readonly BiomeThemeProfile Act3Profile = new BiomeThemeProfile(
            act: GameAct.Act3,
            themeNameKo: "화산 심연 이그니스",
            cameraBackground: new RgbaColor(0.14f, 0.05f, 0.04f, 1.0f),
            tileBaseTint: new RgbaColor(1.00f, 0.95f, 0.92f, 1.0f),
            legacyFallbackTint: new RgbaColor(1.00f, 0.62f, 0.48f, 1.0f),
            atmospherePrimary: new RgbaColor(1.00f, 0.42f, 0.12f, 1.0f),
            atmosphereSecondary: new RgbaColor(1.00f, 0.74f, 0.24f, 1.0f),
            atmosphereEdge: new RgbaColor(0.18f, 0.04f, 0.02f, 1.0f),
            atmosphereShaderMode: 2,
            atmosphereIntensity: 0.20f,
            particleColorA: new RgbaColor(1.00f, 0.52f, 0.16f, 0.72f),
            particleColorB: new RgbaColor(1.00f, 0.86f, 0.34f, 0.62f),
            particleDriftX: 0.26f,
            particleDriftY: 0.95f,
            particleMode: BiomeParticleMode.VolcanoEmber);

        private static readonly BiomeThemeProfile Act4Profile = new BiomeThemeProfile(
            act: GameAct.Act4,
            themeNameKo: "공허 성채 오블리비온",
            cameraBackground: new RgbaColor(0.06f, 0.04f, 0.13f, 1.0f),
            tileBaseTint: new RgbaColor(0.95f, 0.92f, 1.00f, 1.0f),
            legacyFallbackTint: new RgbaColor(0.68f, 0.56f, 0.98f, 1.0f),
            atmospherePrimary: new RgbaColor(0.66f, 0.30f, 0.98f, 1.0f),
            atmosphereSecondary: new RgbaColor(0.24f, 0.88f, 0.96f, 1.0f),
            atmosphereEdge: new RgbaColor(0.05f, 0.02f, 0.14f, 1.0f),
            atmosphereShaderMode: 3,
            atmosphereIntensity: 0.19f,
            particleColorA: new RgbaColor(0.76f, 0.46f, 1.00f, 0.64f),
            particleColorB: new RgbaColor(0.36f, 0.94f, 1.00f, 0.56f),
            particleDriftX: -0.22f,
            particleDriftY: 0.34f,
            particleMode: BiomeParticleMode.VoidWisp);

        public static BiomeThemeProfile GetProfile(GameAct act)
        {
            switch (act)
            {
                case GameAct.Act2: return Act2Profile;
                case GameAct.Act3: return Act3Profile;
                case GameAct.Act4: return Act4Profile;
                case GameAct.Act1:
                default:
                    return Act1Profile;
            }
        }

        /// <summary>
        /// Cycles Endless Mode across all 4 biomes every 2 waves:
        /// Waves 1-2 -> Act1, 3-4 -> Act2, 5-6 -> Act3, 7-8 -> Act4, 9-10 -> Act1...
        /// </summary>
        public static GameAct ResolveEndlessBiome(int waveNumber)
        {
            int clampedWave = Math.Max(1, waveNumber);
            int idx = ((clampedWave - 1) / 2) % 4;
            switch (idx)
            {
                case 1: return GameAct.Act2;
                case 2: return GameAct.Act3;
                case 3: return GameAct.Act4;
                default: return GameAct.Act1;
            }
        }
    }
}

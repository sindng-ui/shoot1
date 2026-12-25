using NUnit.Framework;
using HappyShoot.Domain.Background;
using HappyShoot.Domain.Events;

namespace HappyShoot.Domain.Tests
{
    [TestFixture]
    public class Phase11ABiomeBackgroundTests
    {
        [Test]
        public void BiomeThemeCatalog_ProvidesDistinctProfilesForAllFourActs()
        {
            var p1 = BiomeThemeCatalog.GetProfile(GameAct.Act1);
            var p2 = BiomeThemeCatalog.GetProfile(GameAct.Act2);
            var p3 = BiomeThemeCatalog.GetProfile(GameAct.Act3);
            var p4 = BiomeThemeCatalog.GetProfile(GameAct.Act4);

            Assert.AreEqual(GameAct.Act1, p1.Act);
            Assert.AreEqual(GameAct.Act2, p2.Act);
            Assert.AreEqual(GameAct.Act3, p3.Act);
            Assert.AreEqual(GameAct.Act4, p4.Act);

            Assert.AreEqual(0, p1.AtmosphereShaderMode);
            Assert.AreEqual(1, p2.AtmosphereShaderMode);
            Assert.AreEqual(2, p3.AtmosphereShaderMode);
            Assert.AreEqual(3, p4.AtmosphereShaderMode);

            Assert.AreEqual(BiomeParticleMode.FireflyLeaf, p1.ParticleMode);
            Assert.AreEqual(BiomeParticleMode.ArcaneSpark, p2.ParticleMode);
            Assert.AreEqual(BiomeParticleMode.VolcanoEmber, p3.ParticleMode);
            Assert.AreEqual(BiomeParticleMode.VoidWisp, p4.ParticleMode);

            Assert.IsFalse(string.IsNullOrEmpty(p1.ThemeNameKo));
            Assert.IsFalse(string.IsNullOrEmpty(p2.ThemeNameKo));
            Assert.IsFalse(string.IsNullOrEmpty(p3.ThemeNameKo));
            Assert.IsFalse(string.IsNullOrEmpty(p4.ThemeNameKo));
        }

        [Test]
        public void BiomeThemeCatalog_ResolveEndlessBiome_CyclesEveryTwoWavesAcrossFourActs()
        {
            Assert.AreEqual(GameAct.Act1, BiomeThemeCatalog.ResolveEndlessBiome(1));
            Assert.AreEqual(GameAct.Act1, BiomeThemeCatalog.ResolveEndlessBiome(2));
            Assert.AreEqual(GameAct.Act2, BiomeThemeCatalog.ResolveEndlessBiome(3));
            Assert.AreEqual(GameAct.Act2, BiomeThemeCatalog.ResolveEndlessBiome(4));
            Assert.AreEqual(GameAct.Act3, BiomeThemeCatalog.ResolveEndlessBiome(5));
            Assert.AreEqual(GameAct.Act3, BiomeThemeCatalog.ResolveEndlessBiome(6));
            Assert.AreEqual(GameAct.Act4, BiomeThemeCatalog.ResolveEndlessBiome(7));
            Assert.AreEqual(GameAct.Act4, BiomeThemeCatalog.ResolveEndlessBiome(8));
            Assert.AreEqual(GameAct.Act1, BiomeThemeCatalog.ResolveEndlessBiome(9));
        }

        [Test]
        public void InfiniteBiomePropLayout_IsDeterministicAcrossRepeatedQueries()
        {
            var bufA = new BiomePropPlacement[InfiniteBiomePropLayout.MaxPropsPerCell];
            var bufB = new BiomePropPlacement[InfiniteBiomePropLayout.MaxPropsPerCell];

            for (int y = -3; y <= 3; y++)
            {
                for (int x = -3; x <= 3; x++)
                {
                    int cA = InfiniteBiomePropLayout.EvaluateCell(x, y, GameAct.Act1, 2, false, false, bufA, bufA.Length);
                    int cB = InfiniteBiomePropLayout.EvaluateCell(x, y, GameAct.Act1, 2, false, false, bufB, bufB.Length);
                    Assert.AreEqual(cA, cB);
                    for (int i = 0; i < cA; i++)
                    {
                        Assert.AreEqual(bufA[i].PropVariantIndex, bufB[i].PropVariantIndex);
                        Assert.AreEqual(bufA[i].WorldX, bufB[i].WorldX, 0.0001f);
                        Assert.AreEqual(bufA[i].WorldY, bufB[i].WorldY, 0.0001f);
                        Assert.AreEqual(bufA[i].Scale, bufB[i].Scale, 0.0001f);
                    }
                }
            }
        }

        [Test]
        public void InfiniteBiomePropLayout_BastionSafeZone_KeepsArcaneCoreCenterClearOfStandingProps()
        {
            var buf = new BiomePropPlacement[InfiniteBiomePropLayout.MaxPropsPerCell];
            float minSafeSq = InfiniteBiomePropLayout.BastionCoreSafeRadius * InfiniteBiomePropLayout.BastionCoreSafeRadius;

            for (int y = -2; y <= 2; y++)
            {
                for (int x = -2; x <= 2; x++)
                {
                    int count = InfiniteBiomePropLayout.EvaluateCell(
                        x, y, GameAct.Act2, performancePreset: 2,
                        isBastionCoreSafeZone: true, isCarriageLaneMode: false, buf, buf.Length);
                    for (int i = 0; i < count; i++)
                    {
                        if (!buf[i].IsGroundDecal)
                        {
                            float distSq = buf[i].WorldX * buf[i].WorldX + buf[i].WorldY * buf[i].WorldY;
                            Assert.GreaterOrEqual(distSq, minSafeSq, "Standing prop must not obstruct Act 2 Arcane Core center.");
                        }
                    }
                }
            }
        }

        [Test]
        public void InfiniteBiomePropLayout_CarriageLaneMode_ClearsRoadCenterAndPopulatesCanyonEdges()
        {
            var buf = new BiomePropPlacement[InfiniteBiomePropLayout.MaxPropsPerCell];
            int edgeStandingCount = 0;

            for (int y = -2; y <= 2; y++)
            {
                for (int x = -12; x <= 12; x++)
                {
                    int count = InfiniteBiomePropLayout.EvaluateCell(
                        x, y, GameAct.Act2, performancePreset: 2,
                        isBastionCoreSafeZone: false, isCarriageLaneMode: true, buf, buf.Length);
                    for (int i = 0; i < count; i++)
                    {
                        if (!buf[i].IsGroundDecal)
                        {
                            float absY = System.Math.Abs(buf[i].WorldY);
                            Assert.GreaterOrEqual(absY, InfiniteBiomePropLayout.CarriageLaneHalfHeight,
                                "Standing prop must stay outside central carriage road lane.");
                            if (absY >= InfiniteBiomePropLayout.CarriageCanyonMinY && absY <= InfiniteBiomePropLayout.CarriageCanyonMaxY)
                            {
                                edgeStandingCount++;
                            }
                        }
                    }
                }
            }

            Assert.Greater(edgeStandingCount, 8, "Carriage canyon edges must populate rushing landmark props.");
        }

        [Test]
        public void InfiniteBiomePropLayout_PerformancePreset_ScalesPropDensityMonotonically()
        {
            var buf = new BiomePropPlacement[InfiniteBiomePropLayout.MaxPropsPerCell];
            int countLow = 0, countMid = 0, countHigh = 0;

            for (int y = -6; y <= 6; y++)
            {
                for (int x = -6; x <= 6; x++)
                {
                    countLow += InfiniteBiomePropLayout.EvaluateCell(x, y, GameAct.Act3, 0, false, false, buf, buf.Length);
                    countMid += InfiniteBiomePropLayout.EvaluateCell(x, y, GameAct.Act3, 1, false, false, buf, buf.Length);
                    countHigh += InfiniteBiomePropLayout.EvaluateCell(x, y, GameAct.Act3, 2, false, false, buf, buf.Length);
                }
            }

            Assert.Greater(countLow, 0);
            Assert.Less(countLow, countMid);
            Assert.Less(countMid, countHigh);
        }
    }
}

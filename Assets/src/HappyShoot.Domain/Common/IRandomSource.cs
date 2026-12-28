using System;

namespace HappyShoot.Domain.Common
{
    /// <summary>
    /// Pure C# zero-allocation random source abstraction enabling deterministic seeded
    /// wave progression, combat simulation, and unit testing without UnityEngine.Random coupling.
    /// </summary>
    public interface IRandomSource
    {
        /// <summary>Returns a uniform random float in [0.0f, 1.0f).</summary>
        float NextFloat();

        /// <summary>Returns a uniform random integer in [0, maxExclusive).</summary>
        int NextInt(int maxExclusive);

        /// <summary>Returns a uniform random integer in [minInclusive, maxExclusive).</summary>
        int NextInt(int minInclusive, int maxExclusive);

        /// <summary>Returns a uniform random float in [minInclusive, maxInclusive].</summary>
        float NextRange(float minInclusive, float maxInclusive);
    }

    /// <summary>
    /// Runtime default random source backed by System.Random (0-GC per call).
    /// </summary>
    public sealed class SystemRandomSource : IRandomSource
    {
        private readonly Random _random;

        public SystemRandomSource()
        {
            _random = new Random();
        }

        public SystemRandomSource(int seed)
        {
            _random = new Random(seed);
        }

        public float NextFloat() => (float)_random.NextDouble();

        public int NextInt(int maxExclusive) => maxExclusive <= 0 ? 0 : _random.Next(maxExclusive);

        public int NextInt(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive) return minInclusive;
            return _random.Next(minInclusive, maxExclusive);
        }

        public float NextRange(float minInclusive, float maxInclusive)
        {
            if (maxInclusive <= minInclusive) return minInclusive;
            return minInclusive + ((float)_random.NextDouble() * (maxInclusive - minInclusive));
        }
    }

    /// <summary>
    /// Deterministic seeded random source supporting exact sequence replay via Reset().
    /// </summary>
    public sealed class SeededRandomSource : IRandomSource
    {
        private Random _random;

        public int Seed { get; }

        public SeededRandomSource(int seed)
        {
            Seed = seed;
            _random = new Random(seed);
        }

        public void Reset()
        {
            _random = new Random(Seed);
        }

        public float NextFloat() => (float)_random.NextDouble();

        public int NextInt(int maxExclusive) => maxExclusive <= 0 ? 0 : _random.Next(maxExclusive);

        public int NextInt(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive) return minInclusive;
            return _random.Next(minInclusive, maxExclusive);
        }

        public float NextRange(float minInclusive, float maxInclusive)
        {
            if (maxInclusive <= minInclusive) return minInclusive;
            return minInclusive + ((float)_random.NextDouble() * (maxInclusive - minInclusive));
        }
    }
}

using System;

namespace Fangwood.Combat
{
    /// <summary>
    /// Randomness behind an interface so combat rules can be tested with a fixed seed.
    /// This file deliberately has no UnityEngine dependency.
    /// </summary>
    public interface IRandomSource
    {
        /// <summary>Uniform float in [0, 1).</summary>
        float Value();

        /// <summary>Uniform int in [minInclusive, maxExclusive).</summary>
        int Range(int minInclusive, int maxExclusive);
    }

    /// <summary>System.Random-backed source. Pass a seed for repeatable results.</summary>
    public class SystemRandomSource : IRandomSource
    {
        private readonly Random random;

        public SystemRandomSource() { random = new Random(); }
        public SystemRandomSource(int seed) { random = new Random(seed); }

        public float Value() => (float)random.NextDouble();

        public int Range(int minInclusive, int maxExclusive) =>
            maxExclusive <= minInclusive ? minInclusive : random.Next(minInclusive, maxExclusive);
    }

    /// <summary>Shared game-wide random source. Tests may swap it out.</summary>
    public static class GameRandom
    {
        public static IRandomSource Source { get; set; } = new SystemRandomSource();
    }
}

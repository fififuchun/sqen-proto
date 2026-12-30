using System;

namespace Sqen
{
    public interface IRandomSource
    {
        /// <summary>0 以上 1 未満。</summary>
        double NextValue();

        /// <summary>0 以上 max 未満。</summary>
        int NextIndex(int max);
    }

    public sealed class SystemRandomSource : IRandomSource
    {
        readonly Random random;

        public SystemRandomSource() => random = new Random();
        public SystemRandomSource(int seed) => random = new Random(seed);

        public double NextValue() => random.NextDouble();
        public int NextIndex(int max) => random.Next(max);
    }
}

using System;

namespace TheLastSasak.World.Generation
{
    /// <summary>
    /// Explicit deterministic PRNG (Re-make §22.2 / T-82).
    /// Algorithm: SplitMix64 seeding + xoshiro128** style 32-bit output.
    /// Does not use <see cref="UnityEngine.Random"/> or runtime object/string GetHashCode.
    /// Inherits <see cref="Random"/> so legacy catalog APIs accepting System.Random stay compatible.
    /// </summary>
    public sealed class DeterministicRng : Random
    {
        public const string AlgorithmId = "SplitMix64+Xoshiro128StarStar";
        public const int AlgorithmVersion = 1;

        uint _s0;
        uint _s1;
        uint _s2;
        uint _s3;

        public int Seed { get; private set; }

        public DeterministicRng(int seed) : base(SanitizeSeed(seed))
        {
            Reseed(seed);
        }

        public void Reseed(int seed)
        {
            Seed = SanitizeSeed(seed);
            ulong x = SplitMix64((ulong)(uint)Seed);
            _s0 = (uint)x;
            x = SplitMix64(x);
            _s1 = (uint)x;
            x = SplitMix64(x);
            _s2 = (uint)x;
            x = SplitMix64(x);
            _s3 = (uint)x;

            // Escape the all-zero state which is illegal for xoshiro.
            if ((_s0 | _s1 | _s2 | _s3) == 0u)
            {
                _s0 = 0x9E3779B9u;
                _s1 = 0x6C078965u;
                _s2 = 0xBB67AE85u;
                _s3 = 0x3C6EF372u;
            }
        }

        /// <summary>Forks an independent stream from this seed + salt (does not mutate parent state).</summary>
        public DeterministicRng Fork(int salt)
        {
            return new DeterministicRng(SeedHierarchy.HashCombine(Seed, salt));
        }

        public override int Next()
        {
            return (int)(NextUInt32() & 0x7FFFFFFF);
        }

        public override int Next(int maxValue)
        {
            if (maxValue <= 0)
                throw new ArgumentOutOfRangeException(nameof(maxValue));
            return (int)(NextUInt32() % (uint)maxValue);
        }

        public override int Next(int minValue, int maxValue)
        {
            if (minValue > maxValue)
                throw new ArgumentOutOfRangeException(nameof(minValue));
            if (minValue == maxValue)
                return minValue;

            uint range = (uint)(maxValue - minValue);
            return minValue + (int)(NextUInt32() % range);
        }

        public override double NextDouble()
        {
            // 53-bit precision float in [0,1)
            return (NextUInt32() >> 5) * (1.0 / (1u << 27)) + (NextUInt32() >> 6) * (1.0 / (1ul << 53));
        }

        public override void NextBytes(byte[] buffer)
        {
            if (buffer == null)
                throw new ArgumentNullException(nameof(buffer));

            int i = 0;
            while (i < buffer.Length)
            {
                uint value = NextUInt32();
                for (int b = 0; b < 4 && i < buffer.Length; b++, i++)
                {
                    buffer[i] = (byte)(value & 0xFF);
                    value >>= 8;
                }
            }
        }

        public float NextFloat() => (float)NextDouble();

        public bool NextBool() => (NextUInt32() & 1u) != 0u;

        public float Range(float minInclusive, float maxInclusive)
        {
            if (maxInclusive < minInclusive)
            {
                float tmp = minInclusive;
                minInclusive = maxInclusive;
                maxInclusive = tmp;
            }

            return minInclusive + (maxInclusive - minInclusive) * NextFloat();
        }

        protected override double Sample() => NextDouble();

        public uint NextUInt32()
        {
            // xoshiro128**
            uint result = Rotl(_s1 * 5u, 7) * 9u;
            uint t = _s1 << 9;

            _s2 ^= _s0;
            _s3 ^= _s1;
            _s1 ^= _s2;
            _s0 ^= _s3;

            _s2 ^= t;
            _s3 = Rotl(_s3, 11);

            return result;
        }

        public static int SanitizeSeed(int seed)
        {
            if (seed == 0)
                return 1;
            if (seed == int.MinValue)
                return 1;
            return seed;
        }

        static uint Rotl(uint x, int k) => (x << k) | (x >> (32 - k));

        static ulong SplitMix64(ulong x)
        {
            unchecked
            {
                x += 0x9E3779B97F4A7C15UL;
                x = (x ^ (x >> 30)) * 0xBF58476D1CE4E5B9UL;
                x = (x ^ (x >> 27)) * 0x94D049BB133111EBUL;
                return x ^ (x >> 31);
            }
        }
    }
}

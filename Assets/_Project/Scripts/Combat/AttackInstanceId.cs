using System;
using System.Threading;

namespace TheLastSasak.Combat
{
    /// <summary>
    /// Unique identity for a single attack execution (Re-make §7.1 [LOCK]).
    /// Every attack execution must allocate a new id via <see cref="Next"/>.
    /// A normal attack may damage the same entity only once per AttackInstanceId.
    /// </summary>
    [Serializable]
    public readonly struct AttackInstanceId : IEquatable<AttackInstanceId>
    {
        public static readonly AttackInstanceId Invalid = default;

        private static int s_nextValue;

        public readonly uint Value;

        public AttackInstanceId(uint value)
        {
            Value = value;
        }

        public bool IsValid => Value != 0u;

        /// <summary>
        /// Allocates a process-unique attack instance id. Thread-safe for background spawn paths.
        /// </summary>
        public static AttackInstanceId Next()
        {
            int allocated;
            do
            {
                allocated = Interlocked.Increment(ref s_nextValue);
                if (allocated == int.MaxValue)
                    Interlocked.CompareExchange(ref s_nextValue, 0, int.MaxValue);
            }
            while (allocated <= 0);

            return new AttackInstanceId((uint)allocated);
        }

        /// <summary>
        /// Test / deserialization helper. Prefer <see cref="Next"/> for gameplay allocation.
        /// </summary>
        public static AttackInstanceId FromRaw(uint value) => new AttackInstanceId(value);

        /// <summary>
        /// Resets the allocator. Intended for EditMode / domain-reload tests only — not gameplay.
        /// </summary>
        public static void ResetAllocatorForTests()
        {
            Interlocked.Exchange(ref s_nextValue, 0);
        }

        public bool Equals(AttackInstanceId other) => Value == other.Value;

        public override bool Equals(object obj) => obj is AttackInstanceId other && Equals(other);

        public override int GetHashCode() => (int)Value;

        public override string ToString() => IsValid ? $"Atk#{Value}" : "Atk#Invalid";

        public static bool operator ==(AttackInstanceId left, AttackInstanceId right) => left.Equals(right);
        public static bool operator !=(AttackInstanceId left, AttackInstanceId right) => !left.Equals(right);
    }
}

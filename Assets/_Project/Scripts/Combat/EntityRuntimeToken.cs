using System;

namespace TheLastSasak.Combat
{
    /// <summary>
    /// Pool-safe runtime identity for an actor (Re-make §7.2).
    /// Equality compares <see cref="ActorId"/> and <see cref="SpawnGeneration"/> together.
    /// Hash codes may accelerate lookup but are never treated as unique identifiers by themselves.
    /// </summary>
    [Serializable]
    public readonly struct EntityRuntimeToken : IEquatable<EntityRuntimeToken>
    {
        public static readonly EntityRuntimeToken Invalid = default;

        public readonly uint ActorId;
        public readonly uint SpawnGeneration;

        public EntityRuntimeToken(uint actorId, uint spawnGeneration)
        {
            ActorId = actorId;
            SpawnGeneration = spawnGeneration;
        }

        /// <summary>
        /// True when this token has a non-zero ActorId (generation may be 0 only for Invalid).
        /// </summary>
        public bool IsValid => ActorId != 0u;

        /// <summary>
        /// Same actor with SpawnGeneration incremented (Re-make §42.3 OnSpawnFromPool step 1).
        /// </summary>
        public EntityRuntimeToken AdvanceSpawnGeneration()
        {
            if (!IsValid)
                return Invalid;

            uint nextGeneration = SpawnGeneration == uint.MaxValue
                ? 1u
                : SpawnGeneration + 1u;

            return new EntityRuntimeToken(ActorId, nextGeneration);
        }

        /// <summary>
        /// First lifetime token for a newly assigned actor id (generation starts at 1).
        /// </summary>
        public static EntityRuntimeToken CreateInitial(uint actorId)
        {
            if (actorId == 0u)
                return Invalid;

            return new EntityRuntimeToken(actorId, 1u);
        }

        public bool Equals(EntityRuntimeToken other)
        {
            return ActorId == other.ActorId && SpawnGeneration == other.SpawnGeneration;
        }

        public override bool Equals(object obj)
        {
            return obj is EntityRuntimeToken other && Equals(other);
        }

        /// <summary>
        /// Lookup acceleration only — uniqueness always requires full equality of both fields (§7.2).
        /// </summary>
        public override int GetHashCode()
        {
            unchecked
            {
                return ((int)ActorId * 397) ^ (int)SpawnGeneration;
            }
        }

        public override string ToString()
        {
            return IsValid
                ? $"Entity#{ActorId}:gen{SpawnGeneration}"
                : "Entity#Invalid";
        }

        public static bool operator ==(EntityRuntimeToken left, EntityRuntimeToken right) => left.Equals(right);
        public static bool operator !=(EntityRuntimeToken left, EntityRuntimeToken right) => !left.Equals(right);
    }
}

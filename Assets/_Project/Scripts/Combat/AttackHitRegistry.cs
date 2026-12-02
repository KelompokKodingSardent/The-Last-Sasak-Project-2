using System.Collections.Generic;
using UnityEngine;

namespace TheLastSasak.Combat
{
    /// <summary>
    /// Per-attack already-hit set keyed by <see cref="EntityRuntimeToken"/> (Re-make §7.1–7.2).
    /// Uses type-safe struct equality so a pooled actor with a new SpawnGeneration cannot
    /// inherit hit history from a previous lifetime. Hash codes accelerate lookup only.
    /// </summary>
    public sealed class AttackHitRegistry
    {
        /// <summary>
        /// Process-wide registry used by hitboxes, projectiles, and <see cref="PoolManager"/> (§7.1 / T-58).
        /// </summary>
        public static AttackHitRegistry Shared { get; } = new AttackHitRegistry();

        private readonly Dictionary<AttackInstanceId, HashSet<EntityRuntimeToken>> _hitsByAttack =
            new Dictionary<AttackInstanceId, HashSet<EntityRuntimeToken>>();

        private readonly Stack<HashSet<EntityRuntimeToken>> _setPool =
            new Stack<HashSet<EntityRuntimeToken>>(8);

        private readonly List<EntityRuntimeToken> _tokenScratch = new List<EntityRuntimeToken>(8);
        private readonly List<AttackInstanceId> _attackScratch = new List<AttackInstanceId>(8);

        public int ActiveAttackCount => _hitsByAttack.Count;

        /// <summary>
        /// Returns true if this attack has not yet recorded a hit on <paramref name="target"/>,
        /// and records the hit. Returns false if already hit or either identity is invalid.
        /// </summary>
        public bool TryRegisterHit(AttackInstanceId attackId, EntityRuntimeToken target)
        {
            if (!attackId.IsValid || !target.IsValid)
                return false;

            HashSet<EntityRuntimeToken> hits = GetOrCreateHitSet(attackId);
            return hits.Add(target);
        }

        /// <summary>
        /// True when <paramref name="target"/> is already in this attack's hit set.
        /// </summary>
        public bool HasAlreadyHit(AttackInstanceId attackId, EntityRuntimeToken target)
        {
            if (!attackId.IsValid || !target.IsValid)
                return false;

            return _hitsByAttack.TryGetValue(attackId, out HashSet<EntityRuntimeToken> hits)
                   && hits.Contains(target);
        }

        /// <summary>
        /// Count of distinct entity tokens already hit by this attack instance.
        /// </summary>
        public int GetHitCount(AttackInstanceId attackId)
        {
            if (!attackId.IsValid)
                return 0;

            return _hitsByAttack.TryGetValue(attackId, out HashSet<EntityRuntimeToken> hits)
                ? hits.Count
                : 0;
        }

        /// <summary>
        /// Clears hit history for one attack execution (end of swing / attack lifetime).
        /// </summary>
        public void ClearAttack(AttackInstanceId attackId)
        {
            if (!attackId.IsValid)
                return;

            if (!_hitsByAttack.TryGetValue(attackId, out HashSet<EntityRuntimeToken> hits))
                return;

            _hitsByAttack.Remove(attackId);
            RecycleHitSet(hits);
        }

        /// <summary>
        /// Removes every recorded hit that matches <paramref name="actorId"/> across all attacks.
        /// Used when an actor is returned to pool so stale tokens cannot linger (§42.3).
        /// </summary>
        public void ClearHitsForActor(uint actorId)
        {
            if (actorId == 0u || _hitsByAttack.Count == 0)
                return;

            _attackScratch.Clear();

            foreach (KeyValuePair<AttackInstanceId, HashSet<EntityRuntimeToken>> pair in _hitsByAttack)
            {
                HashSet<EntityRuntimeToken> hits = pair.Value;
                if (hits.Count == 0)
                    continue;

                _tokenScratch.Clear();
                foreach (EntityRuntimeToken token in hits)
                {
                    if (token.ActorId == actorId)
                        _tokenScratch.Add(token);
                }

                if (_tokenScratch.Count == 0)
                    continue;

                for (int i = 0; i < _tokenScratch.Count; i++)
                    hits.Remove(_tokenScratch[i]);

                if (hits.Count == 0)
                    _attackScratch.Add(pair.Key);
            }

            for (int i = 0; i < _attackScratch.Count; i++)
            {
                AttackInstanceId id = _attackScratch[i];
                if (!_hitsByAttack.TryGetValue(id, out HashSet<EntityRuntimeToken> hits))
                    continue;

                _hitsByAttack.Remove(id);
                RecycleHitSet(hits);
            }

            _tokenScratch.Clear();
            _attackScratch.Clear();
        }

        /// <summary>
        /// Full registry wipe (Re-make §42.3 Clear Hit Registry state / pool reset).
        /// </summary>
        public void ClearAll()
        {
            if (_hitsByAttack.Count == 0)
                return;

            foreach (HashSet<EntityRuntimeToken> hits in _hitsByAttack.Values)
                RecycleHitSet(hits);

            _hitsByAttack.Clear();
        }

        /// <summary>
        /// Resolves the pool-safe hit identity for a collider / actor hierarchy (§7.2).
        /// Prefers <see cref="PooledObject"/> / <see cref="IPoolSpawnIdentity"/>; returns Invalid when absent.
        /// </summary>
        public static EntityRuntimeToken ResolveTargetToken(Component target)
        {
            if (target == null)
                return EntityRuntimeToken.Invalid;

            return ResolveTargetToken(target.gameObject);
        }

        /// <summary>
        /// Resolves the pool-safe hit identity for a GameObject hierarchy (§7.2).
        /// </summary>
        public static EntityRuntimeToken ResolveTargetToken(GameObject target)
        {
            if (target == null)
                return EntityRuntimeToken.Invalid;

            PooledObject pooled = target.GetComponentInParent<PooledObject>();
            if (pooled != null && pooled.RuntimeToken.IsValid)
                return pooled.RuntimeToken;

            IPoolSpawnIdentity identity = target.GetComponentInParent<IPoolSpawnIdentity>();
            if (identity != null && identity.RuntimeToken.IsValid)
                return identity.RuntimeToken;

            return EntityFactory.GetRuntimeToken(target);
        }

        /// <summary>
        /// Registers a hit against a collider using token identity when available.
        /// Returns false when already hit or identities are invalid.
        /// </summary>
        public bool TryRegisterHit(AttackInstanceId attackId, Collider targetCollider)
        {
            EntityRuntimeToken token = ResolveTargetToken(targetCollider);
            return TryRegisterHit(attackId, token);
        }

        private HashSet<EntityRuntimeToken> GetOrCreateHitSet(AttackInstanceId attackId)
        {
            if (_hitsByAttack.TryGetValue(attackId, out HashSet<EntityRuntimeToken> existing))
                return existing;

            HashSet<EntityRuntimeToken> created = RentHitSet();
            _hitsByAttack.Add(attackId, created);
            return created;
        }

        private HashSet<EntityRuntimeToken> RentHitSet()
        {
            if (_setPool.Count > 0)
                return _setPool.Pop();

            // Default EqualityComparer<EntityRuntimeToken> uses IEquatable — type-safe dual-field equality.
            return new HashSet<EntityRuntimeToken>();
        }

        private void RecycleHitSet(HashSet<EntityRuntimeToken> hits)
        {
            hits.Clear();
            _setPool.Push(hits);
        }
    }
}

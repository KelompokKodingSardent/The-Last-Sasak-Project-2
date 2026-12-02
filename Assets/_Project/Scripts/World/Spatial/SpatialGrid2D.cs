using System;
using System.Collections.Generic;
using TheLastSasak.Data;
using UnityEngine;

namespace TheLastSasak.World.Spatial
{
    /// <summary>
    /// Result of a radius / nearest query against <see cref="SpatialGrid2D"/>.
    /// </summary>
    public readonly struct SpatialQueryHit : IComparable<SpatialQueryHit>
    {
        public readonly int Id;
        public readonly float SqrDistance;
        public readonly Vector3 Position;

        public SpatialQueryHit(int id, float sqrDistance, Vector3 position)
        {
            Id = id;
            SqrDistance = sqrDistance;
            Position = position;
        }

        public float Distance => Mathf.Sqrt(SqrDistance);

        public int CompareTo(SpatialQueryHit other) => SqrDistance.CompareTo(other.SqrDistance);
    }

    /// <summary>
    /// Uniform 2D spatial hash on the XZ gameplay plane (Re-make §41.4 / T-40).
    /// Used by Petir chain queries (§16.2), XP gem overflow merge (§28.4), and spawn candidate scans.
    /// Not a MonoBehaviour — callers own lifetime (encounter / anomaly / loot systems).
    /// </summary>
    public sealed class SpatialGrid2D
    {
        public const float DefaultCellSizeMeters = 2f;
        public const float RecommendedPetirCellSizeMeters = 2.25f;
        public const float RecommendedXpGemCellSizeMeters = 3f;

        readonly float _cellSize;
        readonly float _invCellSize;
        readonly Dictionary<long, List<int>> _cells = new Dictionary<long, List<int>>(256);
        readonly Dictionary<int, Vector3> _positions = new Dictionary<int, Vector3>(256);
        readonly Dictionary<int, long> _cellKeys = new Dictionary<int, long>(256);

        readonly List<SpatialQueryHit> _hitScratch = new List<SpatialQueryHit>(64);

        public float CellSize => _cellSize;
        public int Count => _positions.Count;
        public int OccupiedCellCount => _cells.Count;

        public SpatialGrid2D(float cellSizeMeters = DefaultCellSizeMeters)
        {
            _cellSize = Mathf.Max(0.1f, cellSizeMeters);
            _invCellSize = 1f / _cellSize;
        }

        /// <summary>Factory tuned for Petir 4.5 m chain searches (§16.2).</summary>
        public static SpatialGrid2D CreateForPetirChain()
        {
            return new SpatialGrid2D(RecommendedPetirCellSizeMeters);
        }

        /// <summary>Factory tuned for XP gem overflow merge scans (§28.4).</summary>
        public static SpatialGrid2D CreateForXpGemMerge()
        {
            return new SpatialGrid2D(RecommendedXpGemCellSizeMeters);
        }

        public void Clear()
        {
            _cells.Clear();
            _positions.Clear();
            _cellKeys.Clear();
            _hitScratch.Clear();
        }

        public bool Contains(int id) => _positions.ContainsKey(id);

        public bool TryGetPosition(int id, out Vector3 position) => _positions.TryGetValue(id, out position);

        /// <summary>Insert or replace an entry. Y is preserved for world queries but hashing uses XZ only.</summary>
        public void Insert(int id, Vector3 worldPosition)
        {
            if (_positions.ContainsKey(id))
            {
                Update(id, worldPosition);
                return;
            }

            long key = PackCell(worldPosition);
            _positions[id] = worldPosition;
            _cellKeys[id] = key;
            GetOrCreateCell(key).Add(id);
        }

        public void Insert(int id, float x, float z, float y = 0f)
        {
            Insert(id, new Vector3(x, y, z));
        }

        public bool Remove(int id)
        {
            if (!_positions.Remove(id))
                return false;

            if (_cellKeys.TryGetValue(id, out long key))
            {
                _cellKeys.Remove(id);
                if (_cells.TryGetValue(key, out List<int> bucket))
                {
                    bucket.Remove(id);
                    if (bucket.Count == 0)
                        _cells.Remove(key);
                }
            }

            return true;
        }

        public bool Update(int id, Vector3 worldPosition)
        {
            if (!_positions.ContainsKey(id))
            {
                Insert(id, worldPosition);
                return true;
            }

            long newKey = PackCell(worldPosition);
            long oldKey = _cellKeys[id];
            _positions[id] = worldPosition;

            if (newKey == oldKey)
                return false;

            if (_cells.TryGetValue(oldKey, out List<int> oldBucket))
            {
                oldBucket.Remove(id);
                if (oldBucket.Count == 0)
                    _cells.Remove(oldKey);
            }

            _cellKeys[id] = newKey;
            GetOrCreateCell(newKey).Add(id);
            return true;
        }

        /// <summary>
        /// Collect ids within <paramref name="radiusMeters"/> on the XZ plane (unsorted).
        /// Returns the number of ids written into <paramref name="results"/>.
        /// </summary>
        public int QueryRadius(Vector3 center, float radiusMeters, List<int> results, int maxResults = int.MaxValue)
        {
            if (results == null)
                throw new ArgumentNullException(nameof(results));

            results.Clear();
            if (radiusMeters < 0f || maxResults <= 0 || Count == 0)
                return 0;

            float radiusSqr = radiusMeters * radiusMeters;
            GetCellBounds(center, radiusMeters, out int minX, out int maxX, out int minZ, out int maxZ);

            for (int cz = minZ; cz <= maxZ; cz++)
            {
                for (int cx = minX; cx <= maxX; cx++)
                {
                    long key = PackCellIndices(cx, cz);
                    if (!_cells.TryGetValue(key, out List<int> bucket))
                        continue;

                    for (int i = 0; i < bucket.Count; i++)
                    {
                        int id = bucket[i];
                        if (!_positions.TryGetValue(id, out Vector3 pos))
                            continue;

                        if (HorizontalSqrDistance(center, pos) > radiusSqr)
                            continue;

                        results.Add(id);
                        if (results.Count >= maxResults)
                            return results.Count;
                    }
                }
            }

            return results.Count;
        }

        /// <summary>
        /// Collect hits sorted nearest-first. Optional <paramref name="excludeId"/> skips self (Petir origin).
        /// Caps at <paramref name="maxResults"/> after sort (Petir: <see cref="CombatTaxonomy.PetirMaxTargets"/>).
        /// </summary>
        public int QueryRadiusSorted(
            Vector3 center,
            float radiusMeters,
            List<SpatialQueryHit> results,
            int maxResults = int.MaxValue,
            int excludeId = int.MinValue)
        {
            if (results == null)
                throw new ArgumentNullException(nameof(results));

            results.Clear();
            if (radiusMeters < 0f || maxResults <= 0 || Count == 0)
                return 0;

            float radiusSqr = radiusMeters * radiusMeters;
            GetCellBounds(center, radiusMeters, out int minX, out int maxX, out int minZ, out int maxZ);

            _hitScratch.Clear();
            for (int cz = minZ; cz <= maxZ; cz++)
            {
                for (int cx = minX; cx <= maxX; cx++)
                {
                    long key = PackCellIndices(cx, cz);
                    if (!_cells.TryGetValue(key, out List<int> bucket))
                        continue;

                    for (int i = 0; i < bucket.Count; i++)
                    {
                        int id = bucket[i];
                        if (id == excludeId)
                            continue;

                        if (!_positions.TryGetValue(id, out Vector3 pos))
                            continue;

                        float sqr = HorizontalSqrDistance(center, pos);
                        if (sqr > radiusSqr)
                            continue;

                        _hitScratch.Add(new SpatialQueryHit(id, sqr, pos));
                    }
                }
            }

            _hitScratch.Sort();
            int take = Mathf.Min(maxResults, _hitScratch.Count);
            for (int i = 0; i < take; i++)
                results.Add(_hitScratch[i]);

            return results.Count;
        }

        /// <summary>§16.2 Petir helper — nearest targets inside 4.5 m, max 4, excluding origin.</summary>
        public int QueryPetirChainTargets(
            Vector3 origin,
            List<SpatialQueryHit> results,
            int excludeId = int.MinValue,
            float radiusMeters = -1f,
            int maxTargets = -1)
        {
            if (radiusMeters < 0f)
                radiusMeters = CombatTaxonomy.PetirSearchRadiusMeters;
            if (maxTargets < 0)
                maxTargets = CombatTaxonomy.PetirMaxTargets;

            return QueryRadiusSorted(origin, radiusMeters, results, maxTargets, excludeId);
        }

        /// <summary>
        /// §28.4 XP gem overflow merge — find the nearest existing gem within merge radius.
        /// Returns false when none exist (caller may spawn normally).
        /// </summary>
        public bool TryFindXpGemMergeTarget(
            Vector3 newGemPosition,
            float mergeRadiusMeters,
            out SpatialQueryHit hit,
            int excludeId = int.MinValue)
        {
            hit = default;
            if (mergeRadiusMeters < 0f || Count == 0)
                return false;

            _hitScratch.Clear();
            QueryRadiusSorted(newGemPosition, mergeRadiusMeters, _hitScratch, maxResults: 1, excludeId);
            if (_hitScratch.Count == 0)
                return false;

            hit = _hitScratch[0];
            return true;
        }

        public bool TryFindNearest(
            Vector3 center,
            float radiusMeters,
            out SpatialQueryHit hit,
            int excludeId = int.MinValue)
        {
            hit = default;
            _hitScratch.Clear();
            QueryRadiusSorted(center, radiusMeters, _hitScratch, maxResults: 1, excludeId);
            if (_hitScratch.Count == 0)
                return false;

            hit = _hitScratch[0];
            return true;
        }

        /// <summary>
        /// Spawn fairness helper — gather candidate ids in an annulus [minRadius, maxRadius].
        /// Results are unsorted ids (caller applies viewport / NavMesh filters).
        /// </summary>
        public int QueryAnnulus(
            Vector3 center,
            float minRadiusMeters,
            float maxRadiusMeters,
            List<int> results,
            int maxResults = int.MaxValue)
        {
            if (results == null)
                throw new ArgumentNullException(nameof(results));

            results.Clear();
            if (maxRadiusMeters < 0f || maxResults <= 0 || Count == 0)
                return 0;

            minRadiusMeters = Mathf.Max(0f, minRadiusMeters);
            if (minRadiusMeters > maxRadiusMeters)
                return 0;

            float minSqr = minRadiusMeters * minRadiusMeters;
            float maxSqr = maxRadiusMeters * maxRadiusMeters;
            GetCellBounds(center, maxRadiusMeters, out int minX, out int maxX, out int minZ, out int maxZ);

            for (int cz = minZ; cz <= maxZ; cz++)
            {
                for (int cx = minX; cx <= maxX; cx++)
                {
                    long key = PackCellIndices(cx, cz);
                    if (!_cells.TryGetValue(key, out List<int> bucket))
                        continue;

                    for (int i = 0; i < bucket.Count; i++)
                    {
                        int id = bucket[i];
                        if (!_positions.TryGetValue(id, out Vector3 pos))
                            continue;

                        float sqr = HorizontalSqrDistance(center, pos);
                        if (sqr < minSqr || sqr > maxSqr)
                            continue;

                        results.Add(id);
                        if (results.Count >= maxResults)
                            return results.Count;
                    }
                }
            }

            return results.Count;
        }

        /// <summary>Enumerate all stored ids (allocation-free via callback).</summary>
        public void ForEach(Action<int, Vector3> visitor)
        {
            if (visitor == null)
                return;

            foreach (var kvp in _positions)
                visitor(kvp.Key, kvp.Value);
        }

        public bool RebuildFrom(IReadOnlyList<(int id, Vector3 position)> entries)
        {
            Clear();
            if (entries == null)
                return false;

            for (int i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                Insert(entry.id, entry.position);
            }

            return true;
        }

        List<int> GetOrCreateCell(long key)
        {
            if (!_cells.TryGetValue(key, out List<int> bucket))
            {
                bucket = new List<int>(8);
                _cells[key] = bucket;
            }

            return bucket;
        }

        long PackCell(Vector3 worldPosition)
        {
            int cx = Mathf.FloorToInt(worldPosition.x * _invCellSize);
            int cz = Mathf.FloorToInt(worldPosition.z * _invCellSize);
            return PackCellIndices(cx, cz);
        }

        static long PackCellIndices(int cellX, int cellZ)
        {
            // Pack two signed 32-bit cell indices into one 64-bit key.
            unchecked
            {
                return ((long)cellX << 32) ^ (uint)cellZ;
            }
        }

        void GetCellBounds(
            Vector3 center,
            float radiusMeters,
            out int minX,
            out int maxX,
            out int minZ,
            out int maxZ)
        {
            minX = Mathf.FloorToInt((center.x - radiusMeters) * _invCellSize);
            maxX = Mathf.FloorToInt((center.x + radiusMeters) * _invCellSize);
            minZ = Mathf.FloorToInt((center.z - radiusMeters) * _invCellSize);
            maxZ = Mathf.FloorToInt((center.z + radiusMeters) * _invCellSize);
        }

        static float HorizontalSqrDistance(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return dx * dx + dz * dz;
        }
    }
}

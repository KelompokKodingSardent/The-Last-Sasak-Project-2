using System.Collections.Generic;
using TheLastSasak.World.Generation;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;

/// <summary>
/// Runtime NavMesh bake + continuity helpers (T-83 / §23.4).
/// NavMeshLink must not substitute for incompatible floor geometry.
/// </summary>
[RequireComponent(typeof(NavMeshSurface))]
public class RuntimeNavMeshBuilder : MonoBehaviour
{
    private NavMeshSurface navMeshSurface;

    [Tooltip("Biarkan true untuk scene statis (ForestRun), set false untuk scene prosedural (WorldGenerationTest).")]
    public bool BakeOnStart = true;

    [Header("§23.4 Continuity")]
    [SerializeField] float sampleRadius = 3f;
    [SerializeField] bool rejectArbitraryNavMeshLinkSubstitute = true;

    public bool IsBaked { get; private set; }
    public bool RejectArbitraryNavMeshLinkSubstitute => rejectArbitraryNavMeshLinkSubstitute;

    private void Awake()
    {
        navMeshSurface = GetComponent<NavMeshSurface>();
    }

    private void Start()
    {
        if (BakeOnStart)
            BakeNavMeshRuntime();
    }

    public bool BakeNavMeshRuntime()
    {
        if (navMeshSurface == null)
            navMeshSurface = GetComponent<NavMeshSurface>();

        if (navMeshSurface == null)
        {
            Debug.LogError("[RuntimeNavMeshBuilder] Komponen NavMeshSurface tidak ditemukan.");
            IsBaked = false;
            return false;
        }

        navMeshSurface.BuildNavMesh();
        IsBaked = navMeshSurface.navMeshData != null;
        return IsBaked;
    }

    public void ClearNavMesh()
    {
        if (navMeshSurface != null)
            navMeshSurface.RemoveData();

        IsBaked = false;
    }

    public bool TrySamplePosition(Vector3 rawPosition, float maxDistance, out Vector3 validPosition)
    {
        float radius = maxDistance > 0f ? maxDistance : sampleRadius;
        if (NavMesh.SamplePosition(rawPosition, out NavMeshHit hit, radius, NavMesh.AllAreas))
        {
            validPosition = hit.position;
            return true;
        }

        validPosition = rawPosition;
        return false;
    }

    /// <summary>
    /// §23.4 Validates contiguous NavMesh path across consecutive chunk world positions.
    /// Does not create NavMeshLinks to paper over gaps.
    /// </summary>
    public bool ValidateChunkRouteContinuity(GeneratedChunkMap map, List<string> errors)
    {
        if (map == null || map.Route == null || map.Route.Count == 0)
        {
            errors?.Add("GeneratedChunkMap route empty.");
            return false;
        }

        if (!IsBaked && !BakeNavMeshRuntime())
        {
            errors?.Add("NavMesh bake failed before continuity check.");
            return false;
        }

        bool ok = true;
        NavMeshPath path = new NavMeshPath();

        for (int i = 0; i < map.Route.Count; i++)
        {
            ChunkPlanEntry entry = map.Route[i];
            if (entry == null)
                continue;

            if (!TrySamplePosition(entry.WorldPosition, sampleRadius, out Vector3 sampled))
            {
                errors?.Add($"Chunk '{entry.ChunkId}' center not on NavMesh.");
                ok = false;
                continue;
            }

            entry.WorldPosition = sampled;

            if (i == 0)
                continue;

            ChunkPlanEntry prev = map.Route[i - 1];
            if (prev == null)
                continue;

            if (!TrySamplePosition(prev.WorldPosition, sampleRadius, out Vector3 prevSampled))
                continue;

            bool pathFound = NavMesh.CalculatePath(prevSampled, sampled, NavMesh.AllAreas, path);
            if (!pathFound || path.status != NavMeshPathStatus.PathComplete)
            {
                errors?.Add(
                    $"NavMesh discontinuity between '{prev.ChunkId}' → '{entry.ChunkId}' " +
                    $"(status={path.status}). NavMeshLink substitute forbidden={rejectArbitraryNavMeshLinkSubstitute}.");
                ok = false;
            }

            // Floor height compatibility (soft): large deltas indicate incompatible geometry.
            if (prev.Metadata != null && entry.Metadata != null
                && prev.Metadata.RequiresCompatibleFloorGeometry
                && entry.Metadata.RequiresCompatibleFloorGeometry)
            {
                float dy = Mathf.Abs(prev.Metadata.GroundHeight - entry.Metadata.GroundHeight);
                if (dy > 1.25f)
                {
                    errors?.Add(
                        $"Floor height mismatch {dy:F2}m between '{prev.ChunkId}' and '{entry.ChunkId}' (§23.4).");
                    ok = false;
                }
            }
        }

        return ok;
    }
}

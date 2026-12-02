using System.Collections.Generic;
using TheLastSasak.Data;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Authored spawn anchor for room/chunk encounters.
/// Fairness validation (distance + viewport) is owned by SpawnFairnessValidator (T-74).
/// </summary>
public class EnemySpawnPoint : MonoBehaviour
{
    [Header("Legacy Fallback Archetype")]
    [Tooltip("Digunakan jika RoomController tidak memakai EncounterCompositionSO.")]
    [FormerlySerializedAs("Archetype")]
    public EnemyArchetype Archetype = EnemyArchetype.Melee;

    [Header("Remake Roster (§17.1 / §20)")]
    [SerializeField] private EnemyRosterArchetype remakeRosterArchetype = EnemyRosterArchetype.Chaser;
    [SerializeField] private bool useRemakeRosterOverride;

    [Header("Phase 05 — Spatial Spawn Tags")]
    [Tooltip("Contoh: Center, OuterPerimeter, RangedPosition, ElitePosition, AmbushPosition")]
    [FormerlySerializedAs("SpawnTags")]
    public List<string> SpawnTags = new List<string>();

    [Header("Fairness (§24.1 — SpawnFairnessValidator)")]
    [SerializeField] private bool requireOffScreenSpawn = true;
    [SerializeField] private float overrideMinPlayerDistance = -1f;
    [SerializeField] private Collider spawnBoundsOverride;

    [Header("Gizmo Visualization")]
    [FormerlySerializedAs("ShowGizmos")]
    public bool ShowGizmos = true;

    public EnemyRosterArchetype RemakeRosterArchetype =>
        useRemakeRosterOverride
            ? remakeRosterArchetype
            : CombatTaxonomy.FromLegacyEnemyArchetype(Archetype);

    public bool RequireOffScreenSpawn => requireOffScreenSpawn;
    public Collider SpawnBounds => spawnBoundsOverride != null ? spawnBoundsOverride : GetComponent<Collider>();

    public float ResolveMinPlayerDistance(float defaultMeters)
    {
        return overrideMinPlayerDistance > 0f ? overrideMinPlayerDistance : defaultMeters;
    }

    /// <summary>Distance + viewport exclusion via <see cref="TheLastSasak.World.Spawning.SpawnFairnessValidator"/>.</summary>
    public bool PassesFairness(Transform player)
    {
        if (!requireOffScreenSpawn)
            return true;

        float minDist = ResolveMinPlayerDistance(
            TheLastSasak.World.Spawning.SpawnFairnessValidator.DefaultMinPlayerDistanceMeters);

        TheLastSasak.World.Spawning.SpawnFairnessValidator validator =
            TheLastSasak.World.Spawning.SpawnFairnessValidator.Instance;
        if (validator != null)
            return validator.ValidateCandidate(transform.position, player, SpawnBounds, minDist);

        if (player == null)
            return true;

        Vector3 flat = player.position;
        flat.y = transform.position.y;
        return (transform.position - flat).sqrMagnitude >= minDist * minDist;
    }

    public bool HasTag(string tag)
    {
        if (string.IsNullOrWhiteSpace(tag) || SpawnTags == null)
            return false;

        string target = tag.Trim();
        for (int i = 0; i < SpawnTags.Count; i++)
        {
            if (!string.IsNullOrWhiteSpace(SpawnTags[i]) &&
                string.Equals(SpawnTags[i].Trim(), target, System.StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    public bool HasAnyTag()
    {
        if (SpawnTags == null)
            return false;

        for (int i = 0; i < SpawnTags.Count; i++)
        {
            if (!string.IsNullOrWhiteSpace(SpawnTags[i]))
                return true;
        }

        return false;
    }

    void OnDrawGizmos()
    {
        if (!ShowGizmos)
            return;

        Gizmos.color = ResolveGizmoColor();
        Vector3 pos = transform.position;

        Gizmos.DrawWireSphere(pos + Vector3.up * 0.25f, 0.55f);
        Gizmos.DrawLine(pos, pos + Vector3.up * 1.6f);
        Gizmos.DrawLine(pos + Vector3.up * 0.5f, pos + Vector3.up * 0.5f + transform.forward.normalized * 1.1f);
    }

    Color ResolveGizmoColor()
    {
        if (HasTag("ElitePosition") || RemakeRosterArchetype == EnemyRosterArchetype.EliteTank)
            return new Color(0.85f, 0.2f, 0.95f, 0.9f);
        if (HasTag("RangedPosition") || RemakeRosterArchetype == EnemyRosterArchetype.Ranged)
            return new Color(0.2f, 0.75f, 1f, 0.9f);
        if (HasTag("AmbushPosition") || HasTag("OuterPerimeter") || RemakeRosterArchetype == EnemyRosterArchetype.Charger)
            return new Color(1f, 0.55f, 0.15f, 0.9f);

        return new Color(1f, 0.25f, 0.25f, 0.9f);
    }
}

using System.Collections;
using System.Collections.Generic;
using TheLastSasak.World.Budgets;
using TheLastSasak.World.Spawning;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Serialization;

/// <summary>
/// Lightweight ambient spawner. Spawn permission is owned by <see cref="EnemySpawnBudget"/>;
/// position fairness by <see cref="SpawnFairnessValidator"/> (§24.1–24.2).
/// </summary>
public class EnemySpawner : MonoBehaviour
{
    [Header("Spawner Settings")]
    public GameObject enemyPrefab;
    public Transform playerTransform;
    [FormerlySerializedAs("maxEnemies")]
    [SerializeField] private int maxEnemies = 5;
    public float spawnRadius = 16f;
    public float spawnInterval = 3f;
    public bool AutoSpawn;

    [Header("Population (§19.3)")]
    [SerializeField] private EncounterPopulationKind populationProfile = EncounterPopulationKind.Normal;
    [SerializeField] private bool clampToPopulationProfile = true;

    [Header("Fairness (§24.1)")]
    [SerializeField] private float minSpawnDistance = SpawnFairnessValidator.DefaultMinPlayerDistanceMeters;
    [SerializeField] private bool enforceViewportExclusion = true;
    [SerializeField] private int fairnessAttempts = SpawnFairnessValidator.DefaultCandidateAttempts;

    readonly HashSet<Health> _trackedAlive = new HashSet<Health>();

    public int MaxEnemies
    {
        get => ResolveLocalCap();
        set => maxEnemies = Mathf.Max(0, value);
    }

    public EncounterPopulationKind PopulationProfile
    {
        get => populationProfile;
        set => populationProfile = value;
    }

    void Start()
    {
        if (playerTransform == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
                playerTransform = player.transform;
        }

        if (AutoSpawn)
            StartCoroutine(SpawnRoutine());
    }

    void OnEnable()
    {
        GameEvents.OnEntityDied += HandleEntityDied;
    }

    void OnDisable()
    {
        GameEvents.OnEntityDied -= HandleEntityDied;
        foreach (Health health in _trackedAlive)
        {
            if (health != null)
                EnemySpawnBudget.ReleaseStatic(health.gameObject);
        }

        _trackedAlive.Clear();
    }

    IEnumerator SpawnRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(spawnInterval);
            PruneInvalidEntries();
            if (_trackedAlive.Count < ResolveLocalCap())
                SpawnEnemy();
        }
    }

    public void SpawnEnemy()
    {
        if (enemyPrefab == null || playerTransform == null)
            return;

        if (_trackedAlive.Count >= ResolveLocalCap())
            return;

        if (!EnemySpawnBudget.TryAuthorizeStatic(out string reject))
        {
            if (!string.IsNullOrEmpty(reject))
                Debug.LogWarning($"[EnemySpawner] {reject}", this);
            return;
        }

        if (!TryResolveFairSpawnPosition(out Vector3 spawnPos))
        {
            Debug.LogWarning("[EnemySpawner] No fair off-screen spawn candidate found (§24.1).", this);
            return;
        }

        GameObject instance = PoolManager.Instance != null
            ? PoolManager.Instance.Get(enemyPrefab, spawnPos, Quaternion.identity)
            : Instantiate(enemyPrefab, spawnPos, Quaternion.identity);

        if (instance == null)
            return;

        if (!EnemySpawnBudget.TryRegisterStatic(instance))
        {
            if (PoolManager.Instance != null)
                PoolManager.Instance.Release(instance);
            else
                Destroy(instance);
            return;
        }

        SpawnFairnessValidator.BeginSpawnLifecycle(instance);

        Health health = instance.GetComponent<Health>();
        if (health != null)
            _trackedAlive.Add(health);
    }

    bool TryResolveFairSpawnPosition(out Vector3 spawnPos)
    {
        spawnPos = playerTransform.position;
        float minDist = Mathf.Max(0.5f, minSpawnDistance);
        float maxDist = Mathf.Max(minDist + 1f, spawnRadius);

        SpawnFairnessValidator validator = SpawnFairnessValidator.Instance;
        if (validator != null && enforceViewportExclusion)
        {
            Vector3 desired = playerTransform.position +
                new Vector3(1f, 0f, 0f) * Random.Range(minDist, maxDist);
            return validator.TryFindFairPosition(
                desired,
                playerTransform,
                maxDist,
                out spawnPos,
                null,
                minDist,
                fairnessAttempts);
        }

        // Distance-only fallback when viewport validator is not wired (still enforces §24.1 distance floor).
        for (int i = 0; i < Mathf.Max(1, fairnessAttempts); i++)
        {
            Vector2 randomDirection = Random.insideUnitCircle;
            if (randomDirection.sqrMagnitude < 0.001f)
                randomDirection = Vector2.right;
            randomDirection.Normalize();

            Vector3 desiredPosition = playerTransform.position +
                new Vector3(randomDirection.x, 0f, randomDirection.y) * Random.Range(minDist, maxDist);

            if (!NavMesh.SamplePosition(desiredPosition, out NavMeshHit hit, 2f, NavMesh.AllAreas))
                continue;

            float sqr = (hit.position - playerTransform.position).sqrMagnitude;
            if (sqr < minDist * minDist)
                continue;

            spawnPos = hit.position;
            return true;
        }

        return false;
    }

    int ResolveLocalCap()
    {
        int local = Mathf.Max(0, maxEnemies);
        if (clampToPopulationProfile)
        {
            (_, int profileMax) = EncounterPopulationProfiles.GetExpectedRange(populationProfile);
            local = Mathf.Min(local, profileMax);
        }

        int budgetRemaining = EnemySpawnBudget.Instance != null
            ? EnemySpawnBudget.Instance.RemainingEnemySlots + _trackedAlive.Count
            : EncounterPopulationProfiles.AbsoluteActiveCap;

        return EncounterPopulationProfiles.ClampSpawnRequest(local, budgetRemaining);
    }

    void HandleEntityDied(Health health)
    {
        if (health == null)
            return;

        _trackedAlive.Remove(health);
        EnemySpawnBudget.ReleaseStatic(health.gameObject);
    }

    void PruneInvalidEntries()
    {
        _trackedAlive.RemoveWhere(h =>
        {
            if (h == null || h.IsDead || !h.gameObject.activeInHierarchy)
            {
                if (h != null)
                    EnemySpawnBudget.ReleaseStatic(h.gameObject);
                return true;
            }

            return false;
        });
    }
}

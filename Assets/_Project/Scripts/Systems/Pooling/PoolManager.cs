using System;
using System.Collections.Generic;
using TheLastSasak.Combat;
using TheLastSasak.Enemy;
using TheLastSasak.Enemy.Combat;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Pool;

[Serializable]
public struct PoolMetricSnapshot
{
    public string PrefabName;
    public int TotalCreated;
    public int ActiveRented;
    public int InactiveAvailable;
}

/// <summary>
/// Pool retain/reuse authority (Re-make §42.1–42.3). RenameInPlace from ObjectPoolManager —
/// script GUID preserved. Hard caps for active gameplay population belong to spawn budgets (T-37),
/// not <see cref="ObjectPool{T}.maxSize"/>.
/// </summary>
public class PoolManager : MonoBehaviour
{
    public static PoolManager Instance { get; private set; }

    [Header("Optional Prewarm Catalog")]
    [SerializeField] private PoolCatalogSO poolCatalog;
    [SerializeField] private Transform poolRootContainer;

    private class PoolWrap
    {
        public GameObject Prefab;
        public ObjectPool<GameObject> Pool;
        public int TotalCreated;
        public int ActiveRented;
    }

    private readonly Dictionary<GameObject, PoolWrap> _pools = new Dictionary<GameObject, PoolWrap>();
    private readonly Dictionary<GameObject, PoolWrap> _instanceToPool = new Dictionary<GameObject, PoolWrap>();
    private int _leaseCounter;
    private AttackHitRegistry _hitRegistry;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
#pragma warning disable CS0618 // Bind obsolete ObjectPoolManager facade for legacy callers
        ObjectPoolManager.Bind(this);
#pragma warning restore CS0618

        // Default to process-wide registry so §42.3 ClearHitsForActor always has an owner (T-58).
        if (_hitRegistry == null)
            _hitRegistry = AttackHitRegistry.Shared;

        if (poolRootContainer == null)
        {
            GameObject root = new GameObject("PooledInstances");
            root.transform.SetParent(transform);
            poolRootContainer = root.transform;
        }
    }

    private void Start()
    {
        PrewarmFromCatalog();
    }

    public void SetHitRegistry(AttackHitRegistry registry)
    {
        _hitRegistry = registry ?? AttackHitRegistry.Shared;
    }

    public AttackHitRegistry HitRegistry => _hitRegistry ?? AttackHitRegistry.Shared;

    public void PrewarmFromCatalog()
    {
        if (poolCatalog == null || poolCatalog.Entries == null)
            return;

        IReadOnlyList<PoolCatalogSO.PoolEntry> entries = poolCatalog.Entries;
        for (int i = 0; i < entries.Count; i++)
        {
            PoolCatalogSO.PoolEntry entry = entries[i];
            if (entry.Prefab == null)
                continue;

            GetOrCreatePool(entry.Prefab, entry.DefaultCapacity, entry.MaxSize);
            if (entry.PrewarmCount > 0)
                Prewarm(entry.Prefab, entry.PrewarmCount);
        }
    }

    public void Prewarm(GameObject prefab, int targetCount)
    {
        if (prefab == null || targetCount <= 0)
            return;

        PoolWrap wrap = GetOrCreatePool(prefab, Mathf.Max(8, targetCount), Mathf.Max(64, targetCount * 2));
        int toCreate = targetCount - wrap.TotalCreated;
        if (toCreate <= 0)
            return;

        List<GameObject> temp = new List<GameObject>(toCreate);
        for (int i = 0; i < toCreate; i++)
            temp.Add(wrap.Pool.Get());

        for (int i = 0; i < temp.Count; i++)
            wrap.Pool.Release(temp[i]);
    }

    public GameObject Get(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        if (prefab == null)
        {
            Debug.LogError("[PoolManager] Get called with null prefab — spawn aborted.", this);
            return null;
        }

        PoolWrap wrap = GetOrCreatePool(prefab, 8, 64);
        GameObject instance = wrap.Pool.Get();
        if (instance == null)
        {
            Debug.LogError(
                $"[PoolManager] Pool.Get returned null for prefab '{prefab.name}'. Check createFunc / maxSize.",
                prefab);
            return null;
        }

        instance.transform.SetPositionAndRotation(position, rotation);
        ExecuteOnSpawnReset(instance);
        SyncNavigationAndPhysics(instance, position);

        _leaseCounter++;
        PoolLeaseId leaseId = new PoolLeaseId(_leaseCounter);

        PooledObject pooledMeta = instance.GetComponent<PooledObject>();
        if (pooledMeta != null)
            pooledMeta.MarkRented(leaseId);

        _instanceToPool[instance] = wrap;
        wrap.ActiveRented++;

        instance.SetActive(true);
        ValidateSpawnInitialization(instance);
        return instance;
    }

    public void Release(GameObject instance)
    {
        if (instance == null)
            return;

        PooledObject pooledMeta = instance.GetComponent<PooledObject>();
        if (pooledMeta != null && !pooledMeta.IsRented)
            return;

        ExecuteOnReturnReset(instance, pooledMeta);

        if (_instanceToPool.TryGetValue(instance, out PoolWrap wrap))
        {
            if (pooledMeta != null)
                pooledMeta.MarkReturned();

            wrap.ActiveRented = Mathf.Max(0, wrap.ActiveRented - 1);
            wrap.Pool.Release(instance);
            return;
        }

        if (pooledMeta != null)
            pooledMeta.MarkReturned();

        instance.SetActive(false);
    }

    public List<PoolMetricSnapshot> GetPoolMetrics()
    {
        List<PoolMetricSnapshot> snapshots = new List<PoolMetricSnapshot>(_pools.Count);
        foreach (KeyValuePair<GameObject, PoolWrap> kvp in _pools)
        {
            PoolWrap wrap = kvp.Value;
            snapshots.Add(new PoolMetricSnapshot
            {
                PrefabName = wrap.Prefab != null ? wrap.Prefab.name : "NullPrefab",
                TotalCreated = wrap.TotalCreated,
                ActiveRented = wrap.ActiveRented,
                InactiveAvailable = wrap.Pool.CountInactive
            });
        }

        return snapshots;
    }

    /// <summary>§42.3 OnSpawnFromPool — full reset before activation.</summary>
    public void ExecuteOnSpawnReset(GameObject go)
    {
        if (go == null)
            return;

        // 2–3. HP / Poise
        EnemyHealthPoise enemyPoise = go.GetComponent<EnemyHealthPoise>();
        if (enemyPoise != null)
            enemyPoise.ResetCombatState(fillHealth: true);
        else
            go.GetComponent<Health>()?.ResetHealth();

        go.GetComponent<StaggerComponent>()?.ResetStagger();

        // 4. Clear Anomaly Marks + cancel scheduled ticks (§42.3 / T-62)
        AnomalyMarkController.ClearOnPooledActor(go);
        if (AnomalyTickScheduler.Instance != null)
            AnomalyTickScheduler.Instance.CancelAllForTarget(go);

        // 5. Animator.speed
        ResetAnimators(go, speed: 1f);

        // 6. Release stale Attack Tokens
        EnemyBrain brain = go.GetComponent<EnemyBrain>();
        if (brain != null)
        {
            AttackTokenDirector.TryRelease(brain);
            brain.ResetBrain();
        }

        // 8. TrailRenderer — clear prior lifetime ribbons; leave emitting for owner systems.
        ClearTrails(go, stopEmitting: false);

        // 9–10. Temporary status / timers
        go.GetComponent<InvulnerabilityHandler>()?.Clear();

        Projectile projectile = go.GetComponent<Projectile>();
        if (projectile != null)
            projectile.Owner = null;

        // 7. Hit registry cleared on return; spawn starts clean via new SpawnGeneration.
    }

    /// <summary>§42.3 OnReturnToPool — disable combat ownership before deactivate.</summary>
    public void ExecuteOnReturnReset(GameObject go, PooledObject pooledMeta)
    {
        if (go == null)
            return;

        // 1. Disable Active Hitboxes + clear attack hit sets
        HitboxController[] hitboxes = go.GetComponentsInChildren<HitboxController>(true);
        for (int i = 0; i < hitboxes.Length; i++)
            hitboxes[i]?.EndAttack();

        Collider[] colliders = go.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < colliders.Length; i++)
        {
            // 7. Disable collision where appropriate (trigger volumes stay configurable by implementers).
            if (colliders[i] != null && !colliders[i].isTrigger)
                colliders[i].enabled = false;
        }

        // 2. Release Attack Tokens
        EnemyBrain brain = go.GetComponent<EnemyBrain>();
        if (brain != null)
            AttackTokenDirector.TryRelease(brain);

        // 4–5. Stop temp effects + restore Animator; clear Anomaly Marks / ticks (§42.3 / T-62)
        ClearTrails(go, stopEmitting: true);
        ResetAnimators(go, speed: 1f);
        AnomalyMarkController.ClearOnPooledActor(go);
        if (AnomalyTickScheduler.Instance != null)
        {
            AnomalyTickScheduler.Instance.CancelAllForTarget(go);
            if (pooledMeta != null && pooledMeta.RuntimeToken.IsValid)
                AnomalyTickScheduler.Instance.CancelAllForActor(pooledMeta.RuntimeToken.ActorId);
        }

        if (HitstopScheduler.Instance != null)
            HitstopScheduler.Instance.NotifyReturnedToPool(go);

        // 7. Clear hit registry for this actor id
        if (pooledMeta != null && pooledMeta.RuntimeToken.IsValid)
            HitRegistry.ClearHitsForActor(pooledMeta.RuntimeToken.ActorId);

        // 6. Clear ownership references
        Projectile projectile = go.GetComponent<Projectile>();
        if (projectile != null)
            projectile.Owner = null;

        DisableNavigationBeforeRelease(go);
    }

    private static void ValidateSpawnInitialization(GameObject go)
    {
        if (go.GetComponent<PooledObject>() == null)
            Debug.LogWarning($"[PoolManager] '{go.name}' missing PooledObject after spawn.", go);

        Collider[] colliders = go.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < colliders.Length; i++)
        {
            if (colliders[i] != null && !colliders[i].enabled && !colliders[i].isTrigger)
                colliders[i].enabled = true;
        }
    }

    private static void ResetAnimators(GameObject go, float speed)
    {
        Animator[] animators = go.GetComponentsInChildren<Animator>(true);
        for (int i = 0; i < animators.Length; i++)
        {
            if (animators[i] != null)
                animators[i].speed = speed;
        }
    }

    private static void ClearTrails(GameObject go, bool stopEmitting)
    {
        TrailRenderer[] trails = go.GetComponentsInChildren<TrailRenderer>(true);
        for (int i = 0; i < trails.Length; i++)
        {
            if (trails[i] == null)
                continue;
            trails[i].Clear();
            if (stopEmitting)
                trails[i].emitting = false;
        }
    }

    private PoolWrap GetOrCreatePool(GameObject prefab, int defaultCapacity, int maxSize)
    {
        if (_pools.TryGetValue(prefab, out PoolWrap existing))
            return existing;

        PoolWrap wrap = new PoolWrap { Prefab = prefab };
        wrap.Pool = new ObjectPool<GameObject>(
            createFunc: () =>
            {
                if (prefab == null)
                {
                    Debug.LogError("[PoolManager] createFunc: prefab became null before Instantiate.", this);
                    return null;
                }

                GameObject go = Instantiate(prefab, poolRootContainer);
                if (go == null)
                {
                    Debug.LogError(
                        $"[PoolManager] Instantiate returned null for prefab '{prefab.name}'.",
                        prefab);
                    return null;
                }

                go.SetActive(false);

                PooledObject meta = go.GetComponent<PooledObject>();
                if (meta == null)
                    meta = go.AddComponent<PooledObject>();
                meta.BindPrefab(prefab);

                wrap.TotalCreated++;
                return go;
            },
            actionOnGet: null,
            actionOnRelease: go =>
            {
                if (go == null)
                    return;

                DisableNavigationBeforeRelease(go);
                go.SetActive(false);
                if (poolRootContainer != null)
                    go.transform.SetParent(poolRootContainer);
            },
            actionOnDestroy: go =>
            {
                if (go != null)
                {
                    _instanceToPool.Remove(go);
                    Destroy(go);
                }
            },
            collectionCheck: true,
            defaultCapacity: Mathf.Max(1, defaultCapacity),
            maxSize: Mathf.Max(1, maxSize));

        _pools.Add(prefab, wrap);
        return wrap;
    }

    private static void SyncNavigationAndPhysics(GameObject go, Vector3 targetPosition)
    {
        Rigidbody rb = go.GetComponent<Rigidbody>();
        if (rb != null && !rb.isKinematic)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        NavMeshAgent agent = go.GetComponent<NavMeshAgent>();
        if (agent != null)
        {
            if (!agent.enabled)
                agent.enabled = true;

            agent.Warp(targetPosition);
            if (agent.isOnNavMesh)
                agent.ResetPath();
        }
    }

    private static void DisableNavigationBeforeRelease(GameObject go)
    {
        NavMeshAgent agent = go.GetComponent<NavMeshAgent>();
        if (agent != null && agent.enabled)
        {
            if (agent.isOnNavMesh)
                agent.ResetPath();
            agent.enabled = false;
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
#pragma warning disable CS0618
            ObjectPoolManager.Bind(null);
#pragma warning restore CS0618
        }
    }
}

/// <summary>
/// Compile-safe legacy facade after RenameInPlace to <see cref="PoolManager"/> (T-36).
/// Scene components bind via the preserved script GUID on PoolManager.cs.
/// </summary>
[Obsolete("Use PoolManager (T-36 RenameInPlace).")]
public static class ObjectPoolManager
{
    public static PoolManager Instance { get; private set; }

    internal static void Bind(PoolManager manager)
    {
        Instance = manager;
    }

    public static GameObject Get(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        return Instance != null ? Instance.Get(prefab, position, rotation) : null;
    }

    public static void Release(GameObject instance)
    {
        Instance?.Release(instance);
    }

    public static void Prewarm(GameObject prefab, int targetCount)
    {
        Instance?.Prewarm(prefab, targetCount);
    }

    public static List<PoolMetricSnapshot> GetPoolMetrics()
    {
        return Instance != null ? Instance.GetPoolMetrics() : new List<PoolMetricSnapshot>();
    }
}

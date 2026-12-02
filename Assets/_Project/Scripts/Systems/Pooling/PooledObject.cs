using TheLastSasak.Combat;
using UnityEngine;

/// <summary>
/// Pool metadata + SpawnGeneration identity (§7.2 / §42.3). ActorId is stable per instance;
/// SpawnGeneration advances every rent from the pool.
/// </summary>
public class PooledObject : MonoBehaviour, IPoolSpawnIdentity
{
    public GameObject SourcePrefab { get; private set; }
    public PoolLeaseId CurrentLeaseId { get; private set; }
    public bool IsRented { get; private set; }
    public int RentCount { get; private set; }
    public EntityRuntimeToken RuntimeToken { get; private set; }

    static uint _nextActorId = 1u;

    private IPoolable[] _poolables;
    private bool _poolablesCached;

    internal void BindPrefab(GameObject sourcePrefab)
    {
        SourcePrefab = sourcePrefab;
        EnsureActorId();
        CachePoolables(force: true);
    }

    internal void MarkRented(PoolLeaseId leaseId)
    {
        EnsureActorId();
        CachePoolables(force: false);
        CurrentLeaseId = leaseId;
        IsRented = true;
        RentCount++;

        // §42.3 OnSpawnFromPool step 1 — Increment SpawnGeneration.
        RuntimeToken = RuntimeToken.IsValid
            ? RuntimeToken.AdvanceSpawnGeneration()
            : EntityRuntimeToken.CreateInitial(AllocateActorId());

        for (int i = 0; i < _poolables.Length; i++)
            _poolables[i]?.OnRentFromPool(leaseId);
    }

    internal void MarkReturned()
    {
        CachePoolables(force: false);
        IsRented = false;
        CurrentLeaseId = default;

        for (int i = 0; i < _poolables.Length; i++)
            _poolables[i]?.OnReturnToPool();
    }

    public void ReleaseSelf()
    {
        if (!IsRented)
            return;

        if (PoolManager.Instance != null)
            PoolManager.Instance.Release(gameObject);
        else
            gameObject.SetActive(false);
    }

    void EnsureActorId()
    {
        if (RuntimeToken.IsValid)
            return;

        RuntimeToken = EntityRuntimeToken.CreateInitial(AllocateActorId());
    }

    static uint AllocateActorId()
    {
        uint id = _nextActorId;
        if (_nextActorId == uint.MaxValue)
            _nextActorId = 1u;
        else
            _nextActorId++;
        return id;
    }

    private void CachePoolables(bool force)
    {
        if (_poolablesCached && !force)
            return;

        _poolables = GetComponentsInChildren<IPoolable>(true);
        _poolablesCached = true;
    }
}

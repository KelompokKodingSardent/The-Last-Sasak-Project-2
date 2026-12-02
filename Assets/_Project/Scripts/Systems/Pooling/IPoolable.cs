using TheLastSasak.Combat;

/// <summary>
/// Pooled entity reset contract (Re-make §42.3).
/// Implementers must clear lifetime state on rent and return — no prior-lifetime leakage.
/// </summary>
public interface IPoolable
{
    void OnRentFromPool(PoolLeaseId leaseId);
    void OnReturnToPool();
}

/// <summary>
/// Optional identity surface for pooled actors that expose <see cref="EntityRuntimeToken"/>.
/// </summary>
public interface IPoolSpawnIdentity
{
    EntityRuntimeToken RuntimeToken { get; }
}

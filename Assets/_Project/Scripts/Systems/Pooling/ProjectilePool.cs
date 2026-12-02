using TheLastSasak.Combat;
using TheLastSasak.World.Budgets;
using UnityEngine;

/// <summary>
/// Convenience wrapper around <see cref="PoolManager"/> for projectiles.
/// Active projectile hard-cap ownership belongs to ProjectileSpawnBudget (T-37).
/// </summary>
public class ProjectilePool : MonoBehaviour
{
    public GameObject Prefab;

    public Projectile Spawn(Vector3 position, Vector3 direction, GameObject owner, bool fromPlayer, float damage)
    {
        return Spawn(position, direction, owner, fromPlayer, damage, AttackInstanceId.Invalid, 1, true);
    }

    public Projectile Spawn(
        Vector3 position,
        Vector3 direction,
        GameObject owner,
        bool fromPlayer,
        float damage,
        AttackInstanceId attackId,
        int maxDistinctTargets = 1,
        bool destroyOnHitCap = true)
    {
        if (Prefab == null)
            return null;

        if (!ProjectileSpawnBudget.TryAuthorizeStatic(fromPlayer, out string reject))
        {
            if (!string.IsNullOrEmpty(reject))
                Debug.LogWarning($"[ProjectilePool] {reject}", this);
            return null;
        }

        Quaternion rotation = direction.sqrMagnitude > 0.0001f
            ? Quaternion.LookRotation(direction)
            : Quaternion.identity;

        GameObject go = PoolManager.Instance != null
            ? PoolManager.Instance.Get(Prefab, position, rotation)
            : Instantiate(Prefab, position, rotation);

        Projectile projectile = go != null ? go.GetComponent<Projectile>() : null;
        if (projectile == null)
        {
            if (go != null)
            {
                if (PoolManager.Instance != null)
                    PoolManager.Instance.Release(go);
                else
                    Destroy(go);
            }

            return null;
        }

        AttackInstanceId resolvedId = attackId.IsValid ? attackId : AttackInstanceId.Next();
        projectile.Launch(direction, owner, fromPlayer, damage, resolvedId, maxDistinctTargets, destroyOnHitCap);
        return projectile;
    }
}

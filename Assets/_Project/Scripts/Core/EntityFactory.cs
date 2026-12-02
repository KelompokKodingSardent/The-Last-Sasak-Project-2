using TheLastSasak.Combat;
using UnityEngine;

/// <summary>
/// Thin spawn helpers that always go through <see cref="PoolManager"/> when available.
/// Player/Enemy/Projectile prefab authorship stays scene/prefab owned — this is not a second spawn budget.
/// </summary>
public static class EntityFactory
{
    public static GameObject SpawnPooled(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        if (prefab == null)
            return null;

        if (PoolManager.Instance != null)
            return PoolManager.Instance.Get(prefab, position, rotation);

        return Object.Instantiate(prefab, position, rotation);
    }

    public static void DespawnPooled(GameObject instance)
    {
        if (instance == null)
            return;

        if (PoolManager.Instance != null)
        {
            PoolManager.Instance.Release(instance);
            return;
        }

        instance.SetActive(false);
    }

    public static EntityRuntimeToken GetRuntimeToken(GameObject instance)
    {
        if (instance == null)
            return EntityRuntimeToken.Invalid;

        PooledObject pooled = instance.GetComponent<PooledObject>();
        return pooled != null ? pooled.RuntimeToken : EntityRuntimeToken.Invalid;
    }
}

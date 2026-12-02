using UnityEngine;

/// <summary>
/// Convenience wrapper around <see cref="PoolManager"/> for enemy prefabs.
/// Active enemy hard-cap ownership belongs to EnemySpawnBudget (T-37), not pool maxSize.
/// </summary>
public class EnemyPool : MonoBehaviour
{
    public GameObject Get(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        if (PoolManager.Instance != null)
            return PoolManager.Instance.Get(prefab, position, rotation);

        return Instantiate(prefab, position, rotation);
    }

    public void Release(GameObject instance)
    {
        if (PoolManager.Instance != null)
            PoolManager.Instance.Release(instance);
        else if (instance != null)
            instance.SetActive(false);
    }
}

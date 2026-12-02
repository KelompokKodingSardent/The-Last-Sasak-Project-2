using UnityEngine;

/// <summary>Spawns a short-lived impact prefab for hits and perfect parries.</summary>
public class CombatImpactVfx : MonoBehaviour
{
    public static CombatImpactVfx Instance { get; private set; }

    [SerializeField] private GameObject sparkPrefab;
    [SerializeField] private GameObject shockwavePrefab;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public static void PlayAt(Vector3 worldPosition)
    {
        if (Instance == null)
            return;

        Instance.Spawn(Instance.sparkPrefab, worldPosition);
        Instance.Spawn(Instance.shockwavePrefab, worldPosition);
    }

    private void Spawn(GameObject prefab, Vector3 worldPosition)
    {
        if (prefab == null)
            return;

        GameObject fx = Instantiate(prefab, worldPosition, Quaternion.identity);
        Destroy(fx, 2.2f);
    }
}

using System.Collections;
using TheLastSasak.Core;
using TheLastSasak.Presentation;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Legacy impact VFX entry points. AdapterWrap → <see cref="VFXController"/> (T-100 / §41.6).
/// Prefab field GUIDs preserved; spark/shockwave bindings migrate via <see cref="FormerlySerializedAs"/>.
/// </summary>
public class CombatImpactVfx : MonoBehaviour
{
    public static CombatImpactVfx Instance { get; private set; }

    [FormerlySerializedAs("sparkPrefab")]
    [SerializeField] private GameObject sparkPrefab;
    [FormerlySerializedAs("shockwavePrefab")]
    [SerializeField] private GameObject shockwavePrefab;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
        SyncLegacyPrefabsIntoController();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    /// <summary>Legacy API — forwards to <see cref="VFXController.PlayImpactAt"/> when present.</summary>
    public static void PlayAt(Vector3 worldPosition)
    {
        VFXController controller = VFXController.Instance;
        if (controller != null)
        {
            controller.PlayImpactAt(worldPosition);
            return;
        }

        if (Instance == null)
            return;

        Instance.SpawnLegacy(Instance.sparkPrefab, worldPosition);
        Instance.SpawnLegacy(Instance.shockwavePrefab, worldPosition);
    }

    /// <summary>Parry spark path used by CombatFeedbackRouter after T-100.</summary>
    public static void PlayParryAt(Vector3 worldPosition)
    {
        VFXController controller = VFXController.Instance;
        if (controller != null)
        {
            controller.PlayParryImpactAt(worldPosition);
            return;
        }

        PlayAt(worldPosition);
    }

    public void SetPrefabs(GameObject spark, GameObject shockwave)
    {
        sparkPrefab = spark;
        shockwavePrefab = shockwave;
        SyncLegacyPrefabsIntoController();
    }

    private void SyncLegacyPrefabsIntoController()
    {
        VFXController controller = VFXController.Instance;
        if (controller == null)
            controller = FindFirstObjectByType<VFXController>();

        if (controller == null)
            return;

        controller.ImportLegacyImpactPrefabs(sparkPrefab, shockwavePrefab);
    }

    private void SpawnLegacy(GameObject prefab, Vector3 worldPosition)
    {
        if (prefab == null)
            return;

        if (PoolManager.Instance != null)
        {
            GameObject fx = PoolManager.Instance.Get(prefab, worldPosition, Quaternion.identity);
            if (fx != null)
            {
                StartCoroutine(ReleasePooledAfterUnscaled(fx, VFXController.DefaultImpactLifetimeSeconds));
                return;
            }
        }

        GameObject spawned = Instantiate(prefab, worldPosition, Quaternion.identity);
        Destroy(spawned, VFXController.DefaultImpactLifetimeSeconds);
    }

    private IEnumerator ReleasePooledAfterUnscaled(GameObject fx, float lifetimeSeconds)
    {
        float remaining = Mathf.Max(0.01f, lifetimeSeconds);
        while (remaining > 0f)
        {
            if (TimeScaleCoordinator.Instance == null || !TimeScaleCoordinator.Instance.IsGloballyPaused)
                remaining -= Time.unscaledDeltaTime;
            yield return null;
        }

        if (fx == null)
            yield break;

        TrailRenderer[] trails = fx.GetComponentsInChildren<TrailRenderer>(true);
        for (int i = 0; i < trails.Length; i++)
        {
            if (trails[i] == null)
                continue;
            trails[i].Clear();
            trails[i].emitting = false;
        }

        if (PoolManager.Instance != null)
            PoolManager.Instance.Release(fx);
        else
            Destroy(fx);
    }
}

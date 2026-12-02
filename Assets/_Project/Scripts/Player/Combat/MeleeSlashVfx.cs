using System.Collections;
using TheLastSasak.Combat;
using TheLastSasak.Core;
using TheLastSasak.Presentation;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Sword trail during melee combo + muzzle flash for bow (visual-only, T-100).
/// Clears TrailRenderer state for pool safety (§45.7 / T-58 / T-36) — no gameplay authority.
/// </summary>
public class MeleeSlashVfx : MonoBehaviour, IPoolable
{
    public const float LightTrailTimeSeconds = 0.10f;
    public const float FinisherTrailTimeSeconds = 0.18f;
    public const float SlashEmitDurationSeconds = 0.16f;

    [FormerlySerializedAs("slashTrail")]
    [SerializeField] private TrailRenderer slashTrail;
    [FormerlySerializedAs("muzzlePrefab")]
    [SerializeField] private GameObject muzzlePrefab;

    [Header("Trail Defaults (weapon Visual)")]
    [SerializeField] private float lightTrailTime = LightTrailTimeSeconds;
    [SerializeField] private float finisherTrailTime = FinisherTrailTimeSeconds;
    [SerializeField] private float emitDurationSeconds = SlashEmitDurationSeconds;
    [SerializeField] private Color trailColor = new Color(1f, 0.95f, 0.75f, 0.85f);
    [SerializeField] private float trailWidth = 0.12f;

    private Coroutine trailRoutine;
    private AttackInstanceId _boundAttack = AttackInstanceId.Invalid;
    private PoolLeaseId _leaseId;

    public AttackInstanceId BoundAttackInstanceId => _boundAttack;
    public PoolLeaseId CurrentLeaseId => _leaseId;

    private void Awake()
    {
        EnsureTrailConfigured();
        ResetVisualState();
    }

    public void OnRentFromPool(PoolLeaseId leaseId)
    {
        _leaseId = leaseId;
        EnsureTrailConfigured();
        ResetVisualState();
    }

    public void OnReturnToPool()
    {
        ResetVisualState();
        _leaseId = default;
    }

    public void BeginSlash(int comboStep)
    {
        BeginSlash(comboStep, AttackInstanceId.Invalid);
    }

    /// <summary>
    /// Starts slash trail emission for the active attack. Visual-only — does not own hit registry.
    /// </summary>
    public void BeginSlash(int comboStep, AttackInstanceId attackId)
    {
        _boundAttack = attackId;

        if (slashTrail == null)
            EnsureTrailConfigured();

        if (slashTrail == null)
            return;

        slashTrail.Clear();
        slashTrail.emitting = true;
        slashTrail.time = comboStep >= 3 ? finisherTrailTime : lightTrailTime;

        if (trailRoutine != null)
            StopCoroutine(trailRoutine);
        trailRoutine = StartCoroutine(StopTrailUnscaled(emitDurationSeconds));
    }

    public void EndSlash()
    {
        if (trailRoutine != null)
        {
            StopCoroutine(trailRoutine);
            trailRoutine = null;
        }

        if (slashTrail != null)
        {
            slashTrail.emitting = false;
            slashTrail.Clear();
        }

        _boundAttack = AttackInstanceId.Invalid;
    }

    /// <summary>§45.7 — no retained TrailRenderer state across pool lifetimes / attack cancels.</summary>
    public void ResetVisualState()
    {
        EndSlash();
    }

    public void PlayMuzzle(Vector3 position, Vector3 direction)
    {
        VFXController vfx = VFXController.Instance;
        if (vfx != null)
        {
            vfx.PlayMuzzle(position, direction, muzzlePrefab);
            return;
        }

        if (muzzlePrefab == null)
            return;

        Quaternion rotation = direction.sqrMagnitude > 0.01f
            ? Quaternion.LookRotation(direction)
            : Quaternion.identity;

        if (PoolManager.Instance != null)
        {
            GameObject pooled = PoolManager.Instance.Get(muzzlePrefab, position, rotation);
            if (pooled != null)
            {
                ClearChildTrails(pooled);
                StartCoroutine(ReleasePooledAfterUnscaled(pooled, VFXController.DefaultMuzzleLifetimeSeconds));
                return;
            }
        }

        GameObject fx = Instantiate(muzzlePrefab, position, rotation);
        Destroy(fx, VFXController.DefaultMuzzleLifetimeSeconds);
    }

    private IEnumerator ReleasePooledAfterUnscaled(GameObject fx, float lifetimeSeconds)
    {
        float remaining = Mathf.Max(0.01f, lifetimeSeconds);
        while (remaining > 0f)
        {
            if (!IsGloballyPaused())
                remaining -= Time.unscaledDeltaTime;
            yield return null;
        }

        if (fx == null)
            yield break;

        ClearChildTrails(fx);
        if (PoolManager.Instance != null)
            PoolManager.Instance.Release(fx);
        else
            Destroy(fx);
    }

    private IEnumerator StopTrailUnscaled(float delay)
    {
        float remaining = Mathf.Max(0.01f, delay);
        while (remaining > 0f)
        {
            if (!IsGloballyPaused())
                remaining -= Time.unscaledDeltaTime;
            yield return null;
        }

        if (slashTrail != null)
        {
            slashTrail.emitting = false;
            slashTrail.Clear();
        }

        trailRoutine = null;
    }

    private void EnsureTrailConfigured()
    {
        if (slashTrail == null)
            slashTrail = GetComponentInChildren<TrailRenderer>(true);

        if (slashTrail == null)
            return;

        // Author baseline readability for greybox weapons without requiring per-prefab polish.
        if (slashTrail.widthMultiplier <= 0.001f)
            slashTrail.widthMultiplier = trailWidth;

        Gradient gradient = slashTrail.colorGradient;
        if (gradient == null || gradient.colorKeys == null || gradient.colorKeys.Length == 0)
        {
            gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(trailColor, 0f),
                    new GradientColorKey(trailColor, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(trailColor.a, 0f),
                    new GradientAlphaKey(0f, 1f)
                });
            slashTrail.colorGradient = gradient;
        }

        slashTrail.emitting = false;
        slashTrail.Clear();
    }

    private static void ClearChildTrails(GameObject go)
    {
        if (go == null)
            return;

        TrailRenderer[] trails = go.GetComponentsInChildren<TrailRenderer>(true);
        for (int i = 0; i < trails.Length; i++)
        {
            if (trails[i] == null)
                continue;
            trails[i].Clear();
            trails[i].emitting = false;
        }
    }

    private static bool IsGloballyPaused()
    {
        return TimeScaleCoordinator.Instance != null && TimeScaleCoordinator.Instance.IsGloballyPaused;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (slashTrail == null)
            slashTrail = GetComponentInChildren<TrailRenderer>(true);

        lightTrailTime = Mathf.Max(0.01f, lightTrailTime);
        finisherTrailTime = Mathf.Max(lightTrailTime, finisherTrailTime);
        emitDurationSeconds = Mathf.Max(0.01f, emitDurationSeconds);
    }
#endif
}

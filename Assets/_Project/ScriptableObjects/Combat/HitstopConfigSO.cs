using TheLastSasak.Data;
using UnityEngine;

/// <summary>
/// Per-actor hitstop presentation timings (Re-make §32.1 / T-24).
/// Hitstop is owned by HitstopScheduler per ActorRuntimeID — never via global Time.timeScale.
/// Legacy <see cref="Duration"/> preserved for existing consumers (defaults to Light baseline).
/// </summary>
[CreateAssetMenu(fileName = "HitstopConfig", menuName = "The Last Sasak/Combat/Hitstop Config")]
public class HitstopConfigSO : ScriptableObject
{
    public const float RemakeLightHitstopSeconds = 0.035f;
    public const float RemakeFinisherHitstopSeconds = 0.060f;
    public const float RemakePooledAnimatorSpeedReset = 1.0f;

    [Header("Legacy Bridge")]
    [Tooltip("Legacy single-duration field. Remake consumers should prefer LightHitstop / FinisherHitstop.")]
    public float Duration = RemakeLightHitstopSeconds;

    [Header("Remake Per-Actor Hitstop (§32.1)")]
    [SerializeField] private float lightHitstopSeconds = RemakeLightHitstopSeconds;
    [SerializeField] private float finisherHitstopSeconds = RemakeFinisherHitstopSeconds;

    [Tooltip("§32.1 When multiple hits overlap, keep the maximum remaining duration — never sum.")]
    [SerializeField] private bool keepMaximumRemainingDurationOnOverlap = true;

    [Tooltip("§32.1 On PoolManager return: Animator.speed must reset to 1.0.")]
    [SerializeField] private float pooledAnimatorSpeedReset = RemakePooledAnimatorSpeedReset;

    [Tooltip("§32.1 Hitstop must not drive global Time.timeScale (TimeScaleCoordinator owns that).")]
    [SerializeField] private bool neverDrivesGlobalTimeScale = true;

    [SerializeField] private bool isVerticalSliceBaseline = true;

    public float LightHitstopSeconds => lightHitstopSeconds;
    public float FinisherHitstopSeconds => finisherHitstopSeconds;
    public bool KeepMaximumRemainingDurationOnOverlap => keepMaximumRemainingDurationOnOverlap;
    public float PooledAnimatorSpeedReset => pooledAnimatorSpeedReset;
    public bool NeverDrivesGlobalTimeScale => neverDrivesGlobalTimeScale;
    public bool IsVerticalSliceBaseline => isVerticalSliceBaseline;

    /// <summary>Resolved hitstop for an <see cref="AttackCategory"/>.</summary>
    public float ResolveHitstopSeconds(AttackCategory category)
    {
        switch (category)
        {
            case AttackCategory.Heavy:
            case AttackCategory.ParryCounter:
            case AttackCategory.DodgeCounter:
            case AttackCategory.CinematicCounter:
                return finisherHitstopSeconds;
            case AttackCategory.Light:
            default:
                return lightHitstopSeconds;
        }
    }

    /// <summary>
    /// §32.1 Overlap policy: returns max(remaining, incoming). Never sums durations.
    /// </summary>
    public float ResolveOverlappingHitstop(float remainingSeconds, float incomingSeconds)
    {
        float remaining = Mathf.Max(0f, remainingSeconds);
        float incoming = Mathf.Max(0f, incomingSeconds);
        if (!keepMaximumRemainingDurationOnOverlap)
            return incoming;
        return Mathf.Max(remaining, incoming);
    }

    public void EditorApplyRemakeBaseline()
    {
        lightHitstopSeconds = RemakeLightHitstopSeconds;
        finisherHitstopSeconds = RemakeFinisherHitstopSeconds;
        Duration = RemakeLightHitstopSeconds;
        keepMaximumRemainingDurationOnOverlap = true;
        pooledAnimatorSpeedReset = RemakePooledAnimatorSpeedReset;
        neverDrivesGlobalTimeScale = true;
        isVerticalSliceBaseline = true;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        lightHitstopSeconds = Mathf.Max(0f, lightHitstopSeconds);
        finisherHitstopSeconds = Mathf.Max(0f, finisherHitstopSeconds);
        Duration = Mathf.Max(0f, Duration);
        pooledAnimatorSpeedReset = 1.0f;
        neverDrivesGlobalTimeScale = true;
    }
#endif
}

using UnityEngine;

/// <summary>
/// Poise / stagger baseline data (Re-make §12.3). Runtime mutable state must not live on this asset.
/// </summary>
[CreateAssetMenu(fileName = "StaggerConfig", menuName = "The Last Sasak/Combat/Stagger Config")]
public class StaggerConfigSO : ScriptableObject
{
    public const float RemakeStunDurationSeconds = 3.0f;
    public const float RemakePartialPoiseRecoveryDelaySeconds = 4.0f;
    public const float RemakePoiseRecoveryPerSecond = 15f;
    public const float RemakeOrdinaryHitReactionRecoverySeconds = 0.45f;

    [Header("Legacy")]
    public float MaxStagger = 100f;

    [Header("Remake §12.3 Elite/Boss Poise")]
    [Min(0f)]
    [SerializeField] private float stunDurationSeconds = RemakeStunDurationSeconds;

    [Min(0f)]
    [SerializeField] private float partialPoiseRecoveryDelaySeconds = RemakePartialPoiseRecoveryDelaySeconds;

    [Min(0f)]
    [SerializeField] private float poiseRecoveryPerSecond = RemakePoiseRecoveryPerSecond;

    [Header("Remake §17.2 Ordinary")]
    [Min(0f)]
    [SerializeField] private float ordinaryHitReactionRecoverySeconds = RemakeOrdinaryHitReactionRecoverySeconds;

    public float StunDurationSeconds => stunDurationSeconds;
    public float PartialPoiseRecoveryDelaySeconds => partialPoiseRecoveryDelaySeconds;
    public float PoiseRecoveryPerSecond => poiseRecoveryPerSecond;
    public float OrdinaryHitReactionRecoverySeconds => ordinaryHitReactionRecoverySeconds;

    public void EditorApplyRemakeBaseline()
    {
        stunDurationSeconds = RemakeStunDurationSeconds;
        partialPoiseRecoveryDelaySeconds = RemakePartialPoiseRecoveryDelaySeconds;
        poiseRecoveryPerSecond = RemakePoiseRecoveryPerSecond;
        ordinaryHitReactionRecoverySeconds = RemakeOrdinaryHitReactionRecoverySeconds;
    }

    void OnValidate()
    {
        MaxStagger = Mathf.Max(0f, MaxStagger);
        stunDurationSeconds = Mathf.Max(0f, stunDurationSeconds);
        partialPoiseRecoveryDelaySeconds = Mathf.Max(0f, partialPoiseRecoveryDelaySeconds);
        poiseRecoveryPerSecond = Mathf.Max(0f, poiseRecoveryPerSecond);
        ordinaryHitReactionRecoverySeconds = Mathf.Max(0f, ordinaryHitReactionRecoverySeconds);
    }
}

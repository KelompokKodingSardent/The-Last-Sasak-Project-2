using TheLastSasak.Data;
using UnityEngine;

namespace TheLastSasak.World
{
    /// <summary>
    /// Greed Bell timer time domain (§30 / T-95). Explicit so pause/draft policy is authored, not implied.
    /// </summary>
    public enum GreedBellTimerDomain : byte
    {
        /// <summary>Advances with <see cref="Time.deltaTime"/> (freezes while TimeScaleCoordinator pauses).</summary>
        ScaledGameplay = 0,
        /// <summary>Advances with <see cref="Time.unscaledDeltaTime"/> (continues during Level-Up Draft / pause).</summary>
        UnscaledRealtime = 1
    }

    /// <summary>
    /// Greed Bell optional risk-versus-reward event config (Re-make §30 / T-22 / T-95).
    /// Reward granted only on successful completion; obeys global Spawn Budget / enemy cap 50.
    /// Dinar reward is Optional income (§29.3) — never guaranteed baseline.
    /// </summary>
    [CreateAssetMenu(fileName = "CFG-GreedBell_", menuName = "The Last Sasak/World/Greed Bell Config")]
    public class GreedBellConfigSO : ScriptableObject
    {
        public const float RemakeDurationSeconds = 30f;
        public const float RemakeSpawnPressureMultiplier = 2f;
        public const int RemakeActiveEnemyCap = 50;
        public const int RemakeXpReward = 120;
        public const int RemakeDinarReward = 25;
        public const GreedBellTimerDomain RemakeTimerDomain = GreedBellTimerDomain.UnscaledRealtime;

        [Header("Baseline (§30)")]
        [Min(0.1f)]
        [SerializeField] private float durationSeconds = RemakeDurationSeconds;
        [Min(1f)]
        [SerializeField] private float spawnPressureMultiplier = RemakeSpawnPressureMultiplier;
        [Min(1)]
        [SerializeField] private int activeEnemyCap = RemakeActiveEnemyCap;
        [Min(0)]
        [SerializeField] private int xpReward = RemakeXpReward;
        [Min(0)]
        [SerializeField] private int dinarReward = RemakeDinarReward;

        [Header("Timer Domain (§30)")]
        [Tooltip("Explicit time domain for the 30s event timer.")]
        [SerializeField] private GreedBellTimerDomain timerDomain = RemakeTimerDomain;

        [Header("Rules (§30)")]
        [Tooltip("Reward granted only after successful completion.")]
        [SerializeField] private bool rewardOnlyOnSuccessfulCompletion = true;

        [Tooltip("Failure does not grant completion rewards.")]
        [SerializeField] private bool failureGrantsNoCompletionRewards = true;

        [Tooltip("Enemy spawning must obey the global Spawn Budget.")]
        [SerializeField] private bool obeysGlobalSpawnBudget = true;

        [Tooltip("Event must not exceed the hard enemy cap.")]
        [SerializeField] private bool respectsHardEnemyCap = true;

        [Tooltip("EncounterDirector and WaveDirector must coordinate event activity.")]
        [SerializeField] private bool requiresDirectorCoordination = true;

        [Tooltip("Existing combat and attack-token rules remain valid.")]
        [SerializeField] private bool preservesCombatAndAttackTokenRules = true;

        [Tooltip("§29.3 Greed Bell is optional income — not part of guaranteed Dinar budget.")]
        [SerializeField] private bool excludedFromGuaranteedDinarBudget = true;

        [SerializeField] private bool isVerticalSliceBaseline = true;

        public float DurationSeconds => durationSeconds;
        public float SpawnPressureMultiplier => spawnPressureMultiplier;
        public int ActiveEnemyCap => activeEnemyCap;
        public int XpReward => xpReward;
        public int DinarReward => dinarReward;
        public GreedBellTimerDomain TimerDomain => timerDomain;
        public bool RewardOnlyOnSuccessfulCompletion => rewardOnlyOnSuccessfulCompletion;
        public bool FailureGrantsNoCompletionRewards => failureGrantsNoCompletionRewards;
        public bool ObeysGlobalSpawnBudget => obeysGlobalSpawnBudget;
        public bool RespectsHardEnemyCap => respectsHardEnemyCap;
        public bool RequiresDirectorCoordination => requiresDirectorCoordination;
        public bool PreservesCombatAndAttackTokenRules => preservesCombatAndAttackTokenRules;
        public bool ExcludedFromGuaranteedDinarBudget => excludedFromGuaranteedDinarBudget;
        public bool IsVerticalSliceBaseline => isVerticalSliceBaseline;

        /// <summary>
        /// Resolves completion payout. Returns zeros when unsuccessful and reward gating is enabled.
        /// </summary>
        public void ResolveCompletionReward(bool successful, out int xp, out int dinar)
        {
            if (successful || !rewardOnlyOnSuccessfulCompletion)
            {
                xp = xpReward;
                dinar = dinarReward;
                return;
            }

            xp = 0;
            dinar = failureGrantsNoCompletionRewards ? 0 : dinarReward;
        }

        public float GetTimerDeltaSeconds()
        {
            return timerDomain == GreedBellTimerDomain.UnscaledRealtime
                ? Time.unscaledDeltaTime
                : Time.deltaTime;
        }

        public void EditorApplyRemakeBaseline()
        {
            durationSeconds = RemakeDurationSeconds;
            spawnPressureMultiplier = RemakeSpawnPressureMultiplier;
            activeEnemyCap = RemakeActiveEnemyCap;
            xpReward = RemakeXpReward;
            dinarReward = RemakeDinarReward;
            timerDomain = RemakeTimerDomain;
            rewardOnlyOnSuccessfulCompletion = true;
            failureGrantsNoCompletionRewards = true;
            obeysGlobalSpawnBudget = true;
            respectsHardEnemyCap = true;
            requiresDirectorCoordination = true;
            preservesCombatAndAttackTokenRules = true;
            excludedFromGuaranteedDinarBudget = true;
            isVerticalSliceBaseline = true;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            durationSeconds = Mathf.Max(0.1f, durationSeconds);
            spawnPressureMultiplier = Mathf.Max(1f, spawnPressureMultiplier);
            activeEnemyCap = Mathf.Max(1, activeEnemyCap);
            // §18.2 / §30 hard enemy cap aligns with global 50.
            if (activeEnemyCap > 50)
                activeEnemyCap = 50;
            xpReward = Mathf.Max(0, xpReward);
            dinarReward = Mathf.Max(0, dinarReward);
        }
#endif
    }
}

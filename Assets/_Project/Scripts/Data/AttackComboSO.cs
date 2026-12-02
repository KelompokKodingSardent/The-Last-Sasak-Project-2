using UnityEngine;

namespace TheLastSasak.Data
{
    /// <summary>
    /// Deterministic player attack timeline definition (Re-make §6.1–6.4).
    /// Animator is visual-only; <see cref="EvaluateActionProgress"/> and phase ranges own gameplay validity.
    /// Runtime mutable state must not be stored on this shared asset (§46.4).
    /// </summary>
    [CreateAssetMenu(fileName = "ATK-", menuName = "The Last Sasak/Combat/Attack Combo")]
    public class AttackComboSO : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Unique attack identifier (stable across runs / saves).")]
        [SerializeField] private string attackID = string.Empty;

        [SerializeField] private AttackCategory attackCategory = AttackCategory.Light;

        [Header("Timeline (seconds + normalized ranges)")]
        [Tooltip("Total action duration in real seconds. ActionProgress = elapsed / this.")]
        [Min(0.0001f)]
        [SerializeField] private float totalActionDuration = 0.38f;

        [Tooltip("Normalized startup interval [x,y] in 0..1.")]
        [SerializeField] private Vector2 startupRange = new Vector2(0f, 0.21f);

        [Tooltip("Normalized hitbox-active interval [x,y] in 0..1.")]
        [SerializeField] private Vector2 activeRange = new Vector2(0.21f, 0.53f);

        [Tooltip("Normalized follow-up combo input window [x,y] in 0..1.")]
        [SerializeField] private Vector2 comboTransitionRange = new Vector2(0.45f, 1f);

        [Tooltip("Normalized dash-cancel window [x,y]. Empty (x >= y) disables dash cancel.")]
        [SerializeField] private Vector2 cancelToDashRange = new Vector2(0.62f, 1f);

        [Tooltip("Normalized parry-cancel window [x,y]. Empty (x >= y) disables parry cancel.")]
        [SerializeField] private Vector2 cancelToParryRange = new Vector2(0.62f, 1f);

        [Header("Combat Multipliers & Feel")]
        [Min(0f)]
        [SerializeField] private float damageMultiplier = CombatTaxonomy.LightAttackDamageMultiplier;

        [Min(0f)]
        [SerializeField] private float poiseMultiplier = CombatTaxonomy.LightAttackPoiseMultiplier;

        [Min(0f)]
        [SerializeField] private float lungeDistance = 0.18f;

        [Min(0f)]
        [SerializeField] private float hitstopDuration = 0.03f;

        [Min(0f)]
        [SerializeField] private float traumaAmount = 0.6f;

        public string AttackID => attackID;
        public AttackCategory AttackCategory => attackCategory;
        public float TotalActionDuration => totalActionDuration;
        public Vector2 StartupRange => startupRange;
        public Vector2 ActiveRange => activeRange;
        public Vector2 ComboTransitionRange => comboTransitionRange;
        public Vector2 CancelToDashRange => cancelToDashRange;
        public Vector2 CancelToParryRange => cancelToParryRange;
        public float DamageMultiplier => damageMultiplier;
        public float PoiseMultiplier => poiseMultiplier;
        public float LungeDistance => lungeDistance;
        public float HitstopDuration => hitstopDuration;
        public float TraumaAmount => traumaAmount;

        /// <summary>
        /// Normalized action progress in [0,1] from elapsed real seconds (§6.1).
        /// </summary>
        public float EvaluateActionProgress(float elapsedActionTime)
        {
            if (totalActionDuration <= 0f)
                return 1f;
            return Mathf.Clamp01(elapsedActionTime / totalActionDuration);
        }

        public bool IsInStartup(float actionProgress) => IsInNormalizedRange(actionProgress, startupRange);

        public bool IsHitboxActive(float actionProgress) => IsInNormalizedRange(actionProgress, activeRange);

        public bool CanAcceptComboInput(float actionProgress) =>
            IsInNormalizedRange(actionProgress, comboTransitionRange);

        public bool CanCancelToDash(float actionProgress) =>
            IsInNormalizedRange(actionProgress, cancelToDashRange);

        public bool CanCancelToParry(float actionProgress) =>
            IsInNormalizedRange(actionProgress, cancelToParryRange);

        /// <summary>
        /// True when the interval is authored as open (x &lt; y). Closed/empty windows disable that cancel.
        /// </summary>
        public static bool IsRangeEnabled(Vector2 range) => range.y > range.x;

        public static bool IsInNormalizedRange(float actionProgress, Vector2 range)
        {
            if (!IsRangeEnabled(range))
                return false;
            return actionProgress >= range.x && actionProgress <= range.y;
        }

        /// <summary>
        /// Builds normalized phase ranges from absolute Startup / Active / Recovery seconds
        /// (legacy <c>AttackDefinitionSO</c> timing model → remake normalized model).
        /// </summary>
        public static void BuildNormalizedPhases(
            float startupSeconds,
            float activeSeconds,
            float recoverySeconds,
            out float totalDuration,
            out Vector2 startup,
            out Vector2 active)
        {
            float safeStartup = Mathf.Max(0f, startupSeconds);
            float safeActive = Mathf.Max(0f, activeSeconds);
            float safeRecovery = Mathf.Max(0f, recoverySeconds);
            totalDuration = safeStartup + safeActive + safeRecovery;
            if (totalDuration <= 0f)
            {
                totalDuration = 0.0001f;
                startup = Vector2.zero;
                active = Vector2.zero;
                return;
            }

            float startupEnd = safeStartup / totalDuration;
            float activeEnd = (safeStartup + safeActive) / totalDuration;
            startup = new Vector2(0f, startupEnd);
            active = new Vector2(startupEnd, activeEnd);
        }

        /// <summary>
        /// Light Attack cancel windows (§6.3): Dash and Parry begin after the first 20% of post-active.
        /// </summary>
        public static void ComputeLightCancelWindows(
            Vector2 active,
            out Vector2 cancelToDash,
            out Vector2 cancelToParry)
        {
            float activeEnd = Mathf.Clamp01(active.y);
            float postActiveLength = Mathf.Max(0f, 1f - activeEnd);
            float cancelStart = activeEnd + (CombatTaxonomy.LightCancelPostActiveFraction * postActiveLength);
            cancelStart = Mathf.Clamp01(cancelStart);
            cancelToDash = new Vector2(cancelStart, 1f);
            cancelToParry = new Vector2(cancelStart, 1f);
        }

        /// <summary>
        /// Heavy Finisher cancel windows (§6.3): Dash after active ends; Parry locked for full action.
        /// </summary>
        public static void ComputeHeavyCancelWindows(
            Vector2 active,
            out Vector2 cancelToDash,
            out Vector2 cancelToParry)
        {
            float activeEnd = Mathf.Clamp01(active.y);
            cancelToDash = new Vector2(activeEnd, 1f);
            // Empty range = locked until action completes (no in-action parry cancel).
            cancelToParry = new Vector2(1f, 1f);
        }

        /// <summary>
        /// Applies category-default damage/poise multipliers from <see cref="CombatTaxonomy"/> (§6.4).
        /// </summary>
        public void ApplyDefaultMultipliersForCategory()
        {
            damageMultiplier = CombatTaxonomy.GetDefaultDamageMultiplier(attackCategory);
            poiseMultiplier = CombatTaxonomy.GetDefaultPoiseMultiplier(attackCategory);
        }

        /// <summary>
        /// Recomputes Dash/Parry cancel ranges from <see cref="activeRange"/> using §6.3 category rules.
        /// </summary>
        public void ApplyControlledCancelRules()
        {
            if (attackCategory == AttackCategory.Heavy)
            {
                ComputeHeavyCancelWindows(activeRange, out cancelToDashRange, out cancelToParryRange);
                return;
            }

            // Light and counter categories follow the Light minimum-recovery cancel rule unless Heavy.
            ComputeLightCancelWindows(activeRange, out cancelToDashRange, out cancelToParryRange);
        }

        /// <summary>
        /// Editor / generator write path. Not for runtime mutation of shared assets (§46.4).
        /// </summary>
        public void EditorConfigure(
            string id,
            AttackCategory category,
            float durationSeconds,
            Vector2 startup,
            Vector2 active,
            Vector2 comboTransition,
            Vector2 cancelDash,
            Vector2 cancelParry,
            float damageMul,
            float poiseMul,
            float lunge,
            float hitstop,
            float trauma)
        {
            attackID = id ?? string.Empty;
            attackCategory = category;
            totalActionDuration = Mathf.Max(0.0001f, durationSeconds);
            startupRange = ClampNormalizedRange(startup);
            activeRange = ClampNormalizedRange(active);
            comboTransitionRange = ClampNormalizedRange(comboTransition);
            cancelToDashRange = ClampNormalizedRange(cancelDash);
            cancelToParryRange = ClampNormalizedRange(cancelParry);
            damageMultiplier = Mathf.Max(0f, damageMul);
            poiseMultiplier = Mathf.Max(0f, poiseMul);
            lungeDistance = Mathf.Max(0f, lunge);
            hitstopDuration = Mathf.Max(0f, hitstop);
            traumaAmount = Mathf.Max(0f, trauma);
        }

        private void OnValidate()
        {
            totalActionDuration = Mathf.Max(0.0001f, totalActionDuration);
            startupRange = ClampNormalizedRange(startupRange);
            activeRange = ClampNormalizedRange(activeRange);
            comboTransitionRange = ClampNormalizedRange(comboTransitionRange);
            cancelToDashRange = ClampNormalizedRange(cancelToDashRange);
            cancelToParryRange = ClampNormalizedRange(cancelToParryRange);
            damageMultiplier = Mathf.Max(0f, damageMultiplier);
            poiseMultiplier = Mathf.Max(0f, poiseMultiplier);
            lungeDistance = Mathf.Max(0f, lungeDistance);
            hitstopDuration = Mathf.Max(0f, hitstopDuration);
            traumaAmount = Mathf.Max(0f, traumaAmount);

            if (string.IsNullOrWhiteSpace(attackID))
                Debug.LogWarning($"[{nameof(AttackComboSO)}] '{name}' has empty attackID.", this);

            if (startupRange.y > activeRange.x + 0.0001f && IsRangeEnabled(startupRange) && IsRangeEnabled(activeRange))
                Debug.LogWarning(
                    $"[{nameof(AttackComboSO)}] '{name}' startupRange overlaps activeRange (startup.y={startupRange.y:F3}, active.x={activeRange.x:F3}).",
                    this);

            ValidateControlledCancelInvariants();
        }

        private void ValidateControlledCancelInvariants()
        {
            if (attackCategory == AttackCategory.Heavy)
            {
                if (IsRangeEnabled(cancelToDashRange) && cancelToDashRange.x + 0.0001f < activeRange.y)
                {
                    Debug.LogWarning(
                        $"[{nameof(AttackComboSO)}] '{name}' Heavy Finisher: cancelToDashRange must start at/after active end (§6.3).",
                        this);
                }

                if (IsRangeEnabled(cancelToParryRange) && cancelToParryRange.x < 0.999f)
                {
                    Debug.LogWarning(
                        $"[{nameof(AttackComboSO)}] '{name}' Heavy Finisher: cancelToParryRange should stay locked for the full action (§6.3).",
                        this);
                }

                return;
            }

            if (attackCategory != AttackCategory.Light)
                return;

            ComputeLightCancelWindows(activeRange, out Vector2 expectedDash, out _);
            if (IsRangeEnabled(cancelToDashRange) &&
                Mathf.Abs(cancelToDashRange.x - expectedDash.x) > 0.02f)
            {
                Debug.LogWarning(
                    $"[{nameof(AttackComboSO)}] '{name}' Light Attack: cancelToDashRange.x ({cancelToDashRange.x:F3}) " +
                    $"should be ~{expectedDash.x:F3} (20% into post-active per §6.3).",
                    this);
            }
        }

        private static Vector2 ClampNormalizedRange(Vector2 range)
        {
            float x = Mathf.Clamp01(range.x);
            float y = Mathf.Clamp01(range.y);
            return new Vector2(x, y);
        }
    }
}

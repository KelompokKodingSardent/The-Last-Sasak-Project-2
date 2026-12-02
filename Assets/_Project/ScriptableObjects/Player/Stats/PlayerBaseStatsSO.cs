using System.Collections.Generic;
using UnityEngine;
using TheLastSasak.Items.Modifiers;

namespace TheLastSasak.Player.Stats
{
    /// <summary>
    /// Player survival / combat baseline data contract (Re-make §11.5, §14.2 / T-14).
    /// Grace and environmental tick policy feed the serialized damage queue (T-34 / §11.6).
    /// Legacy stat fields remain for <see cref="PlayerStatController"/> until later cutovers.
    /// Runtime mutable state must not be stored on this shared asset (§46.4).
    /// </summary>
    [CreateAssetMenu(
        fileName = "PlayerBaseStats_Default",
        menuName = "The Last Sasak/Player/Base Stats")]
    public class PlayerBaseStatsSO : ScriptableObject
    {
        // -------------------------------------------------------------------------
        // Remake §11.5 design-sheet constants
        // -------------------------------------------------------------------------

        public const float RemakeBaseMaxHp = 100f;
        public const float RemakePostHitDirectDamageGraceSeconds = 0.45f;
        public const float RemakeEnvironmentalHazardTickIntervalSeconds = 0.75f;

        /// <summary>
        /// Remake policy: Dash reuse is gated by <c>PlayerMovementConfig.DashReuseLockout</c>,
        /// not by stamina. Stamina must not gate primary combat actions.
        /// </summary>
        public const bool RemakeStaminaGatesCombatActions = false;

        // -------------------------------------------------------------------------
        // Remake §14.2 HP-related sheet cross-refs (armor authored in T-15)
        // -------------------------------------------------------------------------

        /// <summary>§14.2 Chest baseline affix: Maximum HP +25 (flat).</summary>
        public const float RemakeChestMaximumHpAffixBonus = 25f;

        /// <summary>§14.2 Maximum combined bonus within the same affix category: +40%.</summary>
        public const float RemakeSameCategoryAffixStackCap = 0.40f;

        // -------------------------------------------------------------------------
        // Legacy combat / survival stats (serialized names preserved)
        // -------------------------------------------------------------------------

        [Header("Core Combat & Survival Stats (§11.5)")]
        [Tooltip("Base maximum HP before equipment / progression modifiers. Remake baseline 100.")]
        [Min(1f)]
        [SerializeField] private float maxHealth = RemakeBaseMaxHp;

        [Min(0f)]
        [SerializeField] private float attackDamage = 25f;

        [Min(0.1f)]
        [SerializeField] private float attackSpeed = 1.0f;

        [Header("Defense & Poise")]
        [Range(0f, 0.85f)]
        [SerializeField] private float damageReduction = 0f;

        [Min(0f)]
        [SerializeField] private float poiseResistance = 0f;

        [Range(0f, 1f)]
        [SerializeField] private float knockbackResistance = 0f;

        [Header("Mobility & Stamina (Legacy)")]
        [Min(0f)]
        [SerializeField] private float moveSpeed = 5.0f;

        [Tooltip(
            "Legacy stamina regeneration rate. Remake: Dash uses reuse lockout " +
            "(PlayerMovementConfig), not stamina-as-primary. Kept for StatType.StaminaRegen " +
            "consumers until combat-gate cleanup.")]
        [Min(0f)]
        [SerializeField] private float staminaRegen = 15.0f;

        [Tooltip(
            "When true, stamina would gate Dash/Parry/Attack. Remake forces false — " +
            "Dash uses DashReuseLockout. Flag exists so obsolete stamina combat gates " +
            "can be grepped and removed later.")]
        [SerializeField] private bool staminaGatesCombatActions = RemakeStaminaGatesCombatActions;

        // -------------------------------------------------------------------------
        // §11.5 Grace / environmental tick policy
        // -------------------------------------------------------------------------

        [Header("Damage Grace & Hazard Ticks (§11.5)")]
        [Tooltip(
            "Post-hit grace for direct damage sources. Remake baseline 0.45s. " +
            "Prevents multiple same-frame direct attacks from bypassing the first accepted hit (§11.6). " +
            "Does not apply to environmental hazard ticks.")]
        [Min(0f)]
        [SerializeField] private float postHitDirectDamageGrace = RemakePostHitDirectDamageGraceSeconds;

        [Tooltip(
            "Interval between environmental hazard damage applications. Remake baseline 0.75s. " +
            "Environmental damage uses a separate source policy from direct-hit grace.")]
        [Min(0.0001f)]
        [SerializeField] private float environmentalHazardTickInterval = RemakeEnvironmentalHazardTickIntervalSeconds;

        // -------------------------------------------------------------------------
        // Public accessors (legacy names preserved)
        // -------------------------------------------------------------------------

        public float MaxHealth => maxHealth;
        public float AttackDamage => attackDamage;
        public float AttackSpeed => attackSpeed;
        public float DamageReduction => damageReduction;
        public float PoiseResistance => poiseResistance;
        public float KnockbackResistance => knockbackResistance;
        public float MoveSpeed => moveSpeed;
        public float StaminaRegen => staminaRegen;

        /// <summary>§11.5 Base Max HP alias for <see cref="MaxHealth"/>.</summary>
        public float BaseMaxHp => maxHealth;

        /// <summary>§11.5 Post-Hit Direct Damage Grace (seconds).</summary>
        public float PostHitDirectDamageGrace => postHitDirectDamageGrace;

        /// <summary>§11.5 Environmental Hazard Tick Interval (seconds).</summary>
        public float EnvironmentalHazardTickInterval => environmentalHazardTickInterval;

        /// <summary>
        /// Remake: always false at runtime after <see cref="OnValidate"/>.
        /// Dash / Parry / Attack must not consume or wait on stamina.
        /// </summary>
        public bool StaminaGatesCombatActions => staminaGatesCombatActions;

        /// <summary>§14.2 Chest flat Max HP bonus sheet constant (authored on armor in T-15).</summary>
        public float ChestMaximumHpAffixBonus => RemakeChestMaximumHpAffixBonus;

        /// <summary>§14.2 Same-category affix stack cap (+40%).</summary>
        public float SameCategoryAffixStackCap => RemakeSameCategoryAffixStackCap;

        // -------------------------------------------------------------------------
        // Stat dictionary (PlayerStatController)
        // -------------------------------------------------------------------------

        public void PopulateDictionary(Dictionary<StatType, float> target)
        {
            target[StatType.MaxHealth] = maxHealth;
            target[StatType.AttackDamage] = attackDamage;
            target[StatType.AttackSpeed] = attackSpeed;
            target[StatType.DamageReduction] = damageReduction;
            target[StatType.PoiseResistance] = poiseResistance;
            target[StatType.KnockbackResistance] = knockbackResistance;
            target[StatType.MoveSpeed] = moveSpeed;
            target[StatType.StaminaRegen] = staminaRegen;
        }

        // -------------------------------------------------------------------------
        // §11.5 / §11.6 evaluation helpers (data-side; runtime queue owns sequencing)
        // -------------------------------------------------------------------------

        /// <summary>
        /// True while elapsed time since the last accepted direct hit is still inside grace.
        /// Environmental sources must not use this path.
        /// </summary>
        public bool IsPostHitDirectDamageGraceActive(float elapsedSecondsSinceAcceptedDirectHit)
        {
            if (elapsedSecondsSinceAcceptedDirectHit < 0f)
                return true;

            return elapsedSecondsSinceAcceptedDirectHit < postHitDirectDamageGrace;
        }

        /// <summary>
        /// Direct-hit acceptance under §11.5 / §11.6 grace rules.
        /// First accepted hit establishes grace; later direct hits inside the window are rejected.
        /// </summary>
        public bool CanAcceptDirectDamage(float elapsedSecondsSinceAcceptedDirectHit)
        {
            return !IsPostHitDirectDamageGraceActive(elapsedSecondsSinceAcceptedDirectHit);
        }

        /// <summary>
        /// Environmental hazard tick eligibility. Separate from direct-hit grace (§11.5).
        /// </summary>
        public bool CanApplyEnvironmentalHazardTick(float elapsedSecondsSinceLastEnvTick)
        {
            if (elapsedSecondsSinceLastEnvTick < 0f)
                return true;

            return elapsedSecondsSinceLastEnvTick >= environmentalHazardTickInterval;
        }

        /// <summary>
        /// Theoretical Max HP if the §14.2 Chest baseline flat affix is equipped and no other
        /// Max HP modifiers apply. Armor ownership remains Hub-only (T-15).
        /// </summary>
        public float ComputeBaselineMaxHealthWithChestAffix()
        {
            return maxHealth + RemakeChestMaximumHpAffixBonus;
        }

        /// <summary>
        /// Clamps a same-category multiplicative/percentage bonus to the §14.2 +40% cap.
        /// Pass the combined fractional bonus (e.g. 0.12 + 0.20 = 0.32).
        /// </summary>
        public static float ClampSameCategoryAffixBonus(float combinedFractionalBonus)
        {
            if (combinedFractionalBonus <= 0f)
                return 0f;

            return Mathf.Min(combinedFractionalBonus, RemakeSameCategoryAffixStackCap);
        }

        /// <summary>
        /// True when remake forbids stamina as a primary combat gate.
        /// </summary>
        public bool IsStaminaCombatGateDisabled => !staminaGatesCombatActions;

        // -------------------------------------------------------------------------
        // Editor / generator write path
        // -------------------------------------------------------------------------

        public static PlayerBaseStatsSO CreateRuntime()
        {
            PlayerBaseStatsSO stats = CreateInstance<PlayerBaseStatsSO>();
            stats.EditorApplyRemakeBaseline();
            return stats;
        }

        /// <summary>
        /// Editor / generator write path. Not for runtime mutation of shared assets (§46.4).
        /// Writes every §11.5 baseline and remake stamina policy into serialized fields.
        /// Preserves non-remake legacy combat defaults (attackDamage / attackSpeed / defenses / moveSpeed)
        /// unless <paramref name="resetLegacyCombatDefaults"/> is true.
        /// </summary>
        public void EditorApplyRemakeBaseline(bool resetLegacyCombatDefaults = false)
        {
            maxHealth = RemakeBaseMaxHp;
            postHitDirectDamageGrace = RemakePostHitDirectDamageGraceSeconds;
            environmentalHazardTickInterval = RemakeEnvironmentalHazardTickIntervalSeconds;
            staminaGatesCombatActions = RemakeStaminaGatesCombatActions;

            if (resetLegacyCombatDefaults)
            {
                attackDamage = 25f;
                attackSpeed = 1.0f;
                damageReduction = 0f;
                poiseResistance = 0f;
                knockbackResistance = 0f;
                moveSpeed = 5.0f;
                staminaRegen = 15.0f;
            }
        }

        private void OnValidate()
        {
            maxHealth = Mathf.Max(1f, maxHealth);
            attackDamage = Mathf.Max(0f, attackDamage);
            attackSpeed = Mathf.Max(0.1f, attackSpeed);
            damageReduction = Mathf.Clamp(damageReduction, 0f, 0.85f);
            poiseResistance = Mathf.Max(0f, poiseResistance);
            knockbackResistance = Mathf.Clamp01(knockbackResistance);
            moveSpeed = Mathf.Max(0f, moveSpeed);
            staminaRegen = Mathf.Max(0f, staminaRegen);

            postHitDirectDamageGrace = Mathf.Max(0f, postHitDirectDamageGrace);
            environmentalHazardTickInterval = Mathf.Max(0.0001f, environmentalHazardTickInterval);

            // §11.5 remake lock: stamina must not gate Dash / primary combat actions.
            if (staminaGatesCombatActions != RemakeStaminaGatesCombatActions)
            {
                Debug.LogWarning(
                    $"[{nameof(PlayerBaseStatsSO)}] '{name}' staminaGatesCombatActions={staminaGatesCombatActions} " +
                    $"violates Remake policy (Dash uses lockout, not stamina). Forcing {RemakeStaminaGatesCombatActions}.",
                    this);
                staminaGatesCombatActions = RemakeStaminaGatesCombatActions;
            }
        }
    }
}

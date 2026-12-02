using TheLastSasak.Data;
using UnityEngine;

/// <summary>
/// Legacy absolute-timing attack definition (Startup / Active / Recovery seconds).
/// Remake authority is <see cref="AttackComboSO"/> (T-10). Prefer wiring <see cref="RemakeCombo"/>
/// or migrating callers to AttackComboSO; this type remains as a compile-safe adapter so existing
/// prefabs, weapons, and .asset files keep their serialized fields.
/// </summary>
[CreateAssetMenu(fileName = "AttackDefinition", menuName = "TLS/Combat/Attack Definition")]
public class AttackDefinitionSO : ScriptableObject
{
    [Header("Core Combat")]
    public float Damage = 20f;
    public float Startup = 0.08f;
    public float Active = 0.12f;
    public float Recovery = 0.18f;
    public float Range = 1.4f;
    public float Radius = 0.7f;
    public float Stagger = 10f;

    [Header("Combo & Cancel Rules")]
    public AttackDefinitionSO NextAttack;
    [Range(0f, 1f)] public float ComboWindowStartNormalized = 0.45f;
    public bool CanCancelToDodge = true;
    public bool CanCancelToParry = true;

    [Header("Movement & Game Feel")]
    public float ForwardLungeSpeed = 2.2f;
    public float ForwardLungeDuration = 0.08f;
    public float HitstopDuration = 0.03f;
    public float CameraShakeIntensity = 0.6f;

    [Header("Remake Bridge (T-10)")]
    [Tooltip("Optional remake timeline authority. When assigned, preferred over absolute Startup/Active/Recovery.")]
    [SerializeField] private AttackComboSO remakeCombo;

    /// <summary>Optional remake <see cref="AttackComboSO"/> authority for this legacy definition.</summary>
    public AttackComboSO RemakeCombo
    {
        get => remakeCombo;
        set => remakeCombo = value;
    }

    /// <summary>Total absolute action length, or remake duration when bridged.</summary>
    public float ResolvedTotalActionDuration =>
        remakeCombo != null
            ? remakeCombo.TotalActionDuration
            : Mathf.Max(0.0001f, Startup + Active + Recovery);

    /// <summary>
    /// Estimated forward lunge distance from legacy speed × duration (matches AttackComboSO.lungeDistance role).
    /// </summary>
    public float ResolvedLungeDistance =>
        remakeCombo != null
            ? remakeCombo.LungeDistance
            : Mathf.Max(0f, ForwardLungeSpeed * ForwardLungeDuration);

    public float ResolvedHitstopDuration =>
        remakeCombo != null ? remakeCombo.HitstopDuration : HitstopDuration;

    public float ResolvedTraumaAmount =>
        remakeCombo != null ? remakeCombo.TraumaAmount : CameraShakeIntensity;

    public float ResolvedDamageMultiplier =>
        remakeCombo != null
            ? remakeCombo.DamageMultiplier
            : CombatTaxonomy.LightAttackDamageMultiplier;

    public float ResolvedPoiseMultiplier =>
        remakeCombo != null
            ? remakeCombo.PoiseMultiplier
            : CombatTaxonomy.LightAttackPoiseMultiplier;

    /// <summary>
    /// Builds normalized phase windows from this asset's absolute timings (or copies remake ranges).
    /// Does not mutate shared ScriptableObject runtime state (§46.4).
    /// </summary>
    public void GetNormalizedTimeline(
        out float totalDuration,
        out Vector2 startupRange,
        out Vector2 activeRange,
        out Vector2 comboTransitionRange,
        out Vector2 cancelToDashRange,
        out Vector2 cancelToParryRange)
    {
        if (remakeCombo != null)
        {
            totalDuration = remakeCombo.TotalActionDuration;
            startupRange = remakeCombo.StartupRange;
            activeRange = remakeCombo.ActiveRange;
            comboTransitionRange = remakeCombo.ComboTransitionRange;
            cancelToDashRange = remakeCombo.CancelToDashRange;
            cancelToParryRange = remakeCombo.CancelToParryRange;
            return;
        }

        AttackComboSO.BuildNormalizedPhases(
            Startup,
            Active,
            Recovery,
            out totalDuration,
            out startupRange,
            out activeRange);

        float comboStart = Mathf.Clamp01(ComboWindowStartNormalized);
        comboTransitionRange = new Vector2(comboStart, 1f);

        AttackComboSO.ComputeLightCancelWindows(activeRange, out Vector2 lightDash, out Vector2 lightParry);
        cancelToDashRange = CanCancelToDodge ? lightDash : new Vector2(1f, 1f);
        cancelToParryRange = CanCancelToParry ? lightParry : new Vector2(1f, 1f);
    }

    /// <summary>
    /// Creates a transient (non-asset) <see cref="AttackComboSO"/> snapshot for callers that need the remake API
    /// without requiring a generated database entry yet. Caller owns the instance lifetime.
    /// </summary>
    public AttackComboSO CreateTransientComboSnapshot(string attackId, AttackCategory category = AttackCategory.Light)
    {
        if (remakeCombo != null)
            return remakeCombo;

        GetNormalizedTimeline(
            out float totalDuration,
            out Vector2 startup,
            out Vector2 active,
            out Vector2 combo,
            out Vector2 dash,
            out Vector2 parry);

        AttackComboSO snapshot = CreateInstance<AttackComboSO>();
        snapshot.hideFlags = HideFlags.HideAndDontSave;
        snapshot.EditorConfigure(
            string.IsNullOrEmpty(attackId) ? name : attackId,
            category,
            totalDuration,
            startup,
            active,
            combo,
            dash,
            parry,
            CombatTaxonomy.GetDefaultDamageMultiplier(category),
            CombatTaxonomy.GetDefaultPoiseMultiplier(category),
            ResolvedLungeDistance,
            ResolvedHitstopDuration,
            ResolvedTraumaAmount);
        return snapshot;
    }

    public static AttackDefinitionSO CreateRuntime(string name, float damage, float range)
    {
        AttackDefinitionSO so = CreateInstance<AttackDefinitionSO>();
        so.name = name;
        so.Damage = damage;
        so.Range = range;
        return so;
    }

    private void OnValidate()
    {
        Startup = Mathf.Max(0f, Startup);
        Active = Mathf.Max(0f, Active);
        Recovery = Mathf.Max(0f, Recovery);
        Damage = Mathf.Max(0f, Damage);
        Range = Mathf.Max(0f, Range);
        Radius = Mathf.Max(0f, Radius);
        Stagger = Mathf.Max(0f, Stagger);
        ComboWindowStartNormalized = Mathf.Clamp01(ComboWindowStartNormalized);
        ForwardLungeSpeed = Mathf.Max(0f, ForwardLungeSpeed);
        ForwardLungeDuration = Mathf.Max(0f, ForwardLungeDuration);
        HitstopDuration = Mathf.Max(0f, HitstopDuration);
        CameraShakeIntensity = Mathf.Max(0f, CameraShakeIntensity);
    }
}

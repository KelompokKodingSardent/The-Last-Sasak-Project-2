using TheLastSasak.Data;
using UnityEngine;

/// <summary>
/// Executes manual Counter Opportunity attacks (Re-make §5.3 / §8.5 / §6.4 / §9.1 / T-56).
/// Perfect Parry / Perfect Dodge / Cinematic Boss Parry never auto-counter — Attack must be pressed.
/// Multipliers: Dodge 1.50× · Parry 1.60× · Cinematic 2.20× (via <see cref="AttackComboSO"/>).
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(-10)]
public class CounterOpportunityController : MonoBehaviour
{
    [Header("Authored Counter Combos (optional — runtime fallbacks if null)")]
    [SerializeField] AttackComboSO dodgeCounterCombo;
    [SerializeField] AttackComboSO parryCounterCombo;
    [SerializeField] AttackComboSO cinematicCounterCombo;

    [Header("Cinematic Counter (§9.1)")]
    [SerializeField] float cinematicCounterInvulnerabilitySeconds =
        CombatTaxonomy.CinematicBossParryCounterInvulnerabilitySeconds;

    ParryDodgeController parryDodge;
    PlayerCombatController combat;
    InvulnerabilityHandler invulnerability;
    PlayerInputBuffer inputBuffer;

    AttackComboSO runtimeDodge;
    AttackComboSO runtimeParry;
    AttackComboSO runtimeCinematic;

    public CounterOpportunityKind ActiveKind =>
        parryDodge != null ? parryDodge.ActiveCounterKind : CounterOpportunityKind.None;

    public bool IsOpportunityActive =>
        parryDodge != null && parryDodge.IsCounterOpportunityActive;

    public AttackComboSO DodgeCounterCombo => dodgeCounterCombo != null ? dodgeCounterCombo : runtimeDodge;
    public AttackComboSO ParryCounterCombo => parryCounterCombo != null ? parryCounterCombo : runtimeParry;
    public AttackComboSO CinematicCounterCombo =>
        cinematicCounterCombo != null ? cinematicCounterCombo : runtimeCinematic;

    void Awake()
    {
        CacheRefs();
        EnsureRuntimeFallbacks();
    }

    void OnEnable()
    {
        CacheRefs();
        if (parryDodge != null)
        {
            parryDodge.OnCounterOpportunityOpened += HandleOpportunityOpened;
            parryDodge.OnCounterOpportunityClosed += HandleOpportunityClosed;
        }
    }

    void OnDisable()
    {
        if (parryDodge != null)
        {
            parryDodge.OnCounterOpportunityOpened -= HandleOpportunityOpened;
            parryDodge.OnCounterOpportunityClosed -= HandleOpportunityClosed;
        }
    }

    void CacheRefs()
    {
        parryDodge = GetComponent<ParryDodgeController>();
        combat = GetComponent<PlayerCombatController>();
        invulnerability = GetComponent<InvulnerabilityHandler>();
        inputBuffer = GetComponent<PlayerInputBuffer>();

        if (parryDodge == null)
            parryDodge = gameObject.AddComponent<ParryDodgeController>();
        if (combat == null)
            combat = gameObject.AddComponent<PlayerCombatController>();
    }

    void EnsureRuntimeFallbacks()
    {
        if (runtimeDodge == null)
            runtimeDodge = CreateRuntimeCounter("ATK-DodgeCounterSlash", AttackCategory.DodgeCounter, lunge: 0.65f);
        if (runtimeParry == null)
            runtimeParry = CreateRuntimeCounter("ATK-ParryCounter", AttackCategory.ParryCounter, lunge: 0.45f);
        if (runtimeCinematic == null)
            runtimeCinematic = CreateRuntimeCounter("ATK-CinematicBossCounter", AttackCategory.CinematicCounter, lunge: 0.85f, hitstop: 0.07f, trauma: 1.2f);
    }

    void HandleOpportunityOpened(CounterOpportunityKind kind, GameObject source)
    {
        combat?.SetCounterOpportunityAvailable(true);
    }

    void HandleOpportunityClosed()
    {
        combat?.SetCounterOpportunityAvailable(false);
    }

    /// <summary>
    /// Attempts to spend the live Counter Opportunity with a manual Attack (§5.3 / §8.5).
    /// </summary>
    public bool TryExecuteCounter()
    {
        CacheRefs();
        EnsureRuntimeFallbacks();

        if (parryDodge == null || !parryDodge.IsCounterOpportunityActive)
            return false;

        CounterOpportunityKind kind = parryDodge.ActiveCounterKind;
        AttackComboSO combo = ResolveCombo(kind);
        if (combo == null || combat == null)
            return false;

        if (!combat.TryPlayCounterAttack(combo, kind))
            return false;

        if (kind == CounterOpportunityKind.CinematicBossParry &&
            cinematicCounterInvulnerabilitySeconds > 0f &&
            invulnerability != null)
        {
            invulnerability.Activate(
                cinematicCounterInvulnerabilitySeconds,
                InvulnerabilityHandler.InvulnerabilitySource.AuthorizedOther);
        }

        parryDodge.NotifyCounterConsumed();
        inputBuffer?.TryConsume(PlayerBufferedAction.CounterOpportunity);
        inputBuffer?.TryConsume(PlayerBufferedAction.Attack);
        return true;
    }

    public AttackComboSO ResolveCombo(CounterOpportunityKind kind)
    {
        switch (kind)
        {
            case CounterOpportunityKind.PerfectDodge:
                return DodgeCounterCombo;
            case CounterOpportunityKind.PerfectParry:
                return ParryCounterCombo;
            case CounterOpportunityKind.CinematicBossParry:
                return CinematicCounterCombo;
            default:
                return null;
        }
    }

    public static AttackComboSO CreateRuntimeCounter(
        string id,
        AttackCategory category,
        float duration = 0.42f,
        float lunge = 0.5f,
        float hitstop = 0.05f,
        float trauma = 0.95f)
    {
        AttackComboSO so = ScriptableObject.CreateInstance<AttackComboSO>();
        so.EditorConfigure(
            id,
            category,
            duration,
            startup: new Vector2(0f, 0.14f),
            active: new Vector2(0.14f, 0.48f),
            comboTransition: new Vector2(1f, 1f),
            cancelDash: new Vector2(0.72f, 1f),
            cancelParry: new Vector2(1f, 1f),
            damageMul: CombatTaxonomy.GetDefaultDamageMultiplier(category),
            poiseMul: CombatTaxonomy.GetDefaultPoiseMultiplier(category),
            lunge: lunge,
            hitstop: hitstop,
            trauma: trauma);
        so.name = id;
        return so;
    }
}

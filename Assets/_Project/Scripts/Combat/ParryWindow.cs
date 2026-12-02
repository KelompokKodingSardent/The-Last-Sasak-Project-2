using TheLastSasak.Data;
using UnityEngine;

/// <summary>
/// Parry phase clock for one activation (Re-make §8.1–8.2).
/// One activation processes at most one hit; Perfect/Guard success ends the activation immediately.
/// </summary>
public class ParryWindow : MonoBehaviour
{
    public enum Phase
    {
        Inactive = 0,
        Startup = 1,
        Perfect = 2,
        Guard = 3,
        Whiff = 4
    }

    [SerializeField] float startupDuration = CombatTaxonomy.ParryStartupSeconds;
    [SerializeField] float perfectDuration = CombatTaxonomy.PerfectParryWindowSeconds;
    [SerializeField] float guardDuration = CombatTaxonomy.NormalGuardWindowSeconds;
    [SerializeField] float whiffDuration = CombatTaxonomy.ParryWhiffRecoverySeconds;

    Phase phase = Phase.Inactive;
    float phaseRemaining;
    float startup;
    float perfect;
    float guard;
    float whiff;

    public Phase CurrentPhase => phase;
    public bool IsActive => phase != Phase.Inactive;
    public bool HasConsumedHit { get; private set; }
    public bool IsPerfectActive => phase == Phase.Perfect && !HasConsumedHit;
    public bool IsGuardActive => phase == Phase.Guard && !HasConsumedHit;
    public bool IsDefendActive => IsPerfectActive || IsGuardActive;

    /// <summary>Legacy single-window API — maps to Perfect+Guard combined length.</summary>
    public float Duration
    {
        get => Mathf.Max(0.05f, perfect + guard);
        set
        {
            float total = Mathf.Max(0.05f, value);
            float ratio = perfect + guard > 0.001f ? perfect / (perfect + guard) : 0.5f;
            perfect = total * ratio;
            guard = total - perfect;
        }
    }

    public void Configure(float startupSeconds, float perfectSeconds, float guardSeconds, float whiffSeconds)
    {
        startup = Mathf.Max(0f, startupSeconds);
        perfect = Mathf.Max(0.01f, perfectSeconds);
        guard = Mathf.Max(0f, guardSeconds);
        whiff = Mathf.Max(0f, whiffSeconds);
        startupDuration = startup;
        perfectDuration = perfect;
        guardDuration = guard;
        whiffDuration = whiff;
    }

    /// <summary>Opens a full §8.2 timeline. Clears any prior consumption flag.</summary>
    public void BeginTimeline(float startupSeconds, float perfectSeconds, float guardSeconds, float whiffSeconds)
    {
        Configure(startupSeconds, perfectSeconds, guardSeconds, whiffSeconds);
        HasConsumedHit = false;
        EnterPhase(startup > 0f ? Phase.Startup : Phase.Perfect);
        enabled = true;
    }

    /// <summary>Legacy Open — treats Duration as Perfect+Guard with zero startup/whiff unless configured.</summary>
    public void Open()
    {
        BeginTimeline(startupDuration, perfectDuration, guardDuration, whiffDuration);
    }

    public void Close()
    {
        phase = Phase.Inactive;
        phaseRemaining = 0f;
        HasConsumedHit = false;
    }

    /// <summary>
    /// Marks the single hit for this activation as processed and ends defend windows immediately (§8.1).
    /// </summary>
    public void ConsumeHit()
    {
        if (!IsActive || HasConsumedHit)
            return;

        HasConsumedHit = true;
        Close();
    }

    void Update()
    {
        if (!IsActive)
            return;

        phaseRemaining -= Time.deltaTime;
        if (phaseRemaining > 0f)
            return;

        AdvancePhase();
    }

    void EnterPhase(Phase next)
    {
        phase = next;
        switch (next)
        {
            case Phase.Startup:
                phaseRemaining = startup;
                break;
            case Phase.Perfect:
                phaseRemaining = perfect;
                break;
            case Phase.Guard:
                phaseRemaining = guard;
                break;
            case Phase.Whiff:
                phaseRemaining = whiff;
                break;
            default:
                phaseRemaining = 0f;
                phase = Phase.Inactive;
                break;
        }
    }

    void AdvancePhase()
    {
        switch (phase)
        {
            case Phase.Startup:
                EnterPhase(Phase.Perfect);
                break;
            case Phase.Perfect:
                if (guard > 0f)
                    EnterPhase(Phase.Guard);
                else if (whiff > 0f)
                    EnterPhase(Phase.Whiff);
                else
                    Close();
                break;
            case Phase.Guard:
                if (whiff > 0f && !HasConsumedHit)
                    EnterPhase(Phase.Whiff);
                else
                    Close();
                break;
            case Phase.Whiff:
                Close();
                break;
            default:
                Close();
                break;
        }
    }
}

public enum DamageOutcome
{
    Applied,
    Blocked,
    Parried,
    Ignored,
    Killed,
    /// <summary>Damage clamped at a boss phase HP threshold; phase transition should begin.</summary>
    PhaseGated
}

public struct DamageResult
{
    public DamageOutcome Outcome;
    public float AppliedAmount;
    public float RemainingHealth;
    public float AppliedPoiseDamage;
    public bool TriggeredBossPhaseGate;

    /// <summary>Amount absorbed by player Shield before HP (§11.7). Impact feedback may still play when HP damage is 0.</summary>
    public float AbsorbedByShield;

    public static DamageResult Ignored => new DamageResult { Outcome = DamageOutcome.Ignored };
    public static DamageResult Blocked => new DamageResult { Outcome = DamageOutcome.Blocked };

    public static DamageResult Applied(float amount, float remaining)
    {
        return new DamageResult
        {
            Outcome = DamageOutcome.Applied,
            AppliedAmount = amount,
            RemainingHealth = remaining
        };
    }

    public static DamageResult Killed(float amount)
    {
        return new DamageResult
        {
            Outcome = DamageOutcome.Killed,
            AppliedAmount = amount,
            RemainingHealth = 0f
        };
    }

    public static DamageResult Parried()
    {
        return new DamageResult { Outcome = DamageOutcome.Parried };
    }

    public static DamageResult PhaseGated(float amount, float remaining)
    {
        return new DamageResult
        {
            Outcome = DamageOutcome.PhaseGated,
            AppliedAmount = amount,
            RemainingHealth = remaining,
            TriggeredBossPhaseGate = true
        };
    }
}

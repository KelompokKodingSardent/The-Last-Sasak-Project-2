/// <summary>
/// Canonical Remake §19.0 enemy brain state labels.
/// Runtime authority remains <see cref="EnemyBrainState"/> (serialized ints preserved).
/// Use <see cref="EnemyStateMapping"/> to convert without breaking prefab ordinals.
/// </summary>
public enum EnemyState
{
    /// <summary>§19.0 entry after pool/spawn activate.</summary>
    Spawn = 0,

    /// <summary>Close distance toward combat band.</summary>
    Approach = 1,

    /// <summary>§19.0 CombatPositioning — strafe / hold / decide.</summary>
    CombatPositioning = 2,

    /// <summary>
    /// Transient permission step inside CombatPositioning (not a timed dwell state).
    /// Maps to Positioning while a token request is in flight.
    /// </summary>
    RequestToken = 3,

    /// <summary>Readable telegraph window.</summary>
    Telegraph = 4,

    /// <summary>§19.0 Windup (legacy EnemyBrainState.Startup).</summary>
    Windup = 5,

    /// <summary>§19.0 ActiveHitbox (legacy EnemyBrainState.Execution).</summary>
    ActiveHitbox = 6,

    /// <summary>Post-hitbox recovery / combo link window.</summary>
    Recovery = 7,

    /// <summary>§19.0 Surround / Reposition when Attack Token denied or post-attack.</summary>
    Surround = 8,

    /// <summary>Elite/Boss poise break or external stun.</summary>
    Staggered = 9,

    /// <summary>§17.2 Ordinary HitReactionRecovery (0.45s, non-extending).</summary>
    HitReactionRecovery = 10,

    /// <summary>HP reached zero — leave all combat states.</summary>
    Dead = 11
}

/// <summary>Bidirectional map between Remake §19 labels and serialized <see cref="EnemyBrainState"/>.</summary>
public static class EnemyStateMapping
{
    public static EnemyState ToRemake(EnemyBrainState state)
    {
        switch (state)
        {
            case EnemyBrainState.Spawn:
            case EnemyBrainState.Idle:
                return EnemyState.Spawn;
            case EnemyBrainState.Approach:
                return EnemyState.Approach;
            case EnemyBrainState.Positioning:
                return EnemyState.CombatPositioning;
            case EnemyBrainState.Telegraph:
                return EnemyState.Telegraph;
            case EnemyBrainState.Startup:
                return EnemyState.Windup;
            case EnemyBrainState.Execution:
                return EnemyState.ActiveHitbox;
            case EnemyBrainState.Recovery:
                return EnemyState.Recovery;
            case EnemyBrainState.Reposition:
                return EnemyState.Surround;
            case EnemyBrainState.Staggered:
                return EnemyState.Staggered;
            case EnemyBrainState.HitReactionRecovery:
                return EnemyState.HitReactionRecovery;
            case EnemyBrainState.Dead:
                return EnemyState.Dead;
            default:
                return EnemyState.Spawn;
        }
    }

    public static EnemyBrainState ToBrain(EnemyState state)
    {
        switch (state)
        {
            case EnemyState.Spawn:
                return EnemyBrainState.Spawn;
            case EnemyState.Approach:
                return EnemyBrainState.Approach;
            case EnemyState.CombatPositioning:
            case EnemyState.RequestToken:
                return EnemyBrainState.Positioning;
            case EnemyState.Telegraph:
                return EnemyBrainState.Telegraph;
            case EnemyState.Windup:
                return EnemyBrainState.Startup;
            case EnemyState.ActiveHitbox:
                return EnemyBrainState.Execution;
            case EnemyState.Recovery:
                return EnemyBrainState.Recovery;
            case EnemyState.Surround:
                return EnemyBrainState.Reposition;
            case EnemyState.Staggered:
                return EnemyBrainState.Staggered;
            case EnemyState.HitReactionRecovery:
                return EnemyBrainState.HitReactionRecovery;
            case EnemyState.Dead:
                return EnemyBrainState.Dead;
            default:
                return EnemyBrainState.Spawn;
        }
    }

    public static bool IsAttackPipeline(EnemyBrainState state)
    {
        return state == EnemyBrainState.Telegraph
               || state == EnemyBrainState.Startup
               || state == EnemyBrainState.Execution;
    }

    public static bool IsInterruptibleAttackPhase(EnemyBrainState state) => IsAttackPipeline(state);
}

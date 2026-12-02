using UnityEngine;

/// <summary>
/// How a Perfect Parry or Normal Guard interacted with an incoming attack (Re-make §8.3).
/// </summary>
public enum ParryInteractionKind
{
    PerfectParry = 0,
    NormalGuard = 1
}

/// <summary>
/// Attack source that can respond to a successful Parry / Guard resolution.
/// </summary>
public interface IParryable
{
    /// <param name="parrySource">Player transform that resolved the parry/guard.</param>
    /// <param name="kind">Perfect Parry vs Normal Guard — projectiles reflect only on Perfect.</param>
    void OnParried(Transform parrySource, ParryInteractionKind kind);
}

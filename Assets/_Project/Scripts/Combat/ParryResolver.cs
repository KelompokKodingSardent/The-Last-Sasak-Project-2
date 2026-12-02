using TheLastSasak.Data;
using UnityEngine;

/// <summary>
/// Outcome of evaluating an incoming hit against the defender's Parry activation (Re-make §8.1–8.3 / §45.2).
/// </summary>
public enum ParryResolveKind
{
    /// <summary>No active defend window, already consumed, or hit during Startup/Whiff.</summary>
    None = 0,

    /// <summary>Unparryable / environmental — full damage; does not consume the activation.</summary>
    Bypass = 1,

    /// <summary>Perfect Parry window + valid threat.</summary>
    PerfectParry = 2,

    /// <summary>Normal Guard window + valid threat.</summary>
    NormalGuard = 3
}

public struct ParryResolveResult
{
    public ParryResolveKind Kind;
    public AttackThreatClass ThreatClass;
    public IParryable Parryable;
    public bool ConsumedActivation;
    public bool GrantsCounterOpportunity;
    public bool TriggersCinematicBossParry;
    public float GuardDamageTakenMultiplier;

    public static ParryResolveResult None => new ParryResolveResult
    {
        Kind = ParryResolveKind.None,
        GuardDamageTakenMultiplier = 1f
    };

    public bool IsPerfectOrGuard =>
        Kind == ParryResolveKind.PerfectParry || Kind == ParryResolveKind.NormalGuard;
}

/// <summary>
/// Resolves incoming damage against Parry/Guard windows. Prefers
/// <see cref="ParryDodgeController"/> when present (T-54 authority).
/// </summary>
public class ParryResolver : MonoBehaviour
{
    public ParryResolveResult Resolve(GameObject defender, in DamageInfo info)
    {
        if (defender == null)
            return ParryResolveResult.None;

        ParryDodgeController authority = defender.GetComponent<ParryDodgeController>();
        if (authority != null)
            return authority.EvaluateIncoming(in info);

        return ResolveLegacyWindow(defender, in info);
    }

    /// <summary>
    /// Legacy bool API — true only for Perfect Parry (old callers treated any window as full negate).
    /// Prefer <see cref="Resolve"/>.
    /// </summary>
    public bool TryResolve(GameObject defender, DamageInfo info, out IParryable parryable)
    {
        ParryResolveResult result = Resolve(defender, in info);
        parryable = result.Parryable;
        return result.Kind == ParryResolveKind.PerfectParry;
    }

    static ParryResolveResult ResolveLegacyWindow(GameObject defender, in DamageInfo info)
    {
        ParryWindow window = defender.GetComponent<ParryWindow>();
        if (window == null || !window.IsActive || window.HasConsumedHit)
            return ParryResolveResult.None;

        AttackThreatClass threat = CombatTaxonomy.InferThreatClass(in info);

        if (!CombatTaxonomy.CanPerfectParry(threat) && !CombatTaxonomy.CanNormalGuard(threat))
        {
            return new ParryResolveResult
            {
                Kind = ParryResolveKind.Bypass,
                ThreatClass = threat,
                GuardDamageTakenMultiplier = 1f
            };
        }

        IParryable parryable = FindParryable(info.Instigator);
        bool perfect = window.IsPerfectActive && CombatTaxonomy.CanPerfectParry(threat);
        bool guard = !perfect && window.IsGuardActive && CombatTaxonomy.CanNormalGuard(threat);

        if (!perfect && !guard)
            return ParryResolveResult.None;

        window.ConsumeHit();

        return new ParryResolveResult
        {
            Kind = perfect ? ParryResolveKind.PerfectParry : ParryResolveKind.NormalGuard,
            ThreatClass = threat,
            Parryable = parryable,
            ConsumedActivation = true,
            GrantsCounterOpportunity = perfect && threat != AttackThreatClass.ReflectableProjectile,
            TriggersCinematicBossParry = perfect && threat == AttackThreatClass.CinematicBossAttack,
            GuardDamageTakenMultiplier = perfect
                ? 0f
                : CombatTaxonomy.NormalGuardDamageTakenMultiplier
        };
    }

    public static IParryable FindParryable(GameObject instigator)
    {
        if (instigator == null)
            return null;

        if (instigator.TryGetComponent(out IParryable direct))
            return direct;

        return instigator.GetComponentInParent<IParryable>();
    }
}

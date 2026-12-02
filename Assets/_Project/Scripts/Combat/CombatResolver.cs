using UnityEngine;
using TheLastSasak.Items.Artifact;
using TheLastSasak.Player.Stats;

public class CombatResolver : MonoBehaviour
{
    ParryResolver _parryResolver;

    void Awake()
    {
        _parryResolver = GetComponent<ParryResolver>();
    }

    public DamageResult Resolve(IDamageable target, DamageInfo info)
    {
        if (target == null)
            return DamageResult.Ignored;

        MonoBehaviour targetBehaviour = target as MonoBehaviour;
        GameObject targetObject = targetBehaviour != null ? targetBehaviour.gameObject : null;

        if (_parryResolver != null && targetObject != null &&
            _parryResolver.TryResolve(targetObject, info, out IParryable parryable))
        {
            targetObject.GetComponent<ParryController>()?.OnParrySuccess(info.Instigator);
            targetObject.GetComponent<ArtifactController>()?.NotifyParrySuccess(info.Instigator);
            parryable?.OnParried(targetObject.transform);
            CombatFeedbackRouter.EmitParryFeedback(targetObject, info.Instigator);
            return DamageResult.Parried();
        }

        if (info.Instigator != null)
        {
            PlayerStatController attackerStats = info.Instigator.GetComponent<PlayerStatController>();
            if (attackerStats != null)
            {
                info.Amount = attackerStats.ComputeOutgoingDamage(info.Amount);
                info.Stagger *= attackerStats.FinalStaggerMultiplier;
            }
        }

        if (targetObject != null)
        {
            PlayerStatController defenderStats = targetObject.GetComponent<PlayerStatController>();
            if (defenderStats != null)
                info.Amount = defenderStats.ComputeIncomingDamage(info.Amount);
        }

        DamageResult result = target.TakeDamage(info);
        if (result.Outcome == DamageOutcome.Applied || result.Outcome == DamageOutcome.Killed)
        {
            if (targetObject != null && info.Stagger > 0f)
                targetObject.GetComponent<StaggerComponent>()?.Add(info.Stagger);

            CombatFeedbackRouter.EmitHitFeedback(info, result, targetObject);
        }

        return result;
    }
}

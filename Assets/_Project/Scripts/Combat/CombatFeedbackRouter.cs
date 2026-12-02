using TheLastSasak.Combat;
using TheLastSasak.Data;
using TheLastSasak.Presentation;
using UnityEngine;

public static class CombatFeedbackRouter
{
    private const float DefaultHitHitstop = HitstopScheduler.LightHitstopDuration;
    private const float DefaultParryHitstop = 0.07f;
    private const float DefaultParryShake = 1.2f;
    private const float KillHitstopMultiplier = 1.35f;
    private const float KillShakeMultiplier = 1.25f;

    public static void EmitParryFeedback(GameObject defender, GameObject instigator)
    {
        float shake = DefaultParryShake;
        float hitstop = DefaultParryHitstop;

        AttackDefinitionSO attackDef = ResolveAttackDefinition(instigator);
        if (attackDef != null)
        {
            if (attackDef.CameraShakeIntensity > 0f)
                shake = Mathf.Max(DefaultParryShake, attackDef.CameraShakeIntensity * 1.35f);
            if (attackDef.HitstopDuration > 0f)
                hitstop = Mathf.Max(DefaultParryHitstop, attackDef.HitstopDuration * 1.5f);
        }

        // Trauma / shake through camera authority only.
        CameraEventManager.TriggerCameraShake(shake);
        ApplyHitstop(hitstop, 0.02f, defender, instigator);

        Vector3 sparkPoint = defender != null ? defender.transform.position + Vector3.up * 1.1f : Vector3.up;
        if (VFXController.Instance != null)
            VFXController.Instance.NotifyParry(defender);
        else
            CombatImpactVfx.PlayParryAt(sparkPoint);

        AudioDirector.Instance?.NotifyPerfectParry(sparkPoint);
    }

    public static void EmitHitFeedback(DamageInfo info, DamageResult result, GameObject targetObject)
    {
        if (result.Outcome != DamageOutcome.Applied
            && result.Outcome != DamageOutcome.Killed
            && result.Outcome != DamageOutcome.PhaseGated)
            return;

        // Fully Shield-absorbed hits still produce impact feedback (§11.7).

        bool isKill = result.Outcome == DamageOutcome.Killed;
        AttackDefinitionSO attackDef = ResolveAttackDefinition(info.Instigator);

        float hitstop = attackDef != null && attackDef.HitstopDuration > 0f
            ? attackDef.HitstopDuration
            : DefaultHitHitstop;
        float shake = attackDef != null ? attackDef.CameraShakeIntensity : 0f;

        if (shake <= 0f && targetObject != null && targetObject.CompareTag("Player"))
        {
            shake = 0.45f;
        }

        if (isKill)
        {
            hitstop = Mathf.Max(hitstop * KillHitstopMultiplier, HitstopScheduler.FinisherHitstopDuration);
            shake *= KillShakeMultiplier;
        }

        // Prefer CFG-VS_Hitstop timings when VFXController has the SO assigned.
        if (VFXController.Instance != null)
        {
            if (isKill || (attackDef != null && attackDef.HitstopDuration <= 0f && info.IsCritical))
                hitstop = Mathf.Max(hitstop, VFXController.Instance.ResolveFinisherHitstopSeconds());
            else if (attackDef == null || attackDef.HitstopDuration <= 0f)
                hitstop = VFXController.Instance.ResolveLightHitstopSeconds();
        }

        if (shake > 0f)
        {
            CameraEventManager.TriggerCameraShake(shake);
        }

        if (hitstop > 0f)
        {
            ApplyHitstop(hitstop, 0.04f, targetObject, info.Instigator);
        }

        Vector3 impactPoint = targetObject != null
            ? targetObject.transform.position + Vector3.up * 1.0f
            : Vector3.zero;

        if (VFXController.Instance != null)
        {
            VFXController.Instance.NotifyCombatHit(in info, in result, targetObject);
        }
        else if (targetObject != null)
        {
            HitFlashKind flash = VFXController.ResolveHitFlashKind(in info, in result, targetObject);
            EnemyVisualFeedback visual = targetObject.GetComponentInParent<EnemyVisualFeedback>();
            if (visual != null)
                visual.PlayHitFlash(flash);

            CombatImpactVfx.PlayAt(impactPoint);
        }

        // §35.2 Material Impact concurrency — AudioDirector steals quietest when >4 / 0.05s.
        if (AudioDirector.Instance != null && targetObject != null)
        {
            AttackCategory category = ResolveAttackCategory(info.Instigator);
            if (category == AttackCategory.Heavy ||
                category == AttackCategory.CinematicCounter ||
                category == AttackCategory.ParryCounter ||
                category == AttackCategory.DodgeCounter ||
                info.IsCritical ||
                isKill)
            {
                AudioDirector.Instance.NotifyHeavyFinisher(impactPoint);
            }
            else
            {
                AudioDirector.Instance.PlayMaterialImpact(null, impactPoint, 0.85f);
                AudioDirector.Instance.PlayWhoosh(null, impactPoint, 0.55f);
            }
        }
    }

    private static void ApplyHitstop(float duration, float animatorSpeed, params GameObject[] actors)
    {
        HitstopScheduler scheduler = HitstopScheduler.Instance;
        if (scheduler != null)
        {
            scheduler.PlayOnActors(duration, animatorSpeed, actors);
            return;
        }

        // Adapter fallback while scene wiring catches up — still no global Time.timeScale.
        TimeEffectController.PlayRequest(new HitstopRequest(duration, animatorSpeed, priority: 0));
    }

    private static AttackDefinitionSO ResolveAttackDefinition(GameObject instigator)
    {
        if (instigator == null)
            return null;

        PlayerCombatController combat = instigator.GetComponentInParent<PlayerCombatController>();
        if (combat != null && combat.CurrentActiveDefinition != null)
            return combat.CurrentActiveDefinition;

#pragma warning disable CS0618
        AttackController playerAttack = instigator.GetComponentInParent<AttackController>();
#pragma warning restore CS0618
        if (playerAttack != null && playerAttack.CurrentActiveDefinition != null)
            return playerAttack.CurrentActiveDefinition;

        return null;
    }

    private static AttackCategory ResolveAttackCategory(GameObject instigator)
    {
        if (instigator == null)
            return AttackCategory.Light;

        PlayerCombatController combat = instigator.GetComponentInParent<PlayerCombatController>();
        if (combat != null && combat.CurrentCombo != null)
            return combat.CurrentCombo.AttackCategory;

        return AttackCategory.Light;
    }
}

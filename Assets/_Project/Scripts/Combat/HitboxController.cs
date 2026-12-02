using System.Collections.Generic;
using TheLastSasak.Combat;
using UnityEngine;

/// <summary>
/// Attack overlap + pool-safe already-hit tracking via <see cref="AttackHitRegistry"/> /
/// <see cref="EntityRuntimeToken"/> (Re-make §7.1–7.2 / T-58).
/// Does not write HP — callers must apply damage exclusively through <see cref="DamageResolver"/>.
/// </summary>
public class HitboxController : MonoBehaviour
{
    readonly Collider[] hits = new Collider[24];

    AttackInstanceId _currentAttack = AttackInstanceId.Invalid;

    /// <summary>
    /// Fallback already-hit set for scene-placed (non-pooled) targets that lack a runtime token.
    /// Pooled actors always go through <see cref="AttackHitRegistry"/> (§7.2 / §45.7).
    /// </summary>
    readonly HashSet<int> _nonPooledHitIds = new HashSet<int>();

    public AttackInstanceId CurrentAttackInstanceId => _currentAttack;

    public Collider[] Buffer => hits;

    /// <summary>Starts a new attack execution and clears prior hit history for this hitbox.</summary>
    public void BeginAttack(AttackInstanceId attackId)
    {
        if (_currentAttack.IsValid && _currentAttack != attackId)
            AttackHitRegistry.Shared.ClearAttack(_currentAttack);

        _currentAttack = attackId;
        _nonPooledHitIds.Clear();

        if (!attackId.IsValid)
            return;

        // Ensure the attack slot exists so EndAttack / ClearAttack are idempotent even with zero hits.
        AttackHitRegistry.Shared.GetHitCount(attackId);
    }

    /// <summary>
    /// Legacy int bridge (PoolManager reset uses -1 / 0 to end). Prefer
    /// <see cref="BeginAttack(AttackInstanceId)"/> for gameplay.
    /// </summary>
    public void BeginAttack(int attackId)
    {
        if (attackId <= 0)
        {
            EndAttack();
            return;
        }

        BeginAttack(AttackInstanceId.FromRaw((uint)attackId));
    }

    /// <summary>Clears the current attack's registry entry and local fallback set (§7.1 / §42.3).</summary>
    public void EndAttack()
    {
        if (_currentAttack.IsValid)
            AttackHitRegistry.Shared.ClearAttack(_currentAttack);

        _currentAttack = AttackInstanceId.Invalid;
        _nonPooledHitIds.Clear();
    }

    /// <summary>
    /// §19.1 / §45.7 interrupt cleanup — disable Active Hitbox ownership and wipe hit registry
    /// so recycled / interrupted swings cannot deal duplicate damage.
    /// </summary>
    public void ForceInterruptCleanup()
    {
        EndAttack();
    }

    /// <summary>True while an AttackInstanceId is armed on this hitbox.</summary>
    public bool IsAttackActive => _currentAttack.IsValid;

    /// <summary>§45.7 pool / despawn — alias that guarantees no stale registry entry remains.</summary>
    public void NotifyReturnedToPool()
    {
        ForceInterruptCleanup();
    }

    public int Overlap(Vector3 origin, float radius, LayerMask mask, Collider[] buffer)
    {
        if (buffer == null || buffer.Length == 0)
            return 0;

        return Physics.OverlapSphereNonAlloc(origin, radius, buffer, mask, QueryTriggerInteraction.Collide);
    }

    /// <summary>
    /// Returns true once per <see cref="AttackInstanceId"/> per distinct target identity.
    /// Pooled targets use <see cref="EntityRuntimeToken"/>; non-pooled fall back to Health/collider InstanceID.
    /// </summary>
    public bool TryHit(Collider col, AttackInstanceId attackId)
    {
        if (col == null || !attackId.IsValid)
            return false;

        if (attackId != _currentAttack)
        {
            if (_currentAttack.IsValid)
                AttackHitRegistry.Shared.ClearAttack(_currentAttack);
            _currentAttack = attackId;
            _nonPooledHitIds.Clear();
        }

        EntityRuntimeToken token = AttackHitRegistry.ResolveTargetToken(col);
        if (token.IsValid)
            return AttackHitRegistry.Shared.TryRegisterHit(attackId, token);

        int fallbackId = ResolveNonPooledHitId(col);
        return _nonPooledHitIds.Add(fallbackId);
    }

    /// <summary>Legacy int bridge — converts to <see cref="AttackInstanceId"/>.</summary>
    public bool TryHit(Collider col, int attackId)
    {
        if (attackId <= 0)
            return false;

        return TryHit(col, AttackInstanceId.FromRaw((uint)attackId));
    }

    /// <summary>Register hit identity then forward damage to the central resolver (§11.1 / §46.3).</summary>
    public bool TryApplyDamage(Collider col, AttackInstanceId attackId, DamageInfo info, out DamageResult result)
    {
        result = DamageResult.Ignored;
        if (!TryHit(col, attackId))
            return false;

        info.AttackId = attackId.IsValid ? (int)attackId.Value : info.AttackId;
        result = ResolveThroughAuthority(col, info);
        return result.Outcome == DamageOutcome.Applied
               || result.Outcome == DamageOutcome.Killed
               || result.Outcome == DamageOutcome.PhaseGated
               || result.Outcome == DamageOutcome.Parried;
    }

    /// <summary>Legacy int bridge for <see cref="TryApplyDamage(Collider, AttackInstanceId, DamageInfo, out DamageResult)"/>.</summary>
    public bool TryApplyDamage(Collider col, int attackId, DamageInfo info, out DamageResult result)
    {
        if (attackId <= 0)
        {
            result = DamageResult.Ignored;
            return false;
        }

        return TryApplyDamage(col, AttackInstanceId.FromRaw((uint)attackId), info, out result);
    }

    static DamageResult ResolveThroughAuthority(Collider col, DamageInfo info)
    {
        if (DamageResolver.Instance != null)
            return DamageResolver.Instance.Resolve(col, info);

        if (CombatSystem.Instance != null)
            return CombatSystem.Instance.ApplyDamage(col, info);

        Debug.LogError("[HitboxController] No DamageResolver — hit blocked (§11.1 / §46.3).");
        return DamageResult.Ignored;
    }

    static int ResolveNonPooledHitId(Collider col)
    {
        Health targetHealth = col.GetComponentInParent<Health>();
        if (targetHealth != null)
            return targetHealth.GetInstanceID();

        if (col.attachedRigidbody != null)
            return col.attachedRigidbody.GetInstanceID();

        return col.gameObject.GetInstanceID();
    }
}

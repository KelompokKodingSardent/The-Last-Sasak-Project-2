using TheLastSasak.Enemy.Combat;
using UnityEngine;

/// <summary>
/// Legacy stagger build-up adapter. Elite/Boss Poise authority is <see cref="EnemyHealthPoise"/> (T-35);
/// <see cref="Add"/> depletes Poise when that authority is present.
/// </summary>
public class StaggerComponent : MonoBehaviour
{
    public float MaxStagger = 100f;
    public float Current;

    [Header("Phase 3 — Stagger Resistance & Bulwark Guard")]
    [Range(0f, 0.85f)] public float StaggerResistance = 0f;
    [Range(0.05f, 1f)] public float GuardStaggerMultiplier = 0.25f;
    public bool IsGuardActive { get; set; }

    public System.Action OnStaggered;

    EnemyHealthPoise _poiseAuthority;
    bool _mirroringFromPoise;

    void Awake()
    {
        _poiseAuthority = GetComponent<EnemyHealthPoise>();
    }

    public void BindEnemyPoiseAuthority(EnemyHealthPoise authority)
    {
        _poiseAuthority = authority;
    }

    public void UnbindEnemyPoiseAuthority(EnemyHealthPoise authority)
    {
        if (_poiseAuthority == authority)
            _poiseAuthority = null;
    }

    /// <summary>
    /// Mirrors remake Poise (remaining) into legacy build-up Current for UI that still reads StaggerComponent.
    /// </summary>
    public void MirrorFromEnemyPoise(EnemyHealthPoise authority)
    {
        if (authority == null)
            return;

        _mirroringFromPoise = true;
        try
        {
            MaxStagger = Mathf.Max(0f, authority.MaxPoise);
            // Legacy filled toward break; remake depletes remaining Poise.
            Current = MaxStagger > 0f
                ? Mathf.Clamp(MaxStagger - authority.CurrentPoise, 0f, MaxStagger)
                : 0f;
        }
        finally
        {
            _mirroringFromPoise = false;
        }
    }

    public void Add(float amount)
    {
        Add(amount, false);
    }

    public void Add(float amount, bool bypassResistance)
    {
        if (_poiseAuthority != null)
        {
            float finalAmount = amount;
            if (!bypassResistance)
            {
                finalAmount *= (1f - Mathf.Clamp01(StaggerResistance));
                if (IsGuardActive)
                    finalAmount *= Mathf.Clamp(GuardStaggerMultiplier, 0.05f, 1f);
            }

            float applied = _poiseAuthority.ApplyPoiseDamage(finalAmount);
            if (applied > 0f && _poiseAuthority.IsStunned)
            {
                IsGuardActive = false;
                OnStaggered?.Invoke();
            }

            return;
        }

        if (_mirroringFromPoise)
            return;

        if (Current >= MaxStagger || amount <= 0f)
            return;

        float legacyAmount = amount;
        if (!bypassResistance)
        {
            legacyAmount *= (1f - Mathf.Clamp01(StaggerResistance));
            if (IsGuardActive)
                legacyAmount *= Mathf.Clamp(GuardStaggerMultiplier, 0.05f, 1f);
        }

        Current += legacyAmount;
        if (Current >= MaxStagger)
        {
            Current = MaxStagger;
            IsGuardActive = false;
            OnStaggered?.Invoke();
            EnemyBrain brain = GetComponent<EnemyBrain>();
            brain?.ResetBrain();
        }
    }

    public void ResetStagger()
    {
        if (_poiseAuthority != null)
        {
            _poiseAuthority.ResetCombatState(fillHealth: false);
            return;
        }

        Current = 0f;
    }

    /// <summary>True when remake Poise is in Stun, or legacy meter is fully built.</summary>
    public bool IsStaggerBroken =>
        _poiseAuthority != null
            ? _poiseAuthority.IsStunned
            : MaxStagger > 0f && Current >= MaxStagger;
}

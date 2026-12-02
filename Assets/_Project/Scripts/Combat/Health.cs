using System;
using TheLastSasak.Enemy.Combat;
using TheLastSasak.Player.Health;
using TheLastSasak.Player.Stats;
using UnityEngine;

/// <summary>
/// Shared HP adapter. Player Root → <see cref="PlayerHealthComponent"/> (T-34).
/// Enemy Root → <see cref="EnemyHealthPoise"/> (T-35). Direct writes remain for non-migrated props only.
/// §2.3: body-contact damage packets (<see cref="DamageInfo.IsBodyContactDamage"/>) are always ignored.
/// </summary>
public class Health : MonoBehaviour, IDamageable, IHealthStatReceiver, IPoolable
{
    /// <summary>§2.3 Zero Body-Contact Damage — OnCollision*/body overlap must never call TakeDamage.</summary>
    public const bool BodyContactDamageForbidden = true;

    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private float currentHealth;

    public float MaxHealth => maxHealth;
    public float CurrentHealth => currentHealth;
    public bool IsDead { get; private set; }
    public PoolLeaseId CurrentLeaseId { get; private set; }

    public event Action<float, float> OnHealthChanged;
    public event Action OnDied;

    private InvulnerabilityHandler _invulnerability;
    private PlayerHealthComponent _playerHealthAuthority;
    private EnemyHealthPoise _enemyHealthAuthority;

    private void Awake()
    {
        _invulnerability = GetComponent<InvulnerabilityHandler>();
        _playerHealthAuthority = GetComponent<PlayerHealthComponent>();
        _enemyHealthAuthority = GetComponent<EnemyHealthPoise>();
        if (currentHealth <= 0f)
            currentHealth = maxHealth;
    }

    public void BindPlayerHealthAuthority(PlayerHealthComponent authority)
    {
        _playerHealthAuthority = authority;
    }

    public void UnbindPlayerHealthAuthority(PlayerHealthComponent authority)
    {
        if (_playerHealthAuthority == authority)
            _playerHealthAuthority = null;
    }

    public void BindEnemyHealthAuthority(EnemyHealthPoise authority)
    {
        _enemyHealthAuthority = authority;
    }

    public void UnbindEnemyHealthAuthority(EnemyHealthPoise authority)
    {
        if (_enemyHealthAuthority == authority)
            _enemyHealthAuthority = null;
    }

    public void MirrorFromPlayerHealth(PlayerHealthComponent authority, bool mirrorCurrent)
    {
        if (authority == null)
            return;

        bool wasDead = IsDead;
        maxHealth = authority.MaxHealth;
        if (mirrorCurrent)
            currentHealth = authority.CurrentHealth;
        IsDead = authority.IsDead;
        OnHealthChanged?.Invoke(currentHealth, maxHealth);

        if (IsDead && !wasDead)
            OnDied?.Invoke();
    }

    public void MirrorFromEnemyHealth(EnemyHealthPoise authority, bool mirrorCurrent)
    {
        if (authority == null)
            return;

        bool wasDead = IsDead;
        maxHealth = authority.MaxHealth;
        if (mirrorCurrent)
            currentHealth = authority.CurrentHealth;
        IsDead = authority.IsDead;
        OnHealthChanged?.Invoke(currentHealth, maxHealth);

        if (IsDead && !wasDead)
            OnDied?.Invoke();
    }

    public void Configure(float max)
    {
        if (_playerHealthAuthority != null)
        {
            _playerHealthAuthority.Configure(max);
            return;
        }

        if (_enemyHealthAuthority != null)
        {
            _enemyHealthAuthority.Configure(max);
            return;
        }

        maxHealth = Mathf.Max(1f, max);
        ResetHealth();
    }

    public void SyncInitialMaxHealth(float initialMax, bool fillCurrentToMax)
    {
        if (_playerHealthAuthority != null)
        {
            _playerHealthAuthority.SyncInitialMaxHealth(initialMax, fillCurrentToMax);
            return;
        }

        if (_enemyHealthAuthority != null)
        {
            _enemyHealthAuthority.SyncInitialMaxHealth(initialMax, fillCurrentToMax);
            return;
        }

        maxHealth = Mathf.Max(1f, initialMax);
        if (!IsDead)
        {
            currentHealth = fillCurrentToMax
                ? maxHealth
                : Mathf.Clamp(currentHealth, 1f, maxHealth);
        }

        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    public void ApplyMaxHealthChange(float previousMaxHealth, float newMaxHealth, MaxHealthRecalculationPolicy policy)
    {
        if (_playerHealthAuthority != null)
        {
            _playerHealthAuthority.ApplyMaxHealthChange(previousMaxHealth, newMaxHealth, policy);
            return;
        }

        if (_enemyHealthAuthority != null)
        {
            _enemyHealthAuthority.ApplyMaxHealthChange(previousMaxHealth, newMaxHealth, policy);
            return;
        }

        float clampedMax = Mathf.Max(1f, newMaxHealth);
        float effectivePrevMax = previousMaxHealth > 0f ? previousMaxHealth : maxHealth;
        maxHealth = clampedMax;

        if (!IsDead)
        {
            float resolved = HealthPolicyUtility.ResolveNewCurrentHealth(
                currentHealth,
                effectivePrevMax,
                maxHealth,
                policy);
            currentHealth = Mathf.Clamp(resolved, 1f, maxHealth);
        }

        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    public void SetMaxHealth(float newMax, bool healDifference = false)
    {
        if (_playerHealthAuthority != null)
        {
            _playerHealthAuthority.SetMaxHealth(newMax, healDifference);
            return;
        }

        if (_enemyHealthAuthority != null)
        {
            float clamped = Mathf.Max(1f, newMax);
            float prev = _enemyHealthAuthority.MaxHealth;
            _enemyHealthAuthority.ApplyMaxHealthChange(
                prev,
                clamped,
                healDifference
                    ? MaxHealthRecalculationPolicy.PreservePercentage
                    : MaxHealthRecalculationPolicy.KeepCurrentAndClamp);
            return;
        }

        float clampedMax = Mathf.Max(1f, newMax);
        float diff = clampedMax - maxHealth;
        maxHealth = clampedMax;

        if (!IsDead)
        {
            if (healDifference && diff > 0f)
                currentHealth = Mathf.Min(maxHealth, currentHealth + diff);
            else
                currentHealth = Mathf.Clamp(currentHealth, 1f, maxHealth);
        }

        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    public void ResetHealth()
    {
        if (_playerHealthAuthority != null)
        {
            _playerHealthAuthority.ResetHealth();
            return;
        }

        if (_enemyHealthAuthority != null)
        {
            _enemyHealthAuthority.ResetCombatState(fillHealth: true);
            return;
        }

        IsDead = false;
        currentHealth = maxHealth;
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    public void OnRentFromPool(PoolLeaseId leaseId)
    {
        CurrentLeaseId = leaseId;
        if (_enemyHealthAuthority != null)
        {
            _enemyHealthAuthority.OnRentFromPool(leaseId);
            return;
        }

        ResetHealth();
    }

    public void OnReturnToPool()
    {
        CurrentLeaseId = default;
        _enemyHealthAuthority?.OnReturnToPool();
    }

    public DamageResult TakeDamage(DamageInfo damageInfo)
    {
        // §2.3 — body colliders never deal damage (Active Hitbox / projectile / env hazard only).
        if (BodyContactDamageForbidden && damageInfo.IsBodyContactDamage)
            return DamageResult.Ignored;

        PlayerHealthComponent playerHealth = _playerHealthAuthority != null
            ? _playerHealthAuthority
            : GetComponent<PlayerHealthComponent>();

        if (playerHealth != null)
        {
            _playerHealthAuthority = playerHealth;
            return playerHealth.TakeDamage(damageInfo);
        }

        EnemyHealthPoise enemyHealth = _enemyHealthAuthority != null
            ? _enemyHealthAuthority
            : GetComponent<EnemyHealthPoise>();

        if (enemyHealth != null)
        {
            _enemyHealthAuthority = enemyHealth;
            return enemyHealth.TakeDamage(damageInfo);
        }

        if (DamageResolver.ResolvingDepth <= 0 && !DamageResolver.AllowDirectTakeDamage)
        {
            if (DamageResolver.Instance != null)
                return DamageResolver.Instance.Resolve(this, damageInfo);

            if (CombatSystem.Instance != null)
                return CombatSystem.Instance.ApplyDamage(this, damageInfo);

            Debug.LogError($"[Health] TakeDamage blocked on '{name}' — no DamageResolver (§11.1).", this);
            return DamageResult.Ignored;
        }

        if (IsDead)
            return DamageResult.Ignored;

        if (_invulnerability != null && _invulnerability.IsInvulnerable)
            return DamageResult.Blocked;

        currentHealth = Mathf.Max(0f, currentHealth - damageInfo.Amount);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);

        if (currentHealth <= 0f)
        {
            IsDead = true;
            GameEvents.RaiseEntityDied(this);
            OnDied?.Invoke();
            return DamageResult.Killed(damageInfo.Amount);
        }

        return DamageResult.Applied(damageInfo.Amount, currentHealth);
    }

    public void Heal(float amount)
    {
        if (_playerHealthAuthority != null)
        {
            _playerHealthAuthority.Heal(amount);
            return;
        }

        if (_enemyHealthAuthority != null)
        {
            _enemyHealthAuthority.Heal(amount);
            return;
        }

        if (IsDead || amount <= 0f)
            return;

        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }
}

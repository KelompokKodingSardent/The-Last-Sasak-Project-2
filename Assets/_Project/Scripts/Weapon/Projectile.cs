using System.Collections.Generic;
using TheLastSasak.Combat;
using TheLastSasak.World.Budgets;
using UnityEngine;

/// <summary>
/// Pooled projectile with <see cref="AttackInstanceId"/> hit dedup via
/// <see cref="AttackHitRegistry"/> (Re-make §7.1–7.2 / T-58).
/// Damage always routes through <see cref="DamageResolver"/>.
/// </summary>
public class Projectile : MonoBehaviour, IParryable, IPoolable
{
    public float Speed = 10f;
    public float Damage = 8f;
    public float Life = 4f;
    public float DeflectSpeedMultiplier = 1.45f;
    public float DeflectDamageMultiplier = 1.5f;
    public GameObject Owner;
    public bool FromPlayer;

    [Header("Hit Registry (T-58)")]
    [SerializeField] [Min(1)] int maxDistinctTargets = 1;
    [SerializeField] bool destroyOnHitCap = true;

    [Header("Wind Wave (§13.2 / T-59)")]
    [SerializeField] float windWaveSpeed = 14f;
    [SerializeField] float windWavePoiseDamage = 12f;

    public PoolLeaseId CurrentLeaseId { get; private set; }
    public AttackInstanceId AttackInstanceId { get; private set; }
    public bool IsWindWave { get; private set; }

    /// <summary>How many distinct targets this projectile may damage before despawn (pierce / wind wave).</summary>
    public int MaxDistinctTargets
    {
        get => maxDistinctTargets;
        set => maxDistinctTargets = Mathf.Max(1, value);
    }

    public bool DestroyOnHitCap
    {
        get => destroyOnHitCap;
        set => destroyOnHitCap = value;
    }

    private Vector3 _direction;
    private float _currentSpeed;
    private float _age;
    private bool _spent;
    private Collider _col;
    private TrailRenderer _trail;
    private readonly HashSet<int> _nonPooledHitIds = new HashSet<int>();
    private int _registeredHitCount;
    private float _baselineLife;
    private float _baselineSpeed;

    private void Awake()
    {
        _col = GetComponent<Collider>();
        if (_col != null)
            _col.isTrigger = true;
        _trail = GetComponentInChildren<TrailRenderer>(true);
        _baselineLife = Life > 0f ? Life : ProjectileSpawnBudget.RemakeBaselineLifetimeSeconds;
        _baselineSpeed = Speed > 0f ? Speed : 10f;
    }

    public void OnRentFromPool(PoolLeaseId leaseId)
    {
        CurrentLeaseId = leaseId;
        ResetLifetimeState(clearAttackRegistry: false);
        ClearTrailVisual();
    }

    public void OnReturnToPool()
    {
        ProjectileSpawnBudget.ReleaseStatic(gameObject);
        ClearAttackRegistryEntry();
        CurrentLeaseId = default;
        Owner = null;
        FromPlayer = false;
        IsWindWave = false;
        ResetLifetimeState(clearAttackRegistry: false);
        ClearTrailVisual();
    }

    public void Launch(Vector3 dir, GameObject owner, bool fromPlayer, float damage)
    {
        Launch(dir, owner, fromPlayer, damage, AttackInstanceId.Next(), maxDistinctTargets, destroyOnHitCap);
    }

    /// <summary>
    /// Launch with an explicit attack identity (shared swing / finisher projectile).
    /// </summary>
    public void Launch(
        Vector3 dir,
        GameObject owner,
        bool fromPlayer,
        float damage,
        AttackInstanceId attackId,
        int distinctTargetCap = 1,
        bool despawnWhenCapReached = true)
    {
        LaunchInternal(
            dir,
            owner,
            fromPlayer,
            damage,
            attackId,
            distinctTargetCap,
            despawnWhenCapReached,
            asWindWave: false,
            rangeMeters: 0f);
    }

    /// <summary>
    /// Keris fifth-hit straight wind wave (§13.2) — pierces up to distinctTargetCap over <paramref name="rangeMeters"/>.
    /// </summary>
    public void LaunchWindWave(
        Vector3 dir,
        GameObject owner,
        float damage,
        float rangeMeters,
        AttackInstanceId attackId,
        int distinctTargetCap = 16,
        float poiseDamage = -1f)
    {
        float range = Mathf.Max(0.5f, rangeMeters);
        if (poiseDamage >= 0f)
            windWavePoiseDamage = poiseDamage;

        LaunchInternal(
            dir,
            owner,
            fromPlayer: true,
            damage,
            attackId,
            distinctTargetCap,
            despawnWhenCapReached: false,
            asWindWave: true,
            rangeMeters: range);
    }

    private void LaunchInternal(
        Vector3 dir,
        GameObject owner,
        bool fromPlayer,
        float damage,
        AttackInstanceId attackId,
        int distinctTargetCap,
        bool despawnWhenCapReached,
        bool asWindWave,
        float rangeMeters)
    {
        if (!ProjectileSpawnBudget.TryAuthorizeStatic(fromPlayer, out string reject))
        {
            if (!string.IsNullOrEmpty(reject))
                Debug.LogWarning($"[Projectile] {reject}", this);
            Despawn();
            return;
        }

        ClearAttackRegistryEntry();

        IsWindWave = asWindWave;
        AttackInstanceId = attackId.IsValid ? attackId : AttackInstanceId.Next();
        MaxDistinctTargets = distinctTargetCap;
        DestroyOnHitCap = despawnWhenCapReached;
        _registeredHitCount = 0;
        _nonPooledHitIds.Clear();

        _direction = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.forward;
        Owner = owner;
        FromPlayer = fromPlayer;
        Damage = damage;
        if (asWindWave)
        {
            _currentSpeed = Mathf.Max(1f, windWaveSpeed);
            Life = rangeMeters > 0f
                ? rangeMeters / _currentSpeed
                : (_baselineLife > 0f ? _baselineLife : ProjectileSpawnBudget.RemakeBaselineLifetimeSeconds);
        }
        else
        {
            _currentSpeed = _baselineSpeed > 0f ? _baselineSpeed : Speed;
            Life = _baselineLife > 0f ? _baselineLife : ProjectileSpawnBudget.RemakeBaselineLifetimeSeconds;
        }

        _age = 0f;
        _spent = false;

        if (!ProjectileSpawnBudget.TryRegisterStatic(gameObject, fromPlayer))
        {
            Despawn();
            return;
        }

        ClearTrailVisual();

        if (!gameObject.activeSelf)
            gameObject.SetActive(true);
    }

    private void Update()
    {
        if (_spent)
            return;

        transform.position += _direction * _currentSpeed * Time.deltaTime;
        if (_direction.sqrMagnitude > 0.01f)
            transform.forward = _direction;

        _age += Time.deltaTime;
        if (_age >= Life)
            Despawn();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_spent || other == null)
            return;

        if (Owner != null && (other.gameObject == Owner || other.transform.IsChildOf(Owner.transform)))
            return;

        int envLayer = GameplayLayers.Environment;
        if (envLayer >= 0 && other.gameObject.layer == envLayer && !other.isTrigger)
        {
            Despawn();
            return;
        }

        if (!FromPlayer)
        {
            Health health = other.GetComponentInParent<Health>();
            if (health != null && health.CompareTag("Player"))
            {
                if (!TryRegisterProjectileHit(other))
                    return;

                DamageInfo info = DamageInfo.Create(Damage, gameObject);
                info.CanBeParried = true;
                info.HasThreatClass = true;
                info.ThreatClass = TheLastSasak.Data.AttackThreatClass.ReflectableProjectile;
                info.AttackId = AttackInstanceId.IsValid ? (int)AttackInstanceId.Value : 0;

                DamageResult result = ResolveDamage(health, info);
                if (result.Outcome == DamageOutcome.Parried)
                    return;

                if (DestroyOnHitCap && _registeredHitCount >= MaxDistinctTargets)
                    Despawn();
            }
            return;
        }

        Health enemyHealth = other.GetComponentInParent<Health>();
        if (other.CompareTag("Enemy") || (enemyHealth != null && !enemyHealth.CompareTag("Player")))
        {
            if (!TryRegisterProjectileHit(other))
                return;

            float poise = IsWindWave ? windWavePoiseDamage : 15f;
            DamageInfo info = DamageInfo.Create(Damage, Owner != null ? Owner : gameObject, false);
            info.Stagger = poise;
            info.PoiseDamage = poise;
            info.AttackId = AttackInstanceId.IsValid ? (int)AttackInstanceId.Value : 0;
            ResolveDamage(other, info);

            if (DestroyOnHitCap && _registeredHitCount >= MaxDistinctTargets)
                Despawn();
        }
    }

    public void OnParried(Transform parrySource, ParryInteractionKind kind)
    {
        if (_spent)
            return;

        // Normal Guard: destroy projectile, no reflect (§8.3).
        if (kind == ParryInteractionKind.NormalGuard)
        {
            ForceDespawn();
            return;
        }

        // Perfect Parry: reflect for 150% original damage (§8.3). Allocate a fresh attack id
        // so reflected hits do not inherit the inbound already-hit set.
        ClearAttackRegistryEntry();
        AttackInstanceId = AttackInstanceId.Next();
        _registeredHitCount = 0;
        _nonPooledHitIds.Clear();

        GameObject originalShooter = Owner;
        FromPlayer = true;
        Owner = parrySource != null ? parrySource.gameObject : Owner;
        ProjectileSpawnBudget.TransferOwnershipStatic(gameObject, nowFromPlayer: true);
        Damage *= DeflectDamageMultiplier;
        _currentSpeed = Speed * DeflectSpeedMultiplier;
        _spent = false;
        _age = 0f;

        if (parrySource != null)
        {
            PlayerFacingController facing = parrySource.GetComponent<PlayerFacingController>();
            if (facing != null)
            {
                _direction = facing.GetAimDirection();
            }
            else if (originalShooter != null)
            {
                Vector3 toShooter = originalShooter.transform.position - transform.position;
                toShooter.y = 0f;
                _direction = toShooter.sqrMagnitude > 0.01f ? toShooter.normalized : -_direction;
            }
            else
            {
                _direction = -_direction;
            }
        }
        else
        {
            _direction = -_direction;
        }
    }

    /// <summary>Public despawn for Normal Guard destroy path (T-54).</summary>
    public void ForceDespawn() => Despawn();

    private bool TryRegisterProjectileHit(Collider other)
    {
        if (!AttackInstanceId.IsValid)
            AttackInstanceId = AttackInstanceId.Next();

        EntityRuntimeToken token = AttackHitRegistry.ResolveTargetToken(other);
        if (token.IsValid)
        {
            if (!AttackHitRegistry.Shared.TryRegisterHit(AttackInstanceId, token))
                return false;

            _registeredHitCount++;
            return true;
        }

        int fallbackId = ResolveNonPooledHitId(other);
        if (!_nonPooledHitIds.Add(fallbackId))
            return false;

        _registeredHitCount++;
        return true;
    }

    private static int ResolveNonPooledHitId(Collider col)
    {
        Health health = col.GetComponentInParent<Health>();
        if (health != null)
            return health.GetInstanceID();
        if (col.attachedRigidbody != null)
            return col.attachedRigidbody.GetInstanceID();
        return col.gameObject.GetInstanceID();
    }

    private static DamageResult ResolveDamage(Health health, DamageInfo info)
    {
        if (DamageResolver.Instance != null)
            return DamageResolver.Instance.Resolve(health, info);
        if (CombatSystem.Instance != null)
            return CombatSystem.Instance.ApplyDamage(health, info);
        return DamageResult.Ignored;
    }

    private static DamageResult ResolveDamage(Collider col, DamageInfo info)
    {
        if (DamageResolver.Instance != null)
            return DamageResolver.Instance.Resolve(col, info);
        if (CombatSystem.Instance != null)
            return CombatSystem.Instance.ApplyDamage(col, info);
        return DamageResult.Ignored;
    }

    private void Despawn()
    {
        if (_spent)
            return;

        _spent = true;
        ClearAttackRegistryEntry();
        Owner = null;
        FromPlayer = false;
        ProjectileSpawnBudget.ReleaseStatic(gameObject);
        ClearTrailVisual();

        if (PoolManager.Instance != null)
            PoolManager.Instance.Release(gameObject);
        else
            gameObject.SetActive(false);
    }

    private void ClearAttackRegistryEntry()
    {
        if (AttackInstanceId.IsValid)
            AttackHitRegistry.Shared.ClearAttack(AttackInstanceId);
        AttackInstanceId = AttackInstanceId.Invalid;
    }

    private void ResetLifetimeState(bool clearAttackRegistry)
    {
        if (clearAttackRegistry)
            ClearAttackRegistryEntry();

        _age = 0f;
        _spent = false;
        _registeredHitCount = 0;
        _nonPooledHitIds.Clear();
        _currentSpeed = Speed;
    }

    private void ClearTrailVisual()
    {
        if (_trail == null)
            return;

        _trail.Clear();
        _trail.emitting = false;
    }
}

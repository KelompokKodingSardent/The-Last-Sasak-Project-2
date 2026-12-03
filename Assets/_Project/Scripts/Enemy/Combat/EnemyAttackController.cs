using System;
using System.Collections.Generic;
using TheLastSasak.Combat;
using TheLastSasak.Data;
using UnityEngine;

/// <summary>
/// Enemy attack pipeline executor for Remake §19.0:
/// Telegraph → Windup → ActiveHitbox → Recovery. Decision ownership stays on <see cref="EnemyBrain"/>.
/// Damage writes go through <see cref="DamageResolver"/> only; Attack Tokens via <see cref="TheLastSasak.Enemy.AttackTokenDirector"/>.
/// §19.1 interrupt cleanup disables hitbox, clears pending state, and prevents duplicate damage.
/// Released projectiles remain independent and keep their trajectory.
/// </summary>
public class EnemyAttackController : MonoBehaviour, IParryable
{
    [Header("Referensi Komponen (Assign di Inspector)")]
    [SerializeField] private GroundTelegraphView telegraphView;
    [SerializeField] private TheLastSasak.Combat.TelegraphIndicator telegraphIndicator;
    [SerializeField] private HitboxController hitboxController;
    [SerializeField] private Transform attackOrigin;
    [SerializeField] private LayerMask playerLayerMask;

    private readonly Collider[] _hitBuffer = new Collider[8];
    private readonly HashSet<GameObject> _hitThisSwing = new HashSet<GameObject>();

    private EnemyAttackPatternSO _activePattern;
    private AttackSwingStep _activeStep;
    private ProjectilePool _projectilePool;
    private Transform _currentTarget;
    private Vector3 _lockedZonePosition;
    private bool _isExecutingHitbox;
    private bool _hasPendingAttack;
    private bool _parriedThisSwing;
    private bool _projectilesReleasedThisSwing;
    private AttackInstanceId _currentAttackInstanceId;
    private int _currentAttackId;

    public bool IsHitboxActive => _isExecutingHitbox || _bossPatternHitboxActive;
    public bool HasPendingAttack => _hasPendingAttack || _bossPatternHitboxActive;
    public bool IsTelegraphActive => _hasPendingAttack && !_isExecutingHitbox && _activeStep != null;
    public bool ProjectilesAlreadyReleased => _projectilesReleasedThisSwing;
    public int CurrentAttackId => _currentAttackId;
    public AttackInstanceId CurrentAttackInstanceId => _currentAttackInstanceId;
    public bool IsBossPatternWindowActive => _bossPatternHitboxActive;

    bool _bossPatternHitboxActive;

    public event Action<float> OnAttackParried;

    private void Awake()
    {
        if (attackOrigin == null)
            attackOrigin = transform;
        if (hitboxController == null)
            hitboxController = GetComponent<HitboxController>() ?? GetComponentInChildren<HitboxController>(true);
        if (telegraphIndicator == null)
            telegraphIndicator = GetComponentInChildren<TheLastSasak.Combat.TelegraphIndicator>(true);
    }

    public void SetProjectilePool(ProjectilePool pool)
    {
        _projectilePool = pool;
    }

    public void SetPlayerLayerMask(LayerMask mask)
    {
        playerLayerMask = mask;
    }

    public void BeginTelegraph(EnemyAttackPatternSO pattern, AttackSwingStep step, Transform target = null)
    {
        _activePattern = pattern;
        _activeStep = step;
        _currentTarget = target;
        _isExecutingHitbox = false;
        _hasPendingAttack = pattern != null && step != null;
        _parriedThisSwing = false;
        _projectilesReleasedThisSwing = false;
        _currentAttackInstanceId = default;
        _currentAttackId = 0;
        _hitThisSwing.Clear();

        if (step == null)
            return;

        if (step.telegraphShape == TelegraphShape.TargetedZone)
        {
            if (step.deliveryType == AttackDeliveryType.SupportEmpower)
                _lockedZonePosition = transform.position;
            else
                _lockedZonePosition = target != null ? target.position : transform.position + transform.forward * 4f;

            if (telegraphView != null)
                telegraphView.Show(step, pattern, _lockedZonePosition);
        }
        else
        {
            if (telegraphView != null)
                telegraphView.Show(step, pattern);
        }
    }

    public void UpdateTelegraphProgress(float normalizedProgress)
    {
        if (_activeStep != null &&
            _activeStep.telegraphShape == TelegraphShape.TargetedZone &&
            _activeStep.deliveryType != AttackDeliveryType.SupportEmpower &&
            _activeStep.trackPlayerDuringTelegraph &&
            _currentTarget != null &&
            normalizedProgress < 0.8f)
        {
            _lockedZonePosition = _currentTarget.position;
            if (telegraphView != null)
                telegraphView.UpdateWorldPosition(_lockedZonePosition);
        }

        if (telegraphView != null)
            telegraphView.SetProgress(normalizedProgress);
    }

    /// <summary>§19.0 Windup — preferred Remake name.</summary>
    public void BeginWindup() => BeginStartup();

    public void BeginStartup()
    {
        if (telegraphView != null)
            telegraphView.TriggerStartupFlash();
    }

    /// <summary>§19.0 ActiveHitbox — preferred Remake name.</summary>
    public void BeginActiveHitbox() => BeginExecution();

    public void BeginExecution()
    {
        _hitThisSwing.Clear();
        _parriedThisSwing = false;
        _projectilesReleasedThisSwing = false;
        _currentAttackInstanceId = AttackInstanceId.Next();
        _currentAttackId = _currentAttackInstanceId.IsValid
            ? unchecked((int)_currentAttackInstanceId.Value)
            : (CombatSystem.Instance != null ? CombatSystem.Instance.NextAttackId() : 0);

        if (telegraphView != null)
            telegraphView.Hide();
        if (telegraphIndicator != null)
            telegraphIndicator.CancelImmediate();

        if (_activePattern == null || _activeStep == null) return;

        if (_currentAttackInstanceId.IsValid)
            hitboxController?.BeginAttack(_currentAttackInstanceId);

        switch (_activeStep.deliveryType)
        {
            case AttackDeliveryType.Melee:
                _isExecutingHitbox = true;
                break;

            case AttackDeliveryType.Projectile:
                _isExecutingHitbox = false;
                FireProjectiles();
                break;

            case AttackDeliveryType.TargetedZone:
                _isExecutingHitbox = false;
                ExecuteTargetedZone();
                break;

            case AttackDeliveryType.SupportEmpower:
                _isExecutingHitbox = false;
                ExecuteSupportEmpower();
                break;
        }
    }

    /// <summary>§19.0 end ActiveHitbox → Recovery.</summary>
    public void EndActiveHitbox() => EndExecution();

    public void EndExecution()
    {
        _isExecutingHitbox = false;
        _hitThisSwing.Clear();
        // Keep AttackInstanceId until swing fully completes / interrupt so late FixedUpdate cannot re-arm.
        if (_currentAttackInstanceId.IsValid)
            hitboxController?.EndAttack();
        _currentAttackInstanceId = default;
        _currentAttackId = 0;
        _hasPendingAttack = false;
    }

    /// <summary>
    /// §19.1 interrupt / death cleanup — disable hitbox, clear pending attack, hide telegraph.
    /// Attack Token release remains EnemyBrain → AttackTokenDirector responsibility.
    /// Projectiles already released are intentionally left alone (§19.1).
    /// </summary>
    public void AbortAttack()
    {
        ExecuteInterruptCleanup();
    }

    /// <summary>T-77 — open a boss-pattern damage window (Ground Slam / Claw / Pillar Sweep).</summary>
    public void BeginBossPatternWindow(AttackInstanceId attackInstanceId)
    {
        _bossPatternHitboxActive = true;
        _hasPendingAttack = true;
        _parriedThisSwing = false;
        _hitThisSwing.Clear();
        _currentAttackInstanceId = attackInstanceId;
        _currentAttackId = attackInstanceId.IsValid
            ? unchecked((int)attackInstanceId.Value)
            : (CombatSystem.Instance != null ? CombatSystem.Instance.NextAttackId() : 0);

        if (_currentAttackInstanceId.IsValid)
            hitboxController?.BeginAttack(_currentAttackInstanceId);
    }

    /// <summary>T-77 — close the boss-pattern damage window without releasing projectiles.</summary>
    public void EndBossPatternWindow()
    {
        _bossPatternHitboxActive = false;
        if (_currentAttackInstanceId.IsValid)
            hitboxController?.EndAttack();
        _currentAttackInstanceId = default;
        _currentAttackId = 0;
        _hasPendingAttack = _isExecutingHitbox;
        _hitThisSwing.Clear();
    }

    /// <summary>
    /// T-77 boss pattern damage delivery. Always routes through <see cref="DamageResolver"/>.
    /// Claw 3 sets <see cref="DamageInfo.IsCinematicBossAttack"/> for cinematic Parry / Counter wiring.
    /// </summary>
    public void DeliverBossPatternDamage(
        GameObject target,
        float damage,
        bool canBeParried,
        AttackThreatClass threatClass,
        bool isCinematicBossAttack,
        AttackInstanceId attackInstanceId)
    {
        if (target == null || damage <= 0f)
            return;

        if (TheLastSasak.World.Spawning.SpawnFairnessValidator.IsEnemyInSpawnGrace(this))
            return;

        if (_hitThisSwing.Contains(target))
            return;
        _hitThisSwing.Add(target);

        DamageInfo info = new DamageInfo
        {
            Amount = damage,
            Instigator = gameObject,
            HitPoint = attackOrigin != null ? attackOrigin : transform,
            CanBeParried = canBeParried || isCinematicBossAttack,
            AttackId = attackInstanceId.IsValid
                ? unchecked((int)attackInstanceId.Value)
                : _currentAttackId,
            IsBodyContactDamage = false,
            HasThreatClass = true,
            ThreatClass = isCinematicBossAttack
                ? AttackThreatClass.CinematicBossAttack
                : threatClass,
            IsCinematicBossAttack = isCinematicBossAttack,
            AttackMultiplier = 1f,
            CriticalMultiplier = 1f,
            PoiseAttackMultiplier = 1f,
            WeaponPoiseModifier = 1f,
            MarkPoiseModifier = 1f,
            BossPhaseModifier = 1f
        };

        DamageResult result;
        if (DamageResolver.Instance != null)
            result = DamageResolver.Instance.Resolve(target, info);
        else if (CombatSystem.Instance != null)
            result = CombatSystem.Instance.ApplyDamage(target, info);
        else
            result = DamageResult.Ignored;

        if (result.Outcome == DamageOutcome.Parried)
            NotifyParried();
    }

    /// <summary>§19.1 canonical cleanup entry used by EnemyBrain interrupt contract.</summary>
    public void ExecuteInterruptCleanup()
    {
        _bossPatternHitboxActive = false;
        // 1. Disable Active Hitbox
        _isExecutingHitbox = false;

        // 4. Prevent duplicate damage — wipe swing set + AttackHitRegistry + HitboxController
        if (_currentAttackInstanceId.IsValid)
        {
            AttackHitRegistry.Shared.ClearAttack(_currentAttackInstanceId);
            hitboxController?.ForceInterruptCleanup();
        }
        else
        {
            hitboxController?.ForceInterruptCleanup();
        }

        _hitThisSwing.Clear();

        // 3. Clear pending attack state (+ telegraph)
        ClearPendingAttackState();
    }

    public void ClearPendingAttackState()
    {
        _isExecutingHitbox = false;
        _hasPendingAttack = false;
        _hitThisSwing.Clear();
        _activePattern = null;
        _activeStep = null;
        _currentTarget = null;
        _parriedThisSwing = false;
        // Do not rewind _projectilesReleasedThisSwing — documents that in-flight projectiles continue.
        _currentAttackInstanceId = default;
        _currentAttackId = 0;

        if (telegraphView != null)
            telegraphView.Hide();
        if (telegraphIndicator != null)
            telegraphIndicator.CancelImmediate();
    }

    public void OnParried(Transform parrier, ParryInteractionKind kind)
    {
        // Normal Guard reduces damage only — does not interrupt the attacker (§8.3).
        if (kind != ParryInteractionKind.PerfectParry)
            return;

        NotifyParried();
    }

    public void NotifyParried()
    {
        if (_parriedThisSwing) return;
        _parriedThisSwing = true;

        float staggerBonus = _activePattern != null ? _activePattern.parryStaggerBonus : 35f;
        ExecuteInterruptCleanup();
        OnAttackParried?.Invoke(staggerBonus);
    }

    private void FixedUpdate()
    {
        if (!_isExecutingHitbox || _activePattern == null || _activeStep == null)
            return;

        if (_activeStep.deliveryType == AttackDeliveryType.Melee)
            EvaluateMeleeHitbox();
    }

    private void OnDisable()
    {
        // §45.7 pool / despawn safety — never leave active hitbox or telegraph alive.
        ExecuteInterruptCleanup();
    }

    private void FireProjectiles()
    {
        // §24.2 / §24.3 — Spawn Grace + ranged acquisition must finish before projectiles.
        if (TheLastSasak.World.Spawning.SpawnFairnessValidator.IsEnemyInSpawnGrace(this))
            return;

        if (_projectilePool == null)
            _projectilePool = FindFirstObjectByType<ProjectilePool>();

        if (_projectilePool == null) return;

        Vector3 spawnPos = attackOrigin.position + Vector3.up * 0.9f;
        Vector3 baseDir = transform.forward;

        if (_currentTarget != null)
        {
            Vector3 toTarget = _currentTarget.position - attackOrigin.position;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude > 0.01f)
                baseDir = toTarget.normalized;
        }

        int count = Mathf.Max(1, _activeStep.projectileCount);
        float finalDamage = GetScaledDamage();
        _projectilesReleasedThisSwing = true;

        if (count == 1)
        {
            _projectilePool.Spawn(spawnPos, baseDir, gameObject, false, finalDamage);
            return;
        }

        float totalSpread = _activeStep.projectileSpreadAngle;
        float startAngle = -totalSpread * 0.5f;
        float stepAngle = count > 1 ? totalSpread / (count - 1) : 0f;

        for (int i = 0; i < count; i++)
        {
            float angle = startAngle + stepAngle * i;
            Vector3 shotDir = Quaternion.Euler(0f, angle, 0f) * baseDir;
            _projectilePool.Spawn(spawnPos, shotDir, gameObject, false, finalDamage);
        }
    }

    private void ExecuteTargetedZone()
    {
        float finalDamage = GetScaledDamage();

        if (_activeStep.zonePersistDuration > 0.05f)
        {
            ArenaHazardZone.Create(
                _lockedZonePosition,
                _activeStep.zoneRadius,
                finalDamage,
                _activeStep.zonePersistDuration,
                _activeStep.zoneTickInterval,
                gameObject,
                playerLayerMask,
                _activeStep.customHazardPrefab
            );
            return;
        }

        int count = Physics.OverlapSphereNonAlloc(_lockedZonePosition, _activeStep.zoneRadius, _hitBuffer, playerLayerMask);
        for (int i = 0; i < count; i++)
        {
            Collider col = _hitBuffer[i];
            if (col == null) continue;

            GameObject targetObj = col.attachedRigidbody != null ? col.attachedRigidbody.gameObject : col.gameObject;
            if (!TryClaimSwingHit(col, targetObj))
                continue;

            DeliverDamage(col, finalDamage, false);
        }
    }

    private void ExecuteSupportEmpower()
    {
        if (CombatDirector.Instance == null) return;

        IReadOnlyList<EnemyBrain> enemies = CombatDirector.Instance.ActiveEnemies;
        float radiusSqr = _activeStep.empowerRadius * _activeStep.empowerRadius;

        for (int i = 0; i < enemies.Count; i++)
        {
            EnemyBrain ally = enemies[i];
            if (ally == null || ally.gameObject == gameObject || ally.CurrentState == EnemyBrainState.Dead)
                continue;

            float sqrDist = (ally.transform.position - transform.position).sqrMagnitude;
            if (sqrDist <= radiusSqr)
            {
                ally.ApplyEmpower(
                    _activeStep.empowerDuration,
                    _activeStep.empowerSpeedMultiplier,
                    _activeStep.empowerDamageMultiplier
                );
            }
        }
    }

    private float GetScaledDamage()
    {
        float mult = 1f;
        EnemyBrain brain = GetComponent<EnemyBrain>();
        if (brain != null)
            mult = brain.DamageMultiplier;

        return _activePattern.baseDamage * _activeStep.damageMultiplier * mult;
    }

    private void EvaluateMeleeHitbox()
    {
        if (_activeStep == null || _activePattern == null)
            return;

        Transform originXf = attackOrigin != null ? attackOrigin : transform;
        Vector3 origin = originXf.position;
        Vector3 forward = transform.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.001f)
            forward = Vector3.forward;
        forward.Normalize();

        float range = Mathf.Max(0f, _activeStep.range);
        int count = Physics.OverlapSphereNonAlloc(origin, range, _hitBuffer, playerLayerMask);

        for (int i = 0; i < count; i++)
        {
            Collider col = _hitBuffer[i];
            if (col == null) continue;
            GameObject targetObj = col.attachedRigidbody != null ? col.attachedRigidbody.gameObject : col.gameObject;
            if (targetObj == null) continue;

            if (!IsInsideShape(origin, forward, targetObj.transform.position, _activeStep))
                continue;

            if (!TryClaimSwingHit(col, targetObj))
                continue;

            DeliverDamage(col, GetScaledDamage(), _activePattern.canBeParried);
        }
    }

    /// <summary>
    /// §19.1 / §45.7 — one damage event per AttackInstanceId per target (token registry preferred).
    /// </summary>
    private bool TryClaimSwingHit(Collider col, GameObject targetObj)
    {
        if (!_currentAttackInstanceId.IsValid)
            return _hitThisSwing.Add(targetObj);

        if (hitboxController != null)
            return hitboxController.TryHit(col, _currentAttackInstanceId);

        EntityRuntimeToken token = AttackHitRegistry.ResolveTargetToken(col);
        if (token.IsValid)
            return AttackHitRegistry.Shared.TryRegisterHit(_currentAttackInstanceId, token);

        // Non-pooled fallback when no runtime token is present.
        return _hitThisSwing.Add(targetObj);
    }

    /// <summary>
    /// Perfect Dodge geometry test (§5.3): would the active melee hitbox intersect a hurtbox capsule.
    /// </summary>
    public bool WouldIntersectHurtbox(Vector3 hurtboxCenter, float hurtboxRadius)
    {
        if (!_isExecutingHitbox || _activeStep == null)
            return false;

        Vector3 origin = attackOrigin != null ? attackOrigin.position : transform.position;
        Vector3 forward = transform.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.001f)
            forward = Vector3.forward;
        forward.Normalize();

        float paddedRange = _activeStep.range + Mathf.Max(0f, hurtboxRadius);
        Vector3 sample = hurtboxCenter;
        sample.y = origin.y;

        Vector3 toTarget = sample - origin;
        toTarget.y = 0f;
        float dist = toTarget.magnitude;
        if (dist > paddedRange)
            return false;

        return IsInsideShape(origin, forward, sample, _activeStep, hurtboxRadius);
    }

    private bool IsInsideShape(Vector3 origin, Vector3 forward, Vector3 targetPos, AttackSwingStep step)
    {
        return IsInsideShape(origin, forward, targetPos, step, hurtboxRadiusPad: 0f);
    }

    private bool IsInsideShape(
        Vector3 origin,
        Vector3 forward,
        Vector3 targetPos,
        AttackSwingStep step,
        float hurtboxRadiusPad)
    {
        if (step == null)
            return false;

        Vector3 toTarget = targetPos - origin;
        toTarget.y = 0f;
        float dist = toTarget.magnitude;
        float pad = Mathf.Max(0f, hurtboxRadiusPad);
        float range = Mathf.Max(0f, step.range);

        if (dist > range + pad) return false;

        switch (step.telegraphShape)
        {
            case TelegraphShape.Circle:
            case TelegraphShape.TargetedZone:
                return true;

            case TelegraphShape.Cone:
                if (dist < 0.01f) return true;
                float angle = Vector3.Angle(forward, toTarget.normalized);
                float anglePad = dist > 0.01f
                    ? Mathf.Asin(Mathf.Clamp01(pad / dist)) * Mathf.Rad2Deg
                    : 0f;
                return angle <= step.angle * 0.5f + anglePad;

            case TelegraphShape.Line:
                float forwardDot = Vector3.Dot(forward, toTarget);
                if (forwardDot < -pad || forwardDot > range + pad) return false;
                Vector3 right = Vector3.Cross(Vector3.up, forward);
                float lateralOffset = Mathf.Abs(Vector3.Dot(right, toTarget));
                return lateralOffset <= step.width * 0.5f + pad;

            default:
                return true;
        }
    }

    private void DeliverDamage(Collider targetCol, float finalDamage, bool canBeParried)
    {
        // §24.2 Spawn Grace — cannot deal damage. §2.3 / T-63 — never body-contact damage.
        if (TheLastSasak.World.Spawning.SpawnFairnessValidator.IsEnemyInSpawnGrace(this))
            return;

        TheLastSasak.Data.AttackThreatClass threat = TheLastSasak.Data.AttackThreatClass.StandardParryableMelee;
        bool hasThreat = false;
        if (_activePattern != null)
        {
            threat = _activePattern.RemakeThreatClass;
            hasThreat = true;
            if (_activePattern.ProjectileReflectableByParry)
            {
                threat = TheLastSasak.Data.AttackThreatClass.ReflectableProjectile;
                hasThreat = true;
            }
        }

        DamageInfo info = new DamageInfo
        {
            Amount = finalDamage,
            Instigator = gameObject,
            HitPoint = attackOrigin,
            CanBeParried = canBeParried,
            Stagger = _activeStep != null ? _activeStep.staggerDamage : 0f,
            AttackId = _currentAttackId,
            IsBodyContactDamage = false,
            HasThreatClass = hasThreat,
            ThreatClass = threat
        };

        DamageResult result;
        if (DamageResolver.Instance != null)
            result = DamageResolver.Instance.Resolve(targetCol, info);
        else if (CombatSystem.Instance != null)
            result = CombatSystem.Instance.ApplyDamage(targetCol, info);
        else
            result = DamageResult.Ignored;

        if (result.Outcome == DamageOutcome.Parried)
        {
            NotifyParried();
            return;
        }

        if (result.Outcome == DamageOutcome.Applied || result.Outcome == DamageOutcome.Killed)
        {
            EnemyArchetypeBehaviour archetype = GetComponent<EnemyArchetypeBehaviour>();
            if (archetype != null && targetCol != null)
                archetype.NotifySuccessfulHit(targetCol.gameObject);
        }
    }
}

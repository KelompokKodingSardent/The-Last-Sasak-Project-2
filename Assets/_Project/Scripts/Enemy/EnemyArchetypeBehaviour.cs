using TheLastSasak.Combat;
using TheLastSasak.Data;
using TheLastSasak.Enemy.Combat;
using TheLastSasak.World.Spawning;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Serialization;

/// <summary>
/// Level 1 roster overlays (Re-make §20.1–20.4 / T-75 / T-76):
/// Chaser (Acid Komodo), Charger (Saw-Backed Babirusa), Ranged (Concrete Orangutan),
/// EliteTank (Rust Bear — frontal hold + claw cone + visible Poise).
/// Root holds this script + NavMeshAgent; Visual stays mesh-only (§2.1).
/// §2.3 / T-63: body colliders never deal damage.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(NavMeshAgent))]
public class EnemyArchetypeBehaviour : MonoBehaviour
{
    /// <summary>§2.3 — enemy Root/body colliders must not author OnCollision* damage.</summary>
    public const bool AllowsBodyContactDamage = false;
    public const bool IsBodyContactDamage = false;

    [SerializeField] private EnemyBrain brain;
    [SerializeField] private EnemyDefinitionSO definitionOverride;
    [SerializeField] private TelegraphIndicator telegraph;
    [SerializeField] private Health health;
    [SerializeField] private EnemyHealthPoise healthPoise;
    [SerializeField] private EnemyAttackController attackController;

    [Header("Roster Override")]
    [SerializeField] private bool forceRosterOverride;
    [SerializeField] private EnemyRosterArchetype rosterOverride = EnemyRosterArchetype.Chaser;

    [Header("Charger (§20.2)")]
    [FormerlySerializedAs("chargeSpeed")]
    [SerializeField] private float chargeSpeed = 11f;
    [FormerlySerializedAs("chargeCooldown")]
    [SerializeField] private float chargeCooldown = 2.4f;
    [FormerlySerializedAs("wallStunDuration")]
    [SerializeField] private float fallbackPillarStunDuration = 2.0f;
    [SerializeField] private float chargeActiveDuration = 1.1f;
    [SerializeField] private LayerMask pillarMask = ~0;
    [SerializeField] private string pillarTag = "Pillar";

    [Header("Chaser (§20.1)")]
    [SerializeField] private float chaserPressureSpeedBonus = 0.35f;
    [SerializeField] private float defaultBiteKnockback = 1.2f;

    [Header("Ranged (§20.3)")]
    [SerializeField] private float rangedHoldBand = 1.5f;

    [Header("Kamikaze (legacy overlay)")]
    [SerializeField] private float deathPoolRadius = 3f;
    [SerializeField] private float deathPoolDuration = 4f;
    [SerializeField] private float deathPoolDps = 8f;

    [Header("Frontal Tank / Elite prep")]
    [FormerlySerializedAs("frontalGuardDegrees")]
    [SerializeField] private float frontalGuardDegrees = 110f;
    [FormerlySerializedAs("backstabMultiplier")]
    [SerializeField] private float backstabMultiplier = 2f;

    [Header("Elite Tank — Rust Bear (§20.4)")]
    [SerializeField] private float eliteHoldBand = 0.55f;
    [SerializeField] private float eliteFaceTurnDegreesPerSecond = 420f;
    [SerializeField] private bool ensureElitePoiseBar = true;

    NavMeshAgent _agent;
    EnemyDefinitionSO _definition;
    EnemyRosterArchetype _roster;
    EnemyRole _role;
    float _chargeCooldownTimer;
    float _chargeActiveTimer;
    float _chargeTelegraphTimer;
    bool _chargeTelegraphing;
    bool _charging;
    Vector3 _chargeDir;
    float _pillarStunSeconds = CombatTaxonomy.SawBackedBabirusaPillarStunSeconds;
    float _knockbackStrength;
    bool _deathHandled;
    bool _subscribedAttackParry;

    public EnemyRosterArchetype ActiveRoster => _roster;
    public bool IsCharging => _charging || _chargeTelegraphing;
    public bool AllowsBodyContactDamageRuntime => AllowsBodyContactDamage;

    void Awake()
    {
        _agent = GetComponent<NavMeshAgent>();
        if (brain == null)
            brain = GetComponent<EnemyBrain>();
        if (telegraph == null)
            telegraph = GetComponentInChildren<TelegraphIndicator>(true);
        if (health == null)
            health = GetComponent<Health>();
        if (healthPoise == null)
            healthPoise = GetComponent<EnemyHealthPoise>();
        if (attackController == null)
            attackController = GetComponent<EnemyAttackController>();
    }

    void OnEnable()
    {
        ResolveDefinition();
        if (health != null)
            health.OnDied += HandleDeath;
        SubscribeAttackEvents(true);
    }

    void OnDisable()
    {
        if (health != null)
            health.OnDied -= HandleDeath;
        SubscribeAttackEvents(false);
        AbortCharge(resetAgent: true);
    }

    void Update()
    {
        if (_definition == null)
            ResolveDefinition();

        if (_definition == null || _agent == null || !_agent.enabled)
            return;

        if (SpawnFairnessValidator.IsEnemyInSpawnGrace(this))
        {
            AbortCharge(resetAgent: true);
            return;
        }

        if (brain != null &&
            (brain.RemakeState == EnemyState.Dead ||
             brain.RemakeState == EnemyState.Staggered ||
             brain.RemakeState == EnemyState.HitReactionRecovery))
        {
            AbortCharge(resetAgent: true);
            return;
        }

        _chargeCooldownTimer -= Time.deltaTime;

        switch (_roster)
        {
            case EnemyRosterArchetype.Chaser:
                TickChaser();
                break;
            case EnemyRosterArchetype.Charger:
                TickCharger();
                break;
            case EnemyRosterArchetype.Ranged:
                TickRangedHold();
                break;
            case EnemyRosterArchetype.EliteTank:
                TickEliteTank();
                break;
        }

        if (_chargeTelegraphing)
            TickChargeTelegraph();
        if (_charging)
            TickChargeMotion();
    }

    public float ModifyIncomingDamage(float rawDamage, Vector3 hitOrigin)
    {
        if (_roster != EnemyRosterArchetype.EliteTank &&
            (_definition == null || !_definition.HasFrontalGuard) &&
            _role != EnemyRole.Tank)
            return rawDamage;

        Vector3 toHit = hitOrigin - transform.position;
        toHit.y = 0f;
        if (toHit.sqrMagnitude < 0.001f)
            return rawDamage;

        float angle = Vector3.Angle(transform.forward, toHit.normalized);
        float guard = _definition != null && _definition.HasFrontalGuard
            ? _definition.FrontalGuardAngle
            : frontalGuardDegrees;

        if (angle <= guard * 0.5f)
            return 0f;

        if (angle >= 180f - 45f)
            return rawDamage * backstabMultiplier;

        return rawDamage;
    }

    /// <summary>§20.1 light knockback after a valid Chaser bite hit.</summary>
    public void NotifySuccessfulHit(GameObject target)
    {
        if (_roster != EnemyRosterArchetype.Chaser || target == null)
            return;

        ApplyKnockbackFromSelf(
            target,
            Mathf.Max(0.1f, _knockbackStrength > 0f ? _knockbackStrength : defaultBiteKnockback));
    }

    void ResolveDefinition()
    {
        _definition = definitionOverride != null
            ? definitionOverride
            : brain != null ? brain.Definition : null;

        if (_definition == null)
            return;

        _role = _definition.Role;
        _roster = forceRosterOverride
            ? rosterOverride
            : _definition.RemakeRosterArchetype;

        if (_roster == EnemyRosterArchetype.Chaser && LooksLikeChargerString())
            _roster = EnemyRosterArchetype.Charger;

        EnemyAttackPatternSO primary = ResolvePrimaryPattern();
        if (primary != null)
        {
            _knockbackStrength = primary.LightKnockbackOnHit > 0f
                ? primary.LightKnockbackOnHit
                : defaultBiteKnockback;
            _pillarStunSeconds = primary.PillarCollisionStunSeconds > 0f
                ? primary.PillarCollisionStunSeconds
                : CombatTaxonomy.SawBackedBabirusaPillarStunSeconds;
        }
        else
        {
            _knockbackStrength = defaultBiteKnockback;
            _pillarStunSeconds = CombatTaxonomy.SawBackedBabirusaPillarStunSeconds;
        }

        if (_roster == EnemyRosterArchetype.EliteTank)
            EnsureEliteTankPoisePresentation();
    }

    void EnsureEliteTankPoisePresentation()
    {
        if (healthPoise == null)
            healthPoise = GetComponent<EnemyHealthPoise>();
        if (healthPoise == null || _definition == null)
            return;

        healthPoise.ConfigureFromDefinition(_definition);

        if (!ensureElitePoiseBar)
            return;

        ElitePoiseBarPresenter presenter = GetComponent<ElitePoiseBarPresenter>();
        if (presenter == null)
            presenter = gameObject.AddComponent<ElitePoiseBarPresenter>();
        presenter.ConfigureForRoster(EnemyRosterArchetype.EliteTank);
        presenter.EnsurePresentation();
    }

    /// <summary>
    /// §20.4 Rust Bear — hold frontal IdealCombatDistance; claw cone is owned by
    /// <see cref="EnemyBrain"/> + <c>ATK-VS_RustBear_Claw_Cone</c>. Frontal guard via <see cref="ModifyIncomingDamage"/>.
    /// </summary>
    void TickEliteTank()
    {
        if (_agent == null || !_agent.isOnNavMesh || brain == null)
            return;

        if (brain.IsInAttackPipeline || brain.IsInHitReactionOrStagger)
            return;

        Transform player = FindPlayer();
        if (player == null)
            return;

        Vector3 toPlayer = player.position - transform.position;
        toPlayer.y = 0f;
        if (toPlayer.sqrMagnitude > 0.001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(toPlayer.normalized, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                targetRot,
                eliteFaceTurnDegreesPerSecond * Time.deltaTime);
        }

        float dist = toPlayer.magnitude;
        float ideal = _definition != null
            ? Mathf.Max(1.6f, _definition.IdealCombatDistance)
            : CombatTaxonomy.RustBearClawRangeMeters * 0.9f;

        if (dist > ideal + eliteHoldBand)
        {
            Vector3 dest = player.position - toPlayer.normalized * ideal;
            if (NavMesh.SamplePosition(dest, out NavMeshHit navHit, 2f, _agent.areaMask))
                _agent.SetDestination(navHit.position);
        }
        else if (dist < ideal - eliteHoldBand * 0.75f)
        {
            Vector3 away = (transform.position - player.position);
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f)
                away = -transform.forward;
            away.Normalize();
            Vector3 dest = transform.position + away * 1.25f;
            if (NavMesh.SamplePosition(dest, out NavMeshHit navHit, 2f, _agent.areaMask))
                _agent.SetDestination(navHit.position);
        }
        else if (_agent.hasPath)
        {
            _agent.ResetPath();
        }
    }

    EnemyAttackPatternSO ResolvePrimaryPattern()
    {
        if (_definition == null || _definition.AttackPatterns == null || _definition.AttackPatterns.Count == 0)
            return null;
        return _definition.AttackPatterns[0];
    }

    bool LooksLikeChargerString()
    {
        string pattern = _definition != null ? _definition.AttackPattern : string.Empty;
        return !string.IsNullOrEmpty(pattern) &&
               (pattern.IndexOf("Dash", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                pattern.IndexOf("Charge", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                pattern.IndexOf("Linear", System.StringComparison.OrdinalIgnoreCase) >= 0);
    }

    void TickChaser()
    {
        // Pressure is primarily owned by EnemyBrain AttackPatterns (Bite 0.45s orange telegraph).
        // Overlay: slight speed bias while closing into bite range.
        if (_agent == null || !_agent.isOnNavMesh || brain == null)
            return;

        Transform player = FindPlayer();
        if (player == null)
            return;

        float dist = Vector3.Distance(transform.position, player.position);
        if (dist > 0.5f && dist < Mathf.Max(2.2f, _definition.AttackRange + 0.8f))
        {
            float boosted = _definition.MoveSpeed * (1f + chaserPressureSpeedBonus);
            if (_agent.speed < boosted)
                _agent.speed = Mathf.Lerp(_agent.speed, boosted, Time.deltaTime * 4f);
        }
    }

    void TickCharger()
    {
        if (_charging || _chargeTelegraphing || _chargeCooldownTimer > 0f)
            return;

        // Prefer brain-driven patterns; overlay only when brain is in CombatPositioning/Approach.
        if (brain != null && brain.IsInAttackPipeline)
            return;

        Transform player = FindPlayer();
        if (player == null)
            return;

        float dist = Vector3.Distance(transform.position, player.position);
        float min = 2.0f;
        float max = 8.0f;
        EnemyAttackPatternSO pattern = ResolvePrimaryPattern();
        if (pattern != null)
        {
            min = pattern.minTriggerRange;
            max = pattern.maxTriggerRange;
        }

        if (dist > max || dist < min)
            return;

        BeginChargeTelegraph(player, pattern);
    }

    void BeginChargeTelegraph(Transform player, EnemyAttackPatternSO pattern)
    {
        _chargeDir = player.position - transform.position;
        _chargeDir.y = 0f;
        if (_chargeDir.sqrMagnitude < 0.01f)
            return;
        _chargeDir.Normalize();

        float teleDuration = pattern != null && pattern.swings != null && pattern.swings.Count > 0
            ? pattern.swings[0].telegraphDuration
            : CombatTaxonomy.SawBackedBabirusaChargeTelegraphSeconds;
        float length = pattern != null && pattern.swings != null && pattern.swings.Count > 0
            ? pattern.swings[0].range
            : 6f;
        float width = pattern != null && pattern.swings != null && pattern.swings.Count > 0
            ? pattern.swings[0].width
            : 1.4f;

        // §20.2 red directional line — Unparryable telegraph class (high-contrast red).
        if (telegraph != null)
        {
            telegraph.Show(
                TelegraphShapeType.Line,
                transform.position,
                _chargeDir,
                length,
                width,
                teleDuration,
                false,
                TelegraphClass.Unparryable);
        }

        _chargeTelegraphing = true;
        _chargeTelegraphTimer = teleDuration;
        _chargeCooldownTimer = chargeCooldown;
        if (_agent.isOnNavMesh)
            _agent.isStopped = true;

        transform.rotation = Quaternion.LookRotation(_chargeDir);
    }

    void TickChargeTelegraph()
    {
        _chargeTelegraphTimer -= Time.deltaTime;
        if (_chargeTelegraphTimer > 0f)
            return;

        _chargeTelegraphing = false;
        _charging = true;
        _chargeActiveTimer = chargeActiveDuration;
    }

    void TickChargeMotion()
    {
        _chargeActiveTimer -= Time.deltaTime;
        Vector3 delta = _chargeDir * chargeSpeed * Time.deltaTime;
        Vector3 next = transform.position + delta;

        RaycastHit[] hits = Physics.RaycastAll(
            transform.position + Vector3.up * 0.6f,
            _chargeDir,
            0.9f,
            pillarMask,
            QueryTriggerInteraction.Ignore);

        for (int i = 0; i < hits.Length; i++)
        {
            RaycastHit hit = hits[i];
            if (hit.collider == null)
                continue;
            if (hit.collider.transform == transform || hit.collider.transform.IsChildOf(transform))
                continue;
            if (hit.collider.CompareTag("Player") || hit.collider.CompareTag("Enemy"))
                continue;

            if (!IsDesignatedPillar(hit.collider))
            {
                // Non-pillar environment stops the charge without stun.
                EndCharge(applyPillarStun: false);
                return;
            }

            EndCharge(applyPillarStun: true);
            telegraph?.Show(
                TelegraphShapeType.ExpandingRing,
                transform.position,
                Vector3.forward,
                1.5f,
                360f,
                0.35f,
                true,
                TelegraphClass.Unparryable);
            return;
        }

        // Charge body never deals contact damage (§2.3) — hit delivery stays on ActiveHitbox.
        transform.position = next;
        transform.rotation = Quaternion.LookRotation(_chargeDir);

        if (_chargeActiveTimer <= 0f)
            EndCharge(applyPillarStun: false);
    }

    bool IsDesignatedPillar(Collider col)
    {
        if (col == null || col.gameObject == null)
            return false;

        if (!string.IsNullOrEmpty(pillarTag) && IsTagRegistered(pillarTag))
        {
            if (col.CompareTag(pillarTag))
                return true;
        }

        if (col.GetComponentInParent<ChargePillarMarker>() != null)
            return true;

        string n = col.gameObject.name;
        return !string.IsNullOrEmpty(n) &&
               (n.IndexOf("Pillar", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.IndexOf("Teak", System.StringComparison.OrdinalIgnoreCase) >= 0);
    }

    static readonly System.Collections.Generic.Dictionary<string, bool> s_tagRegisteredCache =
        new System.Collections.Generic.Dictionary<string, bool>(4);

    static bool IsTagRegistered(string tag)
    {
        if (string.IsNullOrEmpty(tag))
            return false;

        if (s_tagRegisteredCache.TryGetValue(tag, out bool cached))
            return cached;

        bool registered;
        try
        {
            // Throws UnityException when the tag is absent from TagManager.
            GameObject.FindGameObjectsWithTag(tag);
            registered = true;
        }
        catch (UnityException)
        {
            registered = false;
        }

        s_tagRegisteredCache[tag] = registered;
        return registered;
    }

    void EndCharge(bool applyPillarStun)
    {
        _charging = false;
        _chargeTelegraphing = false;
        if (_agent != null && _agent.isOnNavMesh)
        {
            _agent.isStopped = false;
            _agent.velocity = Vector3.zero;
            _agent.Warp(transform.position);
        }

        if (applyPillarStun)
        {
            float stun = _pillarStunSeconds > 0f ? _pillarStunSeconds : fallbackPillarStunDuration;
            brain?.ApplyExternalStun(stun);
        }
    }

    void AbortCharge(bool resetAgent)
    {
        _charging = false;
        _chargeTelegraphing = false;
        _chargeTelegraphTimer = 0f;
        if (resetAgent && _agent != null && _agent.isOnNavMesh)
            _agent.isStopped = false;
    }

    void TickRangedHold()
    {
        Transform player = FindPlayer();
        if (player == null || !_agent.isOnNavMesh)
            return;

        // §24.3 — do not acquire/fire while spawn grace is active (token/projectile gates also enforce).
        if (SpawnFairnessValidator.IsEnemyInSpawnGrace(this))
            return;

        float dist = Vector3.Distance(transform.position, player.position);
        float ideal = Mathf.Max(5f, _definition.IdealCombatDistance);
        float minSafe = Mathf.Max(0f, _definition.MinSafeDistance);

        if (dist < minSafe || dist < ideal - rangedHoldBand)
        {
            Vector3 away = (transform.position - player.position).normalized;
            Vector3 dest = transform.position + away * 2.5f;
            if (NavMesh.SamplePosition(dest, out NavMeshHit navHit, 2f, _agent.areaMask))
                _agent.SetDestination(navHit.position);
        }
        else if (dist > ideal + rangedHoldBand * 1.5f)
        {
            Vector3 toward = (player.position - transform.position).normalized;
            Vector3 dest = player.position - toward * ideal;
            if (NavMesh.SamplePosition(dest, out NavMeshHit navHit, 2f, _agent.areaMask))
                _agent.SetDestination(navHit.position);
        }
    }

    void SubscribeAttackEvents(bool subscribe)
    {
        if (attackController == null)
            return;

        if (subscribe && !_subscribedAttackParry)
        {
            attackController.OnAttackParried += HandleAttackParried;
            _subscribedAttackParry = true;
        }
        else if (!subscribe && _subscribedAttackParry)
        {
            attackController.OnAttackParried -= HandleAttackParried;
            _subscribedAttackParry = false;
        }
    }

    void HandleAttackParried(float staggerBonus)
    {
        AbortCharge(resetAgent: true);
    }

    void HandleDeath()
    {
        if (_deathHandled)
            return;
        _deathHandled = true;
        AbortCharge(resetAgent: false);

        string pattern = _definition != null ? _definition.AttackPattern : string.Empty;
        bool kamikaze = _role == EnemyRole.Melee &&
                        !string.IsNullOrEmpty(pattern) &&
                        (pattern.IndexOf("Explodes", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                         pattern.IndexOf("poison", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                         pattern.IndexOf("DoT", System.StringComparison.OrdinalIgnoreCase) >= 0);

        if (!kamikaze)
            return;

        telegraph?.ShowExpandingRing(transform.position, deathPoolRadius, 0.5f);
        SpawnTransientDotPool(transform.position);
    }

    void SpawnTransientDotPool(Vector3 position)
    {
        var pool = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pool.name = "KamikazeDoTPool";
        Object.Destroy(pool.GetComponent<Collider>());
        pool.transform.position = position + Vector3.up * 0.05f;
        pool.transform.localScale = new Vector3(deathPoolRadius * 2f, 0.02f, deathPoolRadius * 2f);

        var marker = pool.AddComponent<TransientDamagePool>();
        marker.Configure(deathPoolRadius, deathPoolDuration, deathPoolDps);
    }

    public void ApplyKnockbackFromSelf(GameObject target, float strength)
    {
        if (target == null || strength <= 0.01f)
            return;

        PlayerMotor motor = target.GetComponentInParent<PlayerMotor>();
        if (motor == null)
            return;

        Vector3 dir = motor.transform.position - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.001f)
            dir = transform.forward;
        dir.Normalize();

        float duration = 0.12f;
        motor.ApplyImpulse(dir * (strength / duration), duration);
    }

    static Transform FindPlayer()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        return player != null ? player.transform : null;
    }
}

/// <summary>Marks designated pillars for Babirusa §20.2 charge stun.</summary>
[DisallowMultipleComponent]
public sealed class ChargePillarMarker : MonoBehaviour
{
}

/// <summary>
/// Explicit environmental hazard DoT pool spawned by kamikaze deaths (§2.3 / T-63).
/// Not body-contact damage — authorized env hazard via <see cref="DamageResolver"/> only.
/// </summary>
public class TransientDamagePool : MonoBehaviour
{
    float _radius = 3f;
    float _duration = 4f;
    float _dps = 8f;
    float _alive;

    public void Configure(float radius, float duration, float dps)
    {
        _radius = Mathf.Max(0f, radius);
        _duration = Mathf.Max(0f, duration);
        _dps = Mathf.Max(0f, dps);
    }

    void Update()
    {
        _alive += Time.deltaTime;
        if (_alive >= _duration)
        {
            Destroy(gameObject);
            return;
        }

        if (_dps <= 0f || _radius <= 0f)
            return;

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
            return;

        Vector3 delta = player.transform.position - transform.position;
        delta.y = 0f;
        if (delta.sqrMagnitude > _radius * _radius)
            return;

        DamageInfo info = DamageInfo.Create(_dps * Time.deltaTime, gameObject, canBeParried: false);
        info.IsEnvironmentalHazard = true;
        info.IsBodyContactDamage = false;
        info.HasThreatClass = true;
        info.ThreatClass = AttackThreatClass.EnvironmentalHazard;

        if (DamageResolver.Instance != null)
        {
            DamageResolver.Instance.Resolve(player, info);
            return;
        }

        if (CombatSystem.Instance != null)
            CombatSystem.Instance.ApplyDamage(player, info);
    }
}

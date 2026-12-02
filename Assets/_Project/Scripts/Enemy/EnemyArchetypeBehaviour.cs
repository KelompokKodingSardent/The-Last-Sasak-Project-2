using TheLastSasak.Combat;
using TheLastSasak.Data;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Modular archetype overlays that used to live in EnemyController placeholders:
/// charger wall-stun, swarm pack density, ranged hold, frontal tank, kamikaze DoT, dive bomber.
/// Requires EnemyBrain + NavMeshAgent on Root.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(NavMeshAgent))]
public class EnemyArchetypeBehaviour : MonoBehaviour
{
    [SerializeField] private EnemyBrain brain;
    [SerializeField] private EnemyDefinitionSO definitionOverride;
    [SerializeField] private TelegraphIndicator telegraph;
    [SerializeField] private Health health;

    [Header("Charger")]
    [SerializeField] private float chargeSpeed = 10f;
    [SerializeField] private float chargeCooldown = 4f;
    [SerializeField] private float wallStunDuration = 1.2f;

    [Header("Kamikaze")]
    [SerializeField] private float deathPoolRadius = 3f;
    [SerializeField] private float deathPoolDuration = 4f;
    [SerializeField] private float deathPoolDps = 8f;

    [Header("Frontal Tank")]
    [SerializeField] private float frontalGuardDegrees = 110f;
    [SerializeField] private float backstabMultiplier = 2f;

    private NavMeshAgent _agent;
    private EnemyDefinitionSO _definition;
    private EnemyRole _role;
    private float _chargeTimer;
    private bool _charging;
    private Vector3 _chargeDir;
    private bool _deathHandled;

    private void Awake()
    {
        _agent = GetComponent<NavMeshAgent>();
        if (brain == null)
            brain = GetComponent<EnemyBrain>();
        if (telegraph == null)
            telegraph = GetComponent<TelegraphIndicator>();
        if (health == null)
            health = GetComponent<Health>();
    }

    private void OnEnable()
    {
        ResolveDefinition();
        if (health != null)
            health.OnDied += HandleDeath;
    }

    private void OnDisable()
    {
        if (health != null)
            health.OnDied -= HandleDeath;
    }

    private void Update()
    {
        if (_definition == null)
            ResolveDefinition();

        if (_definition == null || _agent == null || !_agent.enabled)
            return;

        _chargeTimer -= Time.deltaTime;

        switch (_role)
        {
            case EnemyRole.Assassin:
            case EnemyRole.Melee:
                if (LooksLikeCharger())
                    TickCharger();
                break;
            case EnemyRole.Tank:
                // Frontal immunity is applied via damage hook / ModifyIncoming.
                break;
            case EnemyRole.Ranged:
            case EnemyRole.Mage:
                TickRangedHold();
                break;
            case EnemyRole.Support:
                // Aerial mine / dive timing uses telegraph only for now.
                break;
        }

        if (_charging)
            TickChargeMotion();
    }

    public float ModifyIncomingDamage(float rawDamage, Vector3 hitOrigin)
    {
        if (_role != EnemyRole.Tank && !_definition.HasFrontalGuard)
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
            return 0f; // frontal immune

        if (angle >= 180f - 45f)
            return rawDamage * backstabMultiplier;

        return rawDamage;
    }

    private void ResolveDefinition()
    {
        _definition = definitionOverride != null
            ? definitionOverride
            : brain != null ? brain.Definition : null;

        if (_definition == null)
            return;

        _role = _definition.Role;
        if (_definition.HasFrontalGuard)
            _role = EnemyRole.Tank;
    }

    private bool LooksLikeCharger()
    {
        string pattern = _definition != null ? _definition.AttackPattern : string.Empty;
        return !string.IsNullOrEmpty(pattern) &&
               (pattern.IndexOf("Dash", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                pattern.IndexOf("Charge", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                pattern.IndexOf("Linear", System.StringComparison.OrdinalIgnoreCase) >= 0);
    }

    private void TickCharger()
    {
        if (_charging || _chargeTimer > 0f)
            return;

        Transform player = FindPlayer();
        if (player == null)
            return;

        float dist = Vector3.Distance(transform.position, player.position);
        if (dist > 9f || dist < 2.5f)
            return;

        _chargeDir = (player.position - transform.position);
        _chargeDir.y = 0f;
        if (_chargeDir.sqrMagnitude < 0.01f)
            return;
        _chargeDir.Normalize();

        telegraph?.ShowLine(transform.position, _chargeDir, Mathf.Min(dist + 2f, 12f), 0.8f, 0.45f);
        _charging = true;
        _chargeTimer = chargeCooldown;
        if (_agent.isOnNavMesh)
            _agent.isStopped = true;
    }

    private void TickChargeMotion()
    {
        Vector3 delta = _chargeDir * chargeSpeed * Time.deltaTime;
        Vector3 next = transform.position + delta;

        RaycastHit[] hits = Physics.RaycastAll(transform.position + Vector3.up * 0.6f, _chargeDir, 0.85f, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < hits.Length; i++)
        {
            RaycastHit hit = hits[i];
            if (hit.collider == null)
                continue;
            if (hit.collider.transform == transform || hit.collider.transform.IsChildOf(transform))
                continue;
            if (hit.collider.CompareTag("Player") || hit.collider.CompareTag("Enemy"))
                continue;

            _charging = false;
            if (_agent.isOnNavMesh)
            {
                _agent.isStopped = false;
                _agent.velocity = Vector3.zero;
            }

            brain?.ApplyExternalStun(wallStunDuration);
            telegraph?.ShowExpandingRing(transform.position, 1.5f, 0.35f);
            return;
        }

        transform.position = next;
        transform.rotation = Quaternion.LookRotation(_chargeDir);

        // End charge after short window if no wall hit.
        if (_chargeTimer < chargeCooldown - 1.1f)
        {
            _charging = false;
            if (_agent.isOnNavMesh)
                _agent.isStopped = false;
        }
    }

    private void TickRangedHold()
    {
        Transform player = FindPlayer();
        if (player == null || !_agent.isOnNavMesh)
            return;

        float dist = Vector3.Distance(transform.position, player.position);
        float ideal = Mathf.Max(5f, _definition.IdealCombatDistance);
        if (dist < ideal - 1.5f)
        {
            Vector3 away = (transform.position - player.position).normalized;
            Vector3 dest = transform.position + away * 2.5f;
            if (NavMesh.SamplePosition(dest, out NavMeshHit navHit, 2f, _agent.areaMask))
                _agent.SetDestination(navHit.position);
        }
    }

    private void HandleDeath()
    {
        if (_deathHandled)
            return;
        _deathHandled = true;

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

    private void SpawnTransientDotPool(Vector3 position)
    {
        var pool = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pool.name = "KamikazeDoTPool";
        Object.Destroy(pool.GetComponent<Collider>());
        pool.transform.position = position + Vector3.up * 0.05f;
        pool.transform.localScale = new Vector3(deathPoolRadius * 2f, 0.02f, deathPoolRadius * 2f);

        var marker = pool.AddComponent<TransientDamagePool>();
        marker.Configure(deathPoolRadius, deathPoolDuration, deathPoolDps);
    }

    private static Transform FindPlayer()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        return player != null ? player.transform : null;
    }
}

/// <summary>Simple ground DoT pool spawned by kamikaze deaths.</summary>
public class TransientDamagePool : MonoBehaviour
{
    private float _radius = 3f;
    private float _duration = 4f;
    private float _dps = 8f;
    private float _alive;

    public void Configure(float radius, float duration, float dps)
    {
        _radius = radius;
        _duration = duration;
        _dps = dps;
    }

    private void Update()
    {
        _alive += Time.deltaTime;
        if (_alive >= _duration)
        {
            Destroy(gameObject);
            return;
        }

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
            return;

        if (Vector3.Distance(player.transform.position, transform.position) > _radius)
            return;

        var health = player.GetComponent<Health>();
        if (health == null)
            return;

        health.TakeDamage(DamageInfo.Create(_dps * Time.deltaTime, gameObject, canBeParried: false));
    }
}

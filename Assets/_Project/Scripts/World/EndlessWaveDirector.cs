using TheLastSasak.Combat;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Endless arena loop: escalating waves, a boss every fifth wave, and run counters.
/// </summary>
public class EndlessWaveDirector : MonoBehaviour
{
    public static EndlessWaveDirector Instance { get; private set; }

    [SerializeField] private EnemyDefinitionSO bear;
    [SerializeField] private EnemyDefinitionSO charger;
    [SerializeField] private EnemyDefinitionSO shooter;
    [SerializeField] private EnemyDefinitionSO boss;
    [SerializeField] private Material enemyBody;
    [SerializeField] private Material pickupMaterial;
    [SerializeField] private float arenaRadius = 16f;
    [SerializeField] private float waveHealFraction = 0.12f;

    public int Wave { get; private set; }
    public int Kills { get; private set; }
    public int Souls { get; private set; }
    public int Experience { get; private set; }

    private int alive;
    private bool spawning;
    private float clearDelay;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
    }

    private void Start()
    {
        BeginWave();
    }

    private void Update()
    {
        if (alive > 0 || spawning)
            return;

        clearDelay -= Time.deltaTime;
        if (clearDelay > 0f)
            return;

        BeginWave();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void Collect(EndlessPickup.Kind kind, int amount)
    {
        if (kind == EndlessPickup.Kind.Souls)
            Souls += amount;
        else
            Experience += amount;
    }

    public void NotifyEnemyDied(Vector3 position, EnemyDefinitionSO definition, bool isBoss)
    {
        alive = Mathf.Max(0, alive - 1);
        Kills++;
        int souls = definition != null ? Mathf.Max(1, definition.SoulsReward) : 1;
        int exp = definition != null ? Mathf.Max(1, definition.ExpReward) : 5;
        if (isBoss)
        {
            souls *= 8;
            exp *= 6;
        }

        SpawnPickup(position + Vector3.right * 0.4f, EndlessPickup.Kind.Souls, souls, 0.35f);
        SpawnPickup(position + Vector3.left * 0.4f, EndlessPickup.Kind.Experience, exp, 0.28f);

        if (alive == 0)
        {
            Health player = FindPlayerHealth();
            if (player != null)
                player.Heal(player.MaxHealth * waveHealFraction);
            clearDelay = 1.4f;
        }
    }

    private void BeginWave()
    {
        Wave++;
        spawning = true;
        clearDelay = 0f;

        if (Wave % 5 == 0)
        {
            SpawnEnemy(boss, true);
            SpawnEnemy(bear, false);
            SpawnEnemy(charger, false);
        }
        else
        {
            int count = Mathf.Clamp(2 + Wave / 2, 2, 8);
            for (int i = 0; i < count; i++)
            {
                EnemyDefinitionSO pick = PickForWave(i);
                SpawnEnemy(pick, false);
            }
        }

        spawning = false;
    }

    private EnemyDefinitionSO PickForWave(int index)
    {
        if (Wave >= 3 && index % 3 == 2 && shooter != null)
            return shooter;
        if (index % 2 == 1 && charger != null)
            return charger;
        return bear != null ? bear : charger;
    }

    private void SpawnEnemy(EnemyDefinitionSO definition, bool isBoss)
    {
        if (definition == null)
            return;

        Vector2 ring = Random.insideUnitCircle.normalized * Random.Range(8f, arenaRadius);
        Vector3 pos = new Vector3(ring.x, 0f, ring.y);
        if (NavMesh.SamplePosition(pos, out NavMeshHit hit, 4f, NavMesh.AllAreas))
            pos = hit.position;

        GameObject body = GameObject.CreatePrimitive(isBoss ? PrimitiveType.Capsule : PrimitiveType.Capsule);
        body.name = definition.DisplayName;
        body.tag = "Enemy";
        body.transform.position = pos + Vector3.up * (isBoss ? 1.4f : 1f);
        body.transform.localScale = isBoss ? new Vector3(1.6f, 1.5f, 1.6f) : Silhouette(definition);
        GameplayLayers.TrySet(body, GameplayLayers.Enemy);

        if (enemyBody != null)
        {
            Renderer renderer = body.GetComponent<Renderer>();
            if (renderer != null)
                renderer.sharedMaterial = enemyBody;
        }

        NavMeshAgent agent = body.AddComponent<NavMeshAgent>();
        agent.radius = isBoss ? 0.8f : 0.45f;
        agent.height = isBoss ? 2.6f : 1.8f;
        agent.speed = definition.MoveSpeed;
        agent.angularSpeed = 720f;
        agent.acceleration = 24f;
        agent.stoppingDistance = 1.1f;

        body.AddComponent<EnemyMovement>();
        EnemyAttackController attacks = body.AddComponent<EnemyAttackController>();
        attacks.SetPlayerLayerMask(GameplayLayers.PlayerMask);
        ProjectilePool pool = FindFirstObjectByType<ProjectilePool>();
        if (pool != null)
            attacks.SetProjectilePool(pool);

        Health health = body.AddComponent<Health>();
        health.Configure(Mathf.Max(1f, definition.MaxHealth));

        StaggerComponent stagger = body.AddComponent<StaggerComponent>();
        stagger.MaxStagger = isBoss ? 70f : 40f;

        body.AddComponent<GroundTelegraphView>();
        body.AddComponent<TelegraphIndicator>();
        EnemyBrain brain = body.AddComponent<EnemyBrain>();
        body.AddComponent<EnemyArchetypeBehaviour>();
        brain.Definition = definition;

        if (isBoss)
        {
            GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.Destroy(bar.GetComponent<Collider>());
            bar.name = "StaggerBar";
            bar.transform.SetParent(body.transform, false);
            bar.transform.localPosition = new Vector3(0f, 1.35f, 0f);
            bar.transform.localScale = new Vector3(1.2f, 0.08f, 0.08f);

            GameObject fill = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.Destroy(fill.GetComponent<Collider>());
            fill.name = "Fill";
            fill.transform.SetParent(bar.transform, false);
            fill.transform.localScale = new Vector3(0.02f, 0.7f, 0.7f);
            Renderer fillRenderer = fill.GetComponent<Renderer>();
            if (fillRenderer != null && enemyBody != null)
                fillRenderer.sharedMaterial = enemyBody;

            BossStaggerBar view = body.AddComponent<BossStaggerBar>();
            view.Bind(stagger, fill.transform);
        }

        EndlessEnemyDeathRelay relay = body.AddComponent<EndlessEnemyDeathRelay>();
        relay.Bind(this, definition, isBoss, health);
        alive++;
    }

    private static Vector3 Silhouette(EnemyDefinitionSO definition)
    {
        if (definition == null)
            return Vector3.one;

        if (definition.Role == TheLastSasak.Data.EnemyRole.Ranged)
            return new Vector3(0.7f, 1.15f, 0.7f);
        if (definition.AttackPattern != null && definition.AttackPattern.ToLowerInvariant().Contains("dash"))
            return new Vector3(1.3f, 0.55f, 0.7f);
        return new Vector3(1.15f, 0.9f, 1.15f);
    }

    private void SpawnPickup(Vector3 position, EndlessPickup.Kind kind, int amount, float scale)
    {
        GameObject orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        orb.name = kind == EndlessPickup.Kind.Souls ? "SoulsPickup" : "ExpPickup";
        orb.transform.position = position + Vector3.up * 0.6f;
        orb.transform.localScale = Vector3.one * scale;
        Collider col = orb.GetComponent<Collider>();
        if (col != null)
            col.isTrigger = true;
        Rigidbody body = orb.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        if (pickupMaterial != null)
        {
            Renderer renderer = orb.GetComponent<Renderer>();
            if (renderer != null)
                renderer.sharedMaterial = pickupMaterial;
        }

        EndlessPickup pickup = orb.AddComponent<EndlessPickup>();
        pickup.kind = kind;
        pickup.amount = amount;
    }

    private static Health FindPlayerHealth()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        return player != null ? player.GetComponent<Health>() : null;
    }

    private void OnGUI()
    {
        GUI.Label(new Rect(16f, 16f, 420f, 24f), "Wave " + Wave + "    Kills " + Kills + "    Souls " + Souls + "    EXP " + Experience);
    }
}

public class EndlessEnemyDeathRelay : MonoBehaviour
{
    private EndlessWaveDirector director;
    private EnemyDefinitionSO definition;
    private bool isBoss;
    private Health health;

    public void Bind(EndlessWaveDirector owner, EnemyDefinitionSO def, bool boss, Health targetHealth)
    {
        director = owner;
        definition = def;
        isBoss = boss;
        health = targetHealth;
        if (health != null)
            health.OnDied += HandleDied;
    }

    private void OnDestroy()
    {
        if (health != null)
            health.OnDied -= HandleDied;
    }

    private void HandleDied()
    {
        director?.NotifyEnemyDied(transform.position, definition, isBoss);
    }
}

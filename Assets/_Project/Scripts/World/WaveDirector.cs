using System;
using TheLastSasak.Combat;
using TheLastSasak.Data;
using TheLastSasak.Enemy.Combat;
using TheLastSasak.Systems.Progression;
using TheLastSasak.World.Budgets;
using TheLastSasak.World.Spawning;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Serialization;

/// <summary>
/// Endless-arena / horde wave authority (Re-make §18.1 / §19.3 / §41.3).
/// RenameInPlace from EndlessWaveDirector — script GUID preserved.
/// Spawn permission is owned exclusively by <see cref="EnemySpawnBudget"/>; this director only requests authorization then acquires via PoolManager.
/// </summary>
[DisallowMultipleComponent]
public class WaveDirector : MonoBehaviour
{
    public static WaveDirector Instance { get; private set; }

    [Header("Enemy Definitions")]
    [FormerlySerializedAs("bear")]
    [SerializeField] private EnemyDefinitionSO chaserDefinition;
    [FormerlySerializedAs("charger")]
    [SerializeField] private EnemyDefinitionSO chargerDefinition;
    [FormerlySerializedAs("shooter")]
    [SerializeField] private EnemyDefinitionSO rangedDefinition;
    [FormerlySerializedAs("boss")]
    [SerializeField] private EnemyDefinitionSO bossDefinition;

    [Header("Optional Prefabs (PoolManager)")]
    [SerializeField] private GameObject chaserPrefab;
    [SerializeField] private GameObject chargerPrefab;
    [SerializeField] private GameObject rangedPrefab;
    [SerializeField] private GameObject bossPrefab;

    [Header("Presentation")]
    [FormerlySerializedAs("enemyBody")]
    [SerializeField] private Material enemyBodyMaterial;
    [FormerlySerializedAs("pickupMaterial")]
    [SerializeField] private Material pickupMaterial;
    [SerializeField] private float arenaRadius = 16f;
    [SerializeField] private float waveHealFraction = 0.12f;

    [Header("Population Profiles (§19.3)")]
    [SerializeField] private EncounterPopulationKind defaultProfile = EncounterPopulationKind.Normal;
    [SerializeField] private bool autoEscalateToHorde = true;
    [SerializeField] private int hordeEscalationWave = 5;

    [Header("Diagnostics")]
    [Tooltip("Developer-only IMGUI overlay. Off by default so production HUD stays clean (GPR-08-UI-01).")]
    [SerializeField] private bool showDebugOverlay;

    public int Wave { get; private set; }
    public int Kills { get; private set; }
    public int Souls { get; private set; }
    public int Experience { get; private set; }
    public EncounterPopulationKind ActiveProfile { get; private set; }
    public int AliveCount => _alive;

    /// <summary>§30 Greed Bell spawn pressure (1 = baseline, 2 = remake event). Clamped ≥ 1.</summary>
    public float GreedBellPressureMultiplier => _greedBellPressure;

    int _alive;
    bool _spawning;
    float _clearDelay;
    float _greedBellPressure = 1f;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
        ActiveProfile = defaultProfile;
    }

    void Start()
    {
        BeginWave();
    }

    void Update()
    {
        if (_alive > 0 || _spawning)
            return;

        _clearDelay -= Time.deltaTime;
        if (_clearDelay > 0f)
            return;

        BeginWave();
    }

    void OnDestroy()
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
        _alive = Mathf.Max(0, _alive - 1);
        Kills++;
        int souls = definition != null ? Mathf.Max(1, definition.SoulsReward) : 1;
        int exp = definition != null ? Mathf.Max(1, definition.ExpReward) : 5;
        if (isBoss)
        {
            souls *= 8;
            exp *= 6;
        }

        if (isBoss)
            ExperienceSystem.Instance?.UnlockBossXpAwards();

        SpawnPickup(position + Vector3.right * 0.4f, EndlessPickup.Kind.Souls, souls, 0.35f);
        SpawnPickup(position + Vector3.left * 0.4f, EndlessPickup.Kind.Experience, exp, 0.28f);

        // T-94: Elite Stamp path (RewardCollector skips WaveEnemyDeathRelay deaths).
        if (!isBoss && definition != null)
        {
            LootEconomyManager.Instance?.TryProcessEliteDeathReward(
                null,
                definition,
                position + Vector3.forward * 0.25f);
        }

        if (_alive == 0)
        {
            Health player = FindPlayerHealth();
            if (player != null)
                player.Heal(player.MaxHealth * waveHealFraction);
            // Under Greed Bell pressure, clear delay shortens so 2× pressure is felt in tempo.
            float delay = 1.4f;
            if (_greedBellPressure > 1.01f)
                delay /= _greedBellPressure;
            _clearDelay = Mathf.Max(0.35f, delay);
        }
    }

    /// <summary>T-95: apply Greed Bell 2× spawn pressure. Still gated by <see cref="EnemySpawnBudget"/>.</summary>
    public void SetGreedBellPressure(float multiplier) =>
        _greedBellPressure = Mathf.Max(1f, multiplier);

    public void ClearGreedBellPressure() => _greedBellPressure = 1f;

    /// <summary>Force a wave spawn pulse if the arena is idle (Greed Bell start).</summary>
    public void RequestGreedBellPulse()
    {
        if (_spawning)
            return;

        if (_alive > 0)
        {
            // Accelerate next clear→wave transition under pressure.
            _clearDelay = Mathf.Min(_clearDelay, 0.35f);
            return;
        }

        _clearDelay = 0f;
        BeginWave();
    }

    public void BeginWave()
    {
        Wave++;
        _spawning = true;
        _clearDelay = 0f;
        ActiveProfile = ResolveProfileForWave(Wave);

        int targetCount = ResolveWaveTargetCount(Wave, ActiveProfile);
        // §30: 2× spawn pressure during Greed Bell — still clamped by hard cap 50.
        if (_greedBellPressure > 1.01f)
            targetCount = Mathf.CeilToInt(targetCount * _greedBellPressure);

        int authorized = EncounterPopulationProfiles.ClampSpawnRequest(
            targetCount,
            EnemySpawnBudget.Instance != null
                ? EnemySpawnBudget.Instance.RemainingEnemySlots
                : EncounterPopulationProfiles.AbsoluteActiveCap);

        if (authorized <= 0)
        {
            Debug.LogWarning("[WaveDirector] EnemySpawnBudget denied wave spawn — no remaining slots.", this);
            _spawning = false;
            _clearDelay = 1.0f;
            return;
        }

        if (Wave % 5 == 0)
        {
            TrySpawnEnemy(bossDefinition, bossPrefab, true);
            if (authorized > 1)
                TrySpawnEnemy(chaserDefinition, chaserPrefab, false);
            if (authorized > 2)
                TrySpawnEnemy(chargerDefinition, chargerPrefab, false);
        }
        else
        {
            for (int i = 0; i < authorized; i++)
            {
                EnemyDefinitionSO pick = PickForWave(i);
                GameObject prefab = PrefabForDefinition(pick);
                TrySpawnEnemy(pick, prefab, false);
            }
        }

        _spawning = false;
    }

    EncounterPopulationKind ResolveProfileForWave(int wave)
    {
        if (autoEscalateToHorde && wave >= Mathf.Max(1, hordeEscalationWave))
            return EncounterPopulationKind.LargeHorde;
        return defaultProfile;
    }

    static int ResolveWaveTargetCount(int wave, EncounterPopulationKind profile)
    {
        (int min, int max) = EncounterPopulationProfiles.GetExpectedRange(profile);
        // Endless arena ramps inside the profile band rather than instantly dumping the max.
        float t = Mathf.Clamp01((wave - 1) / 8f);
        return Mathf.RoundToInt(Mathf.Lerp(min, max, t));
    }

    EnemyDefinitionSO PickForWave(int index)
    {
        if (Wave >= 3 && index % 3 == 2 && rangedDefinition != null)
            return rangedDefinition;
        if (index % 2 == 1 && chargerDefinition != null)
            return chargerDefinition;
        return chaserDefinition != null ? chaserDefinition : chargerDefinition;
    }

    GameObject PrefabForDefinition(EnemyDefinitionSO definition)
    {
        if (definition == null)
            return null;
        if (definition == bossDefinition)
            return bossPrefab;
        if (definition == rangedDefinition)
            return rangedPrefab;
        if (definition == chargerDefinition)
            return chargerPrefab;
        return chaserPrefab;
    }

    bool TrySpawnEnemy(EnemyDefinitionSO definition, GameObject prefab, bool isBoss)
    {
        if (definition == null && prefab == null)
        {
            Debug.LogError("[WaveDirector] TrySpawnEnemy aborted — both definition and prefab are null.", this);
            return false;
        }

        if (prefab == null && definition != null)
        {
            Debug.LogWarning(
                $"[WaveDirector] Prefab missing for '{definition.name}' — falling back to runtime greybox body.",
                this);
        }

        if (!EnemySpawnBudget.TryAuthorizeStatic(out string reject))
        {
            if (!string.IsNullOrEmpty(reject))
                Debug.LogWarning($"[WaveDirector] {reject}", this);
            return false;
        }

        Transform player = FindPlayerTransform();
        if (!TryResolveSpawnPosition(player, out Vector3 pos))
            return false;

        GameObject body = AcquireEnemyBody(definition, prefab, isBoss, pos);
        if (body == null)
            return false;

        if (!EnemySpawnBudget.TryRegisterStatic(body))
        {
            ReleaseEnemyBody(body, prefab != null);
            return false;
        }

        SpawnFairnessValidator.BeginSpawnLifecycle(body);
        _alive++;
        return true;
    }

    bool TryResolveSpawnPosition(Transform player, out Vector3 pos)
    {
        SpawnFairnessValidator validator = SpawnFairnessValidator.Instance;
        if (validator != null && player != null)
        {
            Vector3 desired = player.position + Vector3.forward * Mathf.Max(8f, arenaRadius * 0.6f);
            if (validator.TryFindFairPosition(
                    desired,
                    player,
                    arenaRadius,
                    out pos,
                    null,
                    SpawnFairnessValidator.DefaultMinPlayerDistanceMeters))
            {
                return true;
            }
        }

        Vector2 ring = UnityEngine.Random.insideUnitCircle.normalized * UnityEngine.Random.Range(8f, arenaRadius);
        pos = new Vector3(ring.x, 0f, ring.y);
        if (player != null)
            pos += player.position;

        if (NavMesh.SamplePosition(pos, out NavMeshHit hit, 4f, NavMesh.AllAreas))
        {
            pos = hit.position;
            return true;
        }

        if (NavMesh.SamplePosition(player != null ? player.position : Vector3.zero, out hit, arenaRadius, NavMesh.AllAreas))
        {
            pos = hit.position;
            return true;
        }

        pos = Vector3.zero;
        return false;
    }

    static Transform FindPlayerTransform()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        return player != null ? player.transform : null;
    }

    GameObject AcquireEnemyBody(EnemyDefinitionSO definition, GameObject prefab, bool isBoss, Vector3 pos)
    {
        if (prefab != null)
        {
            GameObject instance;
            if (PoolManager.Instance != null)
            {
                instance = PoolManager.Instance.Get(prefab, pos, Quaternion.identity);
            }
            else
            {
                instance = Instantiate(prefab, pos, Quaternion.identity);
            }

            if (instance == null)
            {
                Debug.LogError(
                    $"[WaveDirector] Failed to acquire enemy body for definition '{(definition != null ? definition.name : "<null>")}' " +
                    $"from prefab '{prefab.name}'. Pool/Instantiate returned null.",
                    this);
                return null;
            }

            ConfigurePooledEnemy(instance, definition, isBoss);
            return instance;
        }

        if (definition == null)
        {
            Debug.LogError("[WaveDirector] AcquireEnemyBody called with null prefab and null definition.", this);
            return null;
        }

        return CreateRuntimeEnemy(definition, isBoss, pos);
    }

    void ReleaseEnemyBody(GameObject body, bool wasPooledPrefab)
    {
        if (body == null)
            return;

        if (wasPooledPrefab && PoolManager.Instance != null)
            PoolManager.Instance.Release(body);
        else
            Destroy(body);
    }

    void ConfigurePooledEnemy(GameObject body, EnemyDefinitionSO definition, bool isBoss)
    {
        if (body == null)
            return;

        try
        {
            if (!body.CompareTag("Enemy"))
                body.tag = "Enemy";
        }
        catch (UnityException)
        {
            // Tag may be missing from TagManager in some test scenes.
        }

        GameplayLayers.TrySet(body, GameplayLayers.Enemy);

        EnemyBrain brain = body.GetComponent<EnemyBrain>();
        if (brain != null && definition != null)
            brain.Definition = definition;

        EnemyAttackController attacks = body.GetComponent<EnemyAttackController>();
        if (attacks != null)
        {
            attacks.SetPlayerLayerMask(GameplayLayers.PlayerMask);
            ProjectilePool pool = FindFirstObjectByType<ProjectilePool>();
            if (pool != null)
                attacks.SetProjectilePool(pool);
        }

        Health health = body.GetComponent<Health>();
        WaveEnemyDeathRelay relay = body.GetComponent<WaveEnemyDeathRelay>();
        if (relay == null)
            relay = body.AddComponent<WaveEnemyDeathRelay>();
        relay.Bind(this, definition, isBoss, health);
    }

    GameObject CreateRuntimeEnemy(EnemyDefinitionSO definition, bool isBoss, Vector3 pos)
    {
        if (definition == null)
            return null;

        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.name = definition.DisplayName;
        body.tag = "Enemy";
        body.transform.position = pos + Vector3.up * (isBoss ? 1.4f : 1f);
        body.transform.localScale = isBoss ? new Vector3(1.6f, 1.5f, 1.6f) : Silhouette(definition);
        GameplayLayers.TrySet(body, GameplayLayers.Enemy);

        if (enemyBodyMaterial != null)
        {
            Renderer renderer = body.GetComponent<Renderer>();
            if (renderer != null)
                renderer.sharedMaterial = enemyBodyMaterial;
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

        EnemyHealthPoise poise = body.AddComponent<EnemyHealthPoise>();
        poise.ConfigureFromDefinition(definition);

        StaggerComponent stagger = body.AddComponent<StaggerComponent>();
        stagger.MaxStagger = isBoss
            ? 70f
            : (definition.IsEliteOrBoss ? Mathf.Max(40f, definition.MaxPoise) : 40f);

        body.AddComponent<GroundTelegraphView>();
        body.AddComponent<TelegraphIndicator>();
        EnemyBrain brain = body.AddComponent<EnemyBrain>();
        body.AddComponent<EnemyArchetypeBehaviour>();
        brain.Definition = definition;

        bool showPoiseBar = isBoss || definition.IsEliteOrBoss || definition.MaxPoise > 0f
            || definition.RemakeRosterArchetype == EnemyRosterArchetype.EliteTank;
        if (showPoiseBar)
            AttachEliteBossPoiseBar(body, poise, stagger, isBoss);

        WaveEnemyDeathRelay relay = body.AddComponent<WaveEnemyDeathRelay>();
        relay.Bind(this, definition, isBoss, health);
        return body;
    }

    void AttachEliteBossPoiseBar(
        GameObject body,
        EnemyHealthPoise poise,
        StaggerComponent stagger,
        bool isBoss)
    {
        ElitePoiseBarPresenter presenter = body.GetComponent<ElitePoiseBarPresenter>();
        if (presenter == null)
            presenter = body.AddComponent<ElitePoiseBarPresenter>();
        presenter.ConfigureForRoster(
            isBoss ? EnemyRosterArchetype.Boss : EnemyRosterArchetype.EliteTank);
        presenter.EnsurePresentation();

        // Keep legacy Bind path for callers that still pass StaggerComponent.
        if (presenter.StaggerBarView == null)
        {
            GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(bar.GetComponent<Collider>());
            bar.name = "StaggerBar";
            bar.transform.SetParent(body.transform, false);
            bar.transform.localPosition = new Vector3(0f, isBoss ? 2.2f : 1.55f, 0f);
            bar.transform.localScale = new Vector3(1.2f, 0.08f, 0.08f);

            GameObject fill = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(fill.GetComponent<Collider>());
            fill.name = "Fill";
            fill.transform.SetParent(bar.transform, false);
            fill.transform.localScale = new Vector3(0.02f, 0.7f, 0.7f);
            Renderer fillRenderer = fill.GetComponent<Renderer>();
            if (fillRenderer != null && enemyBodyMaterial != null)
                fillRenderer.sharedMaterial = enemyBodyMaterial;

            BossStaggerBar view = body.AddComponent<BossStaggerBar>();
            if (poise != null)
                view.Bind(poise, fill.transform);
            else
                view.Bind(stagger, fill.transform);
        }
    }

    static Vector3 Silhouette(EnemyDefinitionSO definition)
    {
        if (definition == null)
            return Vector3.one;

        if (definition.Role == EnemyRole.Ranged)
            return new Vector3(0.7f, 1.15f, 0.7f);
        if (definition.AttackPattern != null && definition.AttackPattern.ToLowerInvariant().Contains("dash"))
            return new Vector3(1.3f, 0.55f, 0.7f);
        return new Vector3(1.15f, 0.9f, 1.15f);
    }

    void SpawnPickup(Vector3 position, EndlessPickup.Kind kind, int amount, float scale)
    {
        if (kind == EndlessPickup.Kind.Experience)
        {
            // T-90 — XP gems go through ExperienceSystem (hard cap 150 / merge @ 120; no XP lost).
            ExperienceSystem xp = ExperienceSystem.Instance;
            if (xp != null)
            {
                // HUD counter tracks spawned (awarded) XP; collection credits ExperienceSystem.
                ExperienceSystem.XpGemSpawnResult result = xp.TrySpawnXpGem(position + Vector3.up * 0.6f, amount);
                if (result != ExperienceSystem.XpGemSpawnResult.Failed)
                    Experience += amount;
                return;
            }
        }

        LootSpawnBudget.LootCategory lootCategory = kind == EndlessPickup.Kind.Souls
            ? LootSpawnBudget.LootCategory.SoulsCoin
            : LootSpawnBudget.LootCategory.XpGem;

        if (!LootSpawnBudget.TryAuthorizeStatic(lootCategory, out string reject))
        {
            if (!string.IsNullOrEmpty(reject))
                Debug.LogWarning($"[WaveDirector] {reject}", this);
            if (kind == EndlessPickup.Kind.Experience)
                ExperienceSystem.Instance?.Add(amount);
            return;
        }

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

        if (!LootSpawnBudget.TryRegisterStatic(orb, lootCategory))
        {
            Destroy(orb);
            if (kind == EndlessPickup.Kind.Experience)
                ExperienceSystem.Instance?.Add(amount);
            return;
        }

        EndlessPickup pickup = orb.AddComponent<EndlessPickup>();
        pickup.Configure(kind, amount);
    }

    static Health FindPlayerHealth()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        return player != null ? player.GetComponent<Health>() : null;
    }

    void OnGUI()
    {
        if (!showDebugOverlay)
            return;

        GUI.Label(
            new Rect(16f, 16f, 520f, 24f),
            $"Wave {Wave} ({ActiveProfile})  Alive {_alive}  Kills {Kills}  Souls {Souls}  EXP {Experience}");
    }
}

/// <summary>Death → WaveDirector notify + EnemySpawnBudget release.</summary>
public class WaveEnemyDeathRelay : MonoBehaviour
{
    WaveDirector _director;
    EnemyDefinitionSO _definition;
    bool _isBoss;
    Health _health;
    bool _released;

    public void Bind(WaveDirector owner, EnemyDefinitionSO def, bool boss, Health targetHealth)
    {
        if (_health != null)
            _health.OnDied -= HandleDied;

        _director = owner;
        _definition = def;
        _isBoss = boss;
        _health = targetHealth;
        _released = false;

        if (_health != null)
            _health.OnDied += HandleDied;
    }

    void OnDestroy()
    {
        if (_health != null)
            _health.OnDied -= HandleDied;
        ReleaseBudget();
    }

    void HandleDied()
    {
        ReleaseBudget();
        _director?.NotifyEnemyDied(transform.position, _definition, _isBoss);
    }

    void ReleaseBudget()
    {
        if (_released)
            return;
        _released = true;
        EnemySpawnBudget.ReleaseStatic(gameObject);
    }
}

/// <summary>
/// Compile-safe legacy type name after RenameInPlace to <see cref="WaveDirector"/> (T-73).
/// Prefab/scene bindings use the preserved WaveDirector script GUID.
/// </summary>
[Obsolete("Use WaveDirector (T-73 RenameInPlace from EndlessWaveDirector).")]
public static class EndlessWaveDirector
{
    public static WaveDirector Instance => WaveDirector.Instance;
}

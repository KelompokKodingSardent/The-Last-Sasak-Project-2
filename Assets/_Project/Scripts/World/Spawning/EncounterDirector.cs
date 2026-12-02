using System.Collections.Generic;
using TheLastSasak.Data;
using TheLastSasak.World.Budgets;
using UnityEngine;
using UnityEngine.AI;

namespace TheLastSasak.World.Spawning
{
    /// <summary>
    /// Room/chunk encounter spawn authority (Re-make §18.1 / §19.3 / §41.3).
    /// ReplaceBridge target for legacy <see cref="global::RoomEncounterController"/>.
    /// Must <see cref="EnemySpawnBudget.TryAuthorize"/> before PoolManager acquire — never a parallel hard-cap owner.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EncounterDirector : MonoBehaviour
    {
        public static EncounterDirector Instance { get; private set; }

        [Header("Enemy Prefabs")]
        [SerializeField] private GameObject meleePrefab;
        [SerializeField] private GameObject skirmisherPrefab;
        [SerializeField] private GameObject rangedPrefab;
        [SerializeField] private GameObject elitePrefab;
        [SerializeField] private GameObject controllerPrefab;
        [SerializeField] private GameObject bossPrefab;

        [Header("Runtime")]
        [SerializeField] private Transform player;
        [SerializeField] private bool spawnFromPool = true;
        [SerializeField] private float navMeshSampleRadius = 2.5f;
        [SerializeField] private float minPlayerSpawnClearance = 3.5f;
        [SerializeField] private EncounterPopulationKind populationProfile = EncounterPopulationKind.Normal;

        readonly List<Health> _alive = new List<Health>();
        EnemyPool _enemyPool;
        ProjectilePool _projectilePool;
        RoomController _activeRoom;
        System.Random _rng;
        bool _running;

        public Transform Player
        {
            get => player;
            set => player = value;
        }

        public bool SpawnFromPool
        {
            get => spawnFromPool;
            set => spawnFromPool = value;
        }

        public EncounterPopulationKind PopulationProfile
        {
            get => populationProfile;
            set => populationProfile = value;
        }

        public bool IsEncounterRunning => _running;
        public int AliveEnemyCount => _alive.Count;
        public RoomController ActiveRoom => _activeRoom;

        /// <summary>§30 Greed Bell spawn pressure (1 = baseline). Still gated by EnemySpawnBudget.</summary>
        public float GreedBellPressureMultiplier => _greedBellPressure;

        float _greedBellPressure = 1f;

        public void SetGreedBellPressure(float multiplier) =>
            _greedBellPressure = Mathf.Max(1f, multiplier);

        public void ClearGreedBellPressure() => _greedBellPressure = 1f;

        // Prefab property bridges for RoomEncounterController Inspector migration.
        public GameObject MeleePrefab { get => meleePrefab; set => meleePrefab = value; }
        public GameObject SkirmisherPrefab { get => skirmisherPrefab; set => skirmisherPrefab = value; }
        public GameObject RangedPrefab { get => rangedPrefab; set => rangedPrefab = value; }
        public GameObject ElitePrefab { get => elitePrefab; set => elitePrefab = value; }
        public GameObject ControllerPrefab { get => controllerPrefab; set => controllerPrefab = value; }
        public GameObject BossPrefab { get => bossPrefab; set => bossPrefab = value; }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            _enemyPool = GetComponent<EnemyPool>();
            _projectilePool = FindFirstObjectByType<ProjectilePool>();
            _rng = new System.Random(System.Environment.TickCount);
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        void OnEnable()
        {
            GameEvents.OnEntityDied += HandleEntityDied;
        }

        void OnDisable()
        {
            GameEvents.OnEntityDied -= HandleEntityDied;
            ClearTracking();
        }

        public void SetSeed(int seed)
        {
            _rng = new System.Random(seed);
        }

        public void StartEncounter(RoomController room)
        {
            StartEncounter(room, null);
        }

        public void StartEncounter(RoomController room, EncounterCompositionSO compositionOverride)
        {
            if (room == null || room.Cleared)
                return;

            ClearTracking();
            _activeRoom = room;
            _running = true;

            int runDepth = RoomManager.Instance != null ? RoomManager.Instance.RunDepth : 1;
            room.BeginRoomEncounter(player, runDepth);

            if (!spawnFromPool)
            {
                TrackExisting(room, runDepth);
                return;
            }

            EnemySpawnPoint[] points = room.SpawnPoints;
            if (points == null || points.Length == 0)
            {
                TrackExisting(room, runDepth);
                return;
            }

            EncounterCompositionSO activeComposition = compositionOverride != null
                ? compositionOverride
                : room.CuratedComposition;

            if (activeComposition != null && activeComposition.Enemies != null && activeComposition.Enemies.Count > 0)
            {
                SpawnFromComposition(activeComposition, points, room, runDepth);
                VerifyEncounterHasEnemies();
                return;
            }

            int authorizedBudget = RemainingBudgetSlots();
            int requestedPoints = points.Length;
            if (_greedBellPressure > 1.01f)
                requestedPoints = Mathf.CeilToInt(requestedPoints * _greedBellPressure);
            int pointCap = EncounterPopulationProfiles.ClampSpawnRequest(requestedPoints, authorizedBudget);
            int spawned = 0;
            // Cycle spawn points when Greed Bell pressure requests more than unique points.
            for (int i = 0; spawned < pointCap && points.Length > 0; i++)
            {
                EnemySpawnPoint point = points[i % points.Length];
                if (point == null)
                {
                    if (i > points.Length * 4)
                        break;
                    continue;
                }

                Vector3 jitter = i >= points.Length ? NextSeededJitter(1.2f) : Vector3.zero;
                if (Spawn(PrefabFor(point.Archetype), point.transform.position + jitter, room, runDepth))
                    spawned++;

                if (i > pointCap + points.Length)
                    break;
            }

            VerifyEncounterHasEnemies();
        }

        void SpawnFromComposition(
            EncounterCompositionSO composition,
            EnemySpawnPoint[] points,
            RoomController room,
            int runDepth)
        {
            Dictionary<EnemySpawnPoint, int> usageCounts = new Dictionary<EnemySpawnPoint, int>(points.Length);
            for (int i = 0; i < points.Length; i++)
            {
                if (points[i] != null && !usageCounts.ContainsKey(points[i]))
                    usageCounts.Add(points[i], 0);
            }

            if (usageCounts.Count == 0)
                return;

            List<EnemyArchetype> enemies = composition.Enemies;
            int requested = EncounterPopulationProfiles.ClampToProfile(enemies.Count, populationProfile);
            if (_greedBellPressure > 1.01f)
                requested = Mathf.CeilToInt(requested * _greedBellPressure);
            requested = EncounterPopulationProfiles.ClampSpawnRequest(requested, RemainingBudgetSlots());

            for (int i = 0; i < enemies.Count && i < requested; i++)
            {
                EnemyArchetype archetype = enemies[i];
                string preferredTag = composition.GetPreferredTagFor(archetype);

                EnemySpawnPoint chosenPoint = SelectBestSpawnPoint(points, preferredTag, usageCounts);
                if (chosenPoint == null)
                    continue;

                int timesUsed = usageCounts[chosenPoint];
                usageCounts[chosenPoint] = timesUsed + 1;

                Vector3 jitter = timesUsed > 0 ? NextSeededJitter(1.4f) : Vector3.zero;
                Spawn(PrefabFor(archetype), chosenPoint.transform.position + jitter, room, runDepth);
            }
        }

        EnemySpawnPoint SelectBestSpawnPoint(
            EnemySpawnPoint[] points,
            string preferredTag,
            Dictionary<EnemySpawnPoint, int> usageCounts)
        {
            bool hasPreferredTag = !string.IsNullOrWhiteSpace(preferredTag);

            if (hasPreferredTag)
            {
                EnemySpawnPoint taggedSafe = PickLowestUsageCandidate(points, usageCounts, preferredTag, requireSafeDistance: true);
                if (taggedSafe != null)
                    return taggedSafe;

                EnemySpawnPoint taggedAny = PickLowestUsageCandidate(points, usageCounts, preferredTag, requireSafeDistance: false);
                if (taggedAny != null)
                    return taggedAny;
            }

            EnemySpawnPoint generalSafe = PickLowestUsageCandidate(points, usageCounts, null, requireSafeDistance: true);
            if (generalSafe != null)
                return generalSafe;

            return PickLowestUsageCandidate(points, usageCounts, null, requireSafeDistance: false);
        }

        EnemySpawnPoint PickLowestUsageCandidate(
            EnemySpawnPoint[] points,
            Dictionary<EnemySpawnPoint, int> usageCounts,
            string requiredTag,
            bool requireSafeDistance)
        {
            int lowestUsage = int.MaxValue;
            List<EnemySpawnPoint> bestCandidates = new List<EnemySpawnPoint>();
            bool filterByTag = !string.IsNullOrWhiteSpace(requiredTag);

            for (int i = 0; i < points.Length; i++)
            {
                EnemySpawnPoint point = points[i];
                if (point == null || !usageCounts.TryGetValue(point, out int usage))
                    continue;

                if (filterByTag && !point.HasTag(requiredTag))
                    continue;

                if (requireSafeDistance && !IsFairSpawnPoint(point))
                    continue;

                if (usage < lowestUsage)
                {
                    lowestUsage = usage;
                    bestCandidates.Clear();
                    bestCandidates.Add(point);
                }
                else if (usage == lowestUsage)
                {
                    bestCandidates.Add(point);
                }
            }

            if (bestCandidates.Count == 0)
                return null;

            if (bestCandidates.Count == 1)
                return bestCandidates[0];

            return bestCandidates[NextInt(0, bestCandidates.Count)];
        }

        bool IsFairSpawnPoint(EnemySpawnPoint point)
        {
            if (point == null)
                return false;

            if (point.RequireOffScreenSpawn)
                return point.PassesFairness(player);

            if (player == null || minPlayerSpawnClearance <= 0f)
                return true;

            float minDist = Mathf.Max(
                minPlayerSpawnClearance,
                point.ResolveMinPlayerDistance(SpawnFairnessValidator.DefaultMinPlayerDistanceMeters));
            float sqrDist = (point.transform.position - player.position).sqrMagnitude;
            return sqrDist >= (minDist * minDist);
        }

        public static bool CanRoomSupportEncounter(RoomController room, EncounterCompositionSO composition)
        {
            if (room == null || composition == null || composition.Enemies == null || composition.Enemies.Count == 0)
                return false;

            EnemySpawnPoint[] points = room.SpawnPoints;
            if (points == null || points.Length == 0)
                return false;

            return composition.Enemies.Count <= points.Length * 2;
        }

        void TrackExisting(RoomController room, int runDepth)
        {
            Health[] healths = room.GetComponentsInChildren<Health>(true);
            for (int i = 0; i < healths.Length; i++)
            {
                Health health = healths[i];
                if (health == null || health.CompareTag("Player") || !health.gameObject.activeInHierarchy || health.IsDead)
                    continue;

                if (!EnemySpawnBudget.TryAuthorizeStatic(out _))
                    break;

                if (!EnemySpawnBudget.TryRegisterStatic(health.gameObject))
                    continue;

                _alive.Add(health);

                EnemyBrain brain = health.GetComponent<EnemyBrain>();
                if (brain != null)
                {
                    brain.Bind(brain.Definition, player, _projectilePool);
                    ApplyRoomAndProgressionModifiers(brain, room, runDepth);
                }
            }

            VerifyEncounterHasEnemies();
        }

        GameObject PrefabFor(EnemyArchetype archetype)
        {
            switch (archetype)
            {
                case EnemyArchetype.Skirmisher:
                    return skirmisherPrefab != null ? skirmisherPrefab : meleePrefab;
                case EnemyArchetype.Ranged:
                case EnemyArchetype.Ranger:
                    return rangedPrefab;
                case EnemyArchetype.Controller:
                    return controllerPrefab != null ? controllerPrefab : rangedPrefab;
                case EnemyArchetype.Elite:
                case EnemyArchetype.Bulwark:
                    return elitePrefab != null ? elitePrefab : meleePrefab;
                case EnemyArchetype.Boss:
                    return bossPrefab != null ? bossPrefab : (elitePrefab != null ? elitePrefab : meleePrefab);
                default:
                    return meleePrefab;
            }
        }

        public GameObject PrefabForRoster(EnemyRosterArchetype roster)
        {
            switch (roster)
            {
                case EnemyRosterArchetype.Charger:
                    return skirmisherPrefab != null ? skirmisherPrefab : meleePrefab;
                case EnemyRosterArchetype.Ranged:
                    return rangedPrefab;
                case EnemyRosterArchetype.EliteTank:
                    return elitePrefab != null ? elitePrefab : meleePrefab;
                case EnemyRosterArchetype.Boss:
                    return bossPrefab != null ? bossPrefab : elitePrefab;
                default:
                    return meleePrefab;
            }
        }

        bool Spawn(GameObject prefab, Vector3 rawPosition, RoomController room, int runDepth)
        {
            if (prefab == null)
                return false;

            if (!EnemySpawnBudget.TryAuthorizeStatic(out string reject))
            {
                if (!string.IsNullOrEmpty(reject))
                    Debug.LogWarning($"[EncounterDirector] {reject}", this);
                return false;
            }

            Vector3 spawnPosition = rawPosition;
            if (NavMesh.SamplePosition(rawPosition, out NavMeshHit hit, navMeshSampleRadius, NavMesh.AllAreas))
                spawnPosition = hit.position;

            GameObject instance = AcquireInstance(prefab, spawnPosition);
            if (instance == null)
                return false;

            if (!EnemySpawnBudget.TryRegisterStatic(instance))
            {
                ReleaseInstance(instance);
                return false;
            }

            EnemyBrain brain = instance.GetComponent<EnemyBrain>();
            Health health = instance.GetComponent<Health>();

            if (brain != null)
            {
                brain.Bind(brain.Definition, player, _projectilePool);
                ApplyRoomAndProgressionModifiers(brain, room, runDepth);
            }

            if (health != null && !_alive.Contains(health))
                _alive.Add(health);

            SpawnFairnessValidator.BeginSpawnLifecycle(instance);
            return true;
        }

        GameObject AcquireInstance(GameObject prefab, Vector3 spawnPosition)
        {
            if (_enemyPool != null)
                return _enemyPool.Get(prefab, spawnPosition, Quaternion.identity);

            if (PoolManager.Instance != null)
                return PoolManager.Instance.Get(prefab, spawnPosition, Quaternion.identity);

            return Instantiate(prefab, spawnPosition, Quaternion.identity);
        }

        void ReleaseInstance(GameObject instance)
        {
            if (instance == null)
                return;

            if (_enemyPool != null)
                _enemyPool.Release(instance);
            else if (PoolManager.Instance != null)
                PoolManager.Instance.Release(instance);
            else
                Destroy(instance);
        }

        void ApplyRoomAndProgressionModifiers(EnemyBrain brain, RoomController room, int runDepth)
        {
            if (brain == null)
                return;

            if (room != null && room.ActiveRoomModifier != null && room.ActiveRoomModifier.ApplyEnemyModifierToAll)
                brain.AddModifier(EnemyModifierSO.CreateRuntime(room.ActiveRoomModifier.InjectedEnemyModifier));

            if (runDepth >= 2)
            {
                float chance = Mathf.Min(0.75f, (runDepth - 1) * 0.25f);
                if (NextDouble() < chance)
                {
                    EnemyModifierType[] scalingPool =
                    {
                        EnemyModifierType.Swift,
                        EnemyModifierType.Aggressive,
                        EnemyModifierType.Tactical,
                        EnemyModifierType.Armored
                    };
                    EnemyModifierType rolled = scalingPool[NextInt(0, scalingPool.Length)];
                    brain.AddModifier(EnemyModifierSO.CreateRuntime(rolled));
                }
            }
        }

        void VerifyEncounterHasEnemies()
        {
            if (_running && _alive.Count == 0)
                CompleteEncounter();
        }

        public void CompleteEncounter()
        {
            _running = false;
            RoomController clearedRoom = _activeRoom;
            _activeRoom = null;
            GameEvents.RaiseRoomCleared(clearedRoom);
        }

        void HandleEntityDied(Health health)
        {
            if (!_running || health == null)
                return;

            if (!_alive.Remove(health))
                return;

            EnemySpawnBudget.ReleaseStatic(health.gameObject);
            _alive.RemoveAll(h => h == null || h.IsDead || !h.gameObject.activeInHierarchy);

            if (_alive.Count == 0)
                CompleteEncounter();
        }

        public void ClearTracking()
        {
            for (int i = 0; i < _alive.Count; i++)
            {
                if (_alive[i] != null)
                    EnemySpawnBudget.ReleaseStatic(_alive[i].gameObject);
            }

            _alive.Clear();
            _activeRoom = null;
            _running = false;
        }

        public void ImportPrefabBindings(
            GameObject melee,
            GameObject skirmisher,
            GameObject ranged,
            GameObject elite,
            GameObject controller,
            GameObject boss,
            Transform playerTransform,
            bool usePool)
        {
            meleePrefab = melee;
            skirmisherPrefab = skirmisher;
            rangedPrefab = ranged;
            elitePrefab = elite;
            controllerPrefab = controller;
            bossPrefab = boss;
            if (playerTransform != null)
                player = playerTransform;
            spawnFromPool = usePool;
        }

        static int RemainingBudgetSlots()
        {
            if (EnemySpawnBudget.Instance == null)
                return EncounterPopulationProfiles.AbsoluteActiveCap;
            return EnemySpawnBudget.Instance.RemainingEnemySlots;
        }

        Vector3 NextSeededJitter(float radius)
        {
            double angle = NextDouble() * Mathf.PI * 2f;
            float dist = Mathf.Sqrt((float)NextDouble()) * radius;
            return new Vector3(Mathf.Cos((float)angle) * dist, 0f, Mathf.Sin((float)angle) * dist);
        }

        double NextDouble()
        {
            if (_rng == null)
                _rng = new System.Random(System.Environment.TickCount);
            return _rng.NextDouble();
        }

        int NextInt(int minInclusive, int maxExclusive)
        {
            if (_rng == null)
                _rng = new System.Random(System.Environment.TickCount);
            return _rng.Next(minInclusive, maxExclusive);
        }
    }
}

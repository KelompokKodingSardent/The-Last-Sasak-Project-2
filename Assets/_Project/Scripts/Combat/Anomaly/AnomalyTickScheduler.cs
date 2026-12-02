using System.Collections.Generic;
using TheLastSasak.Data;
using TheLastSasak.Enemy.Combat;
using TheLastSasak.World.Spatial;
using UnityEngine;

namespace TheLastSasak.Combat
{
    /// <summary>
    /// Schedules Anomaly DoT / Petir chain ticks (Re-make §16.2 / T-62).
    /// All HP writes route through <see cref="DamageResolver"/>. Petir proximity uses
    /// <see cref="SpatialGrid2D"/>; bounce uniqueness uses <see cref="AttackHitRegistry.Shared"/>.
    /// Independent DoTs continue after Disorder until their own expiration (§16.3 step 8).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AnomalyTickScheduler : MonoBehaviour
    {
        public static AnomalyTickScheduler Instance { get; private set; }

        const float BaraTickIntervalSeconds = 1f;

        [SerializeField] LayerMask enemyMask = ~0;
        [SerializeField] bool preferCombatDirectorRegistry = true;

        readonly SpatialGrid2D _petirGrid = SpatialGrid2D.CreateForPetirChain();
        readonly Dictionary<int, GameObject> _gridIdToTarget = new Dictionary<int, GameObject>(64);
        readonly List<SpatialQueryHit> _petirHits = new List<SpatialQueryHit>(8);
        readonly List<BaraDotState> _baraDots = new List<BaraDotState>(32);
        readonly List<int> _baraRemoveScratch = new List<int>(8);
        readonly Collider[] _overlapScratch = new Collider[48];

        struct BaraDotState
        {
            public EntityRuntimeToken Token;
            public GameObject Target;
            public GameObject Instigator;
            public float DamagePerSecond;
            public float EndsAt;
            public float NextTickAt;
            public int SourceId;
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        void Update()
        {
            TickBaraDots();
        }

        /// <summary>
        /// §16.2 Bara — 6 HP/s for 4.0s, does not stack. Existing DoT is left running.
        /// </summary>
        public bool TryScheduleBaraDot(
            GameObject target,
            AnomalyDefinitionSO definition,
            GameObject instigator,
            float damagePerSecond = -1f,
            float durationSeconds = -1f)
        {
            if (target == null)
                return false;

            EntityRuntimeToken token = AttackHitRegistry.ResolveTargetToken(target);
            if (HasActiveBaraDot(token, target))
                return false;

            float dps = damagePerSecond >= 0f
                ? damagePerSecond
                : (definition != null
                    ? definition.BaraDamagePerSecond
                    : CombatTaxonomy.BaraDamagePerSecond);
            float duration = durationSeconds >= 0f
                ? durationSeconds
                : (definition != null
                    ? definition.BaraDurationSeconds
                    : CombatTaxonomy.BaraDurationSeconds);

            if (dps <= 0f || duration <= 0f)
                return false;

            float now = Time.time;
            _baraDots.Add(new BaraDotState
            {
                Token = token,
                Target = target,
                Instigator = instigator,
                DamagePerSecond = dps,
                EndsAt = now + duration,
                NextTickAt = now + BaraTickIntervalSeconds,
                SourceId = target.GetInstanceID()
            });
            return true;
        }

        public bool HasActiveBaraDot(EntityRuntimeToken token, GameObject target)
        {
            for (int i = 0; i < _baraDots.Count; i++)
            {
                BaraDotState dot = _baraDots[i];
                if (dot.Target == null)
                    continue;
                if (Time.time >= dot.EndsAt)
                    continue;

                if (token.IsValid && dot.Token.IsValid && dot.Token == token)
                    return true;
                if (target != null && dot.SourceId == target.GetInstanceID())
                    return true;
            }

            return false;
        }

        /// <summary>
        /// §16.2 Petir — chain lightning to max 4 nearby targets in 4.5 m with 20% reduction per bounce.
        /// </summary>
        public int ExecutePetirChain(
            GameObject originTarget,
            AnomalyDefinitionSO definition,
            GameObject instigator,
            float baseDamage)
        {
            if (originTarget == null || baseDamage <= 0f)
                return 0;

            int maxTargets = definition != null
                ? Mathf.Max(0, definition.PetirMaxTargets)
                : CombatTaxonomy.PetirMaxTargets;
            float radius = definition != null
                ? definition.PetirSearchRadiusMeters
                : CombatTaxonomy.PetirSearchRadiusMeters;
            float reduction = definition != null
                ? definition.PetirDamageReductionPerBounce
                : CombatTaxonomy.PetirDamageReductionPerBounce;

            if (maxTargets <= 0 || radius <= 0f)
                return 0;

            RebuildPetirGrid();

            int originId = ResolveSpatialId(originTarget);
            Vector3 origin = originTarget.transform.position;
            _petirHits.Clear();
            _petirGrid.QueryPetirChainTargets(origin, _petirHits, originId, radius, maxTargets);

            AttackInstanceId attackId = AttackInstanceId.Next();
            int applied = 0;

            for (int bounce = 0; bounce < _petirHits.Count; bounce++)
            {
                SpatialQueryHit hit = _petirHits[bounce];
                if (!_gridIdToTarget.TryGetValue(hit.Id, out GameObject target) || target == null)
                    continue;

                EntityRuntimeToken token = AttackHitRegistry.ResolveTargetToken(target);
                if (token.IsValid && !AttackHitRegistry.Shared.TryRegisterHit(attackId, token))
                    continue;

                float factor = CombatTaxonomy.GetPetirBounceDamageMultiplier(bounce);
                if (definition != null)
                    factor = definition.ComputePetirBounceDamageFactor(bounce);
                else if (reduction > 0f && bounce > 0)
                    factor = Mathf.Pow(1f - reduction, bounce);

                float damage = baseDamage * factor;
                if (damage <= 0f)
                    continue;

                DamageInfo info = BuildAnomalyDerivedDamage(damage, instigator);
                ResolveAnomalyDamage(target, info);
                applied++;
            }

            AttackHitRegistry.Shared.ClearAttack(attackId);
            return applied;
        }

        /// <summary>Cancel all scheduled Bara DoTs for a pooled / despawned actor (§42.3).</summary>
        public void CancelAllForTarget(GameObject target)
        {
            if (target == null)
                return;

            EntityRuntimeToken token = AttackHitRegistry.ResolveTargetToken(target);
            int sourceId = target.GetInstanceID();

            for (int i = _baraDots.Count - 1; i >= 0; i--)
            {
                BaraDotState dot = _baraDots[i];
                bool match = dot.SourceId == sourceId
                             || (token.IsValid && dot.Token.IsValid && dot.Token.ActorId == token.ActorId)
                             || ReferenceEquals(dot.Target, target);
                if (match)
                    _baraDots.RemoveAt(i);
            }
        }

        public void CancelAllForActor(uint actorId)
        {
            if (actorId == 0u)
                return;

            for (int i = _baraDots.Count - 1; i >= 0; i--)
            {
                if (_baraDots[i].Token.ActorId == actorId)
                    _baraDots.RemoveAt(i);
            }
        }

        public void CancelAll()
        {
            _baraDots.Clear();
        }

        void TickBaraDots()
        {
            if (_baraDots.Count == 0)
                return;

            float now = Time.time;
            _baraRemoveScratch.Clear();

            for (int i = 0; i < _baraDots.Count; i++)
            {
                BaraDotState dot = _baraDots[i];
                if (dot.Target == null || now >= dot.EndsAt)
                {
                    _baraRemoveScratch.Add(i);
                    continue;
                }

                if (now < dot.NextTickAt)
                    continue;

                // Keep cadence even if a frame hitch delays the tick.
                while (dot.NextTickAt <= now && dot.NextTickAt <= dot.EndsAt + 0.0001f)
                {
                    DamageInfo info = BuildAnomalyDerivedDamage(dot.DamagePerSecond, dot.Instigator);
                    ResolveAnomalyDamage(dot.Target, info);
                    dot.NextTickAt += BaraTickIntervalSeconds;
                }

                _baraDots[i] = dot;
                if (dot.NextTickAt > dot.EndsAt + BaraTickIntervalSeconds)
                    _baraRemoveScratch.Add(i);
            }

            for (int i = _baraRemoveScratch.Count - 1; i >= 0; i--)
                _baraDots.RemoveAt(_baraRemoveScratch[i]);
        }

        void RebuildPetirGrid()
        {
            _petirGrid.Clear();
            _gridIdToTarget.Clear();

            if (preferCombatDirectorRegistry && CombatDirector.Instance != null)
            {
                IReadOnlyList<EnemyBrain> enemies = CombatDirector.Instance.ActiveEnemies;
                for (int i = 0; i < enemies.Count; i++)
                {
                    EnemyBrain brain = enemies[i];
                    if (brain == null || !brain.isActiveAndEnabled)
                        continue;
                    if (!IsLivingEnemy(brain.gameObject))
                        continue;
                    RegisterPetirCandidate(brain.gameObject);
                }

                if (_gridIdToTarget.Count > 0)
                    return;
            }

            EnemyHealthPoise[] poiseTargets =
                FindObjectsByType<EnemyHealthPoise>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < poiseTargets.Length; i++)
            {
                EnemyHealthPoise health = poiseTargets[i];
                if (health == null || !IsLivingEnemy(health.gameObject))
                    continue;
                RegisterPetirCandidate(health.gameObject);
            }
        }

        void RegisterPetirCandidate(GameObject target)
        {
            int id = ResolveSpatialId(target);
            if (_gridIdToTarget.ContainsKey(id))
                return;

            _gridIdToTarget[id] = target;
            _petirGrid.Insert(id, target.transform.position);
        }

        static int ResolveSpatialId(GameObject target)
        {
            EntityRuntimeToken token = AttackHitRegistry.ResolveTargetToken(target);
            if (token.IsValid)
                return unchecked((int)token.ActorId);

            return target.GetInstanceID();
        }

        static bool IsLivingEnemy(GameObject go)
        {
            if (go == null || !go.activeInHierarchy)
                return false;

            EnemyHealthPoise poise = go.GetComponentInParent<EnemyHealthPoise>();
            if (poise != null)
                return poise.CurrentHealth > 0f;

            Health health = go.GetComponentInParent<Health>();
            return health != null && health.CurrentHealth > 0f;
        }

        static DamageInfo BuildAnomalyDerivedDamage(float amount, GameObject instigator)
        {
            DamageInfo info = DamageInfo.Create(amount, instigator, canBeParried: false);
            info.HasThreatClass = true;
            info.ThreatClass = AttackThreatClass.UnparryableAttack;
            info.AnomalyElementToApply = AnomalyElement.None;
            info.SkipAnomalyMarkProcessing = true;
            info.IgnoresShield = false;
            return info;
        }

        static void ResolveAnomalyDamage(GameObject target, DamageInfo info)
        {
            if (DamageResolver.Instance != null)
            {
                DamageResolver.Instance.Resolve(target, info);
                return;
            }

            if (CombatSystem.Instance != null)
                CombatSystem.Instance.ApplyDamage(target, info);
        }

        /// <summary>
        /// Optional Physics fallback when spatial registry is empty (scene without CombatDirector).
        /// </summary>
        public int QueryEnemiesInRadiusFallback(Vector3 origin, float radius, List<GameObject> results, int maxResults)
        {
            if (results == null)
                return 0;

            results.Clear();
            int count = Physics.OverlapSphereNonAlloc(
                origin, radius, _overlapScratch, enemyMask, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count && results.Count < maxResults; i++)
            {
                Collider col = _overlapScratch[i];
                if (col == null)
                    continue;
                GameObject root = col.transform.root != null
                    ? col.transform.root.gameObject
                    : col.gameObject;
                if (!IsLivingEnemy(root))
                    continue;
                if (results.Contains(root))
                    continue;
                results.Add(root);
            }

            return results.Count;
        }
    }
}

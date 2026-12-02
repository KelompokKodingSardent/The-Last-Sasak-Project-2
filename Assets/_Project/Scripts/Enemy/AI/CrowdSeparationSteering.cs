using System.Collections.Generic;
using TheLastSasak.Data;
using UnityEngine;
using UnityEngine.AI;

namespace TheLastSasak.Enemy.AI
{
    /// <summary>
    /// Soft crowd-separation owner for ordinary enemies (Re-make §2.3 / §45.4 / T-78).
    /// Prevents permanent body trapping at ~30 ordinary enemies. Never deals damage —
    /// body colliders remain non-damaging (§2.3). Elite/Boss skip neighbor soft-push.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(EnemyMovement))]
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class CrowdSeparationSteering : MonoBehaviour
    {
        public const float RemakeNeighborSeparationRadiusMeters = 1.45f;
        public const float RemakeNeighborSeparationStrength = 3.2f;
        public const float RemakeNeighborMaxPushMetersPerSecond = 2.4f;
        public const float RemakePlayerSeparationRadiusMeters =
            EnemyMovement.RemakePlayerSoftSeparationRadiusMeters;
        public const float RemakePlayerSeparationStrength =
            EnemyMovement.RemakePlayerSoftSeparationStrength;
        public const int RemakeOverlapBufferSize = 24;

        [Header("Neighbor Soft Separation (§2.3 / §45.4)")]
        [SerializeField] private float neighborRadius = RemakeNeighborSeparationRadiusMeters;
        [SerializeField] private float neighborStrength = RemakeNeighborSeparationStrength;
        [SerializeField] private float neighborMaxPushMetersPerSecond = RemakeNeighborMaxPushMetersPerSecond;
        [SerializeField] private LayerMask enemyMask = ~0;

        [Header("Player Soft Separation")]
        [SerializeField] private float playerRadius = RemakePlayerSeparationRadiusMeters;
        [SerializeField] private float playerStrength = RemakePlayerSeparationStrength;
        [SerializeField] private bool separateFromPlayer = true;

        [Header("Crowd Fairness")]
        [SerializeField] private bool enabledForOrdinaryOnly = true;
        [SerializeField] private bool usePhysicsNeighborQuery = true;
        [Tooltip("Stagger physics queries across frames for 30-enemy crowds.")]
        [SerializeField] private int physicsQueryStride = 2;

        EnemyMovement _movement;
        EnemyBrain _brain;
        EnemyDefinitionSO _definition;
        readonly Collider[] _overlapBuffer = new Collider[RemakeOverlapBufferSize];
        readonly List<EnemyBrain> _scratchNeighbors = new List<EnemyBrain>(RemakeOverlapBufferSize);
        int _frameOffset;

        public float NeighborRadius
        {
            get => neighborRadius;
            set => neighborRadius = Mathf.Max(0.1f, value);
        }

        public float NeighborStrength
        {
            get => neighborStrength;
            set => neighborStrength = Mathf.Max(0f, value);
        }

        public float PlayerRadius
        {
            get => playerRadius;
            set => playerRadius = Mathf.Max(0.1f, value);
        }

        public float PlayerStrength
        {
            get => playerStrength;
            set => playerStrength = Mathf.Max(0f, value);
        }

        void Awake()
        {
            _movement = GetComponent<EnemyMovement>();
            _brain = GetComponent<EnemyBrain>();
            _frameOffset = Mathf.Abs(GetInstanceID()) % Mathf.Max(1, physicsQueryStride);
            ApplyDefinitionDefaults();
        }

        void OnEnable()
        {
            ApplyDefinitionDefaults();
        }

        /// <summary>Pull radii/strength from <see cref="EnemyDefinitionSO"/> when present.</summary>
        public void ApplyDefinitionDefaults()
        {
            if (_brain == null)
                _brain = GetComponent<EnemyBrain>();
            _definition = _brain != null ? _brain.Definition : null;
            if (_definition == null)
                return;

            if (_definition.SeparationRadius > 0.1f)
                neighborRadius = _definition.SeparationRadius;
            if (_definition.SeparationStrength > 0.01f)
                neighborStrength = _definition.SeparationStrength;
        }

        void LateUpdate()
        {
            Tick(Time.deltaTime);
        }

        public void Tick(float dt)
        {
            if (!isActiveAndEnabled || _movement == null || dt <= 0f)
                return;

            if (_brain != null &&
                (_brain.CurrentState == EnemyBrainState.Dead ||
                 _brain.CurrentState == EnemyBrainState.Staggered))
                return;

            if (enabledForOrdinaryOnly && IsEliteOrBoss())
                return;

            if (_movement.IsLunging)
                return;

            bool runPhysicsThisFrame = !usePhysicsNeighborQuery
                || ((Time.frameCount + _frameOffset) % Mathf.Max(1, physicsQueryStride) == 0);

            IReadOnlyList<EnemyBrain> neighbors = null;
            if (runPhysicsThisFrame && usePhysicsNeighborQuery)
                neighbors = QueryLocalNeighbors();
            else if (CombatDirector.Instance != null)
                neighbors = CombatDirector.Instance.ActiveEnemies;

            Transform player = ResolvePlayer();
            if (separateFromPlayer && player != null)
            {
                _movement.ApplySoftCrowdSeparation(
                    neighbors,
                    neighborRadius,
                    neighborStrength,
                    player.position,
                    playerRadius,
                    playerStrength,
                    dt,
                    neighborMaxPushMetersPerSecond);
            }
            else if (neighbors != null)
            {
                _movement.ApplyNeighborSeparation(
                    neighbors,
                    neighborRadius,
                    neighborStrength,
                    dt,
                    neighborMaxPushMetersPerSecond);
            }
        }

        IReadOnlyList<EnemyBrain> QueryLocalNeighbors()
        {
            _scratchNeighbors.Clear();
            int count = Physics.OverlapSphereNonAlloc(
                transform.position,
                neighborRadius,
                _overlapBuffer,
                enemyMask,
                QueryTriggerInteraction.Ignore);

            for (int i = 0; i < count; i++)
            {
                Collider col = _overlapBuffer[i];
                if (col == null)
                    continue;

                EnemyBrain other = col.GetComponentInParent<EnemyBrain>();
                if (other == null || other.gameObject == gameObject)
                    continue;
                if (other.CurrentState == EnemyBrainState.Dead)
                    continue;

                _scratchNeighbors.Add(other);
            }

            return _scratchNeighbors;
        }

        bool IsEliteOrBoss()
        {
            if (_brain != null && _brain.IsEliteOrBoss)
                return true;
            if (_definition != null &&
                (_definition.RemakeRosterArchetype == EnemyRosterArchetype.EliteTank ||
                 _definition.RemakeRosterArchetype == EnemyRosterArchetype.Boss ||
                 _definition.IsEliteOrBoss))
                return true;
            return false;
        }

        static Transform ResolvePlayer()
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            return player != null ? player.transform : null;
        }
    }
}

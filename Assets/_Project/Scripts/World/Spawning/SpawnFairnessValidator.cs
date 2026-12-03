using UnityEngine;
using UnityEngine.AI;

namespace TheLastSasak.World.Spawning
{
    /// <summary>
    /// Off-screen spawn fairness (Re-make §24.1–24.3 / §45.4).
    /// Candidates must pass minimum player distance AND camera viewport exclusion with margin.
    /// Also owns spawn VFX (0.50s) + Spawn Grace (0.60s: no tokens / projectiles / damage).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SpawnFairnessValidator : MonoBehaviour
    {
        public const float DefaultMinPlayerDistanceMeters = 11.0f;
        public const float DefaultViewportMargin = 0.08f;
        public const float SpawnVisualDurationSeconds = 0.50f;
        public const float SpawnGraceDurationSeconds = 0.60f;
        public const int DefaultCandidateAttempts = 12;

        public static SpawnFairnessValidator Instance { get; private set; }

        [SerializeField] private Camera gameplayCamera;
        [SerializeField] private float minPlayerDistanceMeters = DefaultMinPlayerDistanceMeters;
        [SerializeField] private float viewportMargin = DefaultViewportMargin;
        [SerializeField] private Color spawnIndicatorColor = new Color(1f, 0.25f, 0.12f, 0.85f);
        [SerializeField] private float spawnIndicatorHeight = 1.8f;

        public float MinPlayerDistanceMeters => Mathf.Max(0.1f, minPlayerDistanceMeters);
        public float ViewportMargin => Mathf.Max(0f, viewportMargin);

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            if (gameplayCamera == null)
                gameplayCamera = Camera.main;
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void SetGameplayCamera(Camera camera)
        {
            gameplayCamera = camera;
        }

        public static bool IsEnemyInSpawnGrace(Component enemy)
        {
            if (enemy == null)
                return false;

            EnemySpawnLifecycle life = enemy.GetComponent<EnemySpawnLifecycle>();
            if (life == null)
                life = enemy.GetComponentInParent<EnemySpawnLifecycle>();
            return life != null && life.IsInSpawnGrace;
        }

        public static bool TryAuthorizeCombatAction(Component enemy, out string rejectReason)
        {
            if (IsEnemyInSpawnGrace(enemy))
            {
                rejectReason = "Spawn grace active — tokens/projectiles/damage blocked (§24.2).";
                return false;
            }

            rejectReason = null;
            return true;
        }

        public bool ValidateCandidate(
            Vector3 worldPosition,
            Transform player,
            Collider spawnBounds = null,
            float? minDistanceOverride = null)
        {
            return ValidateCandidate(
                worldPosition,
                player,
                ResolveCamera(),
                spawnBounds,
                minDistanceOverride ?? MinPlayerDistanceMeters,
                ViewportMargin,
                out _);
        }

        public bool ValidateCandidate(
            Vector3 worldPosition,
            Transform player,
            Camera camera,
            Collider spawnBounds,
            float minDistanceMeters,
            float margin,
            out string rejectReason)
        {
            if (player == null)
            {
                rejectReason = "Player transform missing.";
                return false;
            }

            float minDist = Mathf.Max(0.1f, minDistanceMeters);
            Vector3 flatPlayer = player.position;
            flatPlayer.y = worldPosition.y;
            float sqr = (worldPosition - flatPlayer).sqrMagnitude;
            if (sqr < minDist * minDist)
            {
                rejectReason = $"Inside min player distance ({minDist:0.0}m).";
                return false;
            }

            Camera cam = camera != null ? camera : ResolveCamera();
            if (cam == null)
            {
                // Fail-closed on visibility when no camera — distance alone is insufficient (§24.1).
                rejectReason = "Gameplay camera missing for viewport exclusion.";
                return false;
            }

            if (IsInsideViewportWithMargin(worldPosition, cam, margin, spawnBounds))
            {
                rejectReason = "Inside camera viewport (with safety margin).";
                return false;
            }

            rejectReason = null;
            return true;
        }

        public bool TryFindFairPosition(
            Vector3 desired,
            Transform player,
            float sampleRadius,
            out Vector3 fairPosition,
            Collider spawnBounds = null,
            float? minDistanceOverride = null,
            int attempts = DefaultCandidateAttempts)
        {
            fairPosition = desired;
            float minDist = minDistanceOverride ?? MinPlayerDistanceMeters;
            Camera cam = ResolveCamera();

            if (ValidateCandidate(desired, player, cam, spawnBounds, minDist, ViewportMargin, out _))
            {
                if (NavMesh.SamplePosition(desired, out NavMeshHit hit, Mathf.Max(0.5f, sampleRadius), NavMesh.AllAreas))
                {
                    fairPosition = hit.position;
                    return true;
                }
            }

            float ringMin = Mathf.Max(minDist, 1f);
            float ringMax = Mathf.Max(ringMin + 1f, sampleRadius > 0f ? sampleRadius : ringMin + 6f);

            for (int i = 0; i < Mathf.Max(1, attempts); i++)
            {
                Vector2 dir = Random.insideUnitCircle;
                if (dir.sqrMagnitude < 0.001f)
                    dir = Vector2.right;
                dir.Normalize();

                float dist = Random.Range(ringMin, ringMax);
                Vector3 candidate = (player != null ? player.position : desired) +
                    new Vector3(dir.x, 0f, dir.y) * dist;
                candidate.y = desired.y;

                if (!NavMesh.SamplePosition(candidate, out NavMeshHit navHit, 3f, NavMesh.AllAreas))
                    continue;

                candidate = navHit.position;
                if (!ValidateCandidate(candidate, player, cam, spawnBounds, minDist, ViewportMargin, out _))
                    continue;

                fairPosition = candidate;
                return true;
            }

            return false;
        }

        public static EnemySpawnLifecycle BeginSpawnLifecycle(GameObject enemy, Color? indicatorColor = null, float indicatorHeight = 1.8f)
        {
            if (enemy == null)
                return null;

            EnemySpawnLifecycle life = enemy.GetComponent<EnemySpawnLifecycle>();
            if (life == null)
                life = enemy.AddComponent<EnemySpawnLifecycle>();

            Color color = indicatorColor ??
                (Instance != null
                    ? Instance.spawnIndicatorColor
                    : new Color(1f, 0.25f, 0.12f, 0.85f));
            float height = Instance != null ? Instance.spawnIndicatorHeight : indicatorHeight;
            life.Begin(SpawnGraceDurationSeconds, SpawnVisualDurationSeconds, color, height);
            return life;
        }

        public static bool IsInsideViewportWithMargin(
            Vector3 worldPosition,
            Camera camera,
            float margin,
            Collider spawnBounds)
        {
            if (camera == null)
                return true;

            if (IsViewportPointVisible(camera.WorldToViewportPoint(worldPosition), margin))
                return true;

            if (spawnBounds == null)
                return false;

            Bounds b = spawnBounds.bounds;
            Vector3[] corners =
            {
                new Vector3(b.min.x, b.min.y, b.min.z),
                new Vector3(b.min.x, b.min.y, b.max.z),
                new Vector3(b.min.x, b.max.y, b.min.z),
                new Vector3(b.min.x, b.max.y, b.max.z),
                new Vector3(b.max.x, b.min.y, b.min.z),
                new Vector3(b.max.x, b.min.y, b.max.z),
                new Vector3(b.max.x, b.max.y, b.min.z),
                new Vector3(b.max.x, b.max.y, b.max.z),
                b.center
            };

            for (int i = 0; i < corners.Length; i++)
            {
                if (IsViewportPointVisible(camera.WorldToViewportPoint(corners[i]), margin))
                    return true;
            }

            return false;
        }

        static bool IsViewportPointVisible(Vector3 viewport, float margin)
        {
            if (viewport.z < 0f)
                return false;

            float m = Mathf.Max(0f, margin);
            return viewport.x >= -m && viewport.x <= 1f + m &&
                   viewport.y >= -m && viewport.y <= 1f + m;
        }

        Camera ResolveCamera()
        {
            if (gameplayCamera != null)
                return gameplayCamera;
            gameplayCamera = Camera.main;
            return gameplayCamera;
        }
    }
}

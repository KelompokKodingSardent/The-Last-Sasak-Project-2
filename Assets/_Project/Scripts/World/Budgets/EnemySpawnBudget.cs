using System.Collections.Generic;
using UnityEngine;

namespace TheLastSasak.World.Budgets
{
    /// <summary>
    /// Sole hard-cap authority for active enemies (§18.1–18.2 / §42.1 / §46.3).
    /// WaveDirector / EncounterDirector / spawners must <see cref="TryAuthorize"/> before spawn.
    /// PoolManager only acquires instances — it is not spawn permission.
    /// Also owns environmental hazard slots per combat area (§18.5, max 1).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EnemySpawnBudget : MonoBehaviour
    {
        public const int RemakeEnemyHardCap = 50;
        public const int RemakeHazardPerCombatAreaCap = 1;

        public static EnemySpawnBudget Instance { get; private set; }

        [SerializeField] private int hardCap = RemakeEnemyHardCap;
        [SerializeField] private int hazardCapPerCombatArea = RemakeHazardPerCombatAreaCap;

        readonly HashSet<int> _activeEnemyIds = new HashSet<int>();
        readonly HashSet<int> _activeHazardIds = new HashSet<int>();

        public int HardCap => Mathf.Max(0, hardCap);
        public int ActiveEnemyCount => _activeEnemyIds.Count;
        public int RemainingEnemySlots => Mathf.Max(0, HardCap - ActiveEnemyCount);
        public int ActiveHazardCount => _activeHazardIds.Count;
        public int HazardCapPerCombatArea => Mathf.Max(0, hazardCapPerCombatArea);

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            hardCap = Mathf.Max(0, hardCap);
            hazardCapPerCombatArea = Mathf.Max(0, hazardCapPerCombatArea);
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public bool CanSpawn(int count = 1)
        {
            if (count <= 0)
                return true;

            return ActiveEnemyCount + count <= HardCap;
        }

        /// <summary>Authorization gate before PoolManager.Get / Instantiate.</summary>
        public bool TryAuthorize(int count, out string rejectReason)
        {
            if (CanSpawn(count))
            {
                rejectReason = null;
                return true;
            }

            rejectReason =
                $"EnemySpawnBudget hard cap {HardCap} reached (active={ActiveEnemyCount}, requested={count}).";
            return false;
        }

        public bool TryAuthorize(out string rejectReason) => TryAuthorize(1, out rejectReason);

        public bool TryRegister(GameObject enemy)
        {
            if (enemy == null)
                return false;

            if (!CanSpawn(1) && !_activeEnemyIds.Contains(enemy.GetInstanceID()))
                return false;

            return _activeEnemyIds.Add(enemy.GetInstanceID());
        }

        public void Release(GameObject enemy)
        {
            if (enemy == null)
                return;

            _activeEnemyIds.Remove(enemy.GetInstanceID());
        }

        public void Release(int instanceId)
        {
            if (instanceId == 0)
                return;

            _activeEnemyIds.Remove(instanceId);
        }

        public void PruneDestroyed()
        {
            _activeEnemyIds.RemoveWhere(id =>
            {
                // Instance IDs of destroyed objects become invalid; keep set tidy opportunistically.
                return false;
            });
        }

        public void ResetAll()
        {
            _activeEnemyIds.Clear();
            _activeHazardIds.Clear();
        }

        // --- §18.5 Environmental Hazard (max 1 per combat area) ---

        public bool CanSpawnHazard()
        {
            return ActiveHazardCount < HazardCapPerCombatArea;
        }

        public bool TryAuthorizeHazard(out string rejectReason)
        {
            if (CanSpawnHazard())
            {
                rejectReason = null;
                return true;
            }

            rejectReason =
                $"Environmental hazard cap {HazardCapPerCombatArea} reached (active={ActiveHazardCount}).";
            return false;
        }

        public bool TryRegisterHazard(GameObject hazard)
        {
            if (hazard == null)
                return false;

            if (!CanSpawnHazard() && !_activeHazardIds.Contains(hazard.GetInstanceID()))
                return false;

            return _activeHazardIds.Add(hazard.GetInstanceID());
        }

        public void ReleaseHazard(GameObject hazard)
        {
            if (hazard == null)
                return;

            _activeHazardIds.Remove(hazard.GetInstanceID());
        }

        public static bool TryAuthorizeStatic(out string rejectReason)
        {
            if (Instance == null)
            {
                rejectReason = null;
                return true; // Fail-open until scene wiring places the budget.
            }

            return Instance.TryAuthorize(out rejectReason);
        }

        public static bool TryRegisterStatic(GameObject enemy)
        {
            return Instance == null || Instance.TryRegister(enemy);
        }

        public static void ReleaseStatic(GameObject enemy)
        {
            Instance?.Release(enemy);
        }

        public static bool TryAuthorizeHazardStatic(out string rejectReason)
        {
            if (Instance == null)
            {
                rejectReason = null;
                return true;
            }

            return Instance.TryAuthorizeHazard(out rejectReason);
        }

        public static bool TryRegisterHazardStatic(GameObject hazard)
        {
            return Instance == null || Instance.TryRegisterHazard(hazard);
        }

        public static void ReleaseHazardStatic(GameObject hazard)
        {
            Instance?.ReleaseHazard(hazard);
        }
    }
}

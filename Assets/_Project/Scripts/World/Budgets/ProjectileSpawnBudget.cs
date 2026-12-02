using System.Collections.Generic;
using UnityEngine;

namespace TheLastSasak.World.Budgets
{
    /// <summary>
    /// Sole hard-cap authority for active projectiles (§18.1 / §18.4 / §42.1).
    /// Enemy 60 + Player 40 = Total 100. PoolManager is not spawn permission.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ProjectileSpawnBudget : MonoBehaviour
    {
        public const int RemakeEnemyProjectileCap = 60;
        public const int RemakePlayerProjectileCap = 40;
        public const int RemakeTotalProjectileCap = 100;
        public const float RemakeBaselineLifetimeSeconds = 4.0f;

        public static ProjectileSpawnBudget Instance { get; private set; }

        [SerializeField] private int enemyCap = RemakeEnemyProjectileCap;
        [SerializeField] private int playerCap = RemakePlayerProjectileCap;
        [SerializeField] private int totalCap = RemakeTotalProjectileCap;

        readonly HashSet<int> _enemyProjectiles = new HashSet<int>();
        readonly HashSet<int> _playerProjectiles = new HashSet<int>();

        public int EnemyCap => Mathf.Max(0, enemyCap);
        public int PlayerCap => Mathf.Max(0, playerCap);
        public int TotalCap => Mathf.Max(EnemyCap + PlayerCap, totalCap);
        public int ActiveEnemyCount => _enemyProjectiles.Count;
        public int ActivePlayerCount => _playerProjectiles.Count;
        public int ActiveTotalCount => ActiveEnemyCount + ActivePlayerCount;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            enemyCap = Mathf.Max(0, enemyCap);
            playerCap = Mathf.Max(0, playerCap);
            totalCap = Mathf.Max(enemyCap + playerCap, totalCap);
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public bool CanSpawn(bool fromPlayer)
        {
            if (ActiveTotalCount >= TotalCap)
                return false;

            if (fromPlayer)
                return ActivePlayerCount < PlayerCap;

            return ActiveEnemyCount < EnemyCap;
        }

        public bool TryAuthorize(bool fromPlayer, out string rejectReason)
        {
            if (CanSpawn(fromPlayer))
            {
                rejectReason = null;
                return true;
            }

            rejectReason = fromPlayer
                ? $"Player projectile cap {PlayerCap} or total {TotalCap} reached (player={ActivePlayerCount}, total={ActiveTotalCount})."
                : $"Enemy projectile cap {EnemyCap} or total {TotalCap} reached (enemy={ActiveEnemyCount}, total={ActiveTotalCount}).";
            return false;
        }

        public bool TryRegister(GameObject projectile, bool fromPlayer)
        {
            if (projectile == null)
                return false;

            int id = projectile.GetInstanceID();
            if (!CanSpawn(fromPlayer) && !_enemyProjectiles.Contains(id) && !_playerProjectiles.Contains(id))
                return false;

            if (fromPlayer)
            {
                _enemyProjectiles.Remove(id);
                return _playerProjectiles.Add(id);
            }

            _playerProjectiles.Remove(id);
            return _enemyProjectiles.Add(id);
        }

        /// <summary>§18.4 Reflectable ownership transfer after Parry.</summary>
        public void TransferOwnership(GameObject projectile, bool nowFromPlayer)
        {
            if (projectile == null)
                return;

            int id = projectile.GetInstanceID();
            _enemyProjectiles.Remove(id);
            _playerProjectiles.Remove(id);
            if (nowFromPlayer)
                _playerProjectiles.Add(id);
            else
                _enemyProjectiles.Add(id);
        }

        public void Release(GameObject projectile)
        {
            if (projectile == null)
                return;

            int id = projectile.GetInstanceID();
            _enemyProjectiles.Remove(id);
            _playerProjectiles.Remove(id);
        }

        public void ResetAll()
        {
            _enemyProjectiles.Clear();
            _playerProjectiles.Clear();
        }

        public static bool TryAuthorizeStatic(bool fromPlayer, out string rejectReason)
        {
            if (Instance == null)
            {
                rejectReason = null;
                return true;
            }

            return Instance.TryAuthorize(fromPlayer, out rejectReason);
        }

        public static bool TryRegisterStatic(GameObject projectile, bool fromPlayer)
        {
            return Instance == null || Instance.TryRegister(projectile, fromPlayer);
        }

        public static void ReleaseStatic(GameObject projectile)
        {
            Instance?.Release(projectile);
        }

        public static void TransferOwnershipStatic(GameObject projectile, bool nowFromPlayer)
        {
            Instance?.TransferOwnership(projectile, nowFromPlayer);
        }
    }
}

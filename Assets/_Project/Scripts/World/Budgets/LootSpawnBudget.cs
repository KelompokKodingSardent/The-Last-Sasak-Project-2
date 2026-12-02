using System.Collections.Generic;
using UnityEngine;

namespace TheLastSasak.World.Budgets
{
    /// <summary>
    /// Sole hard-cap authority for active loot pickups (§18.1 / §42.1).
    /// XP gem active cap = 150. PoolManager is not spawn permission.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LootSpawnBudget : MonoBehaviour
    {
        public const int RemakeXpGemActiveCap = 150;

        public static LootSpawnBudget Instance { get; private set; }

        public enum LootCategory : byte
        {
            XpGem = 0,
            SoulsCoin = 1,
            Other = 2
        }

        [SerializeField] private int xpGemCap = RemakeXpGemActiveCap;
        [SerializeField] private int soulsCoinCap = RemakeXpGemActiveCap;
        [SerializeField] private int otherLootCap = RemakeXpGemActiveCap;

        readonly HashSet<int> _xpGems = new HashSet<int>();
        readonly HashSet<int> _souls = new HashSet<int>();
        readonly HashSet<int> _other = new HashSet<int>();

        public int XpGemCap => Mathf.Max(0, xpGemCap);
        public int SoulsCoinCap => Mathf.Max(0, soulsCoinCap);
        public int OtherLootCap => Mathf.Max(0, otherLootCap);
        public int ActiveXpGemCount => _xpGems.Count;
        public int ActiveSoulsCoinCount => _souls.Count;
        public int ActiveOtherCount => _other.Count;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            xpGemCap = Mathf.Max(0, xpGemCap);
            soulsCoinCap = Mathf.Max(0, soulsCoinCap);
            otherLootCap = Mathf.Max(0, otherLootCap);
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public bool CanSpawn(LootCategory category)
        {
            switch (category)
            {
                case LootCategory.XpGem:
                    return ActiveXpGemCount < XpGemCap;
                case LootCategory.SoulsCoin:
                    return ActiveSoulsCoinCount < SoulsCoinCap;
                default:
                    return ActiveOtherCount < OtherLootCap;
            }
        }

        public bool TryAuthorize(LootCategory category, out string rejectReason)
        {
            if (CanSpawn(category))
            {
                rejectReason = null;
                return true;
            }

            rejectReason = $"LootSpawnBudget cap reached for {category}.";
            return false;
        }

        public bool TryRegister(GameObject loot, LootCategory category)
        {
            if (loot == null)
                return false;

            int id = loot.GetInstanceID();

            // Idempotent — already-tracked instances succeed (WaveDirector / XpGem dual paths).
            switch (category)
            {
                case LootCategory.XpGem:
                    if (_xpGems.Contains(id))
                        return true;
                    break;
                case LootCategory.SoulsCoin:
                    if (_souls.Contains(id))
                        return true;
                    break;
                default:
                    if (_other.Contains(id))
                        return true;
                    break;
            }

            if (!CanSpawn(category))
                return false;

            switch (category)
            {
                case LootCategory.XpGem:
                    return _xpGems.Add(id);
                case LootCategory.SoulsCoin:
                    return _souls.Add(id);
                default:
                    return _other.Add(id);
            }
        }

        public void Release(GameObject loot)
        {
            if (loot == null)
                return;

            int id = loot.GetInstanceID();
            _xpGems.Remove(id);
            _souls.Remove(id);
            _other.Remove(id);
        }

        public void ResetAll()
        {
            _xpGems.Clear();
            _souls.Clear();
            _other.Clear();
        }

        public static bool TryAuthorizeStatic(LootCategory category, out string rejectReason)
        {
            if (Instance == null)
            {
                rejectReason = null;
                return true;
            }

            return Instance.TryAuthorize(category, out rejectReason);
        }

        public static bool TryRegisterStatic(GameObject loot, LootCategory category)
        {
            return Instance == null || Instance.TryRegister(loot, category);
        }

        public static void ReleaseStatic(GameObject loot)
        {
            Instance?.Release(loot);
        }
    }
}

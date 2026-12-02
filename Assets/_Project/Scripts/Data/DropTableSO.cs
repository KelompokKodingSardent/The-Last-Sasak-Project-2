using System;
using System.Collections.Generic;
using TheLastSasak.Progression;
using TheLastSasak.World.Generation;
using UnityEngine;

namespace TheLastSasak.Data
{
    [Serializable]
    public class DropTableEntry
    {
        public DropSourceType sourceType;
        public string sourceId;
        public string itemId;
        public float weight = 1f;
        public int minQty = 1;
        public int maxQty = 1;
        public string pityRule;

        [Header("T-94 Reward Kind")]
        public DropRewardKind rewardKind = DropRewardKind.Item;

        [Tooltip("Direct Stamp asset when rewardKind == Stamp. Preferred over itemId lookup.")]
        public StampDefinitionSO stampDefinition;

        [Tooltip("When true, this entry always drops in addition to the weighted roll.")]
        public bool guaranteed;

        [Tooltip("Dinar payout when rewardKind == Dinar (qty range still applies as multiplier).")]
        public int dinarAmount;

        [Tooltip("XP payout when rewardKind == Experience.")]
        public int experienceAmount;
    }

    /// <summary>
    /// Weighted loot / stamp drop table (Re-make §25.3 / §29 / T-94).
    /// Elite Level 1 tables grant Stamps via LootEconomyManager (T-94).
    /// </summary>
    [CreateAssetMenu(fileName = "DRP-", menuName = "The Last Sasak/Data/Drop Table")]
    public class DropTableSO : ScriptableObject
    {
        public string id;
        public string displayName;
        public DropTableEntry[] entries = Array.Empty<DropTableEntry>();

        [Header("T-94 Metadata")]
        [SerializeField] private bool isEliteRewardTable;
        [SerializeField] private int levelBandMin = 1;
        [SerializeField] private int levelBandMax = 1;
        [SerializeField] private DropSourceType primarySourceType = DropSourceType.Enemy;
        [SerializeField] private bool isVerticalSliceBaseline;

        public bool IsEliteRewardTable => isEliteRewardTable;
        public int LevelBandMin => levelBandMin;
        public int LevelBandMax => levelBandMax;
        public DropSourceType PrimarySourceType => primarySourceType;
        public bool IsVerticalSliceBaseline => isVerticalSliceBaseline;

        public bool MatchesLevelBand(int level)
        {
            int lo = Mathf.Min(levelBandMin, levelBandMax);
            int hi = Mathf.Max(levelBandMin, levelBandMax);
            return level >= lo && level <= hi;
        }

        /// <summary>
        /// Rolls one weighted entry (non-guaranteed pool). Returns false when the pool is empty.
        /// </summary>
        public bool TryRollWeighted(DeterministicRng rng, out DropTableEntry selected, out int quantity)
        {
            selected = null;
            quantity = 0;
            if (entries == null || entries.Length == 0 || rng == null)
                return false;

            float total = 0f;
            for (int i = 0; i < entries.Length; i++)
            {
                DropTableEntry e = entries[i];
                if (e == null || e.guaranteed || e.weight <= 0f)
                    continue;
                total += e.weight;
            }

            if (total <= 0f)
                return false;

            double roll = rng.NextDouble() * total;
            float acc = 0f;
            for (int i = 0; i < entries.Length; i++)
            {
                DropTableEntry e = entries[i];
                if (e == null || e.guaranteed || e.weight <= 0f)
                    continue;

                acc += e.weight;
                if (roll <= acc)
                {
                    selected = e;
                    quantity = ResolveQuantity(e, rng);
                    return true;
                }
            }

            // Floating-point edge: last weighted entry.
            for (int i = entries.Length - 1; i >= 0; i--)
            {
                DropTableEntry e = entries[i];
                if (e == null || e.guaranteed || e.weight <= 0f)
                    continue;
                selected = e;
                quantity = ResolveQuantity(e, rng);
                return true;
            }

            return false;
        }

        /// <summary>
        /// Collects all guaranteed entries plus one weighted roll into <paramref name="results"/>.
        /// </summary>
        public void ResolveDrops(DeterministicRng rng, List<(DropTableEntry entry, int qty)> results)
        {
            if (results == null)
                throw new ArgumentNullException(nameof(results));

            results.Clear();
            if (entries == null)
                return;

            for (int i = 0; i < entries.Length; i++)
            {
                DropTableEntry e = entries[i];
                if (e == null || !e.guaranteed)
                    continue;
                int qty = ResolveQuantity(e, rng);
                if (qty > 0)
                    results.Add((e, qty));
            }

            if (TryRollWeighted(rng, out DropTableEntry rolled, out int rolledQty) && rolled != null && rolledQty > 0)
                results.Add((rolled, rolledQty));
        }

        /// <summary>First Stamp entry suitable for elite rewards (catalog / fallback).</summary>
        public StampDefinitionSO FindFirstStampDefinition()
        {
            if (entries == null)
                return null;

            for (int i = 0; i < entries.Length; i++)
            {
                DropTableEntry e = entries[i];
                if (e == null)
                    continue;
                if (e.rewardKind == DropRewardKind.Stamp && e.stampDefinition != null)
                    return e.stampDefinition;
            }

            return null;
        }

        public static int ResolveQuantity(DropTableEntry entry, DeterministicRng rng)
        {
            if (entry == null)
                return 0;

            int min = Mathf.Max(0, entry.minQty);
            int max = Mathf.Max(min, entry.maxQty);
            if (rng == null || min == max)
                return min;
            return rng.Next(min, max + 1);
        }

        /// <summary>Editor / generator write path for Vertical Slice elite Level 1 stamp table.</summary>
        public void EditorConfigureEliteLevel1(
            string tableId,
            string name,
            StampDefinitionSO pembelah,
            StampDefinitionSO penghancur,
            float pembelahWeight = 1f,
            float penghancurWeight = 1f)
        {
            id = NormalizeId(tableId);
            displayName = name;
            isEliteRewardTable = true;
            levelBandMin = 1;
            levelBandMax = 1;
            primarySourceType = DropSourceType.Elite;
            isVerticalSliceBaseline = true;

            var list = new List<DropTableEntry>(2);
            if (pembelah != null)
            {
                list.Add(new DropTableEntry
                {
                    sourceType = DropSourceType.Elite,
                    sourceId = "elite.level1",
                    itemId = pembelah.StampId,
                    rewardKind = DropRewardKind.Stamp,
                    stampDefinition = pembelah,
                    weight = Mathf.Max(0.01f, pembelahWeight),
                    minQty = 1,
                    maxQty = 1,
                    guaranteed = false
                });
            }

            if (penghancur != null)
            {
                list.Add(new DropTableEntry
                {
                    sourceType = DropSourceType.Elite,
                    sourceId = "elite.level1",
                    itemId = penghancur.StampId,
                    rewardKind = DropRewardKind.Stamp,
                    stampDefinition = penghancur,
                    weight = Mathf.Max(0.01f, penghancurWeight),
                    minQty = 1,
                    maxQty = 1,
                    guaranteed = false
                });
            }

            entries = list.ToArray();
        }

        /// <summary>Editor / generator write path for a simple chest table (Dinar + optional stamp).</summary>
        public void EditorConfigureChestBaseline(
            string tableId,
            string name,
            int guaranteedDinar,
            StampDefinitionSO optionalStamp,
            float stampWeight)
        {
            id = NormalizeId(tableId);
            displayName = name;
            isEliteRewardTable = false;
            levelBandMin = 1;
            levelBandMax = 99;
            primarySourceType = DropSourceType.Chest;
            isVerticalSliceBaseline = true;

            var list = new List<DropTableEntry>(2)
            {
                new DropTableEntry
                {
                    sourceType = DropSourceType.Chest,
                    sourceId = "chest.baseline",
                    itemId = "dinar",
                    rewardKind = DropRewardKind.Dinar,
                    dinarAmount = Mathf.Max(0, guaranteedDinar),
                    weight = 1f,
                    minQty = 1,
                    maxQty = 1,
                    guaranteed = true
                }
            };

            if (optionalStamp != null && stampWeight > 0f)
            {
                list.Add(new DropTableEntry
                {
                    sourceType = DropSourceType.Chest,
                    sourceId = "chest.baseline",
                    itemId = optionalStamp.StampId,
                    rewardKind = DropRewardKind.Stamp,
                    stampDefinition = optionalStamp,
                    weight = stampWeight,
                    minQty = 1,
                    maxQty = 1,
                    guaranteed = false
                });
            }

            entries = list.ToArray();
        }

        private static string NormalizeId(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return string.Empty;
            return raw.Trim().ToLowerInvariant().Replace(' ', '.');
        }

        private void OnValidate()
        {
            if (!string.IsNullOrEmpty(id))
                id = NormalizeId(id);

            levelBandMin = Mathf.Max(1, levelBandMin);
            levelBandMax = Mathf.Max(levelBandMin, levelBandMax);

            if (entries == null)
                return;

            for (int i = 0; i < entries.Length; i++)
            {
                DropTableEntry e = entries[i];
                if (e == null)
                    continue;
                e.weight = Mathf.Max(0f, e.weight);
                e.minQty = Mathf.Max(0, e.minQty);
                e.maxQty = Mathf.Max(e.minQty, e.maxQty);
                e.dinarAmount = Mathf.Max(0, e.dinarAmount);
                e.experienceAmount = Mathf.Max(0, e.experienceAmount);
            }
        }
    }
}

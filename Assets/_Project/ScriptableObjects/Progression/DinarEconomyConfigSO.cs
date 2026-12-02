using TheLastSasak.Data;
using UnityEngine;

namespace TheLastSasak.Progression
{
    /// <summary>
    /// Dinar zone budgets and vendor costs (Re-make §29.1–29.3 / T-22).
    /// Greed Bell reward is optional income and must not inflate guaranteed budgets (§29.3 / §30).
    /// </summary>
    [CreateAssetMenu(fileName = "CFG-Dinar_", menuName = "The Last Sasak/Progression/Dinar Economy Config")]
    public class DinarEconomyConfigSO : ScriptableObject
    {
        public const int RemakeZoneIDinarMin = 30;
        public const int RemakeZoneIDinarMax = 35;
        public const int RemakeZoneIIDinarMin = 80;
        public const int RemakeZoneIIDinarMax = 105;
        public const int RemakeZoneIIIDinarMin = 65;
        public const int RemakeZoneIIIDinarMax = 75;

        public const int RemakeVendorStampCost = 60;
        public const int RemakeVendorHealCost = 30;
        public const int RemakeVendorCombinedStampAndHealCost =
            RemakeVendorStampCost + RemakeVendorHealCost; // 90

        [Header("Zone Guaranteed Budgets (§29.1)")]
        [SerializeField] private Vector2Int zoneIDinarRange = new Vector2Int(RemakeZoneIDinarMin, RemakeZoneIDinarMax);
        [SerializeField] private Vector2Int zoneIIDinarRange = new Vector2Int(RemakeZoneIIDinarMin, RemakeZoneIIDinarMax);
        [SerializeField] private Vector2Int zoneIIIDinarRange = new Vector2Int(RemakeZoneIIIDinarMin, RemakeZoneIIIDinarMax);

        [Header("Vendor Costs (§29.2)")]
        [SerializeField] private int vendorStampCost = RemakeVendorStampCost;
        [SerializeField] private int vendorHealCost = RemakeVendorHealCost;

        [Header("Guaranteed vs Optional (§29.3)")]
        [Tooltip("Greed Bell reward must not be included in guaranteed baseline income.")]
        [SerializeField] private bool greedBellExcludedFromGuaranteedBudget = true;

        [Tooltip("§29.3 A player with 80–89 Dinar cannot be guaranteed both Stamp + Heal.")]
        [SerializeField] private bool combinedPurchaseIsPlayerChoiceNotGuarantee = true;

        [SerializeField] private bool isVerticalSliceBaseline = true;

        public Vector2Int ZoneIDinarRange => zoneIDinarRange;
        public Vector2Int ZoneIIDinarRange => zoneIIDinarRange;
        public Vector2Int ZoneIIIDinarRange => zoneIIIDinarRange;
        public int VendorStampCost => vendorStampCost;
        public int VendorHealCost => vendorHealCost;
        public int VendorCombinedStampAndHealCost => vendorStampCost + vendorHealCost;
        public bool GreedBellExcludedFromGuaranteedBudget => greedBellExcludedFromGuaranteedBudget;
        public bool CombinedPurchaseIsPlayerChoiceNotGuarantee => combinedPurchaseIsPlayerChoiceNotGuarantee;
        public bool IsVerticalSliceBaseline => isVerticalSliceBaseline;

        public Vector2Int GetGuaranteedBudgetForZone(StoryZone zone)
        {
            switch (zone)
            {
                case StoryZone.ZoneI_Arrival:
                    return zoneIDinarRange;
                case StoryZone.ZoneII_Escalation:
                    return zoneIIDinarRange;
                case StoryZone.ZoneIII_Climax:
                    return zoneIIIDinarRange;
                default:
                    return Vector2Int.zero;
            }
        }

        /// <summary>
        /// True when <paramref name="availableDinar"/> can buy both Stamp and Heal.
        /// Per §29.3 this must be communicated as a choice, not an assured dual purchase
        /// when guaranteed Zone II income is below 90.
        /// </summary>
        public bool CanAffordStampAndHeal(int availableDinar) =>
            availableDinar >= VendorCombinedStampAndHealCost;

        /// <summary>
        /// True when Zone II guaranteed max is below the combined vendor cost — dual buy is a choice (§29.3).
        /// </summary>
        public bool ZoneIIGuaranteedBudgetForcesVendorChoice() =>
            zoneIIDinarRange.y < VendorCombinedStampAndHealCost
            || (combinedPurchaseIsPlayerChoiceNotGuarantee && zoneIIDinarRange.x < VendorCombinedStampAndHealCost);

        public void EditorApplyRemakeBaseline()
        {
            zoneIDinarRange = new Vector2Int(RemakeZoneIDinarMin, RemakeZoneIDinarMax);
            zoneIIDinarRange = new Vector2Int(RemakeZoneIIDinarMin, RemakeZoneIIDinarMax);
            zoneIIIDinarRange = new Vector2Int(RemakeZoneIIIDinarMin, RemakeZoneIIIDinarMax);
            vendorStampCost = RemakeVendorStampCost;
            vendorHealCost = RemakeVendorHealCost;
            greedBellExcludedFromGuaranteedBudget = true;
            combinedPurchaseIsPlayerChoiceNotGuarantee = true;
            isVerticalSliceBaseline = true;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            zoneIDinarRange = SanitizeRange(zoneIDinarRange);
            zoneIIDinarRange = SanitizeRange(zoneIIDinarRange);
            zoneIIIDinarRange = SanitizeRange(zoneIIIDinarRange);
            vendorStampCost = Mathf.Max(0, vendorStampCost);
            vendorHealCost = Mathf.Max(0, vendorHealCost);
        }

        private static Vector2Int SanitizeRange(Vector2Int range)
        {
            int min = Mathf.Max(0, range.x);
            int max = Mathf.Max(min, range.y);
            return new Vector2Int(min, max);
        }
#endif
    }
}

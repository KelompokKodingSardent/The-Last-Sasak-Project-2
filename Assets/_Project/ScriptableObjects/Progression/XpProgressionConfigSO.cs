using TheLastSasak.Data;
using UnityEngine;

namespace TheLastSasak.Progression
{
    /// <summary>
    /// Experience progression formula, zone XP targets, and XP gem rules
    /// (Re-make §28.1–28.4 / T-22). Runtime mutable XP state must not live on this asset (§46.4).
    /// </summary>
    [CreateAssetMenu(fileName = "CFG-XP_", menuName = "The Last Sasak/Progression/XP Progression Config")]
    public class XpProgressionConfigSO : ScriptableObject
    {
        // --- §28.1 formula mirrors ---
        public const int RemakeXpBase = 50;
        public const int RemakeXpPerLevel = 25;

        // --- §28.2 zone targets ---
        public const int RemakeZoneITargetXp = 280;
        public const int RemakeZoneIIAdditionalXp = 700;
        public const int RemakeZoneIICumulativeXp = 980;
        public const int RemakeZoneIIIAdditionalXp = 580;
        public const int RemakeBossEntryCumulativeXp = 1560;
        public const int RemakeLevel10CumulativeXp = 1575;

        // --- §28.3 visual bands ---
        public const int RemakeGemGreenMaxInclusive = 9;
        public const int RemakeGemBlueMaxInclusive = 49;

        // --- §28.4 hard cap / merge ---
        public const int RemakeXpGemHardCap = 150;
        public const int RemakeXpGemMergeThreshold = 120;

        [Header("Formula (§28.1)")]
        [Tooltip("XP_next = xpBase + (CurrentLevel × xpPerLevel).")]
        [SerializeField] private int xpBase = RemakeXpBase;
        [SerializeField] private int xpPerLevel = RemakeXpPerLevel;

        [Header("Zone XP Targets (§28.2)")]
        [SerializeField] private int zoneITargetXp = RemakeZoneITargetXp;
        [SerializeField] private int zoneIIAdditionalXp = RemakeZoneIIAdditionalXp;
        [SerializeField] private int zoneIICumulativeXp = RemakeZoneIICumulativeXp;
        [SerializeField] private int zoneIIIAdditionalXp = RemakeZoneIIIAdditionalXp;
        [SerializeField] private int bossEntryCumulativeXp = RemakeBossEntryCumulativeXp;

        [Tooltip("§28.2 Boss XP awarded only after Boss defeat — never in pre-Boss guarantees.")]
        [SerializeField] private bool bossXpAwardedOnlyAfterDefeat = true;

        [Header("XP Gem (§28.3 / §28.4)")]
        [SerializeField] private int xpGemHardCap = RemakeXpGemHardCap;
        [SerializeField] private int xpGemMergeThreshold = RemakeXpGemMergeThreshold;
        [Tooltip("§28.4 Overflow merge must preserve integer accuracy; no XP may be lost.")]
        [SerializeField] private bool overflowMergePreservesIntegerAccuracy = true;

        [SerializeField] private bool isVerticalSliceBaseline = true;

        public int XpBase => xpBase;
        public int XpPerLevel => xpPerLevel;
        public int ZoneITargetXp => zoneITargetXp;
        public int ZoneIIAdditionalXp => zoneIIAdditionalXp;
        public int ZoneIICumulativeXp => zoneIICumulativeXp;
        public int ZoneIIIAdditionalXp => zoneIIIAdditionalXp;
        public int BossEntryCumulativeXp => bossEntryCumulativeXp;
        public bool BossXpAwardedOnlyAfterDefeat => bossXpAwardedOnlyAfterDefeat;
        public int XpGemHardCap => xpGemHardCap;
        public int XpGemMergeThreshold => xpGemMergeThreshold;
        public bool OverflowMergePreservesIntegerAccuracy => overflowMergePreservesIntegerAccuracy;
        public bool IsVerticalSliceBaseline => isVerticalSliceBaseline;

        /// <summary>§28.1 XP required to advance from <paramref name="currentLevel"/> to next.</summary>
        public int GetXpToNextLevel(int currentLevel)
        {
            int level = Mathf.Max(1, currentLevel);
            return Mathf.Max(1, xpBase + (level * xpPerLevel));
        }

        /// <summary>Cumulative XP required to reach <paramref name="targetLevel"/> from Level 1 (0 XP).</summary>
        public int GetCumulativeXpForLevel(int targetLevel)
        {
            int level = Mathf.Max(1, targetLevel);
            if (level <= 1)
                return 0;

            int cumulative = 0;
            for (int l = 1; l < level; l++)
                cumulative += GetXpToNextLevel(l);
            return cumulative;
        }

        /// <summary>
        /// Resolves current level and XP into-next from a cumulative XP total (Level 1 @ 0).
        /// </summary>
        public void ResolveLevelFromCumulativeXp(int cumulativeXp, out int level, out int xpIntoLevel, out int xpToNext)
        {
            int xp = Mathf.Max(0, cumulativeXp);
            level = 1;
            while (true)
            {
                xpToNext = GetXpToNextLevel(level);
                if (xp < xpToNext)
                {
                    xpIntoLevel = xp;
                    return;
                }
                xp -= xpToNext;
                level++;
            }
        }

        public static XpGemVisualTier ResolveGemVisualTier(int xpValue)
        {
            int v = Mathf.Max(0, xpValue);
            if (v <= 0)
                return XpGemVisualTier.None;
            if (v <= RemakeGemGreenMaxInclusive)
                return XpGemVisualTier.Green;
            if (v <= RemakeGemBlueMaxInclusive)
                return XpGemVisualTier.Blue;
            return XpGemVisualTier.Gold;
        }

        public XpGemVisualTier GetGemVisualTier(int xpValue) => ResolveGemVisualTier(xpValue);

        /// <summary>True when active gem count has reached the overflow-merge threshold (§28.4).</summary>
        public bool ShouldOverflowMerge(int activeGemCount) =>
            activeGemCount >= xpGemMergeThreshold;

        /// <summary>True when the hard cap is reached (no new gem instances without merge).</summary>
        public bool IsAtHardCap(int activeGemCount) =>
            activeGemCount >= xpGemHardCap;

        public void EditorApplyRemakeBaseline()
        {
            xpBase = RemakeXpBase;
            xpPerLevel = RemakeXpPerLevel;
            zoneITargetXp = RemakeZoneITargetXp;
            zoneIIAdditionalXp = RemakeZoneIIAdditionalXp;
            zoneIICumulativeXp = RemakeZoneIICumulativeXp;
            zoneIIIAdditionalXp = RemakeZoneIIIAdditionalXp;
            bossEntryCumulativeXp = RemakeBossEntryCumulativeXp;
            bossXpAwardedOnlyAfterDefeat = true;
            xpGemHardCap = RemakeXpGemHardCap;
            xpGemMergeThreshold = RemakeXpGemMergeThreshold;
            overflowMergePreservesIntegerAccuracy = true;
            isVerticalSliceBaseline = true;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            xpBase = Mathf.Max(0, xpBase);
            xpPerLevel = Mathf.Max(1, xpPerLevel);
            xpGemHardCap = Mathf.Max(1, xpGemHardCap);
            xpGemMergeThreshold = Mathf.Clamp(xpGemMergeThreshold, 1, xpGemHardCap);
            zoneIICumulativeXp = zoneITargetXp + zoneIIAdditionalXp;
            // Prefer authored boss entry; keep ≥ zone II cumulative.
            bossEntryCumulativeXp = Mathf.Max(zoneIICumulativeXp + zoneIIIAdditionalXp, bossEntryCumulativeXp);
        }
#endif
    }
}

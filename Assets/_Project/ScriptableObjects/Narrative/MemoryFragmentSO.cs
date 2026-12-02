using UnityEngine;

namespace TheLastSasak.Narrative
{
    /// <summary>
    /// One of 17 Memory Fragments across 5 narrative acts (Re-make §39.2 / T-103).
    /// Unlock persistence is owned by <see cref="TheLastSasak.Systems.Progression.LoomMetaManager"/>.
    /// </summary>
    [CreateAssetMenu(fileName = "MEM_", menuName = "The Last Sasak/Narrative/Memory Fragment")]
    public sealed class MemoryFragmentSO : ScriptableObject
    {
        public const int TotalCount = 17;
        public const int ActCount = 5;

        [SerializeField] [Range(1, TotalCount)] int fragmentIndex = 1;
        [SerializeField] string fragmentId;
        [SerializeField] [Range(1, ActCount)] int act = 1;
        [SerializeField] string displayTitle;
        [TextArea(3, 8)] [SerializeField] string bodyText;
        [SerializeField] string actTheme;
        [SerializeField] bool isVerticalSliceBaseline = true;

        public int FragmentIndex => fragmentIndex;
        public string FragmentId => string.IsNullOrWhiteSpace(fragmentId)
            ? FormatId(fragmentIndex)
            : fragmentId.Trim();
        public int Act => act;
        public string DisplayTitle => displayTitle;
        public string BodyText => bodyText;
        public string ActTheme => actTheme;
        public bool IsVerticalSliceBaseline => isVerticalSliceBaseline;

        public static string FormatId(int fragmentIndex1Based) =>
            $"mem.fragment.{Mathf.Clamp(fragmentIndex1Based, 1, TotalCount):00}";

        public static int ResolveAct(int fragmentIndex1Based)
        {
            if (fragmentIndex1Based <= 3) return 1;
            if (fragmentIndex1Based <= 6) return 2;
            if (fragmentIndex1Based <= 10) return 3;
            if (fragmentIndex1Based <= 14) return 4;
            return 5;
        }

        public static string ResolveActTheme(int actNumber)
        {
            switch (Mathf.Clamp(actNumber, 1, ActCount))
            {
                case 1: return "Encounter";
                case 2: return "Promise";
                case 3: return "Conflict";
                case 4: return "Curse";
                default: return "Time Cycle";
            }
        }

        public void EditorApplyBaseline(int index1Based)
        {
            fragmentIndex = Mathf.Clamp(index1Based, 1, TotalCount);
            act = ResolveAct(fragmentIndex);
            fragmentId = FormatId(fragmentIndex);
            actTheme = ResolveActTheme(act);
            displayTitle = $"Memory Fragment {fragmentIndex:00}";
            bodyText = $"Act {act} — {actTheme}. Placeholder lore for Baiq Rumi Kinasih (VS).";
            isVerticalSliceBaseline = true;
        }

#if UNITY_EDITOR
        void OnValidate()
        {
            fragmentIndex = Mathf.Clamp(fragmentIndex, 1, TotalCount);
            act = ResolveAct(fragmentIndex);
            if (string.IsNullOrWhiteSpace(fragmentId))
                fragmentId = FormatId(fragmentIndex);
            if (string.IsNullOrWhiteSpace(actTheme))
                actTheme = ResolveActTheme(act);
        }
#endif
    }
}

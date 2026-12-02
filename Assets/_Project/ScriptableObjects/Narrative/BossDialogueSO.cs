using System;
using UnityEngine;

namespace TheLastSasak.Narrative
{
    public enum BossDialogueTiming : byte
    {
        PreEncounter = 0,
        PostEncounter = 1
    }

    [Serializable]
    public struct BossDialogueLine
    {
        public string speakerName;
        [TextArea(2, 4)] public string text;
        [Min(0.1f)] public float autoAdvanceSeconds;
        public AudioClip voiceClip;
    }

    /// <summary>
    /// Boss pre/post encounter dialogue (Re-make §39.3 / T-103).
    /// Must not compromise combat readability or input responsiveness by default.
    /// </summary>
    [CreateAssetMenu(fileName = "DLG_Boss_", menuName = "The Last Sasak/Narrative/Boss Dialogue")]
    public sealed class BossDialogueSO : ScriptableObject
    {
        [SerializeField] string dialogueId = "dlg.boss.wanara.pre";
        [SerializeField] string bossId = "boss.patih_wanara";
        [SerializeField] BossDialogueTiming timing = BossDialogueTiming.PreEncounter;
        [SerializeField] BossDialogueLine[] lines;
        [SerializeField] CutsceneSequence legacyCutsceneSequence;

        [Tooltip("§39.3 — default false so combat input stays responsive.")]
        [SerializeField] bool blocksCombatInput;

        [Tooltip("Optional Memory Fragment unlocked when this dialogue completes.")]
        [SerializeField] MemoryFragmentSO unlockMemoryFragmentOnComplete;

        [SerializeField] [Min(0.05f)] float skipHoldSeconds = 0.35f;
        [SerializeField] bool isVerticalSliceBaseline = true;

        public string DialogueId => string.IsNullOrWhiteSpace(dialogueId) ? name : dialogueId.Trim();
        public string BossId => bossId;
        public BossDialogueTiming Timing => timing;
        public BossDialogueLine[] Lines => lines;
        public CutsceneSequence LegacyCutsceneSequence => legacyCutsceneSequence;
        public bool BlocksCombatInput => blocksCombatInput;
        public MemoryFragmentSO UnlockMemoryFragmentOnComplete => unlockMemoryFragmentOnComplete;
        public float SkipHoldSeconds => skipHoldSeconds;
        public bool IsVerticalSliceBaseline => isVerticalSliceBaseline;
        public int LineCount => lines != null ? lines.Length : 0;

        public void EditorApplyWanaraBaseline(BossDialogueTiming dialogueTiming)
        {
            timing = dialogueTiming;
            bossId = "boss.patih_wanara";
            blocksCombatInput = false;
            skipHoldSeconds = 0.35f;
            isVerticalSliceBaseline = true;

            if (dialogueTiming == BossDialogueTiming.PreEncounter)
            {
                dialogueId = "dlg.boss.wanara.pre";
                lines = new[]
                {
                    new BossDialogueLine
                    {
                        speakerName = "Patih Wanara",
                        text = "Baiq Rumi Kinasih… the loom still remembers your step.",
                        autoAdvanceSeconds = 3.2f
                    },
                    new BossDialogueLine
                    {
                        speakerName = "Baiq Rumi Kinasih",
                        text = "Then face me. I will cut the curse from this land.",
                        autoAdvanceSeconds = 3.0f
                    }
                };
            }
            else
            {
                dialogueId = "dlg.boss.wanara.post";
                lines = new[]
                {
                    new BossDialogueLine
                    {
                        speakerName = "Patih Wanara",
                        text = "The cycle frays… but Time still binds us.",
                        autoAdvanceSeconds = 3.2f
                    },
                    new BossDialogueLine
                    {
                        speakerName = "Baiq Rumi Kinasih",
                        text = "Then I will return, until the last thread yields.",
                        autoAdvanceSeconds = 3.0f
                    }
                };
            }
        }

#if UNITY_EDITOR
        void OnValidate()
        {
            skipHoldSeconds = Mathf.Max(0.05f, skipHoldSeconds);
            if (string.IsNullOrWhiteSpace(dialogueId))
                dialogueId = name;
        }
#endif
    }
}

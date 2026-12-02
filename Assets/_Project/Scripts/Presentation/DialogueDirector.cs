using System;
using System.Collections;
using TheLastSasak.Core;
using TheLastSasak.Narrative;
using TheLastSasak.Systems.Progression;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TheLastSasak.Presentation
{
    /// <summary>
    /// Boss + Memory Fragment dialogue presentation (Re-make §39.1–39.3 / §36 skip mapping / T-103).
    /// Default non-blocking so combat input stays responsive. Never writes <see cref="Time.timeScale"/>.
    /// Subtitle hooks expose speaker/text for accessibility (T-113).
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-6)]
    public sealed class DialogueDirector : MonoBehaviour
    {
        public static DialogueDirector Instance { get; private set; }

        public static event Action<string, string> OnSubtitleChanged;
        public static event Action OnDialogueStarted;
        public static event Action OnDialogueCompleted;
        public static event Action<MemoryFragmentSO> OnMemoryFragmentPresented;

        [Header("Boss Dialogue Catalog")]
        [SerializeField] BossDialogueSO wanaraPreEncounter;
        [SerializeField] BossDialogueSO wanaraPostEncounter;
        [SerializeField] CutsceneSequence legacyBos01Cutscene;

        [Header("Skip (§36.1–36.2)")]
        [SerializeField] float defaultSkipHoldSeconds = 0.35f;
        [SerializeField] bool allowSpaceSkip = true;
        [SerializeField] bool allowInteractSkip = true;

        [Header("Accessibility Hook (T-113)")]
        [SerializeField] bool subtitlesEnabled = true;

        [Header("Optional Combat Soft-Lock")]
        [SerializeField] PlayerCombatController playerCombat;
        [SerializeField] PlayerMotor playerMotor;
        [SerializeField] PlayerInputReader playerInput;

        Coroutine _routine;
        bool _blocksCombat;
        bool _cachedInputEnabled = true;
        bool _cachedMotorEnabled = true;
        float _skipHold;
        string _activeDialogueId;
        string _currentSpeaker;
        string _currentText;

        public bool IsPlaying => _routine != null;
        public bool BlocksCombatInput => _blocksCombat;
        public bool SubtitlesEnabled
        {
            get => subtitlesEnabled;
            set => subtitlesEnabled = value;
        }
        public string CurrentSpeaker => _currentSpeaker;
        public string CurrentText => _currentText;
        public string ActiveDialogueId => _activeDialogueId;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            ResolvePlayerRefs();
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void SetSubtitlesEnabled(bool enabled) => subtitlesEnabled = enabled;

        public void BindWanaraDialogues(BossDialogueSO pre, BossDialogueSO post, CutsceneSequence legacyBos01 = null)
        {
            if (pre != null)
                wanaraPreEncounter = pre;
            if (post != null)
                wanaraPostEncounter = post;
            if (legacyBos01 != null)
                legacyBos01Cutscene = legacyBos01;
        }

        public bool TryPlayWanaraPreEncounter() =>
            TryPlayBossDialogue(wanaraPreEncounter);

        public bool TryPlayWanaraPostEncounter() =>
            TryPlayBossDialogue(wanaraPostEncounter);

        /// <summary>
        /// Plays <see cref="Cutscene_Bos_01"/> consumers via remake director when possible.
        /// Prefers authored <see cref="BossDialogueSO"/>; falls back to legacy sequence dialogue lines.
        /// </summary>
        public bool TryPlayLegacyBos01()
        {
            if (wanaraPreEncounter != null)
                return TryPlayBossDialogue(wanaraPreEncounter);

            CutsceneSequence sequence = legacyBos01Cutscene;
            if (sequence == null)
                sequence = Resources.Load<CutsceneSequence>("Cutscene_Bos_01");

            return TryPlayCutsceneDialogueLines(sequence, "dlg.boss.wanara.legacy_bos01", blocksCombat: false);
        }

        /// <summary>Plays PlayDialogue steps from a legacy <see cref="CutsceneSequence"/> as non-blocking subtitles.</summary>
        public bool TryPlayCutsceneDialogueLines(
            CutsceneSequence sequence,
            string dialogueId,
            bool blocksCombat = false)
        {
            return TryPlayCutsceneSequenceAsSubtitles(sequence, dialogueId, blocksCombat);
        }

        public bool TryPlayBossDialogue(BossDialogueSO dialogue)
        {
            if (dialogue == null || dialogue.LineCount <= 0)
                return false;

            if (_routine != null)
                StopCoroutine(_routine);

            _routine = StartCoroutine(BossDialogueRoutine(dialogue));
            return true;
        }

        public bool TryPresentMemoryFragment(MemoryFragmentSO fragment)
        {
            if (fragment == null)
                return false;

            LoomMetaManager.Instance?.TryUnlockMemoryFragment(fragment.FragmentId);
            OnMemoryFragmentPresented?.Invoke(fragment);

            if (subtitlesEnabled)
            {
                _currentSpeaker = fragment.DisplayTitle;
                _currentText = fragment.BodyText;
                OnSubtitleChanged?.Invoke(_currentSpeaker, _currentText);
            }

            return true;
        }

        public void SkipActiveDialogueImmediate()
        {
            if (_routine == null)
                return;

            StopCoroutine(_routine);
            _routine = null;
            FinishPresentation(recordHistory: true, unlockFragment: null);
        }

        public bool IsSkipDialogueHeld()
        {
            bool held = false;

            if (allowInteractSkip)
            {
                if (playerInput != null && playerInput.Enabled)
                {
                    // Prefer continuous hold read from Input System actions.
                }

                Keyboard kb = Keyboard.current;
                if (kb != null && kb.eKey.isPressed)
                    held = true;

                Gamepad pad = Gamepad.current;
                if (pad != null && pad.buttonNorth.isPressed)
                    held = true;
            }

            if (allowSpaceSkip)
            {
                Keyboard kb = Keyboard.current;
                if (kb != null && kb.spaceKey.isPressed)
                    held = true;
            }

            return held;
        }

        IEnumerator BossDialogueRoutine(BossDialogueSO dialogue)
        {
            _activeDialogueId = dialogue.DialogueId;
            _blocksCombat = dialogue.BlocksCombatInput;
            _skipHold = 0f;

            BeginPresentation(_blocksCombat);
            OnDialogueStarted?.Invoke();

            BossDialogueLine[] lines = dialogue.Lines;
            for (int i = 0; i < lines.Length; i++)
            {
                BossDialogueLine line = lines[i];
                PresentLine(line.speakerName, line.text);

                if (line.voiceClip != null && AudioDirector.Instance != null)
                    AudioDirector.Instance.PlayCombatAccent(line.voiceClip, transform.position, 1f);

                float auto = Mathf.Max(0.1f, line.autoAdvanceSeconds);
                float skipRequired = Mathf.Max(0.05f, dialogue.SkipHoldSeconds > 0f
                    ? dialogue.SkipHoldSeconds
                    : defaultSkipHoldSeconds);

                float elapsed = 0f;
                _skipHold = 0f;
                while (elapsed < auto)
                {
                    if (IsGloballyPaused())
                    {
                        yield return null;
                        continue;
                    }

                    float dt = Time.unscaledDeltaTime;
                    elapsed += dt;

                    if (IsSkipDialogueHeld())
                    {
                        _skipHold += dt;
                        if (_skipHold >= skipRequired)
                            break;
                    }
                    else
                    {
                        _skipHold = 0f;
                    }

                    yield return null;
                }
            }

            MemoryFragmentSO unlock = dialogue.UnlockMemoryFragmentOnComplete;
            FinishPresentation(recordHistory: true, unlockFragment: unlock);
            _routine = null;
        }

        IEnumerator CutsceneSubtitleRoutine(CutsceneSequence sequence, string dialogueId, bool blocksCombat)
        {
            _activeDialogueId = dialogueId;
            _blocksCombat = blocksCombat;
            BeginPresentation(blocksCombat);
            OnDialogueStarted?.Invoke();

            if (sequence != null && sequence.sequenceSteps != null)
            {
                for (int i = 0; i < sequence.sequenceSteps.Count; i++)
                {
                    CutsceneAction step = sequence.sequenceSteps[i];
                    if (step == null || step.actionType != CutsceneActionType.PlayDialogue)
                        continue;

                    PresentLine(step.speakerName, step.dialogueText);

                    float auto = Mathf.Max(0.5f, step.waitTime > 0f ? step.waitTime : 3f);
                    float skipRequired = Mathf.Max(0.05f, defaultSkipHoldSeconds);
                    float elapsed = 0f;
                    _skipHold = 0f;

                    while (elapsed < auto)
                    {
                        if (IsGloballyPaused())
                        {
                            yield return null;
                            continue;
                        }

                        float dt = Time.unscaledDeltaTime;
                        elapsed += dt;

                        if (IsSkipDialogueHeld())
                        {
                            _skipHold += dt;
                            if (_skipHold >= skipRequired)
                                break;
                        }
                        else
                        {
                            _skipHold = 0f;
                        }

                        yield return null;
                    }
                }
            }

            FinishPresentation(recordHistory: true, unlockFragment: null);
            _routine = null;
        }

        bool TryPlayCutsceneSequenceAsSubtitles(CutsceneSequence sequence, string dialogueId, bool blocksCombat)
        {
            if (sequence == null || sequence.sequenceSteps == null || sequence.sequenceSteps.Count == 0)
                return false;

            if (_routine != null)
                StopCoroutine(_routine);

            _routine = StartCoroutine(CutsceneSubtitleRoutine(sequence, dialogueId, blocksCombat));
            return true;
        }

        void BeginPresentation(bool blocksCombat)
        {
            ResolvePlayerRefs();
            if (!blocksCombat)
                return;

            // Soft lock only when an authored SO explicitly requests it.
            if (playerInput != null)
            {
                _cachedInputEnabled = playerInput.Enabled;
                playerInput.Enabled = false;
            }

            if (playerMotor != null)
            {
                _cachedMotorEnabled = playerMotor.CanMove;
                playerMotor.SetMovementEnabled(false);
            }
        }

        void FinishPresentation(bool recordHistory, MemoryFragmentSO unlockFragment)
        {
            if (_blocksCombat)
            {
                if (playerInput != null)
                    playerInput.Enabled = _cachedInputEnabled;
                if (playerMotor != null)
                    playerMotor.SetMovementEnabled(_cachedMotorEnabled);
            }

            _blocksCombat = false;

            if (recordHistory && !string.IsNullOrWhiteSpace(_activeDialogueId))
                LoomMetaManager.Instance?.TryRecordBossDialogue(_activeDialogueId);

            if (unlockFragment != null)
                TryPresentMemoryFragment(unlockFragment);

            ClearSubtitle();
            OnDialogueCompleted?.Invoke();
            _activeDialogueId = null;
        }

        void PresentLine(string speaker, string text)
        {
            _currentSpeaker = speaker ?? string.Empty;
            _currentText = text ?? string.Empty;
            if (subtitlesEnabled)
                OnSubtitleChanged?.Invoke(_currentSpeaker, _currentText);
        }

        void ClearSubtitle()
        {
            _currentSpeaker = string.Empty;
            _currentText = string.Empty;
            if (subtitlesEnabled)
                OnSubtitleChanged?.Invoke(string.Empty, string.Empty);
        }

        void ResolvePlayerRefs()
        {
            if (playerCombat == null)
                playerCombat = FindFirstObjectByType<PlayerCombatController>();
            if (playerMotor == null)
                playerMotor = playerCombat != null
                    ? playerCombat.GetComponent<PlayerMotor>()
                    : FindFirstObjectByType<PlayerMotor>();
            if (playerInput == null)
                playerInput = playerCombat != null
                    ? playerCombat.GetComponent<PlayerInputReader>()
                    : FindFirstObjectByType<PlayerInputReader>();
        }

        static bool IsGloballyPaused()
        {
            return TimeScaleCoordinator.Instance != null && TimeScaleCoordinator.Instance.IsGloballyPaused;
        }
    }
}

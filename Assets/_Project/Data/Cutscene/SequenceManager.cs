using System.Collections;
using TheLastSasak.Presentation;
using UnityEngine;

/// <summary>
/// Legacy cutscene runner. AdapterWrap → <see cref="DialogueDirector"/> for Bos_01 (T-103).
/// </summary>
public class SequenceManager : MonoBehaviour
{
    public static SequenceManager Instance;

    [Header("Managers Reference")]
    public UIDialogueManager dialogueManager;
    public PlayerMovement playerMovement;

    private bool isWaitingForDialogue;

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }

    private void OnEnable()
    {
        UIDialogueManager.OnDialogueFinished += ResumeFromDialogue;
    }

    private void OnDisable()
    {
        UIDialogueManager.OnDialogueFinished -= ResumeFromDialogue;
    }

    private void ResumeFromDialogue()
    {
        isWaitingForDialogue = false;
    }

    public void StartCutscene(CutsceneSequence sequence)
    {
        if (sequence == null)
            return;

        // Remake path: Bos_01 prefers non-blocking DialogueDirector (§39.3).
        if (DialogueDirector.Instance != null &&
            sequence.name.IndexOf("Bos_01", System.StringComparison.OrdinalIgnoreCase) >= 0)
        {
            if (DialogueDirector.Instance.TryPlayLegacyBos01())
                return;
        }

        StartCoroutine(RunSequence(sequence));
    }

    private IEnumerator RunSequence(CutsceneSequence sequence)
    {
        if (playerMovement != null)
            playerMovement.SetMovementState(false);

        foreach (CutsceneAction step in sequence.sequenceSteps)
        {
            switch (step.actionType)
            {
                case CutsceneActionType.SwitchCamera:
                    CameraEventManager.TriggerSwitchCamera(step.cameraID);
                    if (step.waitForCompletion)
                        yield return new WaitForSeconds(step.waitTime);
                    break;

                case CutsceneActionType.PlayDialogue:
                    isWaitingForDialogue = true;
                    if (dialogueManager != null)
                        dialogueManager.PlayDialogue(step);

                    if (step.waitForCompletion)
                        yield return new WaitUntil(() => !isWaitingForDialogue);
                    break;

                case CutsceneActionType.WaitDuration:
                    if (step.waitForCompletion)
                        yield return new WaitForSeconds(step.waitTime);
                    break;

                case CutsceneActionType.EndCutscene:
                    goto EndSequence;
            }
        }

        EndSequence:
        if (dialogueManager != null)
            dialogueManager.HideDialogue();
        CameraEventManager.TriggerSwitchCamera("Player");

        if (playerMovement != null)
            playerMovement.SetMovementState(true);
    }
}

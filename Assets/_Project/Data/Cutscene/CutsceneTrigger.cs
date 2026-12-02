using TheLastSasak.Narrative;
using TheLastSasak.Presentation;
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class CutsceneTrigger : MonoBehaviour
{
    [Tooltip("Masukkan file data cutscene (ScriptableObject) ke sini")]
    public CutsceneSequence cutsceneToPlay;

    [Tooltip("Remake boss dialogue (preferred over legacy CutsceneSequence when assigned).")]
    [SerializeField] BossDialogueSO bossDialogue;

    [Tooltip("Apakah cutscene ini hanya bisa dimainkan sekali?")]
    public bool playOnlyOnce = true;

    [Tooltip("§39.3 — prefer DialogueDirector so combat input stays responsive.")]
    [SerializeField] bool preferDialogueDirector = true;

    private bool hasTriggered;

    private void OnTriggerEnter(Collider other)
    {
        if (hasTriggered && playOnlyOnce)
            return;

        if (!other.CompareTag("Player"))
            return;

        if (preferDialogueDirector && DialogueDirector.Instance != null)
        {
            bool started = false;

            if (bossDialogue != null)
            {
                started = DialogueDirector.Instance.TryPlayBossDialogue(bossDialogue);
            }
            else if (cutsceneToPlay != null &&
                     cutsceneToPlay.name.IndexOf("Bos_01", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                started = DialogueDirector.Instance.TryPlayLegacyBos01();
            }
            else if (cutsceneToPlay != null)
            {
                started = DialogueDirector.Instance.TryPlayCutsceneDialogueLines(
                    cutsceneToPlay,
                    $"dlg.cutscene.{cutsceneToPlay.name}",
                    blocksCombat: false);
            }

            if (started)
            {
                hasTriggered = true;
                return;
            }
        }

        if (cutsceneToPlay != null)
        {
            hasTriggered = true;
            if (SequenceManager.Instance != null)
                SequenceManager.Instance.StartCutscene(cutsceneToPlay);
            else
                Debug.LogWarning("[CutsceneTrigger] SequenceManager missing; assign DialogueDirector for remake path.", this);
        }
        else
        {
            Debug.LogWarning("Naskah cutscene belum dimasukkan ke Trigger!", this);
        }
    }
}

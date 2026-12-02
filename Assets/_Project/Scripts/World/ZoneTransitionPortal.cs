using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Level exit / zone portal. Loads a target scene when the player presses Interact (or auto on enter).
/// </summary>
[DisallowMultipleComponent]
public class ZoneTransitionPortal : MonoBehaviour
{
    public enum ActivationMode
    {
        InteractPrompt,
        AutoOnEnter
    }

    [SerializeField] private string targetSceneName = "Hub";
    [SerializeField] private ActivationMode mode = ActivationMode.InteractPrompt;
    [SerializeField] private string promptText = "[E] Enter";
    [SerializeField] private KeyCode interactKey = KeyCode.E;
    [SerializeField] private bool requirePlayerTag = true;

    private bool _playerInside;

    public string PromptText => promptText;
    public bool PlayerInside => _playerInside;

    private void OnTriggerEnter(Collider other)
    {
        if (!IsPlayer(other))
            return;

        _playerInside = true;
        if (mode == ActivationMode.AutoOnEnter)
            Transition();
    }

    private void OnTriggerExit(Collider other)
    {
        if (!IsPlayer(other))
            return;
        _playerInside = false;
    }

    private void Update()
    {
        if (!_playerInside || mode != ActivationMode.InteractPrompt)
            return;

        if (Input.GetKeyDown(interactKey))
            Transition();
    }

    public void Transition()
    {
        if (string.IsNullOrWhiteSpace(targetSceneName))
        {
            Debug.LogWarning($"[ZoneTransitionPortal] {name} has empty targetSceneName.", this);
            return;
        }

        SceneManager.LoadScene(targetSceneName);
    }

    private bool IsPlayer(Collider other)
    {
        if (!requirePlayerTag)
            return true;
        return other.CompareTag("Player") || other.GetComponentInParent<PlayerMotor>() != null;
    }
}

/// <summary>Alias component for LevelExitTrigger naming in design docs.</summary>
public class LevelExitTrigger : ZoneTransitionPortal
{
}

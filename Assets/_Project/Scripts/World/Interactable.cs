using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Base world interactable (T-85). Gameplay logic stays on Root; Visual child is presentation only.
/// </summary>
public class Interactable : MonoBehaviour
{
    public string Prompt = "Interact";

    public UnityEvent OnInteract;

    [Header("Gate")]
    [SerializeField] protected bool interactOnce;
    [SerializeField] protected bool consumed;

    public bool IsConsumed => consumed;
    public virtual bool CanInteract => !consumed;

    public virtual string GetPrompt() => Prompt;

    public virtual void Interact()
    {
        if (!CanInteract)
            return;

        OnInteract?.Invoke();
        OnInteracted();

        if (interactOnce)
            consumed = true;
    }

    protected virtual void OnInteracted()
    {
    }

    public virtual void ResetInteractable()
    {
        consumed = false;
    }
}

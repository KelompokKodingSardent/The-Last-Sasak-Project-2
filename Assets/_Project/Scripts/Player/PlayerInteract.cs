using UnityEngine;

/// <summary>
/// Player interact scanner (T-85). Uses <see cref="Interactable.CanInteract"/> / <see cref="Interactable.GetPrompt"/>.
/// Does not auto-attack; Interact input only (§47.3).
/// </summary>
public class PlayerInteract : MonoBehaviour
{
    public float Range = 2.2f;
    [SerializeField] LayerMask interactMask = ~0;

    PlayerInputReader input;
    Interactable _currentFocus;

    public Interactable CurrentFocus => _currentFocus;
    public string CurrentPrompt => _currentFocus != null && _currentFocus.CanInteract
        ? _currentFocus.GetPrompt()
        : string.Empty;

    void Awake() => input = GetComponent<PlayerInputReader>();

    void Update()
    {
        _currentFocus = FindClosestInteractable();

        if (input == null || !input.InteractPressed)
            return;

        if (_currentFocus != null && _currentFocus.CanInteract)
            _currentFocus.Interact();
    }

    Interactable FindClosestInteractable()
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, Range, interactMask, QueryTriggerInteraction.Collide);
        Interactable closest = null;
        float best = Range;
        for (int i = 0; i < hits.Length; i++)
        {
            Interactable interactable = hits[i].GetComponentInParent<Interactable>();
            if (interactable == null || !interactable.CanInteract)
                continue;
            float d = Vector3.Distance(transform.position, interactable.transform.position);
            if (d < best)
            {
                best = d;
                closest = interactable;
            }
        }

        return closest;
    }

    // Legacy Collectible auto-grant (+2 souls / +10 exp) removed.
    // Collectibles with LootPickup are handled by LootCollector via OnTriggerEnter
    // and/or ILootInteractable when using Interact input.
}

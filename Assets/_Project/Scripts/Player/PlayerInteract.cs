using UnityEngine;

public class PlayerInteract : MonoBehaviour
{
    public float Range = 2.2f;
    PlayerInputReader input;

    void Awake() => input = GetComponent<PlayerInputReader>();

    void Update()
    {
        if (input == null || !input.InteractPressed)
            return;

        Collider[] hits = Physics.OverlapSphere(transform.position, Range);
        Interactable closest = null;
        float best = Range;
        for (int i = 0; i < hits.Length; i++)
        {
            Interactable interactable = hits[i].GetComponentInParent<Interactable>();
            if (interactable == null)
                continue;
            float d = Vector3.Distance(transform.position, interactable.transform.position);
            if (d < best)
            {
                best = d;
                closest = interactable;
            }
        }

        closest?.Interact();
    }

    // Legacy Collectible auto-grant (+2 souls / +10 exp) removed.
    // Collectibles with LootPickup are handled by LootCollector via OnTriggerEnter
    // and/or ILootInteractable when using Interact input.
}
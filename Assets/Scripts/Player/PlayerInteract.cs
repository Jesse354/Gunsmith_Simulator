using UnityEngine;
using TMPro;

public class PlayerInteract : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform lookOrigin;      // the camera
    [SerializeField] private TMP_Text promptText;       // text on the Canvas
    [SerializeField] private PlayerHealth playerHealth; // optional: no interacting while dead

    [Header("Settings")]
    [SerializeField] private float interactRange = 3f;
    [SerializeField] private KeyCode interactKey = KeyCode.E;

    private void Update()
    {
        if (playerHealth != null && playerHealth.IsDead)
        {
            SetPrompt("");
            return;
        }

        IInteractable target = FindInteractable();
        SetPrompt(target != null ? target.GetPrompt() : "");

        if (target != null && Input.GetKeyDown(interactKey))
        {
            target.Interact();
        }
    }

    private void OnDisable()
    {
        SetPrompt("");
    }

    private IInteractable FindInteractable()
    {
        if (lookOrigin == null) return null;

        RaycastHit hit;
        if (Physics.Raycast(lookOrigin.position, lookOrigin.forward, out hit, interactRange, ~0, QueryTriggerInteraction.Ignore))
        {
            return hit.collider.GetComponentInParent<IInteractable>();
        }

        return null;
    }

    private void SetPrompt(string text)
    {
        if (promptText != null && promptText.text != text)
        {
            promptText.text = text;
        }
    }
}
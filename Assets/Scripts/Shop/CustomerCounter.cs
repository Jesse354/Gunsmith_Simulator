using UnityEngine;

public class CustomerCounter : MonoBehaviour, IInteractable
{
    public string GetPrompt()
    {
        CustomerDirector director = FindFirstObjectByType<CustomerDirector>();
        if (director == null || director.CurrentOrder == null)
            return "Counter — no customer waiting";
        return "Help customer: " + director.CurrentOrder.customerName + " [E]";
    }

    public void Interact()
    {
        CustomerOrderUI ui = FindFirstObjectByType<CustomerOrderUI>();
        if (ui != null) ui.Open();
    }
}

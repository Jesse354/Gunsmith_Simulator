using UnityEngine;

public class DayNightManager : MonoBehaviour
{
    public DayNightController controller;

    private void Awake()
    {
        if (controller == null)
            controller = GetComponent<DayNightController>();
        if (controller == null)
            controller = gameObject.AddComponent<DayNightController>();
    }

    public GamePhase CurrentPhase
    {
        get { return GunsmithGameManager.Instance != null ? GunsmithGameManager.Instance.Phase : GamePhase.Morning; }
    }

    public int CurrentDay
    {
        get { return GunsmithGameManager.Instance != null ? GunsmithGameManager.Instance.Day : 1; }
    }
}

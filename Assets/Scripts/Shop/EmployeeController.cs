using UnityEngine;

public class EmployeeController : MonoBehaviour
{
    public bool EmployeesPresent { get; private set; }

    private void Update()
    {
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (gm == null) return;
        if (!RunRules.DayNightProgressionAllowed(RunRules.MainMenuHoldsGameplay())) return;
        EmployeesPresent = RunRules.EmployeesMayAutomatePresses(gm.Phase) && gm.HiredEmployees > 0;
        if (!EmployeesPresent)
            SendHome();
    }

    public void SendHome()
    {
        EmployeesPresent = false;
        AmmoPressStation[] presses = FindObjectsByType<AmmoPressStation>(FindObjectsSortMode.None);
        foreach (var press in presses)
            press.StopForAfterHours();
    }
}

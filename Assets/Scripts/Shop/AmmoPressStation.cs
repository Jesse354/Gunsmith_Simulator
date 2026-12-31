using UnityEngine;

public class AmmoPressStation : MonoBehaviour, IInteractable
{
    public int pressIndex;
    public string selectedCaliberId = "Ammo_9mm";
    public EnumsAmmoTypeForCost selectedAmmoType = EnumsAmmoTypeForCost.FMJ;
    public bool IsBusy { get; private set; }
    public float RemainingSeconds { get; private set; }
    public bool AutomatedToday { get; private set; }

    private Enums.AmmoType pendingAmmoType;
    private string pendingCaliberId;
    private int pendingRounds;

    public string GetPrompt()
    {
        if (IsBusy) return "Ammo Press working... " + RemainingSeconds.ToString("0.0") + "s";
        return "Ammo Press [E]";
    }

    public void Interact()
    {
        AmmoPressUI ui = FindFirstObjectByType<AmmoPressUI>();
        if (ui != null) ui.Open(this);
    }

    private void Update()
    {
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (gm == null) return;
        if (!RunRules.DayNightProgressionAllowed(RunRules.MainMenuHoldsGameplay())) return;

        if (IsBusy)
        {
            RemainingSeconds -= Time.deltaTime;
            if (RemainingSeconds <= 0f)
                FinishBatch();
            return;
        }

        if (RunRules.EmployeesMayAutomatePresses(gm.Phase) && pressIndex < gm.HiredEmployees)
        {
            AutomatedToday = true;
            TryStartBatch(true);
        }
        else
        {
            AutomatedToday = false;
        }
    }

    public bool TryStartBatch(bool automated)
    {
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (gm == null || IsBusy) return false;
        if (automated && !RunRules.EmployeesMayAutomatePresses(gm.Phase)) return false;
        if (!automated && (gm.Phase == GamePhase.NightDefense || gm.Phase == GamePhase.Victory || gm.Phase == GamePhase.Defeat)) return false;
        if (!gm.CanCraftAmmo(selectedCaliberId, selectedAmmoType, RunRules.AmmoPressBatchSize)) return false;
        if (!gm.ConsumeReloadingForBatch(selectedCaliberId, selectedAmmoType, RunRules.AmmoPressBatchSize)) return false;

        pendingCaliberId = selectedCaliberId;
        pendingAmmoType = RuntimePartLibrary.Instance != null
            ? RuntimePartLibrary.Instance.ToAmmoType(selectedAmmoType)
            : Enums.AmmoType.FMJ;
        pendingRounds = RunRules.AmmoPressBatchSize;
        IsBusy = true;
        RemainingSeconds = RunRules.AmmoPressBatchSeconds;
        return true;
    }

    private void FinishBatch()
    {
        IsBusy = false;
        RemainingSeconds = 0f;
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (gm != null)
            gm.AddCraftedAmmo(pendingCaliberId, pendingAmmoType, pendingRounds);
        ShopHud.ShowToast("Pressed " + pendingRounds + " " + pendingAmmoType + " (" + pendingCaliberId + ")");
    }

    public void StopForAfterHours()
    {
        AutomatedToday = false;
    }
}

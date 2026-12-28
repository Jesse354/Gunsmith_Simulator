using UnityEngine;
using UnityEngine.UI;

public class ComputerTerminalUI : MonoBehaviour
{
    private GameObject panel;
    private Text body;
    private ComputerTerminal terminal;
    private string selectedCaliber = "Ammo_9mm";

    private void Awake()
    {
        terminal = FindFirstObjectByType<ComputerTerminal>();
        Build();
        Close();
    }

    public void Open()
    {
        if (terminal == null) terminal = FindFirstObjectByType<ComputerTerminal>();
        panel.SetActive(true);
        ShopHud.SetUiOpen(true);
        Refresh();
    }

    public void Close()
    {
        if (panel != null) panel.SetActive(false);
        ShopHud.SetUiOpen(false);
    }

    private void Refresh()
    {
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (gm == null || body == null) return;
        ReloadingRecord rec = gm.GetReloading(selectedCaliber);
        body.text = "Cash $" + gm.Cash +
                    "\nPresses " + gm.OwnedAmmoPresses + "  Employees " + gm.HiredEmployees + "/" + gm.OwnedAmmoPresses +
                    "  Wage $" + RunRules.EmployeeWagePerDay + "/day" +
                    "\nCaliber " + selectedCaliber +
                    "  Brass " + rec.brass + "  Powder " + rec.powder + "  Primers " + rec.primers + "  Bullets " + rec.bullets +
                    "\nDefenses B/S/M/T: " + gm.GetOwnedDefense(DefenseKind.Barricade) + "/" +
                    gm.GetOwnedDefense(DefenseKind.SpikeTrap) + "/" +
                    gm.GetOwnedDefense(DefenseKind.Mine) + "/" +
                    gm.GetOwnedDefense(DefenseKind.Turret);
    }

    private void Build()
    {
        Canvas canvas = UiFactory.CreateCanvas("ComputerCanvas");
        canvas.transform.SetParent(transform, false);
        panel = UiFactory.CreatePanel(canvas.transform, "PcPanel", new Vector2(860f, 620f));
        body = UiFactory.CreateText(panel.transform, "Body", "", 20, TextAnchor.UpperLeft);
        RectTransform brt = body.rectTransform;
        brt.anchorMin = new Vector2(0f, 1f);
        brt.anchorMax = new Vector2(1f, 1f);
        brt.pivot = new Vector2(0.5f, 1f);
        brt.anchoredPosition = new Vector2(0f, -16f);
        brt.sizeDelta = new Vector2(-32f, 140f);

        float y = -170f;
        AddButton("Buy Standard Grip stock", y, () => BuyPart("Standard Grip")); y -= 42f;
        AddButton("Buy 9mm Receiver stock", y, () => BuyPart("9mm_Receiver")); y -= 42f;
        AddButton("Buy Short Barrel stock", y, () => BuyPart("R_Short_OneInNine_Fair")); y -= 42f;
        AddButton("Buy Hollow Point blueprint", y, () => BuyBlueprint("Hollow Point")); y -= 42f;
        AddButton("Buy Brass / Powder / Primers / Bullets", y, BuyReloadingPacks); y -= 42f;
        AddButton("Buy Ammo Press", y, () => { if (terminal != null) terminal.BuyPress(); Refresh(); }); y -= 42f;
        AddButton("Hire Employee (1 per press)", y, () => { if (terminal != null) terminal.HireEmployee(); Refresh(); }); y -= 42f;
        AddButton("Buy Barricade / Spikes / Mine / Turret", y, BuyDefenses); y -= 42f;

        Button close = UiFactory.CreateButton(panel.transform, "Close", new Vector2(140f, 40f));
        RectTransform crt = close.GetComponent<RectTransform>();
        crt.anchorMin = new Vector2(1f, 0f);
        crt.anchorMax = new Vector2(1f, 0f);
        crt.pivot = new Vector2(1f, 0f);
        crt.anchoredPosition = new Vector2(-16f, 16f);
        close.onClick.AddListener(Close);
    }

    private void AddButton(string label, float y, UnityEngine.Events.UnityAction action)
    {
        Button b = UiFactory.CreateButton(panel.transform, label, new Vector2(520f, 36f));
        RectTransform rt = b.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(24f, y);
        b.onClick.AddListener(action);
    }

    private void BuyPart(string id)
    {
        if (terminal != null) terminal.BuyPart(id);
        Refresh();
    }

    private void BuyBlueprint(string id)
    {
        if (terminal != null) terminal.BuyBlueprint(id);
        Refresh();
    }

    private void BuyReloadingPacks()
    {
        if (terminal == null) return;
        terminal.BuyReloading(selectedCaliber, ReloadingComponent.Brass);
        terminal.BuyReloading(selectedCaliber, ReloadingComponent.Powder);
        terminal.BuyReloading(selectedCaliber, ReloadingComponent.Primers);
        terminal.BuyReloading(selectedCaliber, ReloadingComponent.Bullets);
        Refresh();
    }

    private void BuyDefenses()
    {
        if (terminal == null) return;
        terminal.BuyDefense(DefenseKind.Barricade);
        terminal.BuyDefense(DefenseKind.SpikeTrap);
        terminal.BuyDefense(DefenseKind.Mine);
        terminal.BuyDefense(DefenseKind.Turret);
        Refresh();
    }
}

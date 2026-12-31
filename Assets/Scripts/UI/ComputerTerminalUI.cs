using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class ComputerTerminalUI : MonoBehaviour
{
    private GameObject panel;
    private Text body;
    private ComputerTerminal terminal;
    private string selectedCaliber = "Ammo_9mm";
    private Transform listRoot;
    private RectTransform listContent;
    private Button pressButton;
    private Button hireButton;
    private Text pressLabel;
    private Text hireLabel;

    private void Awake()
    {
        terminal = FindFirstObjectByType<ComputerTerminal>();
        Build();
        Close();
    }

    public bool IsOpen
    {
        get { return panel != null && panel.activeSelf; }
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
        RefreshFooterPrices(gm);
        body.text = "Cash $" + gm.Cash +
                    "\nPresses " + gm.OwnedAmmoPresses + "  Employees " + gm.HiredEmployees + "/" + gm.OwnedAmmoPresses +
                    "  Wage $" + RunRules.EmployeeWagePerDay + "/day" +
                    "\nCaliber " + selectedCaliber +
                    "  Brass " + rec.brass + "  Powder " + rec.powder + "  Primers " + rec.primers + "  Bullets " + rec.bullets +
                    "\nDefenses B/S/M/T: " + gm.GetOwnedDefense(DefenseKind.Barricade) + "/" +
                    gm.GetOwnedDefense(DefenseKind.SpikeTrap) + "/" +
                    gm.GetOwnedDefense(DefenseKind.Mine) + "/" +
                    gm.GetOwnedDefense(DefenseKind.Turret);
        RebuildShopList();
    }

    private void Build()
    {
        Canvas canvas = UiFactory.CreateCanvas("ComputerCanvas");
        canvas.transform.SetParent(transform, false);
        panel = UiFactory.CreatePanel(canvas.transform, "PcPanel", new Vector2(920f, 700f));
        body = UiFactory.CreateText(panel.transform, "Body", "", 20, TextAnchor.UpperLeft);
        RectTransform brt = body.rectTransform;
        brt.anchorMin = new Vector2(0f, 1f);
        brt.anchorMax = new Vector2(1f, 1f);
        brt.pivot = new Vector2(0.5f, 1f);
        brt.anchoredPosition = new Vector2(0f, -16f);
        brt.sizeDelta = new Vector2(-32f, 120f);

        listRoot = UiFactory.CreateScrollContent(panel.transform, "ShopList", new Vector2(16f, 72f), new Vector2(-16f, -148f));
        listContent = listRoot.GetComponent<RectTransform>();

        pressButton = UiFactory.CreateButton(panel.transform, "Buy Ammo Press", new Vector2(240f, 40f));
        PlaceFooter(pressButton, 16f);
        pressButton.onClick.AddListener(() => { if (terminal != null) terminal.BuyPress(); Refresh(); });
        pressLabel = pressButton.GetComponentInChildren<Text>();

        hireButton = UiFactory.CreateButton(panel.transform, "Hire Employee", new Vector2(240f, 40f));
        PlaceFooter(hireButton, 268f);
        hireButton.onClick.AddListener(() => { if (terminal != null) terminal.HireEmployee(); Refresh(); });
        hireLabel = hireButton.GetComponentInChildren<Text>();

        Button close = UiFactory.CreateButton(panel.transform, "Close", new Vector2(140f, 40f));
        RectTransform crt = close.GetComponent<RectTransform>();
        crt.anchorMin = new Vector2(1f, 0f);
        crt.anchorMax = new Vector2(1f, 0f);
        crt.pivot = new Vector2(1f, 0f);
        crt.anchoredPosition = new Vector2(-16f, 16f);
        close.onClick.AddListener(Close);
    }

    private void RebuildShopList()
    {
        if (listRoot == null) return;
        UiFactory.ClearChildren(listRoot);

        GunsmithGameManager gm = GunsmithGameManager.Instance;
        RuntimePartLibrary lib = RuntimePartLibrary.Instance;
        int index = 0;

        AddShopButton("Cycle caliber (" + selectedCaliber + ")", index++, CycleCaliber);
        AddShopButton("Buy Brass pack $" + CampaignBalance.ReloadingPackPrice(ReloadingComponent.Brass) +
                      "  x" + CampaignBalance.ReloadingPackSize, index++, () => BuyReloading(ReloadingComponent.Brass));
        AddShopButton("Buy Powder pack $" + CampaignBalance.ReloadingPackPrice(ReloadingComponent.Powder) +
                      "  x" + CampaignBalance.ReloadingPackSize, index++, () => BuyReloading(ReloadingComponent.Powder));
        AddShopButton("Buy Primers pack $" + CampaignBalance.ReloadingPackPrice(ReloadingComponent.Primers) +
                      "  x" + CampaignBalance.ReloadingPackSize, index++, () => BuyReloading(ReloadingComponent.Primers));
        AddShopButton("Buy Bullets pack $" + CampaignBalance.ReloadingPackPrice(ReloadingComponent.Bullets) +
                      "  x" + CampaignBalance.ReloadingPackSize, index++, () => BuyReloading(ReloadingComponent.Bullets));

        AddShopButton("Buy Barricade $" + CampaignBalance.DefensePrice(DefenseKind.Barricade), index++, () => BuyDefense(DefenseKind.Barricade));
        AddShopButton("Buy Spike Trap $" + CampaignBalance.DefensePrice(DefenseKind.SpikeTrap), index++, () => BuyDefense(DefenseKind.SpikeTrap));
        AddShopButton("Buy Mine $" + CampaignBalance.DefensePrice(DefenseKind.Mine), index++, () => BuyDefense(DefenseKind.Mine));
        AddShopButton("Buy Turret $" + CampaignBalance.DefensePrice(DefenseKind.Turret), index++, () => BuyDefense(DefenseKind.Turret));

        foreach (string id in CollectCatalogIds(lib))
        {
            string captured = id;
            int stockPrice = CampaignBalance.PartBuyPrice(captured);
            AddShopButton("Buy " + captured + " stock $" + stockPrice, index++, () => BuyPart(captured));
            if (gm != null && !gm.IsBlueprintUnlocked(captured))
            {
                int bpPrice = CampaignBalance.BlueprintPrice(captured);
                AddShopButton("Buy " + captured + " blueprint $" + bpPrice, index++, () => BuyBlueprint(captured));
            }
        }

        if (listContent != null)
            listContent.sizeDelta = new Vector2(0f, 16f + index * 40f);
    }

    private void AddShopButton(string label, int index, UnityEngine.Events.UnityAction action)
    {
        Button button = UiFactory.CreateButton(listRoot, label, new Vector2(820f, 36f));
        button.onClick.AddListener(action);
        RectTransform rt = button.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(8f, -8f - index * 40f);
    }

    private static List<string> CollectCatalogIds(RuntimePartLibrary lib)
    {
        var ids = new List<string>();
        var seen = new HashSet<string>();
        if (lib == null) return ids;
        foreach (var receiver in lib.AllReceivers)
            AddId(ids, seen, receiver != null ? receiver.name : null);
        foreach (var barrel in lib.AllBarrels)
            AddId(ids, seen, barrel != null ? barrel.name : null);
        foreach (var part in lib.AllParts)
            AddId(ids, seen, part != null ? part.name : null);
        int day = gmDay();
        if (RunRules.CatalogShouldIncludeAutoSear(lib.catalog != null && lib.catalog.autoSear != null, day))
            AddId(ids, seen, RunRules.AutoSearId);
        ids.Sort();
        return ids;
    }

    private void RefreshFooterPrices(GunsmithGameManager gm)
    {
        if (gm == null) return;
        int pressPrice = CampaignBalance.PressPrice(gm.OwnedAmmoPresses);
        int hirePrice = RunRules.EmployeeWagePerDay;
        if (pressLabel != null) pressLabel.text = "Buy Ammo Press $" + pressPrice;
        if (hireLabel != null) hireLabel.text = "Hire Employee $" + hirePrice;
    }

    private static int gmDay()
    {
        return GunsmithGameManager.Instance != null ? GunsmithGameManager.Instance.Day : 1;
    }

    private static void AddId(List<string> ids, HashSet<string> seen, string id)
    {
        if (string.IsNullOrEmpty(id) || !seen.Add(id)) return;
        ids.Add(id);
    }

    private void CycleCaliber()
    {
        RuntimePartLibrary lib = RuntimePartLibrary.Instance;
        if (lib == null) return;
        var ids = new List<string>();
        foreach (var caliber in lib.AllCalibers)
            if (caliber != null) ids.Add(RuntimePartLibrary.IdOf(caliber));
        if (ids.Count == 0) return;
        ids.Sort();
        int current = ids.IndexOf(selectedCaliber);
        selectedCaliber = ids[(current + 1 + ids.Count) % ids.Count];
        Refresh();
    }

    private static void PlaceFooter(Button button, float x)
    {
        RectTransform rt = button.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(0f, 0f);
        rt.pivot = new Vector2(0f, 0f);
        rt.anchoredPosition = new Vector2(x, 16f);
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

    private void BuyReloading(ReloadingComponent component)
    {
        if (terminal != null) terminal.BuyReloading(selectedCaliber, component);
        Refresh();
    }

    private void BuyDefense(DefenseKind kind)
    {
        if (terminal != null) terminal.BuyDefense(kind);
        Refresh();
    }
}

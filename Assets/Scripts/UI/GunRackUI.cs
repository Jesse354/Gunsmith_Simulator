using UnityEngine;
using UnityEngine.UI;

public class GunRackUI : MonoBehaviour
{
    private GameObject panel;
    private Text body;
    private int selectedFirearmIndex;

    private void Awake()
    {
        Build();
        Close();
    }

    public bool IsOpen
    {
        get { return panel != null && panel.activeSelf; }
    }

    public void Open()
    {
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
        ClampSelection(gm);
        string text = gm.RackLocked ? "Rack locked.\n" : "Assign up to 3 personal guns.\n";
        for (int i = 0; i < gm.GunRack.Length; i++)
            text += "Slot " + (i + 1) + ": " + (gm.GunRack[i] != null ? gm.GunRack[i].weaponName : "(empty)") + "\n";
        text += "\nSelected firearm: " + SelectedName(gm) + "\n";
        text += "Personal firearms:\n";
        for (int i = 0; i < gm.PersonalFirearms.Count; i++)
        {
            CraftedWeapon weapon = gm.PersonalFirearms[i];
            if (weapon == null) continue;
            text += (i == selectedFirearmIndex ? "> " : "- ") + weapon.weaponName + "\n";
        }
        body.text = text;
    }

    private void Build()
    {
        Canvas canvas = UiFactory.CreateCanvas("GunRackCanvas");
        canvas.transform.SetParent(transform, false);
        panel = UiFactory.CreatePanel(canvas.transform, "RackPanel", new Vector2(640f, 520f));
        body = UiFactory.CreateText(panel.transform, "Body", "", 20, TextAnchor.UpperLeft);
        RectTransform brt = body.rectTransform;
        brt.anchorMin = new Vector2(0f, 1f);
        brt.anchorMax = new Vector2(1f, 1f);
        brt.pivot = new Vector2(0.5f, 1f);
        brt.anchoredPosition = new Vector2(0f, -16f);
        brt.sizeDelta = new Vector2(-32f, 280f);

        Button cycle = UiFactory.CreateButton(panel.transform, "Cycle selected gun", new Vector2(280f, 36f));
        RectTransform cycleRt = cycle.GetComponent<RectTransform>();
        cycleRt.anchorMin = new Vector2(0f, 0f);
        cycleRt.anchorMax = new Vector2(0f, 0f);
        cycleRt.pivot = new Vector2(0f, 0f);
        cycleRt.anchoredPosition = new Vector2(20f, 188f);
        cycle.onClick.AddListener(CycleSelection);

        for (int i = 0; i < 3; i++)
        {
            int slot = i;
            Button b = UiFactory.CreateButton(panel.transform, "Assign selected gun to slot " + (i + 1), new Vector2(320f, 36f));
            RectTransform rt = b.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0f, 0f);
            rt.anchoredPosition = new Vector2(20f, 20f + i * 42f);
            b.onClick.AddListener(() => Assign(slot));
        }

        Button close = UiFactory.CreateButton(panel.transform, "Close", new Vector2(140f, 40f));
        RectTransform crt = close.GetComponent<RectTransform>();
        crt.anchorMin = new Vector2(1f, 0f);
        crt.anchorMax = new Vector2(1f, 0f);
        crt.pivot = new Vector2(1f, 0f);
        crt.anchoredPosition = new Vector2(-16f, 16f);
        close.onClick.AddListener(Close);
    }

    private void CycleSelection()
    {
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (gm == null || gm.PersonalFirearms.Count == 0) return;
        selectedFirearmIndex = (selectedFirearmIndex + 1) % gm.PersonalFirearms.Count;
        Refresh();
    }

    private void Assign(int slot)
    {
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (gm == null || gm.PersonalFirearms.Count == 0) return;
        ClampSelection(gm);
        gm.AssignRackSlot(slot, gm.PersonalFirearms[selectedFirearmIndex]);
        Refresh();
    }

    private void ClampSelection(GunsmithGameManager gm)
    {
        if (gm.PersonalFirearms.Count == 0)
        {
            selectedFirearmIndex = 0;
            return;
        }
        if (selectedFirearmIndex < 0 || selectedFirearmIndex >= gm.PersonalFirearms.Count)
            selectedFirearmIndex = 0;
    }

    private string SelectedName(GunsmithGameManager gm)
    {
        if (gm.PersonalFirearms.Count == 0) return "(none)";
        CraftedWeapon weapon = gm.PersonalFirearms[selectedFirearmIndex];
        return weapon != null ? weapon.weaponName : "(none)";
    }
}

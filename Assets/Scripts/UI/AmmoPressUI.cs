using UnityEngine;
using UnityEngine.UI;

public class AmmoPressUI : MonoBehaviour
{
    private GameObject panel;
    private Text body;
    private AmmoPressStation press;

    private void Awake()
    {
        Build();
        Close();
    }

    public bool IsOpen
    {
        get { return panel != null && panel.activeSelf; }
    }

    public void Open(AmmoPressStation target)
    {
        press = target;
        panel.SetActive(true);
        ShopHud.SetUiOpen(true);
        Refresh();
    }

    public void Close()
    {
        if (panel != null) panel.SetActive(false);
        ShopHud.SetUiOpen(false);
    }

    private void Update()
    {
        if (panel != null && panel.activeSelf) Refresh();
    }

    private void Refresh()
    {
        if (press == null || body == null) return;
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        ReloadingRecord rec = gm != null ? gm.GetReloading(press.selectedCaliberId) : new ReloadingRecord();
        body.text = "Press " + (press.pressIndex + 1) +
                    "\nCaliber " + press.selectedCaliberId + "  Type " + press.selectedAmmoType +
                    "\nBrass " + rec.brass + "  Powder " + rec.powder + "  Primers " + rec.primers + "  Bullets " + rec.bullets +
                    "\nBatch " + RunRules.AmmoPressBatchSize + " rounds / " + RunRules.AmmoPressBatchSeconds + "s" +
                    "\n" + (press.IsBusy ? "Working " + press.RemainingSeconds.ToString("0.0") + "s" : "Idle") +
                    "\nEmployees automate this press only during the day shift.";
    }

    private void Build()
    {
        Canvas canvas = UiFactory.CreateCanvas("AmmoPressCanvas");
        canvas.transform.SetParent(transform, false);
        panel = UiFactory.CreatePanel(canvas.transform, "PressPanel", new Vector2(640f, 460f));
        body = UiFactory.CreateText(panel.transform, "Body", "", 20, TextAnchor.UpperLeft);
        RectTransform brt = body.rectTransform;
        brt.anchorMin = new Vector2(0f, 1f);
        brt.anchorMax = new Vector2(1f, 1f);
        brt.pivot = new Vector2(0.5f, 1f);
        brt.anchoredPosition = new Vector2(0f, -16f);
        brt.sizeDelta = new Vector2(-32f, 180f);

        AddTypeButton("FMJ", EnumsAmmoTypeForCost.FMJ, -210f);
        AddTypeButton("Hollow Point", EnumsAmmoTypeForCost.HollowPoint, -252f);
        AddTypeButton("AP", EnumsAmmoTypeForCost.AP, -294f);
        AddTypeButton("Incendiary", EnumsAmmoTypeForCost.Incendiary, -336f);

        Button start = UiFactory.CreateButton(panel.transform, "Start 10s Batch", new Vector2(220f, 40f));
        RectTransform srt = start.GetComponent<RectTransform>();
        srt.anchorMin = new Vector2(0f, 0f);
        srt.anchorMax = new Vector2(0f, 0f);
        srt.pivot = new Vector2(0f, 0f);
        srt.anchoredPosition = new Vector2(20f, 20f);
        start.onClick.AddListener(() => { if (press != null) press.TryStartBatch(false); Refresh(); });

        Button close = UiFactory.CreateButton(panel.transform, "Close", new Vector2(140f, 40f));
        RectTransform crt = close.GetComponent<RectTransform>();
        crt.anchorMin = new Vector2(1f, 0f);
        crt.anchorMax = new Vector2(1f, 0f);
        crt.pivot = new Vector2(1f, 0f);
        crt.anchoredPosition = new Vector2(-16f, 16f);
        close.onClick.AddListener(Close);
    }

    private void AddTypeButton(string label, EnumsAmmoTypeForCost type, float y)
    {
        Button b = UiFactory.CreateButton(panel.transform, label, new Vector2(220f, 36f));
        RectTransform rt = b.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(20f, y);
        b.onClick.AddListener(() => { if (press != null) press.selectedAmmoType = type; Refresh(); });
    }
}

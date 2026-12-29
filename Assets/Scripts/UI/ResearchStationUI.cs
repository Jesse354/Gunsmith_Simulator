using UnityEngine;
using UnityEngine.UI;

public class ResearchStationUI : MonoBehaviour
{
    private GameObject panel;
    private Transform listRoot;
    private ResearchStation station;

    private void Awake()
    {
        station = FindFirstObjectByType<ResearchStation>();
        Build();
        Close();
    }

    public bool IsOpen
    {
        get { return panel != null && panel.activeSelf; }
    }

    public void Open()
    {
        if (station == null) station = FindFirstObjectByType<ResearchStation>();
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
        UiFactory.ClearChildren(listRoot);

        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (gm == null) return;
        int index = 0;
        foreach (var kv in gm.LeftoverCustomerParts)
        {
            if (kv.Value <= 0) continue;
            string id = kv.Key;
            Button b = UiFactory.CreateButton(listRoot, "Reverse " + id + " x" + kv.Value, new Vector2(520f, 36f));
            RectTransform rt = b.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(16f, -16f - index * 42f);
            b.onClick.AddListener(() => { if (station != null) station.ReverseEngineer(id); Refresh(); });
            index++;
        }
        if (index == 0)
        {
            Text empty = UiFactory.CreateText(listRoot, "Empty", "No left-behind customer parts.", 20, TextAnchor.UpperLeft);
            empty.rectTransform.anchoredPosition = new Vector2(16f, -16f);
        }
    }

    private void Build()
    {
        Canvas canvas = UiFactory.CreateCanvas("ResearchCanvas");
        canvas.transform.SetParent(transform, false);
        panel = UiFactory.CreatePanel(canvas.transform, "ResearchPanel", new Vector2(640f, 480f));
        GameObject list = new GameObject("List");
        list.transform.SetParent(panel.transform, false);
        listRoot = list.transform;
        RectTransform lrt = list.AddComponent<RectTransform>();
        UiFactory.Stretch(lrt);

        Button close = UiFactory.CreateButton(panel.transform, "Close", new Vector2(140f, 40f));
        RectTransform crt = close.GetComponent<RectTransform>();
        crt.anchorMin = new Vector2(1f, 0f);
        crt.anchorMax = new Vector2(1f, 0f);
        crt.pivot = new Vector2(1f, 0f);
        crt.anchoredPosition = new Vector2(-16f, 16f);
        close.onClick.AddListener(Close);
    }
}

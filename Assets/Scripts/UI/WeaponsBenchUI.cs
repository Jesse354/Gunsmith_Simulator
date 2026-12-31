using UnityEngine;
using UnityEngine.UI;

public class WeaponsBenchUI : MonoBehaviour
{
    private GameObject panel;
    private Text statsText;
    private Text slotText;
    private Text orderBanner;
    private Button completeJob;
    private WeaponsBench bench;
    private BenchSlot selected = BenchSlot.Receiver;
    private Transform listRoot;
    private RectTransform listContent;
    private ShopOrder shownOrder;

    private void Awake()
    {
        Build();
        Close();
    }

    public bool IsOpen
    {
        get { return panel != null && panel.activeSelf; }
    }

    public void Open(WeaponsBench target)
    {
        bench = target;
        if (bench != null && GunsmithGameManager.Instance != null && GunsmithGameManager.Instance.PersonalFirearms.Count > 0 &&
            (bench.WorkingWeapon == null || bench.WorkingWeapon.receiver == null))
            bench.LoadWeapon(GunsmithGameManager.Instance.PersonalFirearms[0]);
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
        if (!IsOpen || bench == null) return;
        if (bench.ActiveOrder != shownOrder)
            RefreshOrderBanner();
    }

    private void Refresh()
    {
        if (bench == null) return;
        WeaponStats stats = bench.LiveStats();
        statsText.text = FormatStats(stats);
        slotText.text = "Slot: " + WeaponSlots.Label(selected);
        RefreshOrderBanner();
        RebuildPartList();
        bench.RefreshPreview();
    }

    private void RefreshOrderBanner()
    {
        shownOrder = bench != null ? bench.ActiveOrder : null;
        bool hasJob = shownOrder != null;
        if (orderBanner != null)
        {
            orderBanner.gameObject.SetActive(hasJob);
            if (hasJob)
            {
                orderBanner.text = shownOrder.customerName + "  " + JobLabel(shownOrder.orderType) +
                                   "  Need: " + shownOrder.requestedPartId +
                                   "  Payout: $" + shownOrder.payout;
            }
        }
        if (completeJob != null)
            completeJob.gameObject.SetActive(hasJob);
    }

    private void CompleteActiveJob()
    {
        if (!RunRules.BenchJobActionsAllowed(RunRules.MainMenuHoldsGameplay()))
            return;
        if (bench == null || bench.ActiveOrder == null) return;
        CustomerDirector director = FindFirstObjectByType<CustomerDirector>();
        ShopOrder order = bench.ActiveOrder;
        if (director == null || director.CurrentOrder != order)
        {
            ShopHud.ShowToast("No waiting customer for this job.");
            return;
        }

        if (!bench.FulfillCustomerOrder(order))
        {
            ShopHud.ShowToast("Need the blueprint and a stock part.");
            return;
        }

        director.CompleteCurrentOrder();
        bench.ClearActiveOrder();
        Refresh();
    }

    private static string JobLabel(CustomerOrderType orderType)
    {
        if (orderType == CustomerOrderType.SwapParts) return "Swap";
        if (orderType == CustomerOrderType.Repair) return "Repair";
        return orderType.ToString();
    }

    private void RebuildPartList()
    {
        UiFactory.ClearChildren(listRoot);

        RuntimePartLibrary lib = RuntimePartLibrary.Instance;
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (lib == null || gm == null) return;

        int index = 0;
        if (selected == BenchSlot.Receiver)
        {
            foreach (var receiver in lib.AllReceivers)
            {
                ReceiverData captured = receiver;
                AddChoice(receiver.name, gm.IsBlueprintUnlocked(receiver.name), index++, () => { bench.TryInstallReceiver(captured); Refresh(); });
            }
        }
        else if (selected == BenchSlot.Barrel)
        {
            foreach (var barrel in lib.AllBarrels)
            {
                BarrelData captured = barrel;
                AddChoice(barrel.name, gm.IsBlueprintUnlocked(barrel.name), index++, () => { bench.TryInstallBarrel(captured); Refresh(); });
            }
        }
        else if (selected == BenchSlot.AutoSear)
        {
            AddChoice("AutoSear", gm.IsBlueprintUnlocked("AutoSear"), index++, () => { bench.TryInstallAutoSear(); Refresh(); });
        }
        else if (selected == BenchSlot.EffectComponent)
        {
            foreach (var ec in lib.AllEcs)
            {
                EffectComponentData captured = ec;
                AddChoice(ec.name, true, index++, () => { bench.TryInstallEc(captured); Refresh(); });
            }
        }
        else
        {
            foreach (var part in lib.AllParts)
            {
                if (!PartMatchesSlot(part, selected)) continue;
                WeaponPartData captured = part;
                AddChoice(part.name, gm.IsBlueprintUnlocked(part.name), index++, () => { bench.TryInstallPart(captured); Refresh(); });
            }
        }

        if (listContent != null)
            listContent.sizeDelta = new Vector2(0f, 16f + Mathf.Max(1, index) * 36f);
    }

    private void AddChoice(string label, bool unlocked, int index, UnityEngine.Events.UnityAction action)
    {
        Button button = UiFactory.CreateButton(listRoot, (unlocked ? "" : "[LOCKED] ") + label, new Vector2(360f, 32f));
        button.interactable = unlocked;
        button.onClick.AddListener(action);
        RectTransform rt = button.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(8f, -8f - index * 36f);
    }

    private static bool PartMatchesSlot(WeaponPartData part, BenchSlot slot)
    {
        if (part == null) return false;
        switch (slot)
        {
            case BenchSlot.Magazine: return part.partType == Enums.PartType.Magazine;
            case BenchSlot.Grip: return part.partType == Enums.PartType.Grip;
            case BenchSlot.Stock: return part.partType == Enums.PartType.Stock;
            case BenchSlot.Sight: return part.partType == Enums.PartType.Sight;
            case BenchSlot.Muzzle: return part.partType == Enums.PartType.Muzzle;
            case BenchSlot.AmmoType: return part.partType == Enums.PartType.AmmoType;
            case BenchSlot.RailTop: return part.partType == Enums.PartType.BarrelAttachment && part.railPosition == Enums.RailPosition.Top;
            case BenchSlot.RailBottom: return part.partType == Enums.PartType.BarrelAttachment && part.railPosition == Enums.RailPosition.Bottom;
            case BenchSlot.RailLeft: return part.partType == Enums.PartType.BarrelAttachment && part.railPosition == Enums.RailPosition.Left;
            case BenchSlot.RailRight: return part.partType == Enums.PartType.BarrelAttachment && part.railPosition == Enums.RailPosition.Right;
            default: return false;
        }
    }

    public static string FormatStats(WeaponStats stats)
    {
        if (stats == null || !stats.isComplete) return "Incomplete build — install receiver and barrel.";
        return "DMG " + stats.finalDamage.ToString("0.0") +
               "  ACC " + stats.finalAccuracy.ToString("0.0") +
               "  RNG " + stats.finalRange.ToString("0.0") +
               "\nROF " + stats.finalRateOfFire +
               "  MAG " + stats.magazineSize +
               "  RLD " + stats.finalReloadSpeed.ToString("0.00") +
               "\nVREC " + stats.finalVerticalRecoil.ToString("0.00") +
               "  HREC " + stats.finalHorizontalRecoil.ToString("0.00") +
               "  PEN " + stats.finalPenValue.ToString("0.0");
    }

    private void Build()
    {
        Canvas canvas = UiFactory.CreateCanvas("WeaponsBenchCanvas");
        canvas.transform.SetParent(transform, false);
        panel = UiFactory.CreatePanel(canvas.transform, "BenchPanel", new Vector2(1100f, 680f));

        orderBanner = UiFactory.CreateText(panel.transform, "OrderBanner", "", 20, TextAnchor.UpperLeft);
        orderBanner.color = new Color(0.486f, 0.769f, 0.980f, 1f);
        RectTransform obt = orderBanner.rectTransform;
        obt.anchorMin = new Vector2(0f, 1f);
        obt.anchorMax = new Vector2(0f, 1f);
        obt.pivot = new Vector2(0f, 1f);
        obt.anchoredPosition = new Vector2(420f, -16f);
        obt.sizeDelta = new Vector2(640f, 36f);
        orderBanner.gameObject.SetActive(false);

        statsText = UiFactory.CreateText(panel.transform, "Stats", "", 20, TextAnchor.UpperLeft);
        RectTransform srt = statsText.rectTransform;
        srt.anchorMin = new Vector2(0f, 1f);
        srt.anchorMax = new Vector2(0f, 1f);
        srt.pivot = new Vector2(0f, 1f);
        srt.anchoredPosition = new Vector2(420f, -56f);
        srt.sizeDelta = new Vector2(640f, 140f);

        slotText = UiFactory.CreateText(panel.transform, "Slot", "", 20, TextAnchor.UpperLeft);
        RectTransform sl = slotText.rectTransform;
        sl.anchorMin = new Vector2(0f, 1f);
        sl.anchorMax = new Vector2(0f, 1f);
        sl.pivot = new Vector2(0f, 1f);
        sl.anchoredPosition = new Vector2(420f, -196f);
        sl.sizeDelta = new Vector2(400f, 30f);

        Transform slotsRoot = UiFactory.CreateScrollContent(panel.transform, "Slots", new Vector2(16f, 16f), new Vector2(-704f, -16f));
        RectTransform slotsContent = slotsRoot.GetComponent<RectTransform>();
        slotsContent.sizeDelta = new Vector2(0f, 16f + WeaponSlots.All.Length * 36f);

        for (int i = 0; i < WeaponSlots.All.Length; i++)
        {
            BenchSlot slot = WeaponSlots.All[i];
            Button b = UiFactory.CreateButton(slotsRoot, WeaponSlots.Label(slot), new Vector2(360f, 32f));
            RectTransform rt = b.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(8f, -8f - i * 36f);
            BenchSlot captured = slot;
            b.onClick.AddListener(() => { selected = captured; Refresh(); });
        }

        listRoot = UiFactory.CreateScrollContent(panel.transform, "PartList", new Vector2(420f, 72f), new Vector2(-280f, -236f));
        listContent = listRoot.GetComponent<RectTransform>();

        completeJob = UiFactory.CreateButton(panel.transform, "Complete Job", new Vector2(180f, 40f));
        RectTransform jobRt = completeJob.GetComponent<RectTransform>();
        jobRt.anchorMin = new Vector2(1f, 0f);
        jobRt.anchorMax = new Vector2(1f, 0f);
        jobRt.pivot = new Vector2(1f, 0f);
        jobRt.anchoredPosition = new Vector2(-292f, 20f);
        completeJob.onClick.AddListener(CompleteActiveJob);
        completeJob.gameObject.SetActive(false);

        Button save = UiFactory.CreateButton(panel.transform, "Save Personal Firearm", new Vector2(260f, 40f));
        RectTransform saveRt = save.GetComponent<RectTransform>();
        saveRt.anchorMin = new Vector2(1f, 0f);
        saveRt.anchorMax = new Vector2(1f, 0f);
        saveRt.pivot = new Vector2(1f, 0f);
        saveRt.anchoredPosition = new Vector2(-20f, 20f);
        save.onClick.AddListener(() => { if (bench != null) bench.SavePersonalFirearm(); Refresh(); });

        Button close = UiFactory.CreateButton(panel.transform, "Close", new Vector2(140f, 40f));
        RectTransform closeRt = close.GetComponent<RectTransform>();
        closeRt.anchorMin = new Vector2(1f, 1f);
        closeRt.anchorMax = new Vector2(1f, 1f);
        closeRt.pivot = new Vector2(1f, 1f);
        closeRt.anchoredPosition = new Vector2(-16f, -16f);
        close.onClick.AddListener(Close);
    }
}

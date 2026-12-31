using UnityEngine;

public class WeaponsBench : MonoBehaviour, IInteractable
{
    public Transform previewRoot;
    public CraftedWeapon WorkingWeapon { get; private set; }
    public bool FulfillingCustomerOrder { get; set; }
    public ShopOrder ActiveOrder { get; private set; }

    private void Awake()
    {
        WorkingWeapon = new CraftedWeapon { weaponName = "Bench Build" };
        EnsurePreview();
    }

    public string GetPrompt()
    {
        return "Weapons Bench [E]";
    }

    public void Interact()
    {
        WeaponsBenchUI ui = FindFirstObjectByType<WeaponsBenchUI>();
        if (ui != null) ui.Open(this);
    }

    public void LoadWeapon(CraftedWeapon weapon)
    {
        WorkingWeapon = weapon != null ? weapon.Clone() : new CraftedWeapon { weaponName = "Bench Build" };
        RefreshPreview();
    }

    public WeaponStats LiveStats()
    {
        return WeaponSave.PreviewStats(WorkingWeapon);
    }

    public bool TryInstallReceiver(ReceiverData data)
    {
        if (data == null || WorkingWeapon == null) return false;
        if (!CanUsePart(data.name)) return false;
        WorkingWeapon.receiver = Make(data);
        WorkingWeapon.InvalidateStats();
        RefreshPreview();
        return true;
    }

    public bool TryInstallBarrel(BarrelData data)
    {
        if (data == null || WorkingWeapon == null) return false;
        if (!CanUsePart(data.name)) return false;
        WorkingWeapon.barrel = Make(data);
        WorkingWeapon.InvalidateStats();
        RefreshPreview();
        return true;
    }

    public bool TryInstallPart(WeaponPartData data)
    {
        if (data == null || WorkingWeapon == null) return false;
        if (!CanUsePart(data.name)) return false;
        var instance = MakePart(data);
        bool ok = false;
        switch (data.partType)
        {
            case Enums.PartType.Magazine: ok = WorkingWeapon.TryEquipMagazine(instance); break;
            case Enums.PartType.Grip: ok = WorkingWeapon.TryEquipGrip(instance); break;
            case Enums.PartType.Stock: ok = WorkingWeapon.TryEquipStock(instance); break;
            case Enums.PartType.Sight: ok = WorkingWeapon.TryEquipSight(instance); break;
            case Enums.PartType.Muzzle: ok = WorkingWeapon.TryEquipMuzzle(instance); break;
            case Enums.PartType.AmmoType: ok = WorkingWeapon.TryEquipAmmoType(instance); break;
            case Enums.PartType.BarrelAttachment: ok = WorkingWeapon.TryAttachToRail(instance, data.railPosition); break;
        }
        if (ok) RefreshPreview();
        return ok;
    }

    public bool TryInstallAutoSear()
    {
        if (WorkingWeapon == null || RuntimePartLibrary.Instance == null || RuntimePartLibrary.Instance.catalog == null)
            return false;
        if (!CanUsePart("AutoSear")) return false;
        WorkingWeapon.autoSear = RuntimePartLibrary.Instance.catalog.autoSear;
        WorkingWeapon.InvalidateStats();
        RefreshPreview();
        return WorkingWeapon.hasAutoSear;
    }

    public bool TryInstallEc(EffectComponentData ec)
    {
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (gm == null || gm.PlayerInventory == null || WorkingWeapon == null || ec == null) return false;
        bool ok = gm.PlayerInventory.AttachEC(WorkingWeapon, ec);
        if (ok) RefreshPreview();
        return ok;
    }

    public bool SavePersonalFirearm()
    {
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (gm == null || WorkingWeapon == null) return false;
        WeaponStats stats = LiveStats();
        if (stats == null || !stats.isComplete) return false;
        if (!ConsumeInstalledParts()) return false;
        gm.RegisterPersonalFirearm(WorkingWeapon.Clone());
        ShopHud.ShowToast("Saved personal firearm: " + WorkingWeapon.weaponName);
        return true;
    }

    public bool TryAcceptCustomerOrder(ShopOrder order)
    {
        if (!RunRules.BenchJobActionsAllowed(RunRules.MainMenuHoldsGameplay())) return false;
        if (order == null || order.sketchy) return false;
        if (!RunRules.CustomerOrderUsesBench(order.orderType)) return false;
        if (!RunRules.CanAcceptBenchJob(ActiveOrder != null)) return false;
        ActiveOrder = order;
        FulfillingCustomerOrder = true;
        return true;
    }

    public void ClearActiveOrder()
    {
        ActiveOrder = null;
        FulfillingCustomerOrder = false;
    }

    public bool FulfillCustomerOrder(ShopOrder order)
    {
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (gm == null || order == null) return false;
        if (order.orderType == CustomerOrderType.BuyParts)
        {
            if (!gm.ConsumePart(order.requestedPartId, 1)) return false;
            gm.AddCash(order.payout);
            ShopHud.ShowToast("Sold " + order.requestedPartId + " for $" + order.payout);
            return true;
        }

        if (!gm.IsBlueprintUnlocked(order.requestedPartId)) return false;
        if (!gm.ConsumePart(order.requestedPartId, 1)) return false;

        if (order.orderType == CustomerOrderType.SwapParts && !string.IsNullOrEmpty(order.offeredPartId))
        {
            int leftover;
            gm.LeftoverCustomerParts.TryGetValue(order.offeredPartId, out leftover);
            gm.LeftoverCustomerParts[order.offeredPartId] = leftover + 1;
        }

        gm.AddCash(order.payout);
        ShopHud.ShowToast("Order complete. Paid $" + order.payout);
        return true;
    }

    private bool ConsumeInstalledParts()
    {
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (gm == null || WorkingWeapon == null) return false;
        string[] ids =
        {
            NameOf(WorkingWeapon.receiver),
            NameOf(WorkingWeapon.barrel),
            NameOf(WorkingWeapon.magazine),
            NameOf(WorkingWeapon.grip),
            NameOf(WorkingWeapon.stock),
            NameOf(WorkingWeapon.sight),
            NameOf(WorkingWeapon.muzzle),
            NameOf(WorkingWeapon.topAttachment),
            NameOf(WorkingWeapon.bottomAttachment),
            NameOf(WorkingWeapon.leftAttachment),
            NameOf(WorkingWeapon.rightAttachment)
        };
        var needed = RunRules.TallyHardwareParts(ids, WorkingWeapon.hasAutoSear);
        var stock = new System.Collections.Generic.Dictionary<string, int>();
        foreach (var kv in needed)
        {
            if (!gm.IsBlueprintUnlocked(kv.Key)) return false;
            stock[kv.Key] = gm.GetPartCount(kv.Key);
        }
        if (!RunRules.CanConsumeHardwareParts(stock, needed)) return false;
        foreach (var kv in needed)
            gm.ConsumePart(kv.Key, kv.Value);
        return true;
    }

    private bool CanUsePart(string id)
    {
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (gm == null) return false;
        if (!gm.IsBlueprintUnlocked(id))
        {
            ShopHud.ShowToast("Blueprint locked: " + id);
            return false;
        }
        return true;
    }

    private void EnsurePreview()
    {
        if (previewRoot != null) return;
        GameObject root = new GameObject("BenchPreview");
        root.transform.SetParent(transform, false);
        root.transform.localPosition = new Vector3(0f, 1.2f, 0f);
        previewRoot = root.transform;
        RefreshPreview();
    }

    public void RefreshPreview()
    {
        if (previewRoot == null) return;
        for (int i = previewRoot.childCount - 1; i >= 0; i--)
            Destroy(previewRoot.GetChild(i).gameObject);

        CreateSlotMesh("Receiver", new Vector3(0f, 0f, 0f), new Vector3(0.35f, 0.12f, 0.12f), WorkingWeapon != null && WorkingWeapon.receiver != null);
        CreateSlotMesh("Barrel", new Vector3(0.35f, 0.02f, 0f), new Vector3(0.4f, 0.05f, 0.05f), WorkingWeapon != null && WorkingWeapon.barrel != null);
        CreateSlotMesh("Magazine", new Vector3(0f, -0.16f, 0f), new Vector3(0.08f, 0.18f, 0.06f), WorkingWeapon != null && WorkingWeapon.magazine != null);
        CreateSlotMesh("Grip", new Vector3(-0.08f, -0.14f, 0f), new Vector3(0.07f, 0.16f, 0.06f), WorkingWeapon != null && WorkingWeapon.grip != null);
        CreateSlotMesh("Stock", new Vector3(-0.32f, 0f, 0f), new Vector3(0.22f, 0.1f, 0.08f), WorkingWeapon != null && WorkingWeapon.stock != null);
        CreateSlotMesh("Sight", new Vector3(0.05f, 0.12f, 0f), new Vector3(0.1f, 0.08f, 0.06f), WorkingWeapon != null && WorkingWeapon.sight != null);
        CreateSlotMesh("Muzzle", new Vector3(0.58f, 0.02f, 0f), new Vector3(0.08f, 0.06f, 0.06f), WorkingWeapon != null && WorkingWeapon.muzzle != null);
        CreateSlotMesh("Rail", new Vector3(0.18f, 0.08f, 0f), new Vector3(0.2f, 0.03f, 0.08f), WorkingWeapon != null && (WorkingWeapon.topAttachment != null || WorkingWeapon.bottomAttachment != null));
    }

    private void CreateSlotMesh(string name, Vector3 localPos, Vector3 scale, bool filled)
    {
        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = name;
        cube.transform.SetParent(previewRoot, false);
        cube.transform.localPosition = localPos;
        cube.transform.localScale = scale;
        Collider col = cube.GetComponent<Collider>();
        if (col != null) Destroy(col);
        Renderer renderer = cube.GetComponent<Renderer>();
        if (renderer != null)
            renderer.material.color = filled ? new Color(0.55f, 0.62f, 0.70f) : new Color(0.25f, 0.28f, 0.32f);
    }

    private static CraftedInstance<ReceiverData> Make(ReceiverData data)
    {
        return new CraftedInstance<ReceiverData> { template = data, currentQuality = Enums.QualityTier.Fair };
    }

    private static CraftedInstance<BarrelData> Make(BarrelData data)
    {
        return new CraftedInstance<BarrelData> { template = data, currentQuality = Enums.QualityTier.Fair };
    }

    private static CraftedInstance<WeaponPartData> MakePart(WeaponPartData data)
    {
        return new CraftedInstance<WeaponPartData> { template = data, currentQuality = Enums.QualityTier.Fair };
    }

    private static string NameOf<T>(CraftedInstance<T> slot) where T : ScriptableObject
    {
        return slot != null && slot.template != null ? slot.template.name : null;
    }
}

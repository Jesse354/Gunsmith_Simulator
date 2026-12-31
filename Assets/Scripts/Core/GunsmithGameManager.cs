using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-80)]
public class GunsmithGameManager : MonoBehaviour
{
    public static GunsmithGameManager Instance { get; private set; }

    public static RunSnapshot PendingRestore;
    public static bool PendingFullReset;
    public static bool PlaythroughSketchyAppeared;

    public int Day { get; private set; }
    public int Cash { get; private set; }
    public GamePhase Phase { get; private set; }
    public int OwnedAmmoPresses { get; private set; }
    public int HiredEmployees { get; private set; }
    public int HiredToday { get; private set; }
    public bool RackLocked { get; private set; }
    public StoneState Stone { get; private set; }
    public RunSnapshot MorningSnapshot { get; private set; }

    public readonly Dictionary<string, int> PartStock = new Dictionary<string, int>();
    public readonly HashSet<string> UnlockedBlueprints = new HashSet<string>();
    public readonly Dictionary<string, int> LeftoverCustomerParts = new Dictionary<string, int>();
    public readonly Dictionary<string, ReloadingRecord> Reloading = new Dictionary<string, ReloadingRecord>();
    public readonly Dictionary<DefenseKind, int> OwnedDefenses = new Dictionary<DefenseKind, int>();
    public readonly List<CraftedWeapon> PersonalFirearms = new List<CraftedWeapon>();
    public readonly CraftedWeapon[] GunRack = new CraftedWeapon[RunRules.GunRackSlots];
    public readonly List<PlacedDefenseRecord> PlacedDefenses = new List<PlacedDefenseRecord>();

    public Inventory PlayerInventory { get; private set; }
    public Transform PlayerTransform { get; private set; }

    public event System.Action StateChanged;
    public event System.Action<GamePhase> PhaseChanged;

    private bool wagesPaidToday;
    private bool pendingRestoreApplied;
    private int equippedRackSlot = -1;
    private bool closingAfterHours;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        Time.timeScale = 1f;
        Stone = new StoneState();
        Day = 1;
        Cash = CampaignBalance.StartingCash;
        OwnedAmmoPresses = CampaignBalance.StartingPresses;
        Phase = GamePhase.Morning;
        TryApplyPendingRestore();
    }

    private void Start()
    {
        BindPlayer();
        if (pendingRestoreApplied)
        {
            BeginMorning(false);
        }
        else if (!RunRules.MainMenuHoldsGameplay())
        {
            StartNewRun();
        }

        ShopSceneBootstrap bootstrap = FindFirstObjectByType<ShopSceneBootstrap>();
        if (bootstrap != null)
            bootstrap.RestoreCampaignScene();
    }

    public void TryApplyPendingRestore()
    {
        if (PendingRestore == null || pendingRestoreApplied) return;
        ApplySnapshot(PendingRestore);
        PendingRestore = null;
        PendingFullReset = false;
        pendingRestoreApplied = true;
    }

    public void BindPlayer()
    {
        ShopSceneBootstrap.EnsurePlayerAndCameraTags();
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null) return;
        PlayerTransform = player.transform;
        PlayerInventory = player.GetComponent<Inventory>();
        PlayerHealth health = player.GetComponent<PlayerHealth>();
        if (health != null)
        {
            health.Died -= OnPlayerDied;
            health.Died += OnPlayerDied;
        }
    }

    public void RestartFromEndScreen()
    {
        PendingRestore = null;
        PendingFullReset = true;
        PlaythroughSketchyAppeared = false;
        Time.timeScale = 1f;
        ReloadShopScene();
    }

    public void StartNewRun()
    {
        Day = 1;
        Cash = CampaignBalance.StartingCash;
        OwnedAmmoPresses = CampaignBalance.StartingPresses;
        HiredEmployees = 0;
        HiredToday = 0;
        RackLocked = false;
        wagesPaidToday = false;
        Time.timeScale = 1f;
        PartStock.Clear();
        UnlockedBlueprints.Clear();
        LeftoverCustomerParts.Clear();
        Reloading.Clear();
        OwnedDefenses.Clear();
        PersonalFirearms.Clear();
        PlacedDefenses.Clear();
        for (int i = 0; i < GunRack.Length; i++) GunRack[i] = null;
        Stone = new StoneState { sketchyAppearedThisPlaythrough = PlaythroughSketchyAppeared };
        SeedStartingStock();
        ClearNightActors();
        BeginMorning(true);
        if (ShopHud.Instance != null)
            ShopHud.Instance.HideEndScreen();
    }

    public void BeginMorning(bool captureSnapshot)
    {
        Phase = GamePhase.Morning;
        RackLocked = false;
        // Reset HiredToday before PayEmployeeWages on purpose: hires are charged up front in TryHireEmployee(), so EmployeesOwedWages(HiredEmployees, HiredToday) only matters if wages ever move to end of day, and the ordering must be revisited then.
        HiredToday = 0;
        Time.timeScale = 1f;
        RestorePlayerForMorning();
        SyncInventoryAmmoFromState();
        if (captureSnapshot)
            PayEmployeeWages();
        if (captureSnapshot || MorningSnapshot == null)
            MorningSnapshot = CaptureSnapshot();
        SetPhase(GamePhase.DayShift);
        Notify();
    }

    public void EnterAfterHours()
    {
        if (closingAfterHours) return;
        closingAfterHours = true;
        CustomerDirector director = FindFirstObjectByType<CustomerDirector>();
        if (director != null) director.CloseDay();
        closingAfterHours = false;
        if (Phase != GamePhase.DayShift) return;
        SetPhase(GamePhase.AfterHours);
        Notify();
    }

    public bool TryEnterYardPrep()
    {
        if (Phase == GamePhase.YardPrep) return true;
        if (Phase != GamePhase.AfterHours) return false;
        SetPhase(GamePhase.YardPrep);
        Notify();
        return true;
    }

    public bool TryBeginNight()
    {
        if (!RunRules.CanStartNight(Phase, CountRackGuns())) return false;
        RackLocked = true;
        int firstSlot = FirstOccupiedRackSlot();
        if (firstSlot < 0) return false;
        EquipRackSlot(firstSlot);
        EnsurePlayerInYardForNight();
        SetPhase(GamePhase.NightDefense);
        DemoNightQa.BeginNight(Day);
        Notify();
        return true;
    }

    public void EnsurePlayerInYardForNight()
    {
        BindPlayer();
        if (PlayerTransform == null) return;

        GameObject yardGo = GameObject.Find("YardSpawn");
        GameObject insideGo = GameObject.Find("InsideSpawn");
        Transform yard = yardGo != null ? yardGo.transform : null;
        Transform inside = insideGo != null ? insideGo.transform : null;
        bool inYard = false;
        if (yard != null && inside != null)
            inYard = RunRules.PlayerIsInYard(PlayerTransform.position.z, yard.position.z, inside.position.z);
        else if (yard != null)
            inYard = RunRules.IsYardSideOfBackDoor(PlayerTransform.position.z);

        if (!RunRules.ShouldMovePlayerToYardOnNightStart(inYard) || yard == null) return;

        PlayerTransform.position = yard.position + Vector3.up;
        Rigidbody rb = PlayerTransform.GetComponent<Rigidbody>();
        if (rb != null) rb.linearVelocity = Vector3.zero;
    }

    public void NotifyNightSurvived()
    {
        if (Phase != GamePhase.NightDefense) return;
        DemoNightQa.EndNight();
        if (RunRules.IsVictoryNight(Day))
        {
            SetPhase(GamePhase.Victory);
            Notify();
            return;
        }

        Day += 1;
        wagesPaidToday = false;
        CapturePlacedDefenseAmmo();
        BeginMorning(true);
    }

    public void FailNight(string reason)
    {
        if (Phase == GamePhase.Victory || Phase == GamePhase.Defeat) return;
        Debug.Log("Night failed: " + reason);
        DemoNightQa.EndNight();

        if (RunRules.CanUseStone(Stone.held, Stone.receivedDay, Day) && MorningSnapshot != null)
        {
            ShopHud.ShowToast("The stone spends itself. This morning returns.");
            Stone.held = false;
            RunSnapshot rewind = MorningSnapshot.Clone();
            rewind.stone.held = false;
            rewind.stone.receivedDay = Stone.receivedDay;
            rewind.stone.sketchyAppearedThisPlaythrough = Stone.sketchyAppearedThisPlaythrough;
            rewind.stone.sketchyHelped = Stone.sketchyHelped;
            PendingRestore = rewind;
            Time.timeScale = 1f;
            ReloadShopScene();
            return;
        }

        if (Stone != null && Stone.held)
            ShopHud.ShowToast("The stone stays cold. It cannot rewind the night you received it.");
        PlaythroughSketchyAppeared = false;
        PendingFullReset = true;
        PendingRestore = null;
        SetPhase(GamePhase.Defeat);
        Notify();
    }

    public RunSnapshot CaptureSnapshot()
    {
        var snap = new RunSnapshot();
        snap.dayNumber = Day;
        snap.cash = Cash;
        snap.ownedAmmoPresses = OwnedAmmoPresses;
        snap.hiredEmployees = HiredEmployees;
        snap.hiredToday = HiredToday;
        snap.rackLocked = RackLocked;
        snap.stone = new StoneState
        {
            held = Stone.held,
            receivedDay = Stone.receivedDay,
            sketchyAppearedThisPlaythrough = Stone.sketchyAppearedThisPlaythrough,
            sketchyHelped = Stone.sketchyHelped
        };

        foreach (var kv in PartStock)
            snap.inventoryParts.Add(new CountRecord { id = kv.Key, count = kv.Value });
        snap.unlockedBlueprints.AddRange(UnlockedBlueprints);
        foreach (var kv in LeftoverCustomerParts)
            snap.leftoverCustomerParts.Add(new CountRecord { id = kv.Key, count = kv.Value });
        foreach (var kv in Reloading)
        {
            snap.reloadingComponents.Add(new ReloadingRecord
            {
                caliberId = kv.Key,
                brass = kv.Value.brass,
                powder = kv.Value.powder,
                primers = kv.Value.primers,
                bullets = kv.Value.bullets
            });
        }

        if (PlayerInventory != null)
        {
            foreach (var stack in PlayerInventory.ammoStacks)
            {
                if (stack == null || stack.caliber == null) continue;
                snap.craftedAmmo.Add(new AmmoRecord
                {
                    caliberId = RuntimePartLibrary.IdOf(stack.caliber),
                    ammoType = (int)stack.ammoType,
                    quantity = stack.quantity
                });
            }
        }

        foreach (var weapon in PersonalFirearms)
            snap.personalFirearms.Add(WeaponSave.ToRecord(weapon));
        for (int i = 0; i < GunRack.Length; i++)
            snap.rackInstanceIds[i] = GunRack[i] != null ? GunRack[i].instanceId : null;

        foreach (var kv in OwnedDefenses)
            snap.ownedDefenses.Add(new CountRecord { id = kv.Key.ToString(), count = kv.Value });
        snap.placedDefenses.AddRange(PlacedDefenses);
        return snap;
    }

    public void ApplySnapshot(RunSnapshot snap)
    {
        if (snap == null) return;
        Day = snap.dayNumber;
        Cash = snap.cash;
        OwnedAmmoPresses = snap.ownedAmmoPresses;
        HiredEmployees = snap.hiredEmployees;
        HiredToday = snap.hiredToday;
        RackLocked = snap.rackLocked;
        Stone = snap.stone ?? new StoneState();
        PlaythroughSketchyAppeared = Stone.sketchyAppearedThisPlaythrough;

        PartStock.Clear();
        foreach (var rec in snap.inventoryParts)
            PartStock[rec.id] = rec.count;
        UnlockedBlueprints.Clear();
        foreach (var id in snap.unlockedBlueprints)
            UnlockedBlueprints.Add(id);
        LeftoverCustomerParts.Clear();
        foreach (var rec in snap.leftoverCustomerParts)
            LeftoverCustomerParts[rec.id] = rec.count;
        Reloading.Clear();
        foreach (var rec in snap.reloadingComponents)
            Reloading[rec.caliberId] = rec;

        PersonalFirearms.Clear();
        foreach (var rec in snap.personalFirearms)
            PersonalFirearms.Add(WeaponSave.FromRecord(rec));
        for (int i = 0; i < GunRack.Length; i++)
        {
            GunRack[i] = null;
            string rackId = snap.rackInstanceIds != null && i < snap.rackInstanceIds.Length ? snap.rackInstanceIds[i] : null;
            if (string.IsNullOrEmpty(rackId)) continue;
            GunRack[i] = PersonalFirearms.Find(w => w != null && w.instanceId == rackId);
        }

        OwnedDefenses.Clear();
        foreach (var rec in snap.ownedDefenses)
        {
            DefenseKind kind;
            if (System.Enum.TryParse(rec.id, out kind))
                OwnedDefenses[kind] = rec.count;
        }
        PlacedDefenses.Clear();
        PlacedDefenses.AddRange(snap.placedDefenses);

        BindPlayer();
        if (PlayerInventory != null)
        {
            PlayerInventory.ammoStacks.Clear();
            PlayerInventory.savedWeaponBuilds.Clear();
            foreach (var ammo in snap.craftedAmmo)
            {
                CaliberData caliber = RuntimePartLibrary.Instance != null ? RuntimePartLibrary.Instance.GetCaliber(ammo.caliberId) : null;
                if (caliber != null)
                    PlayerInventory.AddAmmo(caliber, (Enums.AmmoType)ammo.ammoType, ammo.quantity);
            }
            foreach (var weapon in PersonalFirearms)
                PlayerInventory.AddBuild(weapon);
        }

        MorningSnapshot = snap.Clone();
        Notify();
    }

    public bool TrySpend(int amount)
    {
        if (amount < 0 || Cash < amount) return false;
        Cash -= amount;
        Notify();
        PlaceholderAudio.PlayCashRegister();
        return true;
    }

    public void AddCash(int amount)
    {
        Cash += Mathf.Max(0, amount);
        Notify();
        if (amount > 0) PlaceholderAudio.PlayCashRegister();
    }

    public int GetPartCount(string id)
    {
        int count;
        return PartStock.TryGetValue(id, out count) ? count : 0;
    }

    public void AddPart(string id, int count = 1)
    {
        if (string.IsNullOrEmpty(id) || count == 0) return;
        PartStock[id] = GetPartCount(id) + count;
        Notify();
    }

    public bool ConsumePart(string id, int count = 1)
    {
        if (GetPartCount(id) < count) return false;
        PartStock[id] = GetPartCount(id) - count;
        Notify();
        return true;
    }

    public bool IsBlueprintUnlocked(string id)
    {
        return UnlockedBlueprints.Contains(id);
    }

    public void UnlockBlueprint(string id)
    {
        if (string.IsNullOrEmpty(id)) return;
        UnlockedBlueprints.Add(id);
        Notify();
    }

    public ReloadingRecord GetReloading(string caliberId)
    {
        ReloadingRecord rec;
        if (!Reloading.TryGetValue(caliberId, out rec) || rec == null)
        {
            rec = new ReloadingRecord { caliberId = caliberId };
            Reloading[caliberId] = rec;
        }
        return rec;
    }

    public void AddReloading(string caliberId, ReloadingComponent component, int amount)
    {
        ReloadingRecord rec = GetReloading(caliberId);
        switch (component)
        {
            case ReloadingComponent.Brass: rec.brass += amount; break;
            case ReloadingComponent.Powder: rec.powder += amount; break;
            case ReloadingComponent.Primers: rec.primers += amount; break;
            case ReloadingComponent.Bullets: rec.bullets += amount; break;
        }
        Notify();
    }

    public bool CanCraftAmmo(string caliberId, EnumsAmmoTypeForCost ammoType, int rounds)
    {
        ReloadingRecord rec = GetReloading(caliberId);
        int brass = RunRules.ReloadingCost(ReloadingComponent.Brass, ammoType) * rounds;
        int powder = RunRules.ReloadingCost(ReloadingComponent.Powder, ammoType) * rounds;
        int primers = RunRules.ReloadingCost(ReloadingComponent.Primers, ammoType) * rounds;
        int bullets = RunRules.ReloadingCost(ReloadingComponent.Bullets, ammoType) * rounds;
        return rec.brass >= brass && rec.powder >= powder && rec.primers >= primers && rec.bullets >= bullets;
    }

    public bool ConsumeReloadingForBatch(string caliberId, EnumsAmmoTypeForCost ammoType, int rounds)
    {
        if (!CanCraftAmmo(caliberId, ammoType, rounds)) return false;
        ReloadingRecord rec = GetReloading(caliberId);
        rec.brass -= RunRules.ReloadingCost(ReloadingComponent.Brass, ammoType) * rounds;
        rec.powder -= RunRules.ReloadingCost(ReloadingComponent.Powder, ammoType) * rounds;
        rec.primers -= RunRules.ReloadingCost(ReloadingComponent.Primers, ammoType) * rounds;
        rec.bullets -= RunRules.ReloadingCost(ReloadingComponent.Bullets, ammoType) * rounds;
        Notify();
        return true;
    }

    public void AddCraftedAmmo(string caliberId, Enums.AmmoType ammoType, int amount)
    {
        if (PlayerInventory == null) BindPlayer();
        CaliberData caliber = RuntimePartLibrary.Instance != null ? RuntimePartLibrary.Instance.GetCaliber(caliberId) : null;
        if (PlayerInventory != null && caliber != null)
            PlayerInventory.AddAmmo(caliber, ammoType, amount);
        Notify();
    }

    public bool TryHireEmployee()
    {
        if (HiredEmployees >= OwnedAmmoPresses) return false;
        int wage = RunRules.EmployeeWagePerDay;
        if (!TrySpend(wage))
        {
            ShopHud.ShowToast("Need $" + wage + " to cover the first day's wage.");
            return false;
        }
        HiredEmployees += 1;
        HiredToday += 1;
        Notify();
        return true;
    }

    public void BuyPress()
    {
        OwnedAmmoPresses += 1;
        Notify();
    }

    public int GetOwnedDefense(DefenseKind kind)
    {
        int count;
        return OwnedDefenses.TryGetValue(kind, out count) ? count : 0;
    }

    public void AddOwnedDefense(DefenseKind kind, int count = 1)
    {
        OwnedDefenses[kind] = GetOwnedDefense(kind) + count;
        Notify();
    }

    public bool ConsumeOwnedDefense(DefenseKind kind)
    {
        if (GetOwnedDefense(kind) <= 0) return false;
        OwnedDefenses[kind] = GetOwnedDefense(kind) - 1;
        Notify();
        return true;
    }

    public void GiveStone()
    {
        Stone.held = true;
        Stone.receivedDay = Day;
        Stone.sketchyHelped = true;
        Stone.sketchyAppearedThisPlaythrough = true;
        PlaythroughSketchyAppeared = true;
        Notify();
    }

    public void MarkSketchyAppeared()
    {
        Stone.sketchyAppearedThisPlaythrough = true;
        PlaythroughSketchyAppeared = true;
        Notify();
    }

    public string GetStoneTooltip()
    {
        return RunRules.StoneTooltip;
    }

    public bool AssignRackSlot(int slot, CraftedWeapon weapon)
    {
        if (RackLocked) return false;
        if (slot < 0 || slot >= GunRack.Length) return false;
        GunRack[slot] = weapon;
        Notify();
        return true;
    }

    public int EquippedRackSlot
    {
        get { return equippedRackSlot; }
    }

    public int CountRackGuns()
    {
        int count = 0;
        for (int i = 0; i < GunRack.Length; i++)
            if (GunRack[i] != null) count++;
        return count;
    }

    public int FirstOccupiedRackSlot()
    {
        return RunRules.FirstOccupiedRackSlot(
            GunRack[0] != null,
            GunRack[1] != null,
            GunRack[2] != null);
    }

    public void EquipRackSlot(int slot)
    {
        if (slot < 0 || slot >= GunRack.Length || GunRack[slot] == null) return;
        if (PlayerTransform == null) BindPlayer();
        EquippedWeapon equipped = PlayerTransform != null ? PlayerTransform.GetComponentInChildren<EquippedWeapon>() : null;
        Attack attack = PlayerTransform != null ? PlayerTransform.GetComponentInChildren<Attack>() : null;
        if (equipped == null) return;
        SyncEquippedAmmoToRack(equipped);
        equipped.Equip(GunRack[slot].Clone());
        equippedRackSlot = slot;
        if (attack != null) attack.weaponCheck(equipped);
    }

    private void SyncEquippedAmmoToRack(EquippedWeapon equipped)
    {
        if (equipped == null || equipped.CurrentWeapon == null) return;
        if (equippedRackSlot < 0 || equippedRackSlot >= GunRack.Length) return;
        if (GunRack[equippedRackSlot] == null) return;
        GunRack[equippedRackSlot].currentAmmoInMag = RunRules.SyncMagazineAmmo(equipped.CurrentWeapon.currentAmmoInMag);
    }

    public void RegisterPersonalFirearm(CraftedWeapon weapon)
    {
        if (weapon == null) return;
        PersonalFirearms.RemoveAll(w => w != null && w.instanceId == weapon.instanceId);
        PersonalFirearms.Add(weapon);
        if (PlayerInventory != null)
        {
            PlayerInventory.savedWeaponBuilds.RemoveAll(w => w != null && w.instanceId == weapon.instanceId);
            PlayerInventory.AddBuild(weapon);
        }
        Notify();
    }

    public void Notify()
    {
        if (StateChanged != null) StateChanged();
    }

    private void SetPhase(GamePhase phase)
    {
        Phase = phase;
        if (PhaseChanged != null) PhaseChanged(phase);
    }

    private void PayEmployeeWages()
    {
        if (wagesPaidToday) return;
        wagesPaidToday = true;
        int wage = RunRules.EmployeeWagePerDay;
        int payable = RunRules.EmployeesOwedWages(HiredEmployees, HiredToday);
        int affordable = RunRules.AffordableEmployees(Cash, payable, wage);
        if (payable <= 0) return;
        if (affordable < payable)
        {
            int released = payable - affordable;
            HiredEmployees -= released;
            Cash -= RunRules.WageBill(affordable, wage);
            ShopHud.ShowToast("Paid $" + RunRules.WageBill(affordable, wage) + " in wages and let " + released + " employee(s) go.");
            Notify();
            return;
        }

        Cash -= RunRules.WageBill(payable, wage);
    }

    public void ClearNightActors()
    {
        EnemyHealth[] enemies = FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None);
        foreach (var enemy in enemies)
        {
            if (enemy != null) Destroy(enemy.gameObject);
        }
        NightWaveSpawner spawner = FindFirstObjectByType<NightWaveSpawner>();
        if (spawner != null) spawner.StopNight();
    }

    private void RestorePlayerForMorning()
    {
        BindPlayer();
        if (PlayerTransform == null) return;
        GameObject inside = GameObject.Find("InsideSpawn");
        if (inside != null)
        {
            PlayerTransform.position = inside.transform.position + Vector3.up;
            Rigidbody rb = PlayerTransform.GetComponent<Rigidbody>();
            if (rb != null) rb.linearVelocity = Vector3.zero;
        }
        PlayerHealth health = PlayerTransform.GetComponent<PlayerHealth>();
        if (health != null) health.Revive();
    }

    private void SyncInventoryAmmoFromState()
    {
        if (PlayerInventory == null) BindPlayer();
    }

    private void SeedStartingStock()
    {
        UnlockAndStock("9mm_Receiver");
        UnlockAndStock("R_Short_OneInNine_Fair");
        UnlockAndStock("Standard Magazine");
        UnlockAndStock("Standard Grip");
        UnlockAndStock("Fixed Stock");
        UnlockAndStock("Holographic");
        UnlockAndStock("Thread Protector");
        UnlockAndStock("FMJ");
        UnlockedBlueprints.Add("Hollow Point");
        UnlockedBlueprints.Add("AP");
        UnlockedBlueprints.Add("Incendiary");

        foreach (var caliber in RuntimePartLibrary.Instance != null ? RuntimePartLibrary.Instance.AllCalibers : new CaliberData[0])
        {
            ReloadingRecord rec = GetReloading(RuntimePartLibrary.IdOf(caliber));
            rec.brass = CampaignBalance.StartingReloadingEach;
            rec.powder = CampaignBalance.StartingReloadingEach;
            rec.primers = CampaignBalance.StartingReloadingEach;
            rec.bullets = CampaignBalance.StartingReloadingEach;
        }

        CraftedWeapon starter = WeaponSave.BuildStarterPistol();
        if (starter != null)
        {
            RegisterPersonalFirearm(starter);
            GunRack[0] = starter;
        }

        if (PlayerInventory != null)
        {
            CaliberData nine = RuntimePartLibrary.Instance != null ? RuntimePartLibrary.Instance.GetCaliber("Ammo_9mm") : null;
            if (nine != null)
                PlayerInventory.AddAmmo(nine, Enums.AmmoType.FMJ, CampaignBalance.StartingFmjAmmo);
        }
    }

    private void UnlockAndStock(string id)
    {
        UnlockedBlueprints.Add(id);
        AddPart(id, 2);
    }

    private void CapturePlacedDefenseAmmo()
    {
        PlacedDefenses.Clear();
        AmmoFedTurret[] turrets = FindObjectsByType<AmmoFedTurret>(FindObjectsSortMode.None);
        foreach (var turret in turrets)
            PlacedDefenses.Add(turret.ToRecord());
        Barricade[] barricades = FindObjectsByType<Barricade>(FindObjectsSortMode.None);
        foreach (var item in barricades)
            PlacedDefenses.Add(item.ToRecord());
        SpikeTrap[] spikes = FindObjectsByType<SpikeTrap>(FindObjectsSortMode.None);
        foreach (var item in spikes)
            PlacedDefenses.Add(item.ToRecord());
        LandMine[] mines = FindObjectsByType<LandMine>(FindObjectsSortMode.None);
        foreach (var item in mines)
            if (!item.Detonated) PlacedDefenses.Add(item.ToRecord());
    }

    private void OnPlayerDied()
    {
        if (Phase == GamePhase.NightDefense)
            FailNight("player death");
    }

    private void ReloadShopScene()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("weapon_shop");
    }
}

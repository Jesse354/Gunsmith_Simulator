using System.Collections.Generic;
using UnityEngine;

public class CustomerDirector : MonoBehaviour
{
    public ShopOrder CurrentOrder { get; private set; }
    public int ServedToday { get; private set; }
    public int CustomersToday { get; private set; }

    private readonly Queue<ShopOrder> queue = new Queue<ShopOrder>();
    private ShopCustomer activeCustomer;
    private Transform spawnPoint;
    private Transform counterPoint;
    private WeaponsBench cachedBench;
    private int lastDay = -1;
    private bool abandonedJobAtClose;

    private void Update()
    {
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (gm == null) return;
        if (!RunRules.CustomerDirectorMayProgress(RunRules.MainMenuHoldsGameplay())) return;

        if (gm.Phase == GamePhase.DayShift && lastDay != gm.Day)
            StartDay(gm.Day);

        if (gm.Phase != GamePhase.DayShift)
        {
            if (!abandonedJobAtClose)
                AbandonAcceptedJobAtClose();
            return;
        }

        if (activeCustomer == null && queue.Count > 0)
            SpawnNext();

        if (activeCustomer != null && CurrentOrder == null && activeCustomer.arrived)
            CurrentOrder = activeCustomer.order;
    }

    public void StartDay(int day)
    {
        lastDay = day;
        ServedToday = 0;
        CustomersToday = RunRules.CustomersForDay(day);
        queue.Clear();
        CurrentOrder = null;
        abandonedJobAtClose = false;
        ClearBenchActiveOrder();
        if (activeCustomer != null) Destroy(activeCustomer.gameObject);

        for (int i = 0; i < CustomersToday; i++)
            queue.Enqueue(BuildOrder(day, i));

        TryInsertSketchy(day);
    }

    public bool CompleteCurrentOrder()
    {
        if (CurrentOrder == null) return false;
        ServedToday += 1;
        CurrentOrder = null;
        ClearBenchActiveOrder();
        if (activeCustomer != null)
        {
            Destroy(activeCustomer.gameObject);
            activeCustomer = null;
        }

        if (queue.Count == 0 && ServedToday >= CustomersToday)
        {
            GunsmithGameManager gm = GunsmithGameManager.Instance;
            if (gm != null) gm.EnterAfterHours();
            EmployeeController employees = FindFirstObjectByType<EmployeeController>();
            if (employees != null) employees.SendHome();
        }
        return true;
    }

    public void CloseDay()
    {
        AbandonAcceptedJobAtClose();
    }

    public bool HelpSketchyCustomer()
    {
        if (CurrentOrder == null || !CurrentOrder.sketchy) return false;
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (gm == null) return false;
        gm.GiveStone();
        ShopHud.ShowToast("You got a strange stone. If a later night falls, it rewinds to this morning.");
        return CompleteCurrentOrder();
    }

    public bool RefuseSketchyCustomer()
    {
        if (CurrentOrder == null || !CurrentOrder.sketchy) return false;
        return CompleteCurrentOrder();
    }

    public bool DeclineCurrentOrder()
    {
        return DeclineCurrentOrder(false);
    }

    private bool DeclineCurrentOrder(bool atClose)
    {
        if (CurrentOrder == null || !RunRules.CanDeclineRegularCustomer(CurrentOrder.sketchy)) return false;
        ShopHud.ShowToast(atClose ? RunRules.UnfinishedBenchJobCloseToast : "Turned away. No payout.");
        return CompleteCurrentOrder();
    }

    private void AbandonAcceptedJobAtClose()
    {
        if (abandonedJobAtClose) return;
        if (cachedBench != null && cachedBench.ActiveOrder == null) return;
        WeaponsBench bench = ResolveBench();
        bool hasActive = bench != null && bench.ActiveOrder != null;
        if (!RunRules.ShouldAbandonAcceptedJobAtClose(hasActive, abandonedJobAtClose))
            return;

        abandonedJobAtClose = true;
        if (CurrentOrder != null && RunRules.CanDeclineRegularCustomer(CurrentOrder.sketchy))
            DeclineCurrentOrder(true);
        else if (bench != null)
            bench.ClearActiveOrder();
    }

    private void ClearBenchActiveOrder()
    {
        WeaponsBench bench = ResolveBench();
        if (bench != null) bench.ClearActiveOrder();
    }

    private WeaponsBench ResolveBench()
    {
        if (cachedBench == null)
            cachedBench = FindFirstObjectByType<WeaponsBench>();
        return cachedBench;
    }

    private void SpawnNext()
    {
        EnsurePoints();
        ShopOrder order = queue.Dequeue();
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        go.name = order.sketchy ? "SketchyCustomer" : "Customer";
        go.transform.position = spawnPoint != null ? spawnPoint.position : new Vector3(200f, 1f, 3.2f);
        go.transform.localScale = new Vector3(0.7f, 0.9f, 0.7f);
        Renderer renderer = go.GetComponent<Renderer>();
        if (renderer != null)
            renderer.material.color = order.sketchy ? new Color(0.25f, 0.22f, 0.28f) : new Color(0.45f, 0.50f, 0.58f);
        activeCustomer = go.AddComponent<ShopCustomer>();
        activeCustomer.order = order;
        activeCustomer.destination = counterPoint;
        CurrentOrder = null;
    }

    private ShopOrder BuildOrder(int day, int index)
    {
        RuntimePartLibrary lib = RuntimePartLibrary.Instance;
        var order = new ShopOrder();
        int typeRoll = (day + index) % 3;
        order.orderType = typeRoll == 0 ? CustomerOrderType.Repair : typeRoll == 1 ? CustomerOrderType.SwapParts : CustomerOrderType.BuyParts;
        order.customerName = "Customer " + (index + 1);

        List<string> pool = CollectPartIds(lib, day);
        if (pool.Count == 0)
        {
            order.requestedPartId = "Standard Grip";
            order.offeredPartId = "Standard Grip";
        }
        else
        {
            order.requestedPartId = pool[(day * 7 + index * 3) % pool.Count];
            order.offeredPartId = pool[(day * 5 + index * 11) % pool.Count];
        }

        order.payout = CampaignBalance.CustomerPayout(order.orderType, order.requestedPartId, day);

        int line = (day + index) % 3;
        if (order.orderType == CustomerOrderType.Repair)
        {
            if (line == 0) order.dialogue = "Fit a " + order.requestedPartId + ". This gun won't last the night.";
            else if (line == 1) order.dialogue = order.requestedPartId + "'s cracked. Fix it or I don't walk home.";
            else order.dialogue = "Need a " + order.requestedPartId + ". Streets already took the last one.";
        }
        else if (order.orderType == CustomerOrderType.SwapParts)
        {
            if (line == 0) order.dialogue = "Swap in a " + order.requestedPartId + ". Keep the old " + order.offeredPartId + ".";
            else if (line == 1) order.dialogue = "Got a " + order.requestedPartId + "? Take my worn " + order.offeredPartId + ".";
            else order.dialogue = "Trade: your " + order.requestedPartId + " for my " + order.offeredPartId + ".";
        }
        else
        {
            if (line == 0) order.dialogue = "I'll pay for a " + order.requestedPartId + " if you've got one.";
            else if (line == 1) order.dialogue = "Need a " + order.requestedPartId + ". Cash still spends here.";
            else order.dialogue = "Sell me a " + order.requestedPartId + ". Night's coming.";
        }
        return order;
    }

    private void TryInsertSketchy(int day)
    {
        GunsmithGameManager gm = GunsmithGameManager.Instance;
        if (gm == null) return;
        bool already = gm.Stone.sketchyAppearedThisPlaythrough || GunsmithGameManager.PlaythroughSketchyAppeared;
        if (!RunRules.SketchyCustomerAppearsOnDay(day, already))
            return;

        gm.MarkSketchyAppeared();
        string sketchyLine;
        int sketchyPick = day % 3;
        if (sketchyPick == 0) sketchyLine = "Keep your voice down. Quiet favor. No questions.";
        else if (sketchyPick == 1) sketchyLine = "Help me and I leave something warm. Don't ask why.";
        else sketchyLine = "Eyes down. One job, then I'm gone.";

        var order = new ShopOrder
        {
            orderType = CustomerOrderType.SketchyHelp,
            customerName = "Sketchy Customer",
            sketchy = true,
            dialogue = sketchyLine,
            payout = 0
        };

        var rebuilt = new Queue<ShopOrder>();
        rebuilt.Enqueue(order);
        while (queue.Count > 0) rebuilt.Enqueue(queue.Dequeue());
        while (rebuilt.Count > 0) queue.Enqueue(rebuilt.Dequeue());
        CustomersToday += 1;
    }

    private static List<string> CollectPartIds(RuntimePartLibrary lib, int day)
    {
        var pool = new List<string>();
        if (lib == null) return pool;
        foreach (var part in lib.AllParts)
        {
            if (part == null) continue;
            if (part.partType == Enums.PartType.AmmoType) continue;
            AddOrderPart(pool, part.name, day);
        }
        foreach (var receiver in lib.AllReceivers)
            if (receiver != null) AddOrderPart(pool, receiver.name, day);
        foreach (var barrel in lib.AllBarrels)
            if (barrel != null) AddOrderPart(pool, barrel.name, day);
        return pool;
    }

    private static void AddOrderPart(List<string> pool, string partId, int day)
    {
        if (string.IsNullOrEmpty(partId)) return;
        if (!RunRules.OrderPoolIncludesPart(day, partId)) return;
        pool.Add(partId);
    }

    private void EnsurePoints()
    {
        if (spawnPoint == null)
        {
            GameObject spawn = GameObject.Find("CustomerSpawn");
            if (spawn == null)
            {
                spawn = new GameObject("CustomerSpawn");
                spawn.transform.position = new Vector3(200f, 1f, 3.2f);
            }
            spawnPoint = spawn.transform;
        }
        if (counterPoint == null)
        {
            GameObject counter = GameObject.Find("CustomerCounter");
            counterPoint = counter != null ? counter.transform : spawnPoint;
        }
    }
}

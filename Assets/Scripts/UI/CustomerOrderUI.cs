using UnityEngine;
using UnityEngine.UI;

public class CustomerOrderUI : MonoBehaviour
{
    private GameObject panel;
    private Text body;
    private Button fulfill;
    private Button decline;
    private Button help;
    private Button refuse;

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
        CustomerDirector director = FindFirstObjectByType<CustomerDirector>();
        WeaponsBench bench = FindFirstObjectByType<WeaponsBench>();
        ShopOrder order = director != null ? director.CurrentOrder : null;
        if (order == null)
        {
            body.text = "No one at the counter.";
            fulfill.gameObject.SetActive(false);
            decline.gameObject.SetActive(false);
            help.gameObject.SetActive(false);
            refuse.gameObject.SetActive(false);
            return;
        }

        bool benchJob = IsBenchJob(order);
        bool accepted = bench != null && bench.ActiveOrder == order;
        body.text = order.customerName + "\n" + order.dialogue +
                    (order.sketchy ? "" : "\nNeed: " + order.requestedPartId + "\nPayout: $" + order.payout);
        if (accepted)
            body.text += "\nAccepted — finish at the bench.";
        else if (benchJob && bench != null && bench.ActiveOrder != null)
            body.text += "\nFinish the current bench job first.";

        fulfill.gameObject.SetActive(!order.sketchy);
        decline.gameObject.SetActive(!order.sketchy);
        help.gameObject.SetActive(order.sketchy);
        refuse.gameObject.SetActive(order.sketchy);

        if (!order.sketchy)
        {
            SetButtonLabel(fulfill, benchJob ? "Accept Job" : "Fulfill Order");
            fulfill.interactable = !benchJob || (!accepted && (bench == null || bench.ActiveOrder == null));
        }
    }

    private void Build()
    {
        Canvas canvas = UiFactory.CreateCanvas("CustomerCanvas");
        canvas.transform.SetParent(transform, false);
        panel = UiFactory.CreatePanel(canvas.transform, "OrderPanel", new Vector2(680f, 380f));
        body = UiFactory.CreateText(panel.transform, "Body", "", 22, TextAnchor.UpperLeft);
        RectTransform brt = body.rectTransform;
        brt.anchorMin = new Vector2(0f, 1f);
        brt.anchorMax = new Vector2(1f, 1f);
        brt.pivot = new Vector2(0.5f, 1f);
        brt.anchoredPosition = new Vector2(0f, -20f);
        brt.sizeDelta = new Vector2(-40f, 210f);

        fulfill = UiFactory.CreateButton(panel.transform, "Fulfill Order", new Vector2(200f, 40f));
        Place(fulfill, 20f);
        fulfill.onClick.AddListener(OnPrimary);

        decline = UiFactory.CreateButton(panel.transform, "Decline / Turn Away", new Vector2(220f, 40f));
        Place(decline, 232f);
        decline.onClick.AddListener(() =>
        {
            CustomerDirector director = FindFirstObjectByType<CustomerDirector>();
            if (director != null) director.DeclineCurrentOrder();
            Close();
        });

        help = UiFactory.CreateButton(panel.transform, "Help Him", new Vector2(160f, 40f));
        Place(help, 20f);
        help.onClick.AddListener(() =>
        {
            CustomerDirector director = FindFirstObjectByType<CustomerDirector>();
            if (director != null) director.HelpSketchyCustomer();
            Close();
        });

        refuse = UiFactory.CreateButton(panel.transform, "Send Him Off", new Vector2(180f, 40f));
        RectTransform rrt = refuse.GetComponent<RectTransform>();
        rrt.anchorMin = new Vector2(0f, 0f);
        rrt.anchorMax = new Vector2(0f, 0f);
        rrt.pivot = new Vector2(0f, 0f);
        rrt.anchoredPosition = new Vector2(200f, 20f);
        refuse.onClick.AddListener(() =>
        {
            CustomerDirector director = FindFirstObjectByType<CustomerDirector>();
            if (director != null) director.RefuseSketchyCustomer();
            Close();
        });

        Button close = UiFactory.CreateButton(panel.transform, "Close", new Vector2(140f, 40f));
        RectTransform crt = close.GetComponent<RectTransform>();
        crt.anchorMin = new Vector2(1f, 0f);
        crt.anchorMax = new Vector2(1f, 0f);
        crt.pivot = new Vector2(1f, 0f);
        crt.anchoredPosition = new Vector2(-16f, 16f);
        close.onClick.AddListener(Close);
    }

    private static void Place(Button button, float x)
    {
        RectTransform rt = button.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(0f, 0f);
        rt.pivot = new Vector2(0f, 0f);
        rt.anchoredPosition = new Vector2(x, 20f);
    }

    private void OnPrimary()
    {
        CustomerDirector director = FindFirstObjectByType<CustomerDirector>();
        WeaponsBench bench = FindFirstObjectByType<WeaponsBench>();
        if (director == null || bench == null || director.CurrentOrder == null) return;

        ShopOrder order = director.CurrentOrder;
        if (IsBenchJob(order))
        {
            AcceptJob(bench, order);
            return;
        }

        if (bench.FulfillCustomerOrder(order))
        {
            director.CompleteCurrentOrder();
            Close();
        }
        else
        {
            ShopHud.ShowToast("Need the blueprint and a stock part, or Decline / Turn Away.");
        }
    }

    private void AcceptJob(WeaponsBench bench, ShopOrder order)
    {
        if (!RunRules.BenchJobActionsAllowed(RunRules.MainMenuHoldsGameplay()))
            return;
        if (bench.ActiveOrder != null)
        {
            ShopHud.ShowToast(bench.ActiveOrder == order
                ? "Job already accepted. Finish it at the bench."
                : "Finish the current bench job first.");
            Refresh();
            return;
        }

        if (!bench.TryAcceptCustomerOrder(order))
        {
            ShopHud.ShowToast("Could not accept that job.");
            return;
        }

        ShopHud.ShowToast("Job accepted. Finish it at the bench.");
        Close();
    }

    private static bool IsBenchJob(ShopOrder order)
    {
        return order != null && RunRules.CustomerOrderUsesBench(order.orderType);
    }

    private static void SetButtonLabel(Button button, string label)
    {
        if (button == null) return;
        Text text = button.GetComponentInChildren<Text>();
        if (text != null) text.text = label;
    }
}

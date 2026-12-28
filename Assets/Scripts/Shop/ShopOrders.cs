using UnityEngine;

[System.Serializable]
public class ShopOrder
{
    public CustomerOrderType orderType;
    public string customerName;
    public string requestedPartId;
    public string offeredPartId;
    public int payout;
    public bool sketchy;
    public string dialogue;
}

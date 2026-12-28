using UnityEngine;

public class ShopCustomer : MonoBehaviour
{
    public ShopOrder order;
    public Transform destination;
    public float moveSpeed = 2.4f;
    public bool arrived;

    private void Update()
    {
        if (destination == null) return;
        Vector3 target = destination.position;
        target.y = transform.position.y;
        transform.position = Vector3.MoveTowards(transform.position, target, moveSpeed * Time.deltaTime);
        Vector3 flat = target - transform.position;
        flat.y = 0f;
        if (flat.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(flat), Time.deltaTime * 8f);
        arrived = Vector3.Distance(transform.position, target) < 0.15f;
    }
}

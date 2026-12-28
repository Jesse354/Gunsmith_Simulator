using UnityEngine;

public class ShopSystems : MonoBehaviour
{
    public PlayerWallet wallet;
    public PartInventory parts;
    public BlueprintBook blueprints;
    public MaterialInventory materials;
    public CustomerDirector customers;
    public EmployeeController employees;

    private void Awake()
    {
        if (wallet == null) wallet = gameObject.AddComponent<PlayerWallet>();
        if (parts == null) parts = gameObject.AddComponent<PartInventory>();
        if (blueprints == null) blueprints = gameObject.AddComponent<BlueprintBook>();
        if (materials == null) materials = gameObject.AddComponent<MaterialInventory>();
        if (customers == null) customers = gameObject.AddComponent<CustomerDirector>();
        if (employees == null) employees = gameObject.AddComponent<EmployeeController>();
    }
}

using UnityEngine;

public static class YardReadability
{
    private static readonly Color DarkSteel = new Color(0.16f, 0.20f, 0.24f, 1f);
    private static readonly Color Concrete = new Color(0.40f, 0.44f, 0.48f, 1f);
    private static readonly Color BreachStrip = new Color(0.49f, 0.77f, 0.98f, 1f);

    public static void Ensure()
    {
        if (GameObject.Find("YardReadabilityRoot") != null) return;

        GameObject root = new GameObject("YardReadabilityRoot");
        BuildFence(root.transform);
        BuildCover(root.transform);
        BuildBreachStrip(root.transform);
    }

    private static void BuildFence(Transform root)
    {
        const float minX = 185.2f;
        const float maxX = 214.8f;
        const float shopZ = -4.25f;
        const float farZ = -53.6f;
        const float spacing = 2.4f;

        for (float z = shopZ; z >= farZ; z -= spacing)
        {
            SpawnPost(root, new Vector3(minX, 0.7f, z));
            SpawnPost(root, new Vector3(maxX, 0.7f, z));
        }

        for (float x = minX; x <= maxX; x += spacing)
            SpawnPost(root, new Vector3(x, 0.7f, farZ));

        for (float x = minX; x <= 194.6f; x += spacing)
            SpawnPost(root, new Vector3(x, 0.7f, shopZ));
        for (float x = 205.4f; x <= maxX; x += spacing)
            SpawnPost(root, new Vector3(x, 0.7f, shopZ));
    }

    private static void SpawnPost(Transform root, Vector3 position)
    {
        GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        post.name = "YardFencePost";
        post.transform.SetParent(root, true);
        post.transform.position = position;
        post.transform.localScale = new Vector3(0.16f, 0.7f, 0.16f);
        DestroyPropCollider(post);
        Tint(post, DarkSteel);
    }

    private static void BuildCover(Transform root)
    {
        SpawnCover(root, new Vector3(196.1f, 0.48f, -13.5f), new Vector3(1.7f, 0.95f, 0.7f));
        SpawnCover(root, new Vector3(203.9f, 0.48f, -18.2f), new Vector3(1.7f, 0.95f, 0.7f));
        SpawnCover(root, new Vector3(196.6f, 0.48f, -24.4f), new Vector3(1.5f, 0.95f, 0.75f));
    }

    private static void SpawnCover(Transform root, Vector3 position, Vector3 scale)
    {
        GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
        block.name = "YardCoverBlock";
        block.transform.SetParent(root, true);
        block.transform.position = position;
        block.transform.localScale = scale;
        DestroyPropCollider(block);
        Tint(block, Concrete);
    }

    private static void BuildBreachStrip(Transform root)
    {
        GameObject strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
        strip.name = "ShopBreachZoneStrip";
        strip.transform.SetParent(root, true);
        strip.transform.position = new Vector3(200f, 0.03f, RunRules.ShopBackDoorWorldZ);
        strip.transform.localScale = new Vector3(10.2f, 0.04f, 0.28f);
        DestroyPropCollider(strip);
        Tint(strip, BreachStrip);
    }

    private static void DestroyPropCollider(GameObject go)
    {
        if (go == null) return;
        Collider col = go.GetComponent<Collider>();
        if (col != null) Object.DestroyImmediate(col);
    }

    private static void Tint(GameObject go, Color color)
    {
        Renderer renderer = go.GetComponent<Renderer>();
        if (renderer != null) renderer.material.color = color;
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class ShopNavMeshBaker : MonoBehaviour
{
    private NavMeshDataInstance instance;

    public void Bake()
    {
        NavMesh.RemoveAllNavMeshData();
        NavMeshBuildSettings settings = NavMesh.GetSettingsByID(0);
        var sources = new List<NavMeshBuildSource>();
        var markups = new List<NavMeshBuildMarkup>();
        Bounds bounds = new Bounds(new Vector3(200f, 1f, -20f), new Vector3(50f, 12f, 80f));
        NavMeshBuilder.CollectSources(bounds, ~0, NavMeshCollectGeometry.PhysicsColliders, 0, markups, sources);
        NavMeshData data = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
        if (data != null)
            instance = NavMesh.AddNavMeshData(data);
    }

    private void OnDestroy()
    {
        if (instance.valid)
            instance.Remove();
    }
}

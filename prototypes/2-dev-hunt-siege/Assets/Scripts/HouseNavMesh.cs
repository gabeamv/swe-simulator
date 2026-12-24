using UnityEngine;
using UnityEngine.AI;

/// <summary>Loads the walkable map that the scene builder baked, so the gunmen can find their way.</summary>
[DefaultExecutionOrder(-100)]
public class HouseNavMesh : MonoBehaviour
{
    public NavMeshData data;
    NavMeshDataInstance instance;
    void OnEnable() => instance = NavMesh.AddNavMeshData(data);
    void OnDisable() => instance.Remove();
}

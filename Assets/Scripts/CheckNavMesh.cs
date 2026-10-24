
using UnityEngine;
using UnityEngine.AI;

public class CheckNavMesh : MonoBehaviour
{
    void Start()
    {
        NavMeshTriangulation mesh = NavMesh.CalculateTriangulation();

        if (mesh.vertices.Length > 0)
        {
            Debug.Log("NavMesh работает!");
        }
        else
        {
            Debug.LogError("NavMesh не найден!");
        }
    }
}

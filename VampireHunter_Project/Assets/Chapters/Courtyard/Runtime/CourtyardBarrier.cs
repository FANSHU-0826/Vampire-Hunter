using UnityEngine;
using UnityEngine.AI;
[RequireComponent(typeof(Collider),typeof(NavMeshObstacle))]
public sealed class CourtyardBarrier : MonoBehaviour
{
    void LateUpdate() { GetComponent<NavMeshObstacle>().enabled=GetComponent<Collider>().enabled; }
}

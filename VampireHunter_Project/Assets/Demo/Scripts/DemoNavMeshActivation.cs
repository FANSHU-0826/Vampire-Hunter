using System.Collections;
using UnityEngine;
using UnityEngine.AI;

// Serialize the agent disabled; register it only after the scene surface is available.
[DefaultExecutionOrder(-1000)]
[RequireComponent(typeof(NavMeshAgent))]
public sealed class DemoNavMeshActivation : MonoBehaviour
{
    public bool Ready { get; private set; }
    void Awake() { TryActivate(); }
    IEnumerator Start()
    {
        for (int i = 0; !Ready && i < 120; i++) { TryActivate(); if (!Ready) yield return null; }
        if (!Ready) Debug.LogError("Navigation surface is not ready for " + name, this);
    }
    void TryActivate()
    {
        var agent = GetComponent<NavMeshAgent>();
        var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
        if (!NavMesh.SamplePosition(transform.position, out var hit, 2, filter)) return;
        if (!agent.enabled) { transform.position = hit.position; agent.enabled = true; }
        Ready = agent.isOnNavMesh;
    }
}

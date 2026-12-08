using UnityEngine;

namespace VampireHunter.Finale
{

public class ThroneRoomLoreMarker : MonoBehaviour
{
    public string markerId;
    public string title;
    [TextArea(2, 5)] public string text;
    public float interactRange = 2.35f;
    public bool HasBeenRead { get; private set; }

    public bool CanReadFrom(Transform actor)
    {
        if (actor == null) return false;
        Vector3 a = actor.position;
        Vector3 b = transform.position;
        a.y = 0f;
        b.y = 0f;
        return Vector3.Distance(a, b) <= interactRange;
    }

    public void MarkRead()
    {
        HasBeenRead = true;
    }
}
}

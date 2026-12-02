using UnityEngine;

public sealed class CourtyardLibraryFacade : MonoBehaviour
{
    public Transform leftLeaf, rightLeaf;
    public BoxCollider lockedBarrier;
    public Light[] doorLamps;

    public void SetOpen(bool open)
    {
        leftLeaf.localRotation = Quaternion.Euler(0, open ? 96 : 0, 0);
        rightLeaf.localRotation = Quaternion.Euler(0, open ? -96 : 0, 0);
        foreach (var lamp in doorLamps) lamp.enabled = open;
    }
}

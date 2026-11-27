using UnityEngine;

public sealed class CourtyardCheckpoint : MonoBehaviour
{
    public CourtyardChapter Chapter { get; set; }

    void OnTriggerStay(Collider other)
    {
        if (Chapter && other.GetComponentInParent<CourtyardChapter>() == Chapter)
            Chapter.ActivateChapelCheckpoint();
    }
}

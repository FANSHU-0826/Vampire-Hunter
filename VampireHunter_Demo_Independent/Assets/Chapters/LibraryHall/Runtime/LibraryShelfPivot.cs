using System.Collections;
using UnityEngine;

// Two-state rotating bookshelf (F14: the puzzle changes which corridors can be
// walked, it does not open a door with a code). The collider is a child so the
// physical block always matches the visible cabinet.
public class LibraryShelfPivot : MonoBehaviour
{
    public string shelfId = "R1";
    public float closedYaw;
    public float openYaw = 90f;
    public float duration = 1.25f;
    public bool isOpen;
    public bool IsAnimating { get; private set; }

    Quaternion target;
    Coroutine routine;

    void Awake()
    {
        closedYaw = transform.eulerAngles.y;
        openYaw = closedYaw + 90f;
        target = transform.rotation;
    }

    public bool Toggle()
    {
        if (IsAnimating) return false;
        if (routine != null) StopCoroutine(routine);
        isOpen = !isOpen;
        target = Quaternion.Euler(0f, isOpen ? openYaw : closedYaw, 0f);
        routine = StartCoroutine(Swing());
        return true;
    }

    IEnumerator Swing()
    {
        IsAnimating = true;
        var start = transform.rotation;
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            transform.rotation = Quaternion.Slerp(start, target, Mathf.SmoothStep(0f, 1f, t / duration));
            yield return null;
        }
        transform.rotation = target;
        IsAnimating = false;
        if (LibraryHallPuzzle.Instance) LibraryHallPuzzle.Instance.Evaluate();
    }
}

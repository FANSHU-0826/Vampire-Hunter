using UnityEngine;

// Click a bookshelf you are standing next to to turn it. Kept deliberately
// small: the full walk-to-anchor interaction arrives with the puzzle pass (F09).
public class LibraryShelfClicker : MonoBehaviour
{
    public Camera viewCamera;
    public CourtyardLibraryConnection connection;
    public float reach = 5f;

    void Update()
    {
        if (FieldNotesJournal.BlocksInput || !Input.GetMouseButtonDown(0) ||
            (connection && !connection.ContainsHallPosition(transform.position))) return;
        var cam = viewCamera ? viewCamera : Camera.main;
        if (!cam) return;
        var ray = cam.ScreenPointToRay(Input.mousePosition);
        if (!Physics.Raycast(ray, out var hit, 90f)) return;
        var shelf = hit.collider.GetComponentInParent<LibraryShelfPivot>();
        if (!shelf) return;
        var player = transform;
        Vector3 delta = shelf.transform.position - player.position;
        delta.y = 0f;
        if (delta.magnitude > reach) return;
        shelf.Toggle();
    }
}

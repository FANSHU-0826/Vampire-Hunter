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
        if (DemoPauseMenu.BlocksInput || FieldNotesJournal.BlocksInput || !Input.GetMouseButtonDown(0) ||
            (connection && (connection.IsFormal || !connection.ContainsHallPosition(transform.position)))) return;
        var cam = viewCamera ? viewCamera : Camera.main;
        if (!cam) return;
        var ray = cam.ScreenPointToRay(Input.mousePosition);
        if (!Physics.Raycast(ray, out var hit, 90f)) return;
        var shelf = hit.collider.GetComponentInParent<LibraryShelfPivot>();
        if (!shelf) return;
        if (CanTurn(shelf)) shelf.Toggle();
    }

    public LibraryShelfPivot NearbyShelf()
    {
        var puzzle = LibraryHallPuzzle.Instance;
        if (!puzzle || puzzle.solved) return null;
        LibraryShelfPivot nearest = null;
        float distance = reach * reach;
        Check(puzzle.r1);
        Check(puzzle.r2);
        Check(puzzle.r3);
        return nearest;

        void Check(LibraryShelfPivot shelf)
        {
            if (!CanTurn(shelf)) return;
            var candidate = DistanceSquared(shelf);
            if (candidate >= distance) return;
            nearest = shelf;
            distance = candidate;
        }
    }

    public bool CanTurn(LibraryShelfPivot shelf) =>
        shelf && !shelf.IsAnimating &&
        (!LibraryHallPuzzle.Instance || !LibraryHallPuzzle.Instance.solved) &&
        DistanceSquared(shelf) <= reach * reach && HasClearApproach(shelf);

    bool HasClearApproach(LibraryShelfPivot shelf)
    {
        if (!connection || !connection.IsFormal) return true;
        var eye = transform.position + Vector3.up * 1.3f;
        var pivot = shelf.transform.position + Vector3.up * 1.3f;
        var direction = pivot - eye;
        return !Physics.Raycast(eye, direction.normalized, out var hit, direction.magnitude,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
            hit.collider.GetComponentInParent<LibraryShelfPivot>() == shelf;
    }

    float DistanceSquared(LibraryShelfPivot shelf)
    {
        var delta = shelf.transform.position - transform.position;
        delta.y = 0;
        return delta.sqrMagnitude;
    }
}

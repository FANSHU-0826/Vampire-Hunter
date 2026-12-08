using UnityEngine;

// Fixed oblique follow camera for Room 02. The hall is only 30 m deep, so a
// 45-degree boom would leave the building near the south wall; the boom is
// clamped inside the room and steepens there instead of showing the outside.
public class LibraryHallCamera : MonoBehaviour
{
    public Transform target;
    public Vector3 offset = new Vector3(0f, 11.5f, -13f);
    public Vector3 min = new Vector3(1.2f, 6f, -12.5f);
    public Vector3 max = new Vector3(40.8f, 21f, 28.4f);
    // The south curtain wall is hidden while the boom sits behind it, which is
    // the usual cutaway for a room this shallow.
    public Renderer southWall;

    void LateUpdate()
    {
        if (!target) return;
        Apply(target.position);
    }

    public void Apply(Vector3 targetPosition)
    {
        transform.position = Solve(targetPosition);
        transform.rotation = Quaternion.LookRotation(
            (targetPosition + Vector3.up * 0.4f) - transform.position);
        if (southWall) southWall.gameObject.SetActive(transform.position.z > 0.4f);
    }

    public Vector3 Solve(Vector3 targetPosition)
    {
        Vector3 ideal = targetPosition + offset;
        ideal.x = Mathf.Clamp(ideal.x, min.x, max.x);
        ideal.y = Mathf.Clamp(ideal.y, min.y, max.y);
        ideal.z = Mathf.Clamp(ideal.z, min.z, max.z);
        return ideal;
    }

    public Quaternion Rotation(Vector3 targetPosition)
    {
        return Quaternion.LookRotation((targetPosition + Vector3.up * 0.4f) - Solve(targetPosition));
    }
}

using UnityEngine;

public static class DemoMelee
{
    public static float HorizontalDistance(Transform attacker, Transform target)
    {
        Vector3 offset = target.position - attacker.position;
        offset.y = 0;
        return offset.magnitude;
    }

    public static bool CanReach(Transform attacker, Transform target, float range)
    {
        if (HorizontalDistance(attacker, target) > range ||
            Mathf.Abs(attacker.position.y - target.position.y) > 1f) return false;

        Vector3 start = attacker.position + Vector3.up * .75f;
        Vector3 end = target.position + Vector3.up * .75f;
        Vector3 delta = end - start;
        foreach (var hit in Physics.RaycastAll(start, delta.normalized, delta.magnitude,
                     Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            Transform obstacle = hit.collider.transform;
            if (!obstacle.IsChildOf(attacker) && !obstacle.IsChildOf(target)) return false;
        }
        return true;
    }
}

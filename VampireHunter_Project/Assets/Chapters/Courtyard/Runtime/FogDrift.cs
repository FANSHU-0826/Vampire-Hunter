using UnityEngine;

// Slow, lightweight drift for the fog-bank quads. Each child keeps its authored position and
// is offset with low-frequency Perlin motion, so Play Mode gets drifting fog without physics.
[DisallowMultipleComponent]
public class FogDrift : MonoBehaviour
{
    public float speed = 0.08f;
    public float distance = 2f;
    public float bob = 0.4f;
    public float swayDegrees = 5f;

    Transform[] children;
    Vector3[] startPos;
    Quaternion[] startRot;
    float[] phase;

    void OnEnable()
    {
        // Flat fog-bank quad planes sit above the character in third-person orbit view;
        // rely on the VolumetricFogVolumeComponent system instead.
        foreach (var renderer in GetComponentsInChildren<Renderer>(true))
            renderer.enabled = false;
        enabled = false;
    }

    void Cache()
    {
        children = new Transform[transform.childCount];
        startPos = new Vector3[children.Length];
        startRot = new Quaternion[children.Length];
        phase = new float[children.Length];
        for (int i = 0; i < children.Length; i++)
        {
            children[i] = transform.GetChild(i);
            startPos[i] = children[i].localPosition;
            startRot[i] = children[i].localRotation;
            phase[i] = i * 1.37f;
        }
    }

    void Update()
    {
        if (children == null || children.Length == 0) return;
        float t = Time.time * speed;
        for (int i = 0; i < children.Length; i++)
        {
            float n1 = Mathf.PerlinNoise(phase[i], t) - .5f;
            float n2 = Mathf.PerlinNoise(phase[i] + 13.1f, t * .7f) - .5f;
            children[i].localPosition = startPos[i] + new Vector3(n1 * distance, n2 * bob, n2 * distance * .5f);
            children[i].localRotation = startRot[i] * Quaternion.Euler(0f, n1 * swayDegrees, 0f);
        }
    }
}

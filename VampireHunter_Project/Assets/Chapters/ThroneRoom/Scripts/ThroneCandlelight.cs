using UnityEngine;

namespace VampireHunter.Finale
{

[RequireComponent(typeof(Light))]
public sealed class ThroneCandlelight : MonoBehaviour
{
    Light candle;
    float baseIntensity;
    float phase;

    void Awake()
    {
        candle = GetComponent<Light>();
        baseIntensity = candle.intensity;
        phase = transform.position.x * 3.7f;
    }

    void Update()
    {
        float flicker = Mathf.PerlinNoise(phase, Time.time * 7.1f);
        candle.intensity = baseIntensity * Mathf.Lerp(0.81f, 1.13f, flicker);
    }
}
}

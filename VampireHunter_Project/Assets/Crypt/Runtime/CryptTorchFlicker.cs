using UnityEngine;

namespace VampireHunter.Crypt
{
    public sealed class CryptTorchFlicker : MonoBehaviour
    {
        public float baseIntensity = 4.2f;
        public float amplitude = 0.65f;
        public float speed = 7.5f;
        public float positionJitter = 0.035f;
        public Color warmColor = new Color(1f, 0.44f, 0.12f);
        public Color hotColor = new Color(1f, 0.62f, 0.24f);

        Light targetLight;
        Vector3 baseLocalPosition;
        float seed;

        void Awake()
        {
            targetLight = GetComponent<Light>();
            baseLocalPosition = transform.localPosition;
            if (targetLight && baseIntensity <= 0f) baseIntensity = targetLight.intensity;
            seed = (transform.position.x * 13.7f + transform.position.z * 7.3f) % 100f;
        }

        void Update()
        {
            if (!targetLight) return;
            float t = Time.time * speed + seed;
            float wave = Mathf.Sin(t) * 0.5f + Mathf.Sin(t * 2.13f + 1.1f) * 0.3f + Mathf.Sin(t * 4.7f + 2.4f) * 0.2f;
            float normalized = wave * 0.5f + 0.5f;
            targetLight.intensity = Mathf.Max(0.2f, baseIntensity + wave * amplitude);
            targetLight.color = Color.Lerp(warmColor, hotColor, normalized);

            if (positionJitter > 0f)
            {
                float jx = Mathf.Sin(t * 1.9f) * positionJitter;
                float jy = Mathf.Cos(t * 2.7f) * positionJitter * 0.8f;
                float jz = Mathf.Sin(t * 2.3f + 0.8f) * positionJitter;
                transform.localPosition = baseLocalPosition + new Vector3(jx, jy, jz);
            }
        }
    }
}

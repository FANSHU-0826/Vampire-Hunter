using UnityEngine;

namespace VampireHunter.Crypt
{
    // Serialized art inventory and restoration data; interaction authority remains on the chapter.
    public sealed class CryptBrazierLecternSet : MonoBehaviour
    {
        public GameObject[] braziers;
        public GameObject lectern;
        public CryptFreeAssetSet.RendererState[] originals;
        public LightState[] lights;
        public GameObject[] stoppedEffects;
        [System.Serializable]
        public sealed class LightState
        {
            public Light light;
            public Vector3 position;
            public float intensity, range, flickerBase, flickerAmplitude;
        }
    }
}

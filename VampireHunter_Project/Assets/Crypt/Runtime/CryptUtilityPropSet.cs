using UnityEngine;

namespace VampireHunter.Crypt
{
    // Visual-only replacements. Original chapter objects remain the interaction authority.
    public sealed class CryptUtilityPropSet : MonoBehaviour
    {
        [System.Serializable] public sealed class LightState { public Light light; public bool enabled; }
        public GameObject[] puddles, checkpoints;
        public GameObject runeStone, preparationLectern, exitDoor;
        public CryptInteractable[] originalTargets;
        public CryptFreeAssetSet.RendererState[] originals;
        public LightState[] originalLights;
        public Renderer[] originalVaultRibs;
        public Material waterMaterial, runeMaterial;
    }
}

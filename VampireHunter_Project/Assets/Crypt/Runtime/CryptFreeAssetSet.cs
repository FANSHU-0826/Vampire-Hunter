using UnityEngine;

namespace VampireHunter.Crypt
{
    // Chapter-local art inventory and reversible editor bookkeeping. No gameplay authority.
    public sealed class CryptFreeAssetSet : MonoBehaviour
    {
        public GameObject[] stoneColumns, gravestones, skulls, runestones, torches, timbers;
        public GameObject altar;
        public RendererState[] originals;
        public Renderer[] originalVaultRibs, originalSurvivorOccluders;
        [System.Serializable]
        public sealed class RendererState
        {
            public Renderer renderer;
            public bool enabled;
            public Material[] materials;
            public MeshFilter filter;
            public Mesh mesh;
        }
    }
}

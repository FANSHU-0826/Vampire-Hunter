using UnityEngine;

namespace VampireHunter.Crypt
{
    // Scene-local visual inventory. Original walls still own collision and navigation.
    public sealed class CryptWallTorchSet : MonoBehaviour
    {
        public GameObject[] wallSegments, wallPanels, torches;
        public Bounds[] originalWallBounds;
        public CryptFreeAssetSet.RendererState[] originals;
        public GameObject[] disabledTorches;
        public Renderer[] originalVaultRibs;
        public Mesh croppedTorch;
        public int removedLegacyWallTriangles;
    }
}

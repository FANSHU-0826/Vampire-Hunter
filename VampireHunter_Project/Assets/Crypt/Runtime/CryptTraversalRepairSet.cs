using UnityEngine;
using UnityEngine.AI;
namespace VampireHunter.Crypt
{
    public sealed class CryptTraversalRepairSet:MonoBehaviour
    {
        public BoxCollider[] bodies;
        public NavMeshObstacle[] obstacles;
        public const string Version="20261207-four-repairs-v1";
    }
}

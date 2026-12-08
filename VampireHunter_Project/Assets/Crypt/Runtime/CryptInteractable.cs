using UnityEngine;

namespace VampireHunter.Crypt
{
    [RequireComponent(typeof(DemoInteractable))]
    public sealed class CryptInteractable : MonoBehaviour
    {
        public string action;
        void OnEnable() { GetComponent<DemoInteractable>().Activated += Activate; }
        void OnDisable() { GetComponent<DemoInteractable>().Activated -= Activate; }
        void Activate()
        {
            var chapter = FindObjectOfType<CryptChapter>();
            if (chapter) chapter.Interact(action);
        }
    }
}

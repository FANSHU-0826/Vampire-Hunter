using UnityEngine;
namespace VampireHunter.Crypt
{
    // The original CryptInteractable owns activation; this binds its replacement art.
    public sealed class CryptInteractionView:MonoBehaviour
    {
        public GameObject visual;
        public Collider[] bodies;
        public Vector3 Point => Bounds.center;
        public Bounds Bounds
        {
            get
            {
                if(!visual)return new Bounds(transform.position,Vector3.one*.5f);
                var renderers=visual.GetComponentsInChildren<MeshRenderer>();
                if(renderers.Length==0)return new Bounds(transform.position,Vector3.one*.5f);
                var b=renderers[0].bounds;foreach(var r in renderers)b.Encapsulate(r.bounds);return b;
            }
        }
        public bool Owns(Collider collider)=>collider && (collider.transform==transform || collider.transform.IsChildOf(transform) || visual && collider.transform.IsChildOf(visual.transform) || bodies!=null && System.Array.IndexOf(bodies,collider)>=0);
    }
}

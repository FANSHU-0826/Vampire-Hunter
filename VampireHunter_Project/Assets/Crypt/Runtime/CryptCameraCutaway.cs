using UnityEngine;
using System.Collections.Generic;

namespace VampireHunter.Crypt
{
    [DefaultExecutionOrder(300)]
    public sealed class CryptCameraCutaway : MonoBehaviour
    {
        public Transform target;
        public Renderer[] vaultRibs;
        public Renderer[] survivorOccluders;
        [System.NonSerialized] public bool showSurvivorDetails;
        readonly HashSet<Renderer> ownedHidden=new HashSet<Renderer>();
        void Hide(Renderer renderer,bool value)
        {
            if(value){if(!renderer.forceRenderingOff)ownedHidden.Add(renderer);renderer.forceRenderingOff=true;}
            else if(ownedHidden.Remove(renderer))renderer.forceRenderingOff=false;
        }
        void LateUpdate()
        {
            if(!target)return;
            Vector3 aim=target.position+Vector3.up, ray=transform.position-aim;
            float length=ray.magnitude;Vector3 direction=ray.normalized;
            foreach(var renderer in vaultRibs)
            {
                if(!renderer)continue;
                if(CryptCameraObstruction.Handles(renderer)){Hide(renderer,false);continue;}
                float along=Vector3.Dot(renderer.bounds.center-aim,direction);
                Vector3 sample=aim+direction*Mathf.Clamp(along,0,length);
                Hide(renderer,along>0 && along<length && Vector3.Distance(renderer.bounds.ClosestPoint(sample),sample)<1);
            }
            if(survivorOccluders!=null)foreach(var renderer in survivorOccluders)
            {
                if(!renderer)continue;
                if(CryptCameraObstruction.Handles(renderer)){Hide(renderer,false);continue;}
                float along=Vector3.Dot(renderer.bounds.center-aim,direction);Vector3 sample=aim+direction*Mathf.Clamp(along,0,length);
                Hide(renderer,showSurvivorDetails && along>0 && along<length && Vector3.Distance(renderer.bounds.ClosestPoint(sample),sample)<.6f);
            }
        }
        void OnDisable(){foreach(var renderer in ownedHidden)if(renderer)renderer.forceRenderingOff=false;ownedHidden.Clear();}
    }
}

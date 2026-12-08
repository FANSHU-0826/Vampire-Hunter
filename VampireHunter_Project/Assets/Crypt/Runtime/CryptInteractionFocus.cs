using UnityEngine;
namespace VampireHunter.Crypt
{
    public sealed class CryptInteractionFocus:MonoBehaviour
    {
        public CryptCombatDriver Driver;
        public CryptInteractable Current {get;private set;}
        CryptInteractable[] targets;
        readonly RaycastHit[] hits=new RaycastHit[64];
        void Start(){targets=FindObjectsOfType<CryptInteractable>(true);}
        Vector3 Point(CryptInteractable target)
        {var binding=target.GetComponent<CryptInteractionView>();return binding?binding.Point:target.transform.position+Vector3.up*.35f;}
        bool Clear(Vector3 from,Vector3 to,CryptInteractable target,bool cameraRay=false)
        {
            var delta=to-from;var view=target.GetComponent<CryptInteractionView>();
            int count=Physics.RaycastNonAlloc(from,delta.normalized,hits,delta.magnitude-.03f,1<<8,QueryTriggerInteraction.Ignore);
            if(count==hits.Length)return false;
            for(int i=0;i<count;i++)if(!(view && view.Owns(hits[i].collider)) && !(cameraRay && CryptCameraObstruction.CameraSeesThrough(hits[i].collider)))return false;
            return true;
        }
        bool Score(CryptInteractable target,out float score)
        {
            score=float.PositiveInfinity;
            if(!target || !target.isActiveAndEnabled)return false;
            var interaction=target.GetComponent<DemoInteractable>();
            if(!interaction || !interaction.isActiveAndEnabled)return false;
            if(Driver.Chapter.IsInteractionCompleted(target.action))return false;
            var binding=target.GetComponent<CryptInteractionView>();
            if(binding && binding.visual)
            {
                bool visible=false;foreach(var r in binding.visual.GetComponentsInChildren<MeshRenderer>())if(r.enabled && !r.forceRenderingOff && !CryptCameraObstruction.IsFaded(r)){visible=true;break;}
                if(!visible)return false;
            }
            float distance=Vector3.Distance(transform.position,target.transform.position);
            if(distance>interaction.range+.3f)return false;
            var point=Point(target);var camera=Driver.Arena.view;
            var viewport=camera.WorldToViewportPoint(point);
            if(viewport.z<=0 || viewport.x<.01f || viewport.x>.99f || viewport.y<.01f || viewport.y>.99f)return false;
            if(!Clear(transform.position+Vector3.up,point,target) || !Clear(camera.transform.position,point,target,true))return false;
            var centered=new Vector2((viewport.x-.5f)*camera.aspect,viewport.y-.5f);
            score=centered.sqrMagnitude+distance*.012f;return true;
        }
        public CryptInteractable Select()
        {
            if(!Driver)return null;
            if(targets==null)targets=FindObjectsOfType<CryptInteractable>(true);
            CryptInteractable best=null;float bestScore=float.PositiveInfinity;
            foreach(var target in targets)if(Score(target,out var score) && score<bestScore){best=target;bestScore=score;}
            if(Current && Current!=best && Score(Current,out var held) && held<=bestScore+.025f)best=Current;
            // Preserve the original deliberate essence hold priority.
            if(Driver.EssenceNearby && (!best || (Driver.Chapter.essencePoint.position-transform.position).sqrMagnitude<(best.transform.position-transform.position).sqrMagnitude))best=null;
            Current=best;return best;
        }
        void OnGUI()
        {
            if(!Driver || Driver.Chapter.BlocksActions || DemoPresentation.Active || !Driver.Fighter.Alive)return;
            var target=Select();if(!target)return;
            var binding=target.GetComponent<CryptInteractionView>();if(!binding)return;
            var bounds=binding.Bounds;var min=new Vector2(float.PositiveInfinity,float.PositiveInfinity);var max=-min;
            for(int i=0;i<8;i++)
            {
                var corner=bounds.center+Vector3.Scale(bounds.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1));
                var p=Driver.Arena.view.WorldToScreenPoint(corner);if(p.z<=0)return;
                var v=new Vector2(p.x,Screen.height-p.y);min=Vector2.Min(min,v);max=Vector2.Max(max,v);
            }
            var old=GUI.color;GUI.color=new Color(1,.79f,.4f,.95f);float length=12,thick=2;
            for(int i=0;i<4;i++)
            {
                float x=(i&1)==0?min.x-5:max.x+5,y=(i&2)==0?min.y-5:max.y+5;
                GUI.DrawTexture(new Rect((i&1)==0?x:x-length,y,length,thick),Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(x,(i&2)==0?y:y-length,thick,length),Texture2D.whiteTexture);
            }
            GUI.color=old;
        }
    }
}

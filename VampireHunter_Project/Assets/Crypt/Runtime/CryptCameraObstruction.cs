using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace VampireHunter.Crypt
{
    // Only the Crypt driver installs this policy. Body colliders remain solid to actors.
    [DefaultExecutionOrder(350)]
    public sealed class CryptCameraObstruction:MonoBehaviour
    {
        public CryptCombatDriver Driver;
        readonly HashSet<Collider> soft=new HashSet<Collider>();
        readonly Dictionary<Renderer,Fade> fades=new Dictionary<Renderer,Fade>();
        readonly RaycastHit[] hits=new RaycastHit[96];
        bool ready,positioned;float offset,pitchLift;Vector3 position,velocity;
        static CryptCameraObstruction active;
        static readonly float[] Angles={0,25,-25,50,-50,75,-75,100,-100};
        static readonly float[] Lifts={0,16,32};
        public const float MinimumOpacity=.45f;
        void OnEnable(){if(ready)active=this;}
        public static bool Handles(Renderer r)=>active && !DemoPresentation.Active && active.fades.ContainsKey(r);
        public static float Opacity(Renderer r)=>active && active.fades.TryGetValue(r,out var fade)?fade.Opacity:1;
        public static bool CameraSeesThrough(Collider collider)=>active && active.soft.Contains(collider);
        public static bool IsFaded(Renderer renderer)=>active && active.fades.TryGetValue(renderer,out var fade) && fade.Invisible;
        public void ResetPose(){positioned=false;offset=pitchLift=0;velocity=Vector3.zero;}
        void Initialize()
        {
            if(ready)return;ready=true;active=this;
            foreach(var c in FindObjectsOfType<Collider>())
                if(c.name=="Gothic stone pier" || c.name=="Pier base")soft.Add(c);
            var art=FindObjectOfType<CryptFreeAssetSet>();
            if(art)
            {
                foreach(var group in new[]{art.stoneColumns,art.gravestones,art.skulls,art.runestones,art.torches,art.timbers})
                    if(group!=null)foreach(var go in group)AddRenderers(go);
                AddRenderers(art.altar);
            }
            var furnishings=FindObjectOfType<CryptBrazierLecternSet>();
            if(furnishings)foreach(var brazier in furnishings.braziers)AddRenderers(brazier);
            var walls=FindObjectOfType<CryptWallTorchSet>();
            if(walls)
                foreach(var group in new[]{walls.torches,walls.wallSegments,walls.wallPanels})
                    if(group!=null)foreach(var go in group)AddRenderers(go);
            var props=FindObjectOfType<CryptUtilityPropSet>();
            var repair=FindObjectOfType<CryptTraversalRepairSet>();
            if(repair)foreach(var collider in repair.bodies)soft.Add(collider);
            if(props)
            {
                AddProp(props.runeStone);AddProp(props.preparationLectern);
                foreach(var checkpoint in props.checkpoints)AddProp(checkpoint);
                AddRenderers(props.exitDoor);
            }
            var stones=FindObjectOfType<CryptHudStonePolishSet>();
            if(stones){AddRenderers(stones.collapsedPier);foreach(var go in stones.coffins)AddRenderers(go);foreach(var go in stones.rubble)AddRenderers(go);}
            AddRenderers(GameObject.Find("Return to library"));
            AddRenderers(GameObject.Find("Survivor — original villager"));
            // Previously these lists also hid coffins and ground rubble as if they were
            // removable roof pieces. Give them the same nonzero-opacity gameplay policy.
            var cutaway=GetComponent<CryptCameraCutaway>();
            if(cutaway){if(cutaway.vaultRibs!=null)foreach(var r in cutaway.vaultRibs)AddRenderer(r);if(cutaway.survivorOccluders!=null)foreach(var r in cutaway.survivorOccluders)AddRenderer(r);}
        }
        void AddProp(GameObject go){AddRenderers(go);foreach(var c in go.GetComponentsInChildren<Collider>())soft.Add(c);}
        void AddRenderers(GameObject go){if(go)foreach(var r in go.GetComponentsInChildren<Renderer>())AddRenderer(r);}
        void AddRenderer(Renderer r){if(r && !fades.ContainsKey(r))fades.Add(r,new Fade(r));}
        float Limit(Vector3 focus,Vector3 direction,float distance)
        {
            int count=Physics.SphereCastNonAlloc(focus,.25f,direction,hits,distance,1<<8,QueryTriggerInteraction.Ignore);
            float limit=distance;if(count==hits.Length)return .35f;
            // Soft interaction visibility is not permission to place the camera inside
            // a pillar or solid prop. Try side/lift poses around all physical geometry.
            for(int i=0;i<count;i++)limit=Mathf.Min(limit,Mathf.Max(.2f,hits[i].distance-.1f));
            return limit;
        }
        public Vector3 Resolve(Vector3 focus,Quaternion rotation,float distance,float dt)
        {
            Initialize();float yaw=rotation.eulerAngles.y,pitch=Mathf.DeltaAngle(0,rotation.eulerAngles.x);
            float clear=Limit(focus,rotation*Vector3.back,distance);
            float chosenAngle=0,chosenLift=0,best=-float.MaxValue;
            if(clear<distance*.88f)
            {
                foreach(float angle in Angles)foreach(float lift in Lifts)
                {
                    var direction=Quaternion.Euler(Mathf.Min(64,pitch+lift),yaw+angle,0)*Vector3.back;
                    float reach=Limit(focus,direction,distance);
                    float score=Mathf.Min(reach,3.4f)*2-Mathf.Abs(angle)*.012f-lift*.012f-Mathf.Abs(angle-offset)*.006f;
                    if(score>best){best=score;chosenAngle=angle;chosenLift=lift;}
                }
            }
            float blend=1-Mathf.Exp(-dt/ .20f);
            offset=positioned?Mathf.Lerp(offset,chosenAngle,blend):chosenAngle;
            pitchLift=positioned?Mathf.Lerp(pitchLift,chosenLift,blend):chosenLift;
            var backward=Quaternion.Euler(Mathf.Min(64,pitch+pitchLift),yaw+offset,0)*Vector3.back;
            var goal=focus+backward*Limit(focus,backward,distance);
            position=positioned?Vector3.SmoothDamp(position,goal,ref velocity,.16f,16,dt):goal;
            // A smoothed transition must still remain on this side of a solid wall.
            var delta=position-focus;float length=delta.magnitude;
            if(length>.01f)position=focus+delta/length*Limit(focus,delta/length,length);
            positioned=true;return position;
        }
        void LateUpdate()
        {
            if(!Driver)return;Initialize();
            var aim=Driver.transform.position+Vector3.up*1.05f;var delta=aim-transform.position;
            foreach(var pair in fades)
            {
                var r=pair.Key;if(!r)continue;
                var b=r.bounds;b.Expand(.06f);
                bool blocked=!DemoPresentation.Active && (b.Contains(transform.position) || b.IntersectRay(new Ray(transform.position,delta.normalized),out var along) && along<delta.magnitude-.15f);
                if(DemoPresentation.Active)pair.Value.Restore();else pair.Value.Tick(blocked?MinimumOpacity:1,Time.unscaledDeltaTime);
            }
        }
        void OnDisable(){foreach(var f in fades.Values)f.Restore();if(active==this)active=null;}
        void OnDestroy(){foreach(var f in fades.Values)f.Dispose();}
        sealed class Fade
        {
            readonly Renderer renderer;readonly Material[] originals,copies;readonly Color[] colors;float alpha=1;bool installed;
            public bool Invisible=>alpha<.02f;
            public float Opacity=>alpha;
            public Fade(Renderer r){renderer=r;originals=r.sharedMaterials;copies=new Material[originals.Length];colors=new Color[originals.Length];}
            public void Tick(float goal,float dt)
            {
                alpha=Mathf.MoveTowards(alpha,goal,dt*5);
                if(alpha>.999f){Restore();return;}
                if(!installed)
                {
                    for(int i=0;i<originals.Length;i++)if(originals[i] && !copies[i])
                    {
                        var m=copies[i]=new Material(originals[i]);colors[i]=m.HasProperty("_BaseColor")?m.GetColor("_BaseColor"):Color.white;
                        m.SetShaderPassEnabled("DepthOnly",false);m.SetShaderPassEnabled("DepthNormals",false);m.SetShaderPassEnabled("ShadowCaster",false);
                        if(!m.HasProperty("_CameraFade") && !(renderer is ParticleSystemRenderer))
                        {
                            m.SetFloat("_Surface",1);m.SetInt("_SrcBlend",(int)BlendMode.SrcAlpha);m.SetInt("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);m.SetInt("_ZWrite",0);
                            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");m.DisableKeyword("_ALPHAPREMULTIPLY_ON");m.SetOverrideTag("RenderType","Transparent");m.renderQueue=3000;m.SetShaderPassEnabled("ShadowCaster",false);
                        }
                    }
                    renderer.sharedMaterials=copies;installed=true;
                }
                for(int i=0;i<copies.Length;i++)
                    if(copies[i] && copies[i].HasProperty("_CameraFade"))copies[i].SetFloat("_CameraFade",alpha);
                    else if(copies[i] && copies[i].HasProperty("_BaseColor")){var color=colors[i];color.a*=alpha;copies[i].SetColor("_BaseColor",color);}
            }
            public void Restore(){if(renderer && installed)renderer.sharedMaterials=originals;installed=false;alpha=1;}
            public void Dispose(){Restore();foreach(var m in copies)if(m)Object.Destroy(m);}
        }
    }
}

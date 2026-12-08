using UnityEngine;
using UnityEngine.Rendering;

namespace VampireHunter.Crypt
{
    [DefaultExecutionOrder(200)]
    public sealed class CryptTargetIndicator:MonoBehaviour
    {
        public CryptChapter chapter;
        public DemoEnemy CurrentTarget {get;private set;}
        public bool Visible => marker && marker.activeSelf;
        public string Mode => !CurrentTarget?null:chapter.Action=="Basic Attack"?"ATTACKING":agent && agent.hasPath?"APPROACHING":"SELECTED";
        DemoMovement movement;
        DemoHealth health;
        UnityEngine.AI.NavMeshAgent agent;
        GameObject marker;
        Material material;
        LineRenderer[] corners;
        void Start()
        {
            movement=GetComponent<DemoMovement>();health=GetComponent<DemoHealth>();agent=GetComponent<UnityEngine.AI.NavMeshAgent>();
            material=new Material(chapter.pulseMaterial);material.color=new Color(.82f,.67f,.34f,.85f);
            marker=new GameObject("Selected enemy gold brackets");marker.transform.SetParent(transform,false);
            corners=new LineRenderer[4];
            for(int i=0;i<4;i++)
            {
                var line=new GameObject("Target corner").AddComponent<LineRenderer>();line.transform.SetParent(marker.transform,false);line.useWorldSpace=false;line.positionCount=3;line.sharedMaterial=material;line.widthMultiplier=.035f;line.numCornerVertices=2;line.numCapVertices=2;line.shadowCastingMode=ShadowCastingMode.Off;line.receiveShadows=false;corners[i]=line;
            }
            marker.SetActive(false);
        }
        void LateUpdate()
        {
            if(!marker)return;
            var target=movement.Target;
            if(DemoGameplayGate.WorldBlocked || !target || !target.IsAlive || !target.gameObject.activeInHierarchy || health.IsDead || chapter.PreparationOpen || chapter.ModalOpen || EvidenceInspection.IsOpen)
            {CurrentTarget=null;marker.SetActive(false);return;}
            CurrentTarget=target;marker.SetActive(true);marker.transform.position=target.transform.position+Vector3.up*.09f;marker.transform.rotation=Quaternion.identity;
            var collider=target.GetComponent<Collider>();float radius=collider?Mathf.Clamp(Mathf.Max(collider.bounds.extents.x,collider.bounds.extents.z)+.2f,.65f,1.1f):.75f;
            for(int i=0;i<4;i++)
            {
                float x=i%2==0?-1:1,z=i<2?-1:1;var corner=new Vector3(x*radius,0,z*radius);
                corners[i].SetPosition(0,corner-Vector3.right*x*.23f);corners[i].SetPosition(1,corner);corners[i].SetPosition(2,corner-Vector3.forward*z*.23f);
            }
        }
        void OnDisable(){if(marker)marker.SetActive(false);CurrentTarget=null;}
        void OnDestroy(){if(marker)Destroy(marker);if(material)Destroy(material);}
    }
}

using UnityEngine;
using UnityEngine.Rendering;

namespace VampireHunter.Crypt
{
    // Visual guidance only: never moves the player, opens the gate or changes story flags.
    [DefaultExecutionOrder(340)]
    public sealed class CryptGuidance:MonoBehaviour
    {
        public CryptChapter chapter;
        public Vector3[] route;
        public Material pulseMaterial;
        public Transform destination;
        LineRenderer pulse;
        Light beacon;
        Material material;
        float clock,length;
        bool active;
        public bool Visible=>pulse && pulse.enabled;
        public float Travel=>Mathf.Clamp01((clock%7)/3.4f);
        void Start()
        {
            if(route==null || route.Length<2)return;
            for(int i=1;i<route.Length;i++)length+=Vector3.Distance(route[i-1],route[i]);
            var go=new GameObject("Blood pulse returning to the old seal");go.transform.SetParent(transform,false);
            pulse=go.AddComponent<LineRenderer>();pulse.useWorldSpace=true;pulse.positionCount=20;pulse.widthMultiplier=.085f;
            pulse.numCornerVertices=3;pulse.shadowCastingMode=ShadowCastingMode.Off;pulse.receiveShadows=false;
            material=new Material(pulseMaterial);material.SetColor("_BaseColor",new Color(1.4f,.09f,.075f,.9f));pulse.sharedMaterial=material;
            var lightObject=new GameObject("Old seal answering glow");lightObject.transform.SetParent(transform,false);beacon=lightObject.AddComponent<Light>();
            beacon.type=LightType.Point;beacon.color=new Color(.9f,.07f,.055f);beacon.range=3;beacon.shadows=LightShadows.None;
            pulse.enabled=false;beacon.enabled=false;
        }
        void Update()
        {
            if(!pulse || !chapter)return;
            bool show=chapter.progress.infected && !chapter.progress.echoAttuned && !chapter.progress.InCombat;
            if(!show){pulse.enabled=false;beacon.enabled=false;active=false;return;}
            var sequence=Camera.main?Camera.main.GetComponent<CryptCinematics>():null;
            if(!active){clock=0;active=true;}
            if(sequence && sequence.Current==CryptSequence.Infection)clock=Mathf.Max(0,sequence.Seconds-7);
            else if(!DemoGameplayGate.WorldBlocked && !chapter.PreparationOpen && !chapter.ModalOpen)clock+=Time.deltaTime;
            float phase=clock%7,head=Travel*length;
            pulse.enabled=phase<3.4f;
            for(int i=0;i<pulse.positionCount;i++)pulse.SetPosition(i,PointAt(Mathf.Clamp(head-1.6f+i*1.6f/(pulse.positionCount-1),0,length))+Vector3.up*.022f);
            beacon.enabled=true;beacon.transform.position=(destination?destination.position:route[route.Length-1])+Vector3.up*.55f;
            beacon.intensity=.8f+1.8f*Mathf.Exp(-Mathf.Pow((phase-3.4f)*2,2));
        }
        Vector3 PointAt(float distance)
        {
            for(int i=1;i<route.Length;i++){float segment=Vector3.Distance(route[i-1],route[i]);if(distance<=segment)return Vector3.Lerp(route[i-1],route[i],segment>.001f?distance/segment:0);distance-=segment;}
            return route[route.Length-1];
        }
        void OnDisable(){if(pulse)pulse.enabled=false;if(beacon)beacon.enabled=false;}
        void OnDestroy(){if(material)Destroy(material);}
    }
}

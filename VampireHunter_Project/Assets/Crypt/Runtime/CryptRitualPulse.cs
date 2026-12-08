using UnityEngine;
using UnityEngine.AI;

namespace VampireHunter.Crypt
{
    public sealed class CryptRitualPulse : MonoBehaviour
    {
        public CryptChapter chapter;
        public float warningSeconds=1.7f, interval=7.5f, radius=2.4f;
        public int damage=12;
        public bool Warning { get; private set; }
        public Vector3 Target { get; private set; }
        public int CompletedPulses { get; private set; }
        public int InterruptedPulses { get; private set; }
        public bool SourceSuppressed { get; private set; }
        float nextAt,releaseAt;
        GameObject visual;
        Renderer[] sourceRenderers;
        Light[] sourceLights;
        float[] lightIntensities;
        MaterialPropertyBlock dimBlock;
        void Awake()
        {
            sourceRenderers=GetComponentsInChildren<Renderer>();sourceLights=GetComponentsInChildren<Light>();
            lightIntensities=new float[sourceLights.Length];for(int i=0;i<sourceLights.Length;i++)lightIntensities[i]=sourceLights[i].intensity;
            dimBlock=new MaterialPropertyBlock();dimBlock.SetColor("_BaseColor",new Color(.055f,.003f,.005f,.3f));
        }
        void SetSuppressed(bool value)
        {
            SourceSuppressed=value;
            if(sourceRenderers!=null)foreach(var renderer in sourceRenderers)if(renderer)renderer.SetPropertyBlock(value?dimBlock:null);
            if(sourceLights!=null)for(int i=0;i<sourceLights.Length;i++)if(sourceLights[i])sourceLights[i].intensity=value?0:lightIntensities[i];
        }
        public void ResetEncounter()
        {
            CancelVisual();SetSuppressed(false);Warning=false;CompletedPulses=InterruptedPulses=0;nextAt=Time.time+5;
        }
        void Update()
        {
            if(DemoGameplayGate.WorldBlocked || chapter && (chapter.SessionBlocked || chapter.InspectingMotion))return;
            if(!chapter || !chapter.progress.InCombat || chapter.GetComponent<DemoHealth>().IsDead)
            {CancelVisual();Warning=false;return;}
            if(chapter.ModalOpen || EvidenceInspection.IsOpen || chapter.PreparationOpen)return;
            if(Warning)
            {
                if(Time.time>=releaseAt)
                {
                    Warning=false;CompletedPulses++;CancelVisual();
                    CryptEffects.Burst(Target,new Color(.85f,.04f,.12f),radius);
                    chapter.GetComponent<CryptSoundscape>()?.Cue("pulse");
                    Vector3 delta=chapter.transform.position-Target;delta.y=0;
                    if(delta.magnitude<=radius)chapter.GetComponent<DemoHealth>().TakeDamage(damage,true);
                    nextAt=Time.time+interval;
                }
            }
            else if(Time.time>=nextAt)BeginWarning(chapter.transform.position);
        }
        public bool BeginWarning(Vector3 target)
        {
            if(!chapter || !chapter.progress.InCombat || Warning)return false;
            // Mark the player's navigable position throughout the room, including edges and the exit passage.
            if(!NavMesh.SamplePosition(target,out var ground,1.5f,NavMesh.AllAreas))return false;
            Target=ground.position+Vector3.up*.12f;SetSuppressed(false);
            Warning=true;releaseAt=Time.time+warningSeconds;
            visual=CryptEffects.Telegraph(Target,radius,warningSeconds);
            chapter.GetComponent<CryptSoundscape>()?.Cue("warning");return true;
        }
        public bool TryInterrupt(Vector3 burstPoint)
        {
            if(!Warning || Vector3.Distance(burstPoint,transform.position)>3.2f)return false;
            Warning=false;InterruptedPulses++;CancelVisual();nextAt=Time.time+interval;SetSuppressed(true);
            CryptEffects.Shatter(transform.position+Vector3.up*.8f);
            chapter.GetComponent<CryptSoundscape>()?.Cue("interrupt");return true;
        }
        void CancelVisual(){if(visual)Destroy(visual);visual=null;}
        void OnDisable(){CancelVisual();Warning=false;SetSuppressed(false);}
    }
}

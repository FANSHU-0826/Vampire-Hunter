using UnityEngine;

namespace VampireHunter.Crypt
{
    [DefaultExecutionOrder(250)]
    public sealed class CryptPerception : MonoBehaviour
    {
        public CryptChapter chapter;
        public GameObject bloodSight,echoInteractable;
        public Light sealLight;
        public bool BloodSightVisible => bloodSight && bloodSight.activeSelf;
        Light[] carriedLights;
        float[] intensities;
        bool wasAwake;
        bool painPlayed,recoveryPlayed;
        void Start()
        {
            carriedLights=GetComponentsInChildren<Light>(true);intensities=new float[carriedLights.Length];
            for(int i=0;i<intensities.Length;i++)intensities[i]=carriedLights[i].intensity;
            Apply();
        }
        public void Apply()
        {
            bool awake=chapter && chapter.progress.infected;
            if(bloodSight)bloodSight.SetActive(awake);
            if(echoInteractable)echoInteractable.SetActive(awake && !chapter.progress.echoAttuned);
            if(sealLight){sealLight.color=awake?new Color(.75f,.025f,.055f):new Color(.28f,.35f,.5f);sealLight.intensity=awake?2.5f:1.1f;}
            wasAwake=awake;
        }
        void Update()
        {
            if(chapter.progress.infected!=wasAwake)Apply();
            float t=chapter.Action=="Infection"?chapter.ActionProgress:0;
            var cinematic=Camera.main?Camera.main.GetComponent<CryptCinematics>():null;
            bool directed=cinematic && cinematic.Current==CryptSequence.Infection;
            if(t<=0){painPlayed=recoveryPlayed=false;}
            if(t>(directed?3f/13:.18f) && !painPlayed){painPlayed=true;if(!directed)GetComponent<HunterGameplayAnimator>()?.SetState("Hit");}
            if(t>(directed?7f/13:.45f) && !recoveryPlayed){recoveryPlayed=true;if(!directed)GetComponent<HunterGameplayAnimator>()?.SetState("Interaction");}
            float dim=t>0 ? Mathf.Lerp(1,.12f,Mathf.Sin(Mathf.Min(t,.7f)/.7f*Mathf.PI)) : 1;
            if(carriedLights!=null)for(int i=0;i<carriedLights.Length;i++)if(carriedLights[i])carriedLights[i].intensity=intensities[i]*dim;
            if(t>.2f && t<.6f && Camera.main)Camera.main.GetComponent<CryptCameraFeedback>()?.Kick(.025f,.08f);
        }
        void OnDisable(){if(carriedLights!=null)for(int i=0;i<carriedLights.Length;i++)if(carriedLights[i])carriedLights[i].intensity=intensities[i];}
    }
}

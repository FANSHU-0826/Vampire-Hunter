using System.Collections.Generic;
using UnityEngine;

namespace VampireHunter.Crypt
{
    public sealed partial class CryptSoundscape : MonoBehaviour
    {
        AudioSource ambient,heart,events;
        bool cinematicPaused;
        readonly Dictionary<string,AudioClip> clips=new Dictionary<string,AudioClip>();
        void Start()
        {
            Bank=Resources.Load<CryptAudioBank>("CryptAudioBank");
            ambient=gameObject.AddComponent<AudioSource>();ambient.loop=true;ambient.volume=Bank?.18f:.12f;ambient.clip=Bank && Bank.ambience?Bank.ambience:Make("crypt",4);ambient.Play();
            heart=gameObject.AddComponent<AudioSource>();heart.loop=true;heart.volume=0;heart.clip=Make("heart",2);heart.Play();
            events=gameObject.AddComponent<AudioSource>();events.volume=.3f;
            foreach(var cue in new[]{"burst","crack","warning","pulse","infection","attune","interrupt"})clips[cue]=Make(cue,cue=="infection"?2:1);
            clips["memory"] = Make("memory", 3);
            clips["gate"] = Make("gate", 1);
            clips["backflow"] = Make("backflow", 1);
            PrepareImportedAudio();
        }
        void Update()
        {
            RefreshPause();if(allPaused)return;
            var chapter=GetComponent<CryptChapter>();
            if(heart)heart.volume=Mathf.Lerp(heart.volume,chapter.progress.infected?.16f:chapter.Action=="Infection"?.25f:0,Time.unscaledDeltaTime*2);
            if(ambient)ambient.volume=chapter.Action=="Infection"?.025f:Bank?.18f:.12f;
            TickImportedAudio();
        }
        public void SetCinematicPaused(bool paused)
        {
            if(cinematicPaused==paused)return;
            cinematicPaused=paused;
            RefreshPause();
        }
        public void Cue(string cue)
        {
            if(Blocked || !events)return;
            if(ImportedCue(cue)){if((cue=="burst" || cue=="crack") && clips.TryGetValue(cue,out var body))events.PlayOneShot(body,.3f);return;}
            if(clips.TryGetValue(cue,out var clip)){events.PlayOneShot(clip);Recorded(cue,clip);}
        }
        static AudioClip Make(string kind,int seconds)
        {
            const int rate=22050;var data=new float[rate*seconds];var random=new System.Random(kind.Length*41);float low=0;
            for(int i=0;i<data.Length;i++)
            {
                float t=i/(float)rate,noise=(float)random.NextDouble()*2-1;low=Mathf.Lerp(low,noise,.025f);
                float sample;
                if(kind=="crypt")sample=low*.25f+Mathf.Sin(t*Mathf.PI*2*44)*.035f;
                else if(kind=="heart")
                {float beat=t%1;float envelope=Mathf.Exp(-beat*28)+.65f*Mathf.Exp(-Mathf.Abs(beat-.22f)*38);sample=Mathf.Sin(t*2*Mathf.PI*58)*envelope*.5f;}
                else if (kind=="memory")
                {
                    float link = Mathf.Exp(-(t % .48f) * 21);
                    float rattle = Mathf.Sin(t * 1840) + .4f * Mathf.Sin(t * 2183);
                    sample = (rattle * link * .13f + low * .38f) * Mathf.Sin(Mathf.PI * t / seconds);
                }
                else if (kind=="gate")
                {
                    float lift = Mathf.Sin(Mathf.PI * t) * (.45f + .55f * Mathf.Pow(Mathf.Sin(t * 29), 2));
                    sample = (low * 1.5f + Mathf.Sin(t * 2 * Mathf.PI * 74) * .25f) * lift;
                }
                else if (kind=="backflow")
                {
                    float fall = 420 * t - 165 * t * t;
                    sample = (Mathf.Sin(2 * Mathf.PI * fall) * .34f + low) * Mathf.Sin(Mathf.PI * t) * (1 - t * .65f);
                }
                else
                {float envelope=Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/seconds))*Mathf.Exp(-t*(kind=="crack"?7:2));float frequency=kind=="warning"?180+t*220:kind=="attune"?280:kind=="interrupt"?Mathf.Lerp(420,85,t):65;sample=(Mathf.Sin(t*Mathf.PI*2*frequency)*.25f+low*(kind=="crack"?1.6f:.65f))*envelope;}
                data[i]=Mathf.Clamp(sample,-.6f,.6f);
            }
            var clip=AudioClip.Create("Original synthesized "+kind,data.Length,1,rate,false);clip.SetData(data,0);return clip;
        }
        void OnDestroy()
        {
            DisposeImportedAudio();
            if(ambient && ambient.clip && (!Bank || ambient.clip!=Bank.ambience))Destroy(ambient.clip);if(heart && heart.clip)Destroy(heart.clip);
            foreach(var clip in clips.Values)if(clip)Destroy(clip);
        }
    }
}

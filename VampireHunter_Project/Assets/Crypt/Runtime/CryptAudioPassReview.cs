#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using VampireCombatTest;
namespace VampireHunter.Crypt
{
    // Explicit review only. Captures game mix on the listener, not microphone input.
    public sealed class CryptAudioMixCapture:MonoBehaviour
    {
        readonly object sync=new object();float[] samples;int written,channels=2;bool recording;
        public int LastSamples {get;private set;}
        public float LastPeak {get;private set;}
        public void Begin(){lock(sync){samples=new float[AudioSettings.outputSampleRate*2*40];written=0;recording=true;}}
        void OnAudioFilterRead(float[] data,int channelCount)
        {lock(sync){if(!recording || samples==null)return;channels=channelCount;int count=Math.Min(data.Length,samples.Length-written);Array.Copy(data,0,samples,written,count);written+=count;}}
        public string End(string path)
        {
            float[] data;int ch;lock(sync){recording=false;data=new float[written];Array.Copy(samples,data,written);ch=channels;}
            LastSamples=data.Length;
            int rate=AudioSettings.outputSampleRate;float peak=data.Length==0?0:data.Max(x=>Mathf.Abs(x));double rms=data.Length==0?0:Math.Sqrt(data.Average(x=>(double)x*x));LastPeak=peak;
            using(var w=new BinaryWriter(File.Create(path)))
            {
                w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));w.Write(36+data.Length*2);w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));w.Write(16);w.Write((short)1);w.Write((short)ch);w.Write(rate);w.Write(rate*ch*2);w.Write((short)(ch*2));w.Write((short)16);w.Write(System.Text.Encoding.ASCII.GetBytes("data"));w.Write(data.Length*2);
                foreach(float value in data)w.Write((short)Mathf.RoundToInt(Mathf.Clamp(value,-1,1)*32767));
            }
            return "samples="+data.Length+", seconds="+(data.Length/(float)(rate*ch)).ToString("F3")+", peak="+peak.ToString("F5")+", rms="+rms.ToString("F5");
        }
    }
    public sealed class CryptAudioPassReview:MonoBehaviour
    {
        public string Output;
        CryptChapter c;CryptCombatDriver d;CombatFighter f;CryptSoundscape sound;CryptInputFrame input;CryptAudioMixCapture capture;
        readonly List<string> results=new List<string>(),errors=new List<string>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Launch()
        {
            var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"--crypt-review-audio");if(i<0 || i+1>=args.Length)return;
            string output=Path.GetFullPath(args[i+1]);var chapter=FindObjectOfType<CryptChapter>();chapter.autoLoad=false;chapter.saveDirectoryOverride=Path.Combine(output,"isolated-saves");chapter.GetComponent<CryptCombatDriver>().Automated=true;Camera.main.GetComponent<CryptCinematics>().enabled=false;
            new GameObject("Chapter audio review").AddComponent<CryptAudioPassReview>().Output=output;
        }
        void OnEnable(){Application.logMessageReceived+=Logged;}
        void OnDisable(){Application.logMessageReceived-=Logged;}
        void Logged(string text,string stack,LogType type){if(type==LogType.Error || type==LogType.Exception || type==LogType.Assert)errors.Add(text+"\n"+stack);}
        void Check(bool pass,string text){results.Add((pass?"PASS ":"FAIL ")+text);Debug.Log(results.Last());if(!pass)throw new Exception(text);}
        IEnumerator Start()
        {
            Directory.CreateDirectory(Output);Application.runInBackground=true;Application.targetFrameRate=60;yield return null;yield return null;
            c=FindObjectOfType<CryptChapter>();d=c.GetComponent<CryptCombatDriver>();f=d.Fighter;sound=c.GetComponent<CryptSoundscape>();c.InputOverride=()=>input;var listenerHost=new GameObject("Review listener at unchanged camera pose");listenerHost.transform.SetParent(Camera.main.transform,false);
            Camera.main.GetComponent<AudioListener>().enabled=false;listenerHost.AddComponent<AudioListener>();capture=listenerHost.AddComponent<CryptAudioMixCapture>();
            int code=0;var stack=new Stack<IEnumerator>();stack.Push(Cases());
            while(stack.Count>0){object next;try{var run=stack.Peek();if(!run.MoveNext()){stack.Pop();continue;}next=run.Current;if(next is IEnumerator nested){stack.Push(nested);continue;}}catch(Exception e){results.Add("FAIL "+e);code=1;break;}yield return next;}
            if(errors.Count>0)code=1;
            File.WriteAllText(Output+"/verification.txt","Unity="+Application.unityVersion+"\nPlatform="+Application.platform+"\nGPU="+SystemInfo.graphicsDeviceName+"\nActual chapter input/physics/AI/audio sources and listener mix capture, isolated saves. Scripted fixtures; not complete OS input or human listening acceptance.\n"+string.Join("\n",results)+"\nRuntimeErrors="+errors.Count+"\n"+string.Join("\n",errors)+"\nExit="+code);
            #if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(code);
            #else
            Application.Quit(code);
            #endif
        }
        void Reset(int preset=1,bool sword=true)
        {
            input=default;c.SetWindowFocus(true);c.ResumeAfterFocus();c.CloseModal();if(c.PreparationOpen)c.TogglePreparation();c.SetPreset(preset);c.elite.enabled=false;c.ritual.enabled=false;
            f.weapon.equipped=sword;f.ResetForChapter(100);d.Capture(false);d.Arena.yaw=0;d.Arena.pitch=26;d.Arena.distance=4.5f;d.Arena.ClearChapterLock();
        }
        AudioSource Source(string field)=>(AudioSource)typeof(CryptSoundscape).GetField(field,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(sound);
        IEnumerator Press(CryptInputFrame frame){input=frame;yield return null;input=default;yield return null;}
        IEnumerator Cases()
        {
            Check(sound.Bank && sound.Bank.repositorySteps.Length==4 && sound.Bank.repositoryLanding,"bank loads original four repository footsteps and landing");
            Check(sound.Bank.repositorySteps.Select(x=>x.name).SequenceEqual(new[]{"Footstep01","Footstep02","Footstep03","Footstep04"}) && sound.Bank.repositoryLanding.name=="Land","repository audio references kept instead of downloaded replacements");
            var clips=sound.Bank.repositorySteps.Concat(new[]{sound.Bank.repositoryLanding,sound.Bank.ambience,sound.Bank.fire}).Concat(sound.Bank.cues.SelectMany(x=>x.clips)).Distinct().ToArray();
            Check(clips.Length==27,"bank references exactly five existing and twenty-two selected CC0 clips");
            foreach(var clip in clips)
            {
                var data=new float[clip.samples*clip.channels];bool read=clip.GetData(data,0);float peak=data.Max(x=>Mathf.Abs(x));
                Check(read && clip.length>.025f && peak>.001f && peak<1.05f,"decoded non-silent bounded audio: "+clip.name+" / duration="+clip.length.ToString("F3")+", peak="+peak.ToString("F4"));
            }
            Reset(0,false);c.Warp(new Vector3(0,0,12));yield return new WaitForSeconds(.35f);
            Check(Source("ambient").isPlaying && Source("ambient").clip==sound.Bank.ambience,"exploration plays imported dungeon ambience");
            Check(sound.PlayingFireCount>0 && sound.PlayingFireCount<=3,"nearby flames play at most three spatial loops");
            capture.Begin();int before=sound.FootstepsPlayed;var variants=new HashSet<AudioClip>();AudioClip previous=null;bool repeated=false;input=new CryptInputFrame{Move=Vector2.up};float until=Time.time+2;
            while(Time.time<until){int count=sound.FootstepsPlayed;yield return null;if(sound.FootstepsPlayed!=count){var clip=sound.LastClip("step");repeated|=clip==previous;variants.Add(clip);previous=clip;}}
            input=default;Check(sound.FootstepsPlayed-before>=3 && variants.Count>=2 && !repeated,"actual walking triggers varied repository footsteps without immediate repeats");
            before=sound.FootstepsPlayed;yield return new WaitForSeconds(.5f);Check(sound.FootstepsPlayed==before,"standing still does not generate footsteps");
            c.Warp(new Vector3(0,0,9));yield return new WaitForSeconds(.2f);Check(sound.FootstepsPlayed==before,"teleport does not create a false footstep");
            int landed=sound.LandingsPlayed;yield return Press(new CryptInputFrame{Dodge=true});yield return new WaitForSeconds(1);
            Check(sound.LandingsPlayed==landed+1 && sound.LastClip("landing")==sound.Bank.repositoryLanding,"real roll lands once using repository Land.wav");
            results.Add("CAPTURE 04 "+capture.End(Output+"/04-walk-and-flames.wav"));Check(capture.LastSamples>10000 && capture.LastPeak>.001f && capture.LastPeak<.98f,"recorded real 04 listener mix is audible and has clipping headroom");
            var ambient=Source("ambient");Check(ambient.timeSamples>0,"audio DSP clock advances during gameplay");
            c.TogglePreparation();yield return null;int sample=ambient.timeSamples;int casts=sound.Played("burst");yield return new WaitForSecondsRealtime(.2f);sound.Cue("burst");
            Check(sound.AudioPaused && !ambient.isPlaying && ambient.timeSamples==sample && sound.Played("burst")==casts,"preparation pauses audio samples and blocks late gameplay cues");c.TogglePreparation();yield return new WaitForSecondsRealtime(.12f);
            Check(!sound.AudioPaused && ambient.isPlaying && ambient.timeSamples!=sample,"closing preparation resumes retained ambience");
            c.SetWindowFocus(false);yield return null;sample=ambient.timeSamples;yield return new WaitForSecondsRealtime(.2f);
            Check(sound.AudioPaused && !ambient.isPlaying && ambient.timeSamples==sample,"window focus pause freezes audio");c.SetWindowFocus(true);c.ResumeAfterFocus();yield return null;
            Check(!sound.AudioPaused && ambient.isPlaying,"explicit focus resume restores audio");
            Reset(0,true);c.Warp(new Vector3(0,0,14));yield return new WaitForSeconds(.2f);int swings=sound.SwingsPlayed;
            yield return Press(new CryptInputFrame{Click=true,Pointer=new Vector2(Screen.width*.5f,Screen.height*.5f)});Check(sound.SwingsPlayed==swings,"capture-only first mouse click produces no sword sound");
            yield return Press(new CryptInputFrame{Click=true});yield return new WaitForSeconds(1.3f);Check(sound.SwingsPlayed==swings+1,"real light attack emits one swing at strike window");
            f.ResetForChapter(100);yield return null;swings=sound.SwingsPlayed;yield return Press(new CryptInputFrame{Combo=true});yield return new WaitForSeconds(3.6f);
            Check(sound.SwingsPlayed==swings+3,"three-hit special emits three synchronized swings");
            f.ResetForChapter(100);yield return null;swings=sound.SwingsPlayed;f.Request(CombatCommand.Light);f.CancelForChapter();yield return new WaitForSeconds(.8f);
            Check(sound.SwingsPlayed==swings,"cancelled before release emits no delayed sword sound");

            Reset();yield return new WaitForSeconds(.2f);Check(c.BeginBattle(),"combat audio fixture explicitly starts guardian encounter");c.Warp(new Vector3(0,0,43.2f));yield return new WaitForSeconds(.2f);capture.Begin();
            int shield=sound.Played("shieldHit");c.elite.ReceiveBasicHit(10);Check(sound.Played("shieldHit")==shield+1,"shielded hit routes metal shield impact");
            casts=sound.Played("burst");int cracks=sound.Played("crack"),hurt=sound.Played("guardianHurt");Check(c.TryBurst(c.elite.transform.position),"real Blood Burst cast starts");yield return new WaitForSeconds(1.05f);
            Check(sound.Played("burst")==casts+1 && sound.Played("crack")==cracks+1 && sound.Played("guardianHurt")==hurt+1 && !c.elite.Shielded,"paid burst release triggers wet burst, shield crack and guardian hurt once");
            int impact=sound.Played("impact");d.Arena.Feedback(c.elite.transform.position+Vector3.up,false);Check(sound.Played("impact")==impact+1,"actual arena feedback callback uses chapter impact audio");
            c.ritual.BeginWarning(c.transform.position);Check(sound.Played("warning")>0,"ritual warning retains distinct priority cue");c.ritual.TryInterrupt(c.ritual.transform.position);Check(sound.Played("interrupt")>0,"ritual interrupt retains its distinct cue");
            int heavy=sound.Played("heavySwing");c.elite.enabled=true;yield return new WaitForSeconds(2.6f);
            Check(sound.Played("heavyWindup")>0 && sound.Played("heavySwing")>heavy,"real guardian AI emits windup and heavy-swing sounds");c.elite.enabled=false;
            int heal=sound.Played("heal");f.ResetForChapter(c.GetComponent<DemoHealth>().Health);Check(c.TryHeal(false),"potion action starts normally");yield return new WaitForSeconds(1.45f);
            Check(sound.Played("heal")==heal+1,"potion sound occurs at actual healing release");
            results.Add("CAPTURE 05 "+capture.End(Output+"/05-combat.wav"));Check(capture.LastSamples>10000 && capture.LastPeak>.001f && capture.LastPeak<.98f,"recorded real 05 listener mix is audible and has clipping headroom");
            int guard=sound.Played("guard");d.Arena.Feedback(c.transform.position+Vector3.up,true);Check(sound.Played("guard")==guard+1,"guard feedback routes distinct metal clash");
            sound.SetCinematicPaused(true);sample=ambient.timeSamples;yield return new WaitForSecondsRealtime(.2f);Check(sound.AudioPaused && ambient.timeSamples==sample && !ambient.isPlaying,"cinematic pause covers chapter ambience and pooled sources");sound.SetCinematicPaused(false);yield return new WaitForSecondsRealtime(.1f);
            Check(!sound.AudioPaused && ambient.isPlaying,"cinematic resume restores chapter sound");
            Reset(0);yield return null;var cinema=Camera.main.GetComponent<CryptCinematics>();cinema.enabled=true;Check(cinema.PlayEntrance(true),"existing entrance cinematic still opens");yield return new WaitForSecondsRealtime(.25f);
            var presenter=Camera.main.GetComponent<DemoPresentation>();presenter.SetPaused(true);yield return null;yield return null;
            Check(sound.AudioPaused && Camera.main.GetComponents<AudioSource>().All(x=>!x.isPlaying),"real cinematic pause stops director and chapter sources together");
            presenter.Skip();yield return null;yield return null;Check(!sound.AudioPaused && ambient.isPlaying && !DemoPresentation.Active,"skipping paused cinematic restores sound without destroying imported assets");cinema.enabled=false;
            Check(sound.Bank.ambience && sound.Bank.repositorySteps.All(x=>x),"shared imported/repository audio survives cinematic cleanup");
        }
    }
}
#endif

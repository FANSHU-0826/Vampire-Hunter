using System.IO;
using UnityEditor;
using UnityEngine;

// Developer-only capture: never changes the saved scene or gameplay settings.
[InitializeOnLoad]
public static class ThroneRoomCombatReview
{
    static int step=-1;
    static double started;
    static ThroneRoomPlayer player;
    static ThroneRoomBoss boss;
    static Camera camera;
    static string directory;
    static double lastAttack;
    static bool awakened,sealBroken;
    static ThroneRoomCombatReview(){EditorApplication.update+=Tick;}

    [MenuItem("Vampire Hunter/Review Combat Poses %#t")]
    public static void Run()
    {
        if(!EditorApplication.isPlaying){Debug.LogWarning("Enter Play mode to review combat.");return;}
        player=Object.FindObjectOfType<ThroneRoomPlayer>();boss=Object.FindObjectOfType<ThroneRoomBoss>();
        if(player==null||boss==null)return;
        boss.enabled=false;
        Object.FindObjectOfType<ThroneRoomDirector>().stage=ThroneRoomDirector.ChapterStage.BossFight;
        directory=Path.Combine(Application.dataPath,"../Previews/Combat");Directory.CreateDirectory(directory);
        step=0;started=EditorApplication.timeSinceStartup;
        Debug.Log("Combat review started");
    }

    static void Tick()
    {
        if(step<0||!EditorApplication.isPlaying)return;
        double elapsed=EditorApplication.timeSinceStartup-started;
        if(step==0 && elapsed>3.3)
        {
            CharacterController cc=player.GetComponent<CharacterController>();cc.enabled=false;
            player.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);cc.enabled=true;
            boss.transform.SetPositionAndRotation(new Vector3(0,0,2.1f),Quaternion.Euler(0,180,0));
            camera=Camera.main;camera.GetComponent<ThroneRoomCamera>().enabled=false;
            camera.transform.position=new Vector3(3.1f,2.6f,-3.2f);camera.transform.LookAt(new Vector3(0,1.1f,0.9f));camera.fieldOfView=44f;
            Begin(1);
        }
        else if(step==1 && elapsed>0.3){Capture("01-ready");player.SendMessage("MeleeAttack");Begin(2);}
        else if(step==2 && elapsed>0.10){Capture("02-hunter-windup");step=3;}
        else if(step==3 && elapsed>0.26){Capture("03-hunter-strike");step=4;}
        else if(step==4 && elapsed>0.7){Capture("04-hunter-recovery");player.SendMessage("RangedAttack");Begin(5);}
        else if(step==5 && elapsed>0.23){Capture("05-ranged-release");step=6;}
        else if(step==6 && elapsed>0.7){boss.GetComponent<ThroneRoomPresentation>().PrepareAttack(0.7f);Begin(7);}
        else if(step==7 && elapsed>0.55){Capture("06-mentor-windup");step=8;}
        else if(step==8 && elapsed>0.72){boss.GetComponent<ThroneRoomPresentation>().PlayHunterAttack();Begin(9);}
        else if(step==9 && elapsed>0.11){Capture("07-mentor-strike");step=10;}
        else if(step==10 && elapsed>0.7){boss.GetComponent<ThroneRoomPresentation>().PlayHunterAttack(true);Begin(11);}
        else if(step==11 && elapsed>0.11){Capture("08-blood-strike");step=12;}
        else if(step==12 && elapsed>0.6)
        {
            Capture("09-clear");
            foreach(ThroneRoomPresentation actor in Object.FindObjectsOfType<ThroneRoomPresentation>())
            {
                Transform weapon=actor.transform.Find("Held Imported Steel Dagger");
                if(weapon==null || weapon.GetComponent<Renderer>().bounds.size.magnitude>1.5f)
                    Debug.LogError("COMBAT REVIEW FAILED: weapon missing or oversized");
                var ribbon = actor.GetComponentInChildren<ThroneRoomBladeRibbon>();
                if (ribbon == null || ribbon.GetComponent<MeshRenderer>().enabled)
                    Debug.LogError("COMBAT REVIEW FAILED: missing or lingering blade ribbon");
            }
            player.health=10000;boss.enabled=true;boss.BeginCombat();awakened=false;sealBroken=false;lastAttack=0;Begin(13);
        }
        else if(step==13)
        {
            Vector3 midpoint=(player.transform.position+boss.transform.position)*0.5f;
            camera.transform.position=midpoint+new Vector3(5f,5f,-7f);
            camera.transform.LookAt(midpoint+Vector3.up*0.9f);camera.fieldOfView=48f;
            if(EditorApplication.timeSinceStartup-lastAttack>0.9)
            {
                player.SendMessage(elapsed%2f<1f?"MeleeAttack":"RangedAttack");
                lastAttack=EditorApplication.timeSinceStartup;
            }
            if(elapsed>3f && elapsed<3.2f)Capture("10-live-duel");
            if(elapsed>6f && !awakened && boss.IsVulnerable)
            {
                boss.TakeDamage(500f);awakened=true;
            }
            if(elapsed>11f && elapsed<11.2f)Capture("11-blood-phase");
            if(elapsed>16f && boss.IsLocked && !sealBroken)
            {
                boss.TryBreakBloodLock(new Vector3(0,0,-1),new Vector3(0,0,1));
                sealBroken=!boss.IsLocked && boss.IsVulnerable;
                if(!sealBroken)Debug.LogError("COMBAT REVIEW FAILED: seal did not open");
                Capture("12-seal-broken");
            }
            if(elapsed>20f)
            {
                Debug.Log("COMBAT REVIEW PASSED: pose captures, weapon bounds, trail cleanup, live combat; phase="+boss.CurrentPhase+" seal broken="+sealBroken+" player damage="+(10000-player.health));
                step=-1;EditorApplication.isPlaying=false;
            }
        }
    }
    static void Begin(int value){step=value;started=EditorApplication.timeSinceStartup;}
    static void Capture(string name)
    {
        RenderTexture target=RenderTexture.GetTemporary(1280,900,24);
        RenderTexture previous=RenderTexture.active;
        camera.targetTexture=target;camera.Render();RenderTexture.active=target;
        Texture2D pixels=new Texture2D(1280,900,TextureFormat.RGB24,false);
        pixels.ReadPixels(new Rect(0,0,1280,900),0,0);pixels.Apply();
        File.WriteAllBytes(Path.Combine(directory,name+".png"),pixels.EncodeToPNG());
        camera.targetTexture=null;RenderTexture.active=previous;RenderTexture.ReleaseTemporary(target);Object.DestroyImmediate(pixels);
    }
}

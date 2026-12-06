using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

// Deterministic Play-mode choreography plus real hit/cancel checks.
[InitializeOnLoad]
public static class ThroneRoomMotionReview
{
    const string Batch="MotionReview.Batch",Failed="MotionReview.Failed";
    static int step=-1,healthBefore,bossHealthBefore;
    static float started;
    static double deadline;
    static ThroneRoomPlayer player;
    static ThroneRoomBoss boss;
    static ThroneRoomPresentation hunterPose,mentorPose;
    static Camera camera;
    static string directory;
    static bool entered;
    static float nextFrame;
    static int frame;
    static readonly System.Collections.Generic.List<float> frameTimes=new System.Collections.Generic.List<float>();

    static ThroneRoomMotionReview()
    {
        EditorApplication.playModeStateChanged+=OnPlayMode;
        EditorApplication.update+=Tick;
        Application.logMessageReceived+=(message,trace,type)=>{
            if(SessionState.GetBool(Batch,false) && (type==LogType.Error||type==LogType.Exception||type==LogType.Assert))SessionState.SetBool(Failed,true);
        };
    }

    public static void RunBatch()
    {
        BuildThroneRoom.Create();
        SessionState.SetBool(Batch,true);SessionState.SetBool(Failed,false);
        EditorApplication.isPlaying=true;
    }

    static void OnPlayMode(PlayModeStateChange state)
    {
        if(!SessionState.GetBool(Batch,false))return;
        if(state==PlayModeStateChange.EnteredPlayMode)Run();
        if(state==PlayModeStateChange.EnteredEditMode)
        {
            bool failed=SessionState.GetBool(Failed,false);
            SessionState.SetBool(Batch,false);
            EditorApplication.Exit(failed?1:0);
        }
    }

    [MenuItem("Vampire Hunter/Review Duel Motion")]
    public static void Run()
    {
        if(!EditorApplication.isPlaying)return;
        player=Object.FindObjectOfType<ThroneRoomPlayer>();boss=Object.FindObjectOfType<ThroneRoomBoss>();
        hunterPose=player.GetComponent<ThroneRoomPresentation>();mentorPose=boss.GetComponent<ThroneRoomPresentation>();
        Object.FindObjectOfType<ThroneRoomDirector>().stage=ThroneRoomDirector.ChapterStage.BossFight;
        boss.enabled=false;
        directory=Path.GetFullPath(Path.Combine(Application.dataPath,"../Previews/DuelMotion"));Directory.CreateDirectory(directory);
        deadline=EditorApplication.timeSinceStartup+55;
        entered=true;Begin(0);
    }

    static void Begin(int next){step=next;started=Time.time;}
    static void Check(bool passed,string message)
    {
        if(!passed){SessionState.SetBool(Failed,true);Debug.LogError("DUEL MOTION FAILED: "+message);}
        else Debug.Log("DUEL MOTION CHECK PASS: "+message);
    }

    static void Tick()
    {
        if(!entered||!EditorApplication.isPlaying||step<0)return;
        try
        {
            if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Review timed out.");
            float age=Time.time-started;
            if(camera!=null && step>=1 && step<=13 && Time.time>=nextFrame)
            {
                string frames=Path.Combine(directory,"Frames");Directory.CreateDirectory(frames);
                SaveFrame(Path.Combine(frames,(frame++).ToString("D4")+".jpg"),720,500,true);
                frameTimes.Add(Time.time);
                nextFrame=Time.time+1f/12f;
            }
            if(step==0 && age>3.4f)
            {
                Place(player.gameObject,Vector3.zero,0);Place(boss.gameObject,new Vector3(0,0,1.7f),180);
                camera=Camera.main;camera.GetComponent<ThroneRoomCamera>().enabled=false;
                camera.transform.position=new Vector3(4.2f,2.8f,-4.5f);camera.transform.LookAt(new Vector3(0.45f,1.05f,0.8f));camera.fieldOfView=43;
                frame=0;frameTimes.Clear();nextFrame=Time.time;
                boss.BeginCombat();bossHealthBefore=boss.CurrentHealth;
                Capture("01-ready");player.SendMessage("MeleeAttack");Begin(1);
            }
            else if(step==1 && age>0.15f){Capture("02-load-and-guard");Check(mentorPose.IsGuarding,"mentor raises guard before melee contact");step=2;}
            else if(step==2 && age>0.275f)
            {
                Capture("03-steel-contact");Check(boss.CurrentHealth==bossHealthBefore,"guarded hit does not damage mentor");
                Check(hunterPose.IsReacting,"blocked blade visibly deflects");step=3;
            }
            else if(step==3 && age>0.85f)
            {
                boss.enabled=true;Begin(4);
            }
            else if(step==4 && age>0.38f)
            {
                Capture("04-counter-windup");healthBefore=player.health;
                boss.enabled=false;
                mentorPose.PlayHunterAttack();
                player.SendMessage("DodgeInDirection",Vector3.right);Begin(5);
            }
            else if(step==5 && age>0.10f)
            {
                Capture("05-dodge-push-off");player.TakeDamage(24);
                Check(player.health==healthBefore,"dodge protects during contact");
                Check(hunterPose.IsDodging,"dodge uses a body pose");step=6;
            }
            else if(step==6 && age>0.22f){Capture("06-dodge-travel");step=7;}
            else if(step==7 && age>0.38f){Capture("07-dodge-landing");step=8;}
            else if(step==8 && age>0.8f)
            {
                player.TakeDamage(1);Check(player.health==healthBefore-1,"invulnerability expires after dodge");
                Begin(9);
            }
            else if(step==9 && age>0.5f)
            {
                Place(player.gameObject,Vector3.zero,0);Place(boss.gameObject,new Vector3(0,0,1.7f),180);
                boss.SendMessage("StartSecondPhase");
                Place(player.gameObject,Vector3.zero,0);Place(boss.gameObject,new Vector3(0,0,1.7f),180);
                boss.SendMessage("CreateBloodLock");boss.TryBreakBloodLock(new Vector3(0,0,-1),new Vector3(0,0,1));
                bossHealthBefore=boss.CurrentHealth;player.SendMessage("MeleeAttack");Begin(10);
            }
            else if(step==10 && age>0.15f){Capture("08-opening-windup");step=11;}
            else if(step==11 && age>0.30f)
            {
                Capture("09-opening-contact");Check(boss.CurrentHealth<bossHealthBefore,"opening attack lands at authored contact time");step=12;
            }
            else if(step==12 && age>0.48f){Capture("10-follow-through");step=13;}
            else if(step==13 && age>1.45f)
            {
                bossHealthBefore=boss.CurrentHealth;
                player.SendMessage("MeleeAttack");Begin(14);
                Check(hunterPose.IsAttacking,"cancellation test begins a real melee attack");
            }
            else if(step==14 && age>0.08f){player.TakeDamage(1);Begin(15);}
            else if(step==15 && age>0.40f)
            {
                Check(boss.CurrentHealth==bossHealthBefore,"being hit cancels a melee strike before release");Begin(16);
            }
            else if(step==16 && age>0.55f)
            {
                bossHealthBefore=boss.CurrentHealth;
                player.SendMessage("MeleeAttack");Begin(17);
                Check(hunterPose.IsAttacking,"dodge cancellation test begins a real melee attack");
            }
            else if(step==17 && age>0.08f){player.SendMessage("StartDodge");Begin(18);}
            else if(step==18 && age>0.45f)
            {
                Check(boss.CurrentHealth==bossHealthBefore,"dodge cancels a melee strike before release");
                foreach(ThroneRoomPresentation actor in Object.FindObjectsOfType<ThroneRoomPresentation>())
                {
                    Transform weapon=actor.transform.Find("Held Imported Steel Dagger");
                    Check(weapon!=null&&weapon.GetComponent<Renderer>().bounds.size.magnitude<1.5f,"weapon retains safe world scale");
                    if(weapon!=null)
                    {
                        Animator rig=actor.GetComponentInChildren<Animator>();
                        Check(Vector3.Distance(weapon.position,rig.GetBoneTransform(HumanBodyBones.RightHand).position)<0.085f,"weapon stays attached to the palm");
                    }
                    var ribbon = actor.GetComponentInChildren<ThroneRoomBladeRibbon>();
                    Check(ribbon != null && !ribbon.GetComponent<MeshRenderer>().enabled, "blade ribbon clears after cancellation");
                    Check(actor.GetComponentInChildren<Animator>().speed>0,"contact hold releases animator");
                }
                Capture("11-reset");
                player.ResetForRetry();
                boss.ResetForRetry();
                Place(player.gameObject,Vector3.zero,0);
                Place(boss.gameObject,new Vector3(0,0,1.7f),180);
                Begin(19);
            }
            else if (step==19 && age>0.40f)
            {
                healthBefore=player.health;
                bossHealthBefore=boss.CurrentHealth;
                mentorPose.PlayHunterAttack();
                player.SendMessage("StartParry");
                Begin(20);
            }
            else if (step==20 && age>ThroneRoomPresentation.MentorContact)
            {
                boss.SendMessage("ResolveMeleeContact",16);
                Check(player.health==healthBefore && boss.IsVulnerable,"timed deflection opens a counter");
                Begin(21);
            }
            else if (step==21 && age>0.10f)
            {
                player.SendMessage("MeleeAttack");
                Begin(22);
            }
            else if (step==22 && age>0.41f)
            {
                Check(boss.CurrentHealth==bossHealthBefore-Mathf.RoundToInt(player.attackDamage),"counter lands once");
                player.SendMessage("MeleeAttack");
                Begin(23);
            }
            else if (step==23 && age>0.70f)
            {
                Check(boss.CurrentHealth==bossHealthBefore-2*Mathf.RoundToInt(player.attackDamage),"buffered return cut lands once");
                Begin(24);
            }
            else if (step==24 && age>0.7f)
            {
                Place(player.gameObject,Vector3.zero,0);
                Place(boss.gameObject,new Vector3(0,0,1.75f),180);
                bossHealthBefore=boss.CurrentHealth;
                player.SendMessage("StartLeap");
                Check(hunterPose.InLeap,"hunter begins a jump from the floor");
                Begin(25);
            }
            else if (step==25 && age>0.35f)
            {
                Check(hunterPose.Airborne && player.transform.position.y>0.65f,"hunter gains physical height");
                player.SendMessage("MeleeAttack");
                Begin(26);
            }
            else if (step==26 && age>0.90f)
            {
                Check(!hunterPose.InLeap && player.transform.position.y<0.20f,"hunter lands and regains footwork");
                Check(boss.CurrentHealth<bossHealthBefore,"airborne cut lands at melee contact");
                boss.ResetForRetry();
                Place(boss.gameObject,new Vector3(0,0,2.55f),180);
                boss.TakeDamage(1f); // An idle guard counters at this distance with a heavy cleave.
                boss.enabled=true;
                Begin(27);
            }
            else if (step==27 && mentorPose.Airborne && boss.transform.position.y>0.32f)
            {
                Check(mentorPose.Rising,"mentor launches before the cleave");
                Begin(28);
            }
            else if (step==28 && boss.ParryFocusActive)
            {
                player.SendMessage("StartParry");
                healthBefore=player.health;
                Begin(29);
            }
            else if (step==29 && age>0.75f)
            {
                Check(!mentorPose.InLeap && boss.transform.position.y<0.2f,"mentor lands after vaulting");
                Check(player.health==healthBefore && boss.IsVulnerable,"mentor leap can be deflected and countered");
                File.WriteAllText(Path.Combine(directory,"frame-count.txt"),frame.ToString());
                File.WriteAllLines(Path.Combine(directory,"frame-times.txt"),frameTimes.ConvertAll(t=>t.ToString(System.Globalization.CultureInfo.InvariantCulture)));
                Debug.Log(SessionState.GetBool(Failed,false)?"DUEL MOTION REVIEW FAILED":"DUEL MOTION REVIEW PASSED");
                step=-1;EditorApplication.isPlaying=false;
            }
        }
        catch(Exception e){SessionState.SetBool(Failed,true);Debug.LogException(e);step=-1;EditorApplication.isPlaying=false;}
    }

    static void Place(GameObject actor,Vector3 position,float yaw)
    {
        CharacterController cc=actor.GetComponent<CharacterController>();bool enabled=cc.enabled;cc.enabled=false;
        actor.transform.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0));cc.enabled=enabled;
    }

    static void Capture(string name)
    {
        SaveFrame(Path.Combine(directory,name+".png"),1440,1000,false);
    }

    static void SaveFrame(string path,int width,int height,bool jpeg)
    {
        RenderTexture rt=RenderTexture.GetTemporary(width,height,24);
        RenderTexture previous=RenderTexture.active;camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;
        Texture2D pixels=new Texture2D(width,height,TextureFormat.RGB24,false);
        pixels.ReadPixels(new Rect(0,0,width,height),0,0);pixels.Apply();
        File.WriteAllBytes(path,jpeg?pixels.EncodeToJPG(85):pixels.EncodeToPNG());
        camera.targetTexture=null;RenderTexture.active=previous;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(pixels);
    }
}

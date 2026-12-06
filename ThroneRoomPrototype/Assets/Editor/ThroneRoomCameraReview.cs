using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static class ThroneRoomCameraReview
{
    const string Active="LockCamera.Batch",Failed="LockCamera.Failed";
    static int step=-1;
    static float started,baseFov,peakKick,peakFov,wideDistance,duelZoom,explorationZoom;
    static double deadline;
    static ThroneRoomPlayer player;
    static ThroneRoomBoss boss;
    static ThroneRoomCamera rig;
    static ThroneRoomDirector director;
    static Camera camera;
    static GameObject obstacle;
    static string directory;
    static Vector3 moveBefore;
    static Vector3 cameraBeforeMove, playerBeforeMove;
    static Quaternion aimBeforeMove;
    static float nextFrame;
    static int frame;
    static readonly System.Collections.Generic.List<float> times=new System.Collections.Generic.List<float>();

    static ThroneRoomCameraReview()
    {
        EditorApplication.update+=Tick;
        EditorApplication.playModeStateChanged+=state=>{
            if(!SessionState.GetBool(Active,false))return;
            if(state==PlayModeStateChange.EnteredPlayMode)Run();
            if(state==PlayModeStateChange.EnteredEditMode)
            {bool failed=SessionState.GetBool(Failed,false);SessionState.SetBool(Active,false);EditorApplication.Exit(failed?1:0);}
        };
        Application.logMessageReceived+=(m,s,t)=>{if(SessionState.GetBool(Active,false)&&(t==LogType.Exception||t==LogType.Error))SessionState.SetBool(Failed,true);};
    }

    public static void RunBatch()
    {
        BuildThroneRoom.Create();SessionState.SetBool(Active,true);SessionState.SetBool(Failed,false);EditorApplication.isPlaying=true;
    }

    [MenuItem("Vampire Hunter/Review Lock Camera")]
    public static void Run()
    {
        if(!EditorApplication.isPlaying)return;
        player=Object.FindObjectOfType<ThroneRoomPlayer>();boss=Object.FindObjectOfType<ThroneRoomBoss>();director=player.director;
        camera=Camera.main;rig=camera.GetComponent<ThroneRoomCamera>();
        director.stage=ThroneRoomDirector.ChapterStage.BossFight;boss.enabled=false;
        directory=Path.GetFullPath(Path.Combine(Application.dataPath,"../Previews/LockCamera"));Directory.CreateDirectory(directory);
        deadline=EditorApplication.timeSinceStartup+70;Begin(0);
    }

    static void Begin(int next){step=next;started=Time.time;peakKick=peakFov=0;}
    static void Check(bool value,string message)
    {if(value)Debug.Log("CAMERA CHECK PASS: "+message);else{SessionState.SetBool(Failed,true);Debug.LogError("CAMERA CHECK FAILED: "+message);}}
    static void Place(GameObject go,Vector3 pos)
    {CharacterController cc=go.GetComponent<CharacterController>();bool on=cc.enabled;cc.enabled=false;go.transform.position=pos;cc.enabled=on;}
    static bool Framed(Transform actor)
    {
        Vector3 body=camera.WorldToViewportPoint(actor.position+Vector3.up);
        Vector3 head=camera.WorldToViewportPoint(actor.position+Vector3.up*1.9f);
        return body.z>0.2f&&body.x>0.06f&&body.x<0.94f&&body.y>0.08f&&body.y<0.92f&&head.y<0.97f;
    }

    static void Tick()
    {
        if(step<0||!EditorApplication.isPlaying)return;
        try
        {
            if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Camera review timeout");
            float age=Time.time-started;
            if(step>=1&&step<=6&&Time.time>=nextFrame)
            {
                string folder=Path.Combine(directory,"Frames");Directory.CreateDirectory(folder);
                SaveShot(Path.Combine(folder,(frame++).ToString("D4")+".jpg"),720,450,true);
                times.Add(Time.time);nextFrame=Time.time+1f/20f;
            }
            peakKick=Mathf.Max(peakKick,rig.LastImpactOffset.magnitude);peakFov=Mathf.Max(peakFov,Mathf.Abs(rig.ImpactFovOffset));
            if(step==0&&age>3.5f)
            {Place(player.gameObject,Vector3.zero);Place(boss.gameObject,new Vector3(0,0,2));boss.BeginCombat();times.Clear();frame=0;nextFrame=Time.time;Begin(1);}
            else if(step==1&&age>1.2f)
            {
                Check(rig.IsLocked,"combat auto-locks on mentor");Check(Framed(player.transform)&&Framed(boss.transform),"close duel keeps both actors framed");
                Vector3 feet = camera.WorldToViewportPoint(player.transform.position);
                Vector3 head = camera.WorldToViewportPoint(player.transform.position + Vector3.up * 1.9f);
                Check(feet.y > 0.08f && head.y - feet.y < 0.40f, "default duel view leaves space around the player");
                Check(camera.transform.position.y<4,"camera uses a low third-person view");
                Vector3 forward=rig.MovementDirection(Vector3.forward),side=rig.MovementDirection(Vector3.right);
                Check(Mathf.Abs(Vector3.Dot(forward,side))<0.01f,"movement axes stay perpendicular");
                Shot("01-close-lock");baseFov=camera.fieldOfView;moveBefore=side;
                rig.Pulse(boss.transform.position,1.1f,-3.6f);Begin(2);
            }
            else if(step==2&&age>0.09f)
            {
                Shot("02-heavy-impact");Check(peakKick>0.005f&&peakKick<=0.251f&&peakFov>0.2f,"impact produces bounded position and FOV response");
                Check(Time.timeScale==1&&Vector3.Distance(moveBefore,rig.MovementDirection(Vector3.right))<0.01f,"camera impact preserves simulation speed and lock movement");Begin(3);
            }
            else if(step==3&&age>1)
            {
                Check(rig.LastImpactOffset.magnitude<0.002f&&Mathf.Abs(camera.fieldOfView-baseFov)<0.15f,"camera settles without accumulated shake or FOV drift");
                cameraBeforeMove = camera.transform.position;
                aimBeforeMove = camera.transform.rotation;
                Place(boss.gameObject, new Vector3(-3f, 0f, 2f));
                Begin(15);
            }
            else if (step == 15 && age > 0.7f)
            {
                Check(Vector3.Distance(moveBefore,rig.MovementDirection(Vector3.right))<0.001f,"A/D axis stays fixed when mentor changes position");
                Check(Vector3.Distance(camera.transform.position, cameraBeforeMove) < 0.06f
                    && Mathf.Abs(camera.fieldOfView - baseFov) < 0.15f
                    && Quaternion.Angle(camera.transform.rotation, aimBeforeMove) > 1f,
                    "mentor movement adjusts aim without pulling or zooming the player camera");
                cameraBeforeMove = camera.transform.position;
                playerBeforeMove = player.transform.position;
                Place(player.gameObject, playerBeforeMove + new Vector3(1.6f, 0f, -0.65f));
                Begin(16);
            }
            else if (step == 16 && age > 0.06f)
            {
                Vector3 playerTravel = player.transform.position - playerBeforeMove;
                Vector3 cameraTravel = camera.transform.position - cameraBeforeMove;
                Check(Vector3.Distance(cameraTravel, playerTravel) < 0.18f && Framed(player.transform),
                    "camera immediately follows player movement in lock mode");
                Place(player.gameObject, Vector3.zero);
                Place(boss.gameObject, new Vector3(0f, 0f, 2f));
                Begin(4);
            }
            else if(step==4)
            {
                float angle=Mathf.Lerp(0,100,Mathf.Clamp01(age/2.2f))*Mathf.Deg2Rad;
                Place(player.gameObject,new Vector3(Mathf.Sin(angle)*2,0,2-Mathf.Cos(angle)*2));
                if(age>3.1f){Check(Framed(player.transform)&&Framed(boss.transform),"player camera frames both actors after a 100-degree strafe");Shot("03-circle-strafe");Begin(5);}
            }
            else if(step==5)
            {
                Place(player.gameObject,new Vector3(0,0,-6));Place(boss.gameObject,new Vector3(0,0,5.3f));
                if(age>1.4f){Check(Framed(player.transform)&&Framed(boss.transform),"player camera frames the distant mentor after a phase reset");rig.Pulse(boss.transform.position,1.65f,5.5f);Begin(6);}
            }
            else if(step==6&&age>0.1f){Shot("04-phase-impact");Check(camera.fieldOfView<=75&&camera.fieldOfView>=52,"phase impact stays within readable FOV bounds");Begin(7);}
            else if(step==7&&age>1.2f)
            {
                Place(player.gameObject,Vector3.zero);Place(boss.gameObject,new Vector3(0,0,2));Begin(8);
            }
            else if(step==8&&age>1.2f)
            {
                wideDistance = Vector3.Distance(camera.transform.position, player.transform.position);
                duelZoom = rig.duelDistance;
                explorationZoom = rig.explorationDistance;
                rig.SendMessage("AdjustZoom", 0.7f);
                Begin(13);
            }
            else if (step==13 && age>0.7f)
            {
                float closeDistance = Vector3.Distance(camera.transform.position, player.transform.position);
                Check(rig.IsLocked && closeDistance < wideDistance - 0.7f && rig.explorationDistance == explorationZoom
                    && Framed(player.transform) && Framed(boss.transform), "scroll changes the locked view while keeping both actors visible");
                rig.duelDistance = duelZoom;
                Begin(14);
            }
            else if(step==14&&age>0.8f)
            {
                Vector3 focus = player.transform.position + Vector3.up * 1.30f;
                obstacle=GameObject.CreatePrimitive(PrimitiveType.Cube);obstacle.name="Temporary Camera Occluder";
                obstacle.transform.position=Vector3.Lerp(focus,camera.transform.position,0.7f);obstacle.transform.localScale=new Vector3(3,4,0.5f);
                Physics.SyncTransforms();Begin(9);
            }
            else if(step==9&&age>0.8f)
            {
                Check(!obstacle.GetComponent<Collider>().bounds.ExpandContains(camera.transform.position),"camera pulls in before a solid obstruction");
                Shot("05-obstruction");Object.DestroyImmediate(obstacle);rig.SetLock(false);Begin(10);
            }
            else if(step==10&&age>0.8f)
            {
                Check(!rig.IsLocked,"manual unlock remains available");
                director.stage=ThroneRoomDirector.ChapterStage.Preparation;
                Place(player.gameObject,director.preparationAltar.position+Vector3.back*1.6f);
                director.TryBeginFinale(player);Begin(11);
            }
            else if(step==11&&age>1)
            {
                Check(rig.IsInspectingAltar&&!rig.IsTransitioning&&director.InteractionLocksPlayer,"altar interaction retains first-person transition and input lock");
                Check(Vector3.Distance(camera.transform.position,player.transform.position+Vector3.up*1.58f)<0.03f,"altar camera remains at eye height");
                Shot("06-altar");director.CancelAltarInspection();Begin(12);
            }
            else if(step==12&&age>1)
            {
                Check(!rig.IsInspectingAltar&&!rig.IsTransitioning&&!director.InteractionLocksPlayer,"altar cancel restores third-person controls");
                bool visible=true;foreach(Renderer r in player.GetComponentsInChildren<Renderer>())visible&=r.shadowCastingMode!=UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
                Check(visible,"player visibility restored");
                File.WriteAllLines(Path.Combine(directory,"frame-times.txt"),times.ConvertAll(t=>t.ToString(System.Globalization.CultureInfo.InvariantCulture)));
                Debug.Log(SessionState.GetBool(Failed,false)?"LOCK CAMERA REVIEW FAILED":"LOCK CAMERA REVIEW PASSED");step=-1;EditorApplication.isPlaying=false;
            }
        }
        catch(Exception e){SessionState.SetBool(Failed,true);Debug.LogException(e);step=-1;EditorApplication.isPlaying=false;}
    }

    static bool ExpandContains(this Bounds bounds,Vector3 point){bounds.Expand(0.1f);return bounds.Contains(point);}
    static void Shot(string name)
    {
        SaveShot(Path.Combine(directory,name+".png"),1440,900,false);
    }

    static void SaveShot(string path,int width,int height,bool jpeg)
    {
        RenderTexture rt=RenderTexture.GetTemporary(width,height,24);RenderTexture previous=RenderTexture.active;
        camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;
        Texture2D image=new Texture2D(width,height,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();
        File.WriteAllBytes(path,jpeg?image.EncodeToJPG(85):image.EncodeToPNG());camera.targetTexture=null;RenderTexture.active=previous;
        RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(image);
    }
}

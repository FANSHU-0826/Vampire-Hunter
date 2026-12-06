using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

[InitializeOnLoad]
public static class ThroneRoomAltarReview
{
    static int step=-1,failures;
    static double clock;
    static ThroneRoomDirector director;
    static ThroneRoomCamera camera;
    static Vector3 playerPosition;
    static float fov;
    static string folder;
    static readonly Dictionary<Renderer,ShadowCastingMode> renderers=new Dictionary<Renderer,ShadowCastingMode>();
    static ThroneRoomAltarReview(){EditorApplication.update+=Tick;}
    [MenuItem("Vampire Hunter/Review Altar Perspective %#y")]
    public static void Run()
    {
        if(!EditorApplication.isPlaying)return;
        director=Object.FindObjectOfType<ThroneRoomDirector>();
        camera=Camera.main.GetComponent<ThroneRoomCamera>();
        if(director.stage!=ThroneRoomDirector.ChapterStage.Preparation||director.IsAltarInteraction){Debug.LogError("Altar review needs a fresh Play session");return;}
        director.UseTemporaryFinaleCheckpointForReview();
        renderers.Clear();
        foreach(Renderer r in director.player.GetComponentsInChildren<Renderer>(true))renderers[r]=r.shadowCastingMode;
        playerPosition=director.player.transform.position;
        folder=Path.Combine(Application.dataPath,"../Previews/Altar");Directory.CreateDirectory(folder);
        failures=0;Next(director.IsOpeningDialogue ? 10 : 0);
    }
    static void Check(bool condition,string reason){if(!condition){failures++;Debug.LogError("ALTAR REVIEW FAILED: "+reason);}}
    static void Next(int value){step=value;clock=EditorApplication.timeSinceStartup;}
    static void Shot(string name){ScreenCapture.CaptureScreenshot(Path.Combine(folder,name+".png"));}
    static void Tick()
    {
        if(step<0||!EditorApplication.isPlaying)return;
        double elapsed=EditorApplication.timeSinceStartup-clock;
        if(elapsed<0.85)return;
        if(step==10)
        {
            if (camera.IsFramingEntryGate) return;
            director.TryBeginFinale(director.player);
            director.SendMessage("ChooseStance", false);
            Check(camera.IsFramingMentor && director.InteractionLocksPlayer && !director.IsAltarInteraction
                && !director.FinalArenaLocked && !director.StanceChosen && !director.boss.CombatActive,
                "opening conversation did not preserve preparation state");
            Shot("00-opening-conversation");
            Next(11);
        }
        else if(step==11)
        {
            if (director.IsOpeningDialogue)
            {
                director.SendMessage("AdvanceMentorDialogue");
                if (elapsed > 6) { Check(false, "opening conversation did not finish"); Next(9); }
                return;
            }
            Check(!camera.IsFramingMentor && !director.InteractionLocksPlayer && !director.FinalArenaLocked,
                "opening conversation did not restore exploration");
            Next(0);
        }
        else if(step==0){fov=Camera.main.fieldOfView;director.TryBeginFinale(director.player);Next(1);}
        else if(step==1)
        {
            Check(camera.IsInspectingAltar&&!camera.IsTransitioning,"entry did not settle into first person");
            Check(Vector3.Distance(camera.transform.position,playerPosition+Vector3.up*1.58f)<0.02f,"camera not at player eye height");
            Check(director.InteractionLocksPlayer&&!director.boss.CombatActive,"actions/AI not suspended");
            foreach(var pair in renderers)Check(pair.Key.shadowCastingMode==ShadowCastingMode.ShadowsOnly,"player geometry visible inside camera");
            director.player.SendMessage("RangedAttack");Shot("01-first-person-confirmation");Next(2);
        }
        else if(step==2){Check(Object.FindObjectOfType<ThroneRoomSilverBolt>()==null,"attack escaped interaction lock");director.CancelAltarInspection();Next(3);}
        else if(step==3)
        {
            Check(!camera.IsInspectingAltar&&!director.InteractionLocksPlayer&&!director.FinalArenaLocked,"cancel failed");
            foreach(var pair in renderers)Check(pair.Key.shadowCastingMode==pair.Value,"visibility not restored after cancel");
            Check(Mathf.Abs(Camera.main.fieldOfView-fov)<0.01f,"FOV not restored");
            director.TryBeginFinale(director.player);Next(4);
        }
        else if(step==4){director.TryBeginFinale(director.player);Next(5);}
        else if(step==5)
        {
            Check(director.FinalArenaLocked && director.stage == ThroneRoomDirector.ChapterStage.FinalDialogue
                && camera.IsFramingMentor && !camera.IsInspectingAltar, "confirmation did not cut to Elias");
            director.SendMessage("ChooseStance", false);
            Check(!director.StanceChosen && !director.boss.CombatActive, "stance could be chosen before the invitation");
            Next(12);
        }
        else if(step==12)
        {
            if (director.IsAwaitingStance) { Shot("02-mentor-invitation"); Next(6); }
            else if (elapsed > 6) { Check(false, "the final dialogue did not reach the invitation"); Next(9); }
            else director.SendMessage("AdvanceMentorDialogue");
        }
        else if(step==6){director.SendMessage("ChooseStance",false);Next(7);}
        else if(step==7)
        {
            Check(director.StanceChosen&&!director.AcceptedPower&&!camera.IsInspectingAltar,"choice did not reveal the arena");
            Check(director.InteractionLocksPlayer&&!director.boss.CombatActive,"combat unlocked during standoff");
            Transform hunter=director.player.transform, mentor=director.boss.transform;
            Vector3 toward=(mentor.position-hunter.position).normalized;
            Check(Vector3.Dot(hunter.forward,toward)>0.98f && Vector3.Dot(mentor.forward,-toward)>0.98f,"duelists are not facing each other");
            Transform torch=hunter.Find("Hunter Handheld Torch");
            Check(torch!=null&&!torch.gameObject.activeInHierarchy,"hunter still carries the torch");
            Shot("03-arena-standoff");Next(8);
        }
        else if(step==8)
        {
            if (!director.boss.CombatActive && elapsed < 4.0) return;
            Check(!director.InteractionLocksPlayer&&director.stage==ThroneRoomDirector.ChapterStage.BossFight&&director.boss.CombatActive,"duel did not start automatically");
            foreach(var pair in renderers)Check(pair.Key.shadowCastingMode==pair.Value,"player remained invisible in combat");
            Shot("04-third-person-duel");
            Debug.Log(failures==0?"ALTAR REVIEW PASSED":"ALTAR REVIEW FAILED count="+failures);
            Next(9);
        }
        else if(step==9){step=-1;EditorApplication.isPlaying=false;}
    }
}

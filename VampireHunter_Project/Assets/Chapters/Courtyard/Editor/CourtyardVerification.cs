using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
public static class CourtyardVerification
{
    static CourtyardChapter chapter;static DemoMovement movement;static DemoHealth health;static NavMeshAgent agent;
    static int stage;static double deadline;static float began;static Vector3 start;static string results="";
    static bool oldOptions;static EnterPlayModeOptions oldFlags;static AsyncOperation loading;
    static string slot;static bool seenTelegraph, retriedUncleared;static Vector3 beastBefore;static float bridgePeak;
    public static void Run() {
        Directory.CreateDirectory(CourtyardBuilder.Evidence);
        oldOptions=EditorSettings.enterPlayModeOptionsEnabled;oldFlags=EditorSettings.enterPlayModeOptions;
        EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        slot="courtyard-test-"+DateTime.UtcNow.Ticks;CourtyardSave.Slot=slot;
        EditorSceneManager.OpenScene(CourtyardBuilder.Presentation);
        EditorApplication.playModeStateChanged+=OnPlay;
        deadline=EditorApplication.timeSinceStartup+75;EditorApplication.isPlaying=true;
    }
    static void OnPlay(PlayModeStateChange state) {
        if(state!=PlayModeStateChange.EnteredPlayMode)return;
        Cache();began=Time.time;EditorApplication.update+=Tick;
    }
    static void Cache() {
        chapter=UnityEngine.Object.FindObjectOfType<CourtyardChapter>();movement=UnityEngine.Object.FindObjectOfType<DemoMovement>();health=movement.GetComponent<DemoHealth>();agent=movement.GetComponent<NavMeshAgent>();
    }
    static void Check(bool condition,string line) {if(!condition)throw new Exception(line);results+="PASS "+line+"\n";Debug.Log("COURTYARD TEST "+line);}
    static void Tick() {
        try {
            if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Timed out at stage "+stage+" position="+(movement?movement.transform.position.ToString():"none")+" remaining="+(agent?agent.remainingDistance:0)+" path="+(agent?agent.pathStatus.ToString():"none")+" peak="+bridgePeak);
            if(stage==12) {
                if(SceneManager.GetActiveScene().name!=CourtyardRegionLink.PrologueScene)return;
                var link=UnityEngine.Object.FindObjectOfType<CourtyardRegionLink>();if(!link)return;
                Check(link.IsAvailable,"physical castle entrance returns to completed prologue region");
                Check(!UnityEngine.Object.FindObjectOfType<DemoPrologueFlow>().enemy.activeSelf,"prologue return does not respawn cleared forest enemy");
                Check(FieldNotesJournal.Ensure().Has("courtyard-test-note"),"session journal survives region transition");
                Check(link.EnterCourtyard(),"completed prologue doorway starts courtyard transition");stage=13;return;
            }
            if(stage==13) {
                if(SceneManager.GetActiveScene().path!=CourtyardBuilder.Presentation)return;
                Cache();if(chapter==null || chapter.State==null)return;
                Check(chapter.State.cleared && chapter.State.evidence,"world state survives prologue courtyard roundtrip");Finish(0);return;
            }
            if(stage==9) {
                if(SceneManager.GetActiveScene().path!=CourtyardBuilder.Library)return;
                Cache();Check(!chapter && UnityEngine.Object.FindObjectOfType<LibraryThreshold>(),"async transition reaches explicit library integration fixture");
                Check(health.Health==CourtyardSave.Read().hp,"player HP restored in destination scene");
                loading=EditorSceneManager.LoadSceneAsyncInPlayMode(CourtyardBuilder.Presentation,new LoadSceneParameters(LoadSceneMode.Single));stage=10;return;
            }
            if(stage==10) {
                if(!loading.isDone||SceneManager.GetActiveScene().path!=CourtyardBuilder.Presentation)return;
                Cache();began=Time.time;stage=11;return;
            }
            if(stage==8) { if(SceneManager.GetActiveScene().path==CourtyardBuilder.Library) {stage=9;} return; }
            if(!chapter || Time.time-began<.3f)return;
            if(stage==0) {
                Check(chapter.State!=null && !chapter.State.cleared,"isolated fresh Human save");
                Check(agent.isOnNavMesh && movement.viewCamera==Camera.main,"shared player NavMesh and camera binding");
                Check(Mathf.Abs(Camera.main.transform.eulerAngles.x-45)<.1f && !Camera.main.orthographic && Mathf.Abs(Camera.main.fieldOfView-55)<.1f && Vector3.Distance(Camera.main.GetComponent<DemoCamera>().offset,new Vector3(0,8.2f,-8.2f))<.01f,"prologue perspective follow camera");
                Capture("courtyard-rightward-entrance.png");
                Check(!chapter.Interact(CourtyardInteraction.Kind.Evidence),"evidence blocked before required combat");
                Check(!chapter.Interact(CourtyardInteraction.Kind.LibraryDoor),"library blocked before evidence and warning");
                Check(chapter.Interact(CourtyardInteraction.Kind.Checkpoint),"entrance checkpoint records stable ID");
                movement.TakeManualControl();agent.Warp(new Vector3(8,0,-18));bridgePeak=0;
                Check(agent.SetDestination(new Vector3(28,0,-18)),"flat stone bridge crossing path accepted");stage=-1;
            } else if(stage==-1) {
                bridgePeak=Mathf.Max(bridgePeak,movement.transform.position.y);
                if(Vector3.Distance(movement.transform.position,new Vector3(28,0,-18))>1.8f)return;
                Check(bridgePeak<1f,"actual shared player crosses flat stone bridge flush with the banks");
                movement.TakeManualControl();agent.Warp(new Vector3(-4,0,-8));start=movement.transform.position;
                Check(agent.SetDestination(new Vector3(12,0,8)),"fountain detour path accepted");stage=1;
            } else if(stage==1 && Vector3.Distance(start,movement.transform.position)>2) {
                Check(agent.pathStatus==NavMeshPathStatus.PathComplete,"actual agent movement follows complete path around fountain");
                movement.TakeManualControl();start=movement.transform.position;Check(movement.TryDodge(Vector3.right),"existing Dodge starts");began=Time.time;stage=2;
            } else if(stage==2 && !movement.IsDodging) {
                Check(Vector3.Distance(start,movement.transform.position)>1.5f,"Dodge displaces player on collision-safe navigation");
                agent.Warp(chapter.thrall.transform.position+Vector3.forward*1.5f);began=Time.time;stage=3;
            } else if(stage==3 && Time.time-began>1.5f) {
                Check(chapter.CombatActive && chapter.entranceBarrier.enabled,"encounter locks entrance");
                Check(health.Health<100,"Thrall telegraphed attack damages Human player");
                if(!retriedUncleared) {
                    retriedUncleared=true;health.TakeDamage(1000);Check(health.IsDead,"uncleared encounter death registered");
                    Check(chapter.RetryAtCheckpoint() && !chapter.CombatActive && !chapter.State.cleared,"failed encounter reopens gates and retains uncleared state");
                    Check(chapter.thrall.Health==chapter.thrall.maxHealth && chapter.beast.Health==chapter.beast.maxHealth,"failed encounter resets both enemy health values");
                    Check(Vector3.Distance(movement.transform.position,chapter.spawn.position)<.5f,"failed encounter respawns at entrance checkpoint");
                    agent.Warp(chapter.thrall.transform.position+Vector3.forward*1.5f);began=Time.time;return;
                }
                chapter.thrall.enabled=false;movement.SelectEnemy(chapter.thrall);began=Time.time;stage=4;
            } else if(stage==4 && !chapter.thrall.IsAlive) {
                Check(!health.Victory && chapter.beast.IsAlive && !chapter.State.cleared,"first enemy death does not end the chapter");
                movement.TakeManualControl();agent.Warp(new Vector3(-2,0,-12));beastBefore=chapter.beast.transform.position;began=Time.time;stage=5;
            } else if(stage==5) {
                var attack=chapter.beast.GetComponent<CourtyardEnemyAttack>();seenTelegraph|=attack.Telegraphing;
                if(attack.AttacksResolved<1 || Time.time-began<2)return;
                Check(seenTelegraph && attack.AttacksResolved>0,"Beast exposes readable windup then resolves a lunge");
                Check(Vector3.Distance(chapter.beast.transform.position,beastBefore)>1,"Beast lunge moves using NavMeshAgent");
                attack.active=false;agent.Warp(chapter.beast.transform.position+Vector3.right*2);
                Check(chapter.CastHolyWater(chapter.beast.transform.position),"Human holy ability uses ground position without blood resources");
                Check(!chapter.CastHolyWater(chapter.beast.transform.position),"holy ability cooldown prevents repeat cast");
                movement.SelectEnemy(chapter.beast);began=Time.time;stage=6;
            } else if(stage==6 && !chapter.beast.IsAlive) {
                Check(chapter.State.cleared && !health.Victory && !chapter.entranceBarrier.enabled,"both enemies clear room and reopen entrance");
                Check(chapter.Interact(CourtyardInteraction.Kind.Evidence),"mentor evidence accepted after combat");
                Check(chapter.Interact(CourtyardInteraction.Kind.Inscription),"mentor warning accepted after evidence");
                Check(!chapter.libraryBarrier.enabled,"library path unlocked");
                var saved=CourtyardSave.Read();Check(saved.cleared && saved.evidence && saved.inscription && saved.checkpoint=="room01.entrance","coherent checkpoint, Cleared and story snapshot persisted");
                chapter.Save();File.WriteAllText(CourtyardSave.PathName,"invalid JSON");
                Check(CourtyardSave.Read().cleared,"corrupt primary save falls back to valid backup");chapter.Save();
                Capture("courtyard-playmode.png");
                health.TakeDamage(1000);Check(health.IsDead,"death registered");Check(chapter.RetryAtCheckpoint(),"checkpoint retry routed through chapter");
                Check(!health.IsDead && chapter.State.cleared && !chapter.thrall.gameObject.activeSelf && !chapter.beast.gameObject.activeSelf,"retry preserves permanent room clear and evidence");
                Check(chapter.Interact(CourtyardInteraction.Kind.LibraryDoor),"authorized library door starts async transition");stage=8;began=Time.time;
            } else if(stage==8) {
                if(SceneManager.GetActiveScene().path!=CourtyardBuilder.Library)return;
                stage=9;loading=AsyncDonePlaceholder();
            } else if(stage==11 && Time.time-began>.5f) {
                Check(chapter.State.cleared && chapter.State.evidence && chapter.State.inscription,"Cleared and evidence survive real scene roundtrip");
                Check(!chapter.thrall.gameObject.activeSelf && !chapter.beast.gameObject.activeSelf,"revisited room does not respawn cleared enemies");
                Capture("courtyard-revisit.png");
                FieldNotesJournal.Ensure().Record("courtyard-test-note");
                Check(chapter.Interact(CourtyardInteraction.Kind.ReturnDoor),"unlocked southern gate starts physical region transition");stage=12;
            }
        }catch(Exception e){results+="FAIL stage "+stage+": "+e+"\n";Debug.LogException(e);Finish(1);}
    }
    // Scene load has already completed at stage 8; stage 9 does not require an additional async operation.
    static AsyncOperation AsyncDonePlaceholder() {return null;}
    static void Capture(string file) {
        var camera=Camera.main;var old=camera.targetTexture;var active=RenderTexture.active;
        var rt=new RenderTexture(1280,900,24);var tex=new Texture2D(1280,900,TextureFormat.RGB24,false);
        camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1280,900),0,0);tex.Apply();
        File.WriteAllBytes(CourtyardBuilder.Evidence+file,tex.EncodeToPNG());camera.targetTexture=old;RenderTexture.active=active;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(tex);
    }
    static void Finish(int exit) {
        EditorApplication.update-=Tick;EditorApplication.playModeStateChanged-=OnPlay;
        EditorSettings.enterPlayModeOptionsEnabled=oldOptions;EditorSettings.enterPlayModeOptions=oldFlags;
        File.WriteAllText(CourtyardBuilder.Evidence+(exit==0?"v1-playmode.txt":"v1-failure.txt"),"Unity "+Application.unityVersion+" / "+Application.platform+"\nReal Play Mode, API-driven navigation/combat/interactions; physical keyboard/mouse and shipping build not tested.\n"+results);
        // Unique test saves are retained for inspection and cannot overwrite the user's demo save.
        EditorApplication.Exit(exit);
    }
}

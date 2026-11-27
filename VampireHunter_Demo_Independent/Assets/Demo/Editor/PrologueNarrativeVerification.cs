using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.Reflection;
using System.IO;
[InitializeOnLoad]
public static class PrologueNarrativeVerification
{
    static double deadline;
    static PrologueNarrativeVerification() { if(SessionState.GetBool("StoryVerification",false)) EditorApplication.update += Tick; }
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Demo/Scenes/PrologueSettlement_TerracedInteriors.unity");
        SessionState.SetBool("StoryVerification",true); deadline=EditorApplication.timeSinceStartup+90;
        EditorApplication.update -= Tick; EditorApplication.update += Tick;
        EditorApplication.isPlaying=true;
    }
    static void Tick()
    {
        if(CinematicChapterReveal.IsPlaying)return;
        if(!EditorApplication.isPlaying || !PrologueNarrative.Instance) return;
        EditorApplication.update-=Tick;
        int code=0; string report="Real Unity Play Mode API checks; no OS mouse/keyboard or visual QA.\n";
        try
        {
            var n=PrologueNarrative.Instance; var inv=n.GetComponent<DemoInvestigation>(); var flow=n.GetComponent<DemoPrologueFlow>();
            Action<bool,string> check=(ok,label)=> { report+=(ok?"PASS ":"FAIL ")+label+"\n"; if(!ok)code=1; };
            var close=typeof(PrologueNarrative).GetMethod("Close",BindingFlags.Instance|BindingFlags.NonPublic);
            var open=typeof(PrologueNarrative).GetMethod("Open",BindingFlags.Instance|BindingFlags.NonPublic);
            inv.Record("emblem"); inv.Record("trail");
            check(!inv.Resolve(true),"Evidence alone cannot unlock hunt");
            n.Witness(); check(!inv.HasWitness,"Opening witness does not record complete testimony");
            check(Time.timeScale==1,"Witness preserves world animation"); close.Invoke(n,null);
            open.Invoke(n,new object[]{2}); check(Time.timeScale==0,"Notes pause world"); close.Invoke(n,null);
            check(Time.timeScale==1,"Closing notes restores world time");
            inv.Record("witness"); check(!inv.Resolve(false)&&inv.WrongAttempt,"Wrong deduction can be retried");
            check(inv.Resolve(true)&&flow.Current==DemoPrologueFlow.Stage.Hunt,"Correct deduction unlocks hunt");
            check(!inv.Resolve(true),"Hunt cannot be triggered twice");
            flow.EnemyDefeated(); check(flow.Current==DemoPrologueFlow.Stage.MentorClue,"Victory unlocks mentor clue");
            flow.DiscoverMentorClue(); check(flow.Current==DemoPrologueFlow.Stage.MentorClue&&Time.timeScale==0,"Mentor presentation precedes completion");
            close.Invoke(n,null); flow.FinishMentorStory();
            check(flow.Current==DemoPrologueFlow.Stage.Complete&&n.GetComponent<DemoHealth>().Victory,"Mentor story completes prologue");
        }
        catch(Exception e){report+=e;code=1;}
        Directory.CreateDirectory("Evidence/prologue-narrative-20261109");
        File.WriteAllText("Evidence/prologue-narrative-20261109/api-checks.txt",report);
        SessionState.SetBool("StoryVerification",false); EditorApplication.Exit(code);
    }
}

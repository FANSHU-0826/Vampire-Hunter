using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace VampireCombatTest.Editor
{
    // Isolated historical P5 playback; temporary definition, never saved to the scene.
    [InitializeOnLoad]
    public static class CombatP5Recording
    {
        const string Pending="CombatP5Recording.Pending";
        const string Output="Evidence/combat-test-20261129/backhand-p5/isolated-preview";
        static CombatArena arena;
        static RenderTexture target;
        static Texture2D pixels;
        static GameObject fill;
        static StringBuilder trace;
        static float start;
        static int frame,lastFrame=-1;
        static bool first,second;
        static CombatP5Recording(){EditorApplication.update+=Tick;}

        public static void Begin()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play first.");
            Directory.CreateDirectory(Output);Directory.CreateDirectory(Output+"/rear");
            EditorSceneManager.OpenScene(CombatTestBuilder.ScenePath);
            EditorSceneManager.playModeStartScene=null;
            SessionState.SetBool(Pending,true);EditorApplication.EnterPlaymode();
        }
        static void Tick()
        {
            if(!SessionState.GetBool(Pending,false) || !EditorApplication.isPlaying || Time.timeSinceLevelLoad<.25f)return;
            try
            {
                if(!arena)
                {
                    arena=UnityEngine.Object.FindObjectOfType<CombatArena>();arena.automated=true;
                    foreach(var e in arena.enemies){e.hasControl=false;e.body.enabled=false;e.transform.position=new Vector3(10,0,10);}
                    var hero=arena.hero;hero.body.enabled=false;hero.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);hero.body.enabled=true;
                    hero.target=null;hero.weapon.equipped=true;hero.motion.Play("Sword Stance",.05f);
                    target=new RenderTexture(800,640,24);pixels=new Texture2D(800,640,TextureFormat.RGB24,false);
                    fill=new GameObject("Recording fill");var light=fill.AddComponent<Light>();light.type=LightType.Directional;light.intensity=.7f;
                    light.shadows=LightShadows.None;
                    trace=new StringBuilder("frame,time,attack,source,stamina,actions\n");
                    Time.captureFramerate=30;start=Time.time;frame=0;first=second=false;lastFrame=-1;
                }
                if(Time.frameCount==lastFrame)return;lastFrame=Time.frameCount;
                var h=arena.hero;float elapsed=Time.time-start;
                if(!first && elapsed>=.35f)
                {
                    h.BeginAttack(new AttackDefinition{id="p5-isolated",motion="Sword Attack",from=1,to=0,speed=1,cost=22,damage=32,
                        windows=new[]{new StrikeWindow{from=.64913046f,to=.8141304f}}});
                    first=true;
                }
                var camera=arena.view;camera.transform.position=h.transform.position+new Vector3(2.2f,1.45f,3.1f);
                camera.transform.LookAt(h.transform.position+Vector3.up*.95f);camera.fieldOfView=42;
                fill.transform.rotation=camera.transform.rotation;
                camera.targetTexture=target;camera.Render();RenderTexture.active=target;
                pixels.ReadPixels(new Rect(0,0,800,640),0,0);pixels.Apply();
                File.WriteAllBytes(Output+"/frame-"+frame.ToString("D3")+".png",pixels.EncodeToPNG());
                camera.transform.position=h.transform.position+new Vector3(.5f,1.6f,-3.6f);
                camera.transform.LookAt(h.transform.position+Vector3.up*.95f);
                fill.transform.rotation=camera.transform.rotation;
                camera.Render();pixels.ReadPixels(new Rect(0,0,800,640),0,0);pixels.Apply();
                File.WriteAllBytes(Output+"/rear/frame-"+frame.ToString("D3")+".png",pixels.EncodeToPNG());
                trace.AppendLine(frame+","+elapsed.ToString("F4")+","+(h.Attack?.id??h.State.ToString())+","+h.motion.SourcePhase.ToString("F4")+","+h.stamina.ToString("F2")+","+h.ActionsStarted);
                frame++;
                if(elapsed>=2.6f)
                {
                    File.WriteAllText(Output+"/frames.csv",trace.ToString());
                    Debug.Log("COMBAT_P5_RECORDING frames="+frame+" actions="+h.ActionsStarted);
                    Finish();
                }
            }
            catch(Exception e){Debug.LogException(e);File.WriteAllText(Output+"/error.txt",e.ToString());Finish();}
        }
        static void Finish()
        {
            SessionState.EraseBool(Pending);Time.captureFramerate=0;
            if(arena)arena.view.targetTexture=null;RenderTexture.active=null;
            if(target){target.Release();UnityEngine.Object.DestroyImmediate(target);}
            if(pixels)UnityEngine.Object.DestroyImmediate(pixels);
            if(fill)UnityEngine.Object.DestroyImmediate(fill);
            arena=null;EditorApplication.ExitPlaymode();
        }
    }
}

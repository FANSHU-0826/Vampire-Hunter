using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace VampireCombatTest.Editor
{
    public static class CombatPoseAudit
    {
        public static void Capture()
        {
            if(!EditorApplication.isPlaying) throw new InvalidOperationException("Pose audit requires Play mode.");
            var arena=UnityEngine.Object.FindObjectOfType<CombatArena>();
            arena.automated=true;
            foreach(var f in arena.enemies.Concat(new[]{arena.hero})) f.hasControl=false;
            var hero=arena.hero;hero.weapon.equipped=true;
            hero.body.enabled=false;hero.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);hero.body.enabled=true;
            foreach(var e in arena.enemies) {e.body.enabled=false;e.transform.position=new Vector3(8,0,8);e.body.enabled=true;}
            var bladeTrace=new StringBuilder();
            hero.motion.Play("Sword Combo");
            for(int i=0;i<360;i++)
            {hero.EvaluateVisual(1f/120);bladeTrace.AppendLine(hero.motion.SourcePhase.ToString("F4")+","+hero.weapon.BladeBase.ToString("F4")+","+hero.weapon.BladeTip.ToString("F4"));}
            File.WriteAllText("Evidence/combat-test-20261129/full-pair-p8/full-combo-blade.csv",bladeTrace.ToString());
            var skins=hero.GetComponentsInChildren<SkinnedMeshRenderer>();
            var baked=skins.Select(s=>new Mesh()).ToArray();
            var standins=skins.Select(s=>{var g=new GameObject("Audit skin bake");g.transform.SetParent(s.transform,false);g.AddComponent<MeshFilter>();g.AddComponent<MeshRenderer>().sharedMaterials=s.sharedMaterials;s.enabled=false;return g;}).ToArray();
            var camera=arena.view;
            camera.transform.position=hero.transform.position+new Vector3(2,1.3f,2.6f);
            camera.transform.LookAt(hero.transform.position+Vector3.up*.9f);
            var fill=new GameObject("Audit fill");
            fill.transform.rotation=camera.transform.rotation;
            var light=fill.AddComponent<Light>();light.type=LightType.Directional;light.intensity=.8f;light.shadows=LightShadows.None;
            var target=new RenderTexture(400,400,24);
            camera.targetTexture=target;
            
            Color[] Pixels()
            {
                for(int i=0;i<skins.Length;i++){skins[i].BakeMesh(baked[i]);standins[i].GetComponent<MeshFilter>().sharedMesh=baked[i];}
                camera.Render();RenderTexture.active=target;
                var tile=new Texture2D(400,400,TextureFormat.RGB24,false);
                tile.ReadPixels(new Rect(0,0,400,400),0,0);tile.Apply();
                var result=tile.GetPixels();UnityEngine.Object.DestroyImmediate(tile);return result;
            }
            void Advance(float duration)
            {for(float time=0;time<duration;){float dt=Mathf.Min(1f/120,duration-time);hero.EvaluateVisual(dt);time+=dt;}}
            var sources=new[]{"Sword Attack","Sword Attack","Sword Block","Roll","Hit","Mixamo Draw Sword","Mixamo Sword Combo"};
            var destinations=new[]{"Sword Attack","Sword Stance","Sword Stance","Walk","Sword Stance","Sword Stance","Sword Stance"};
            var begin=new[]{0f,1f,0,0,0,0,0};
            var end=new[]{1f,0f,1,1,1,1,1};
            var transitions=new Texture2D(400*6,400*sources.Length,TextureFormat.RGB24,false);
            var transitionReport=new StringBuilder("Columns: before transition, 0ms, 33ms, 67ms, 100ms, 150ms\n");
            for(int row=0;row<sources.Length;row++)
            {
                hero.motion.Play(sources[row],.08f,begin[row],end[row],sources[row]=="Sword Block"?hero.motion.Length("Sword Block")/CombatFighter.GuardDuration:1);Advance(hero.motion.Duration);
                transitions.SetPixels(0,(sources.Length-1-row)*400,400,400,Pixels());
                float blend=row==0 ? .08f : .15f;
                hero.motion.Play(destinations[row],blend,row==0 ? 1 : 0,row==0 ? 0 : 1,1);
                transitions.SetPixels(400,(sources.Length-1-row)*400,400,400,Pixels());
                for(int col=2;col<6;col++){Advance(col==5?.05f:1f/30);transitions.SetPixels(col*400,(sources.Length-1-row)*400,400,400,Pixels());}
                transitionReport.AppendLine(row+": "+sources[row]+" ["+begin[row]+","+end[row]+"] -> "+destinations[row]+" blend="+blend);
            }
            transitions.Apply();File.WriteAllBytes("Evidence/combat-test-20261129/full-pair-p8/hero-transitions.png",transitions.EncodeToPNG());
            File.WriteAllText("Evidence/combat-test-20261129/full-pair-p8/hero-transitions.txt",transitionReport.ToString());
            UnityEngine.Object.DestroyImmediate(transitions);
            var rows=new[]{"Sword Attack","Sword Attack","Mixamo Sword Combo","Sword Block","Roll","Hit","Mixamo Sword Death"};
            var sheet=new Texture2D(400*5,400*rows.Length,TextureFormat.RGB24,false);
            float[] phases={0,.25f,.5f,.75f,.99f};
            var report=new StringBuilder("Rows: "+string.Join(", ",rows)+"\nColumns normalized phase: "+string.Join(",",phases)+"\n");
            for(int r=0;r<rows.Length;r++)
            {
                if(rows[r]==hero.death)hero.Receive(arena.enemies[0],999,true,true);
                hero.motion.Play(rows[r],.08f,r==1 ? 1 : 0,r==0 ? 1 : r==1 ? 0 : 1,rows[r]=="Sword Block"?hero.motion.Length("Sword Block")/CombatFighter.GuardDuration:1);
                float elapsed=0;
                for(int col=0;col<phases.Length;col++)
                {
                    float sample=phases[col];
                    float goal=hero.motion.Duration*sample;
                    while(elapsed<goal || elapsed==0)
                    {
                        float dt=Mathf.Min(1f/120,Mathf.Max(.0001f,goal-elapsed));
                        hero.EvaluateVisual(dt);elapsed+=dt;
                    }
                    for(int i=0;i<skins.Length;i++){skins[i].BakeMesh(baked[i]);standins[i].GetComponent<MeshFilter>().sharedMesh=baked[i];}
                    camera.Render();
                    RenderTexture.active=target;
                    var tile=new Texture2D(400,400,TextureFormat.RGB24,false);
                    tile.ReadPixels(new Rect(0,0,400,400),0,0);tile.Apply();
                    sheet.SetPixels(col*400,(rows.Length-1-r)*400,400,400,tile.GetPixels());
                    UnityEngine.Object.DestroyImmediate(tile);
                    report.AppendLine((r==0?"Downstroke":r==1?"Backhand":rows[r])+" "+sample+" hand="+hero.weapon.hand.position+" tip="+hero.weapon.BladeTip);
                }
            }
            sheet.Apply();
            File.WriteAllBytes("Evidence/combat-test-20261129/full-pair-p8/hero-poses.png",sheet.EncodeToPNG());
            File.WriteAllText("Evidence/combat-test-20261129/full-pair-p8/hero-poses.txt",report.ToString());
            for(int i=0;i<skins.Length;i++){skins[i].enabled=true;UnityEngine.Object.DestroyImmediate(standins[i]);UnityEngine.Object.DestroyImmediate(baked[i]);}
            camera.targetTexture=null;RenderTexture.active=null;
            UnityEngine.Object.DestroyImmediate(fill);
            target.Release();UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(sheet);
            EditorApplication.ExitPlaymode();
        }
    }
}

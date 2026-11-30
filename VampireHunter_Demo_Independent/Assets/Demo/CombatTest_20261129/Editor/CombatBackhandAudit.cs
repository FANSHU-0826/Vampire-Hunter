using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace VampireCombatTest.Editor
{
    public static class CombatBackhandAudit
    {
        public const string Evidence="Evidence/combat-test-20261129/rising-cut-p7";
        public static void TraceLibrary()
        {
            var arena=UnityEngine.Object.FindObjectOfType<CombatArena>();
            arena.automated=true;
            foreach(var f in arena.enemies.Concat(new[]{arena.hero}))f.hasControl=false;
            var hero=arena.hero;hero.weapon.equipped=true;
            hero.body.enabled=false;hero.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
            string path="Assets/Demo/ThirdParty/QuaterniusHunterAnimations/AnimationLibrary_Unity_Standard.fbx";
            var clips=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__preview__")).ToArray();
            Directory.CreateDirectory(Evidence);
            File.WriteAllText(Evidence+"/existing-library-clips.txt",string.Join("\n",clips.Select(c=>c.name+" / "+c.length+" / humanoid="+c.humanMotion)));
            var extra=clips.Where(c=>c.humanMotion && new[]{"sword","slash","melee","attack"}.Any(word=>c.name.ToLowerInvariant().Contains(word)))
                .Select(c=>new MotionEntry{key="Audit "+c.name,clip=c}).ToArray();
            extra=extra.Concat(new[]{"Hunter_Attack.anim","Hunter_Attack 1.anim"}.Select(name=>new MotionEntry{key="Audit "+name,clip=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Demo/Characters/Hunter/"+name)}).Where(e=>e.clip)).ToArray();
            hero.motion.library=hero.motion.library.Concat(extra).ToArray();
            var candidates=hero.motion.library.Where(m=>new[]{"Sword Attack","Sword Combo","Light Slash A","Light Slash Recovery","Mixamo Sword Combo"}.Contains(m.key)||m.key.StartsWith("Audit ")).ToArray();
            var trace=new StringBuilder("motion,phase,hand_x,hand_y,hand_z,base_x,base_y,base_z,tip_x,tip_y,tip_z\n");
            foreach(var entry in candidates)
            {
                hero.motion.Play("Sword Stance");for(int i=0;i<40;i++)hero.EvaluateVisual(1f/120);
                hero.motion.Play(entry.key,.08f);
                int count=Mathf.CeilToInt(entry.clip.length*120);
                for(int i=0;i<count;i++)
                {
                    hero.EvaluateVisual(1f/120);
                    Vector3 hand=hero.transform.InverseTransformPoint(hero.weapon.hand.position);
                    Vector3 start=hero.transform.InverseTransformPoint(hero.weapon.BladeBase),end=hero.transform.InverseTransformPoint(hero.weapon.BladeTip);
                    trace.Append(entry.key.Replace(",","_")).Append(',').Append(hero.motion.SourcePhase.ToString("F5",CultureInfo.InvariantCulture));
                    foreach(float value in new[]{hand.x,hand.y,hand.z,start.x,start.y,start.z,end.x,end.y,end.z})trace.Append(',').Append(value.ToString("F5",CultureInfo.InvariantCulture));
                    trace.AppendLine();
                }
            }
            File.WriteAllText(Evidence+"/candidate-motion.csv",trace.ToString());
            Debug.Log("BACKHAND_LIBRARY_AUDIT clips="+candidates.Length);
            EditorApplication.ExitPlaymode();
        }
    }
}

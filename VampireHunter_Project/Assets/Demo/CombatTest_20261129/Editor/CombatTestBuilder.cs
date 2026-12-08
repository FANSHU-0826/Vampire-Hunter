using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace VampireCombatTest.Editor
{
    public static class CombatTestBuilder
    {
        public const string Root="Assets/Demo/CombatTest_20261129";
        public const string ScenePath=Root+"/CombatTest_20261129.unity";
        const string Source="Assets/Demo/Characters/HoodedRogueReview/HoodedRogueReview.unity";
        const string Hunter="Assets/Demo/Characters/Hunter/";
        static readonly string[] HeroKeys={"Sword Combo","Sword Block","Idle","Walk","Run","Sword Attack","Roll","Light Slash A","Light Slash Recovery","Sword Stance","Mixamo Sword Combo","Mixamo Sword Death","Mixamo Draw Sword","Mixamo Sheathe Sword"};
        static string audit;

        [MenuItem("Vampire Demo/Combat Test/Create New Combat Scene")]
        public static void Create()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play mode first.");
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if(File.Exists(ScenePath))
            {
                // Preserve prior hand edits. A rebuild makes a timestamped scene rather than overwriting.
                Build(Root+"/CombatTest_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".unity");
            }
            else Build(ScenePath);
        }
        [MenuItem("Vampire Demo/Combat Test/Open Combat Scene")]
        public static void Open()
        {
            if(!EditorApplication.isPlaying && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath);
        }

        // Available as -executeMethod VampireCombatTest.Editor.CombatTestBuilder.BuildBatch.
        public static void BuildBatch(){Build(ScenePath);}
        public static void Build(string output)
        {
            Directory.CreateDirectory(Root);
            if(!File.Exists(Source)) throw new FileNotFoundException("Existing animation review scene is required",Source);
            audit="Combat scene build / "+DateTime.Now.ToString("O")+"\nCandidate contact windows derive from limb motion, not a visual approval.\n";
            var preview=EditorSceneManager.OpenScene(Source,OpenSceneMode.Single);
            Scene scene=default;
            try
            {
                var behaviours=preview.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<MonoBehaviour>(true)).Where(m=>m).ToArray();
                var review=behaviours.Single(b=>b.GetType().Name=="HoodedRogueReview");
                var sourceHero=(Animator)Field(review,"actor");
                var sourceZombie=(Animator)Field(Field(review,"zombieReview"),"animator");
                var sourceGrip=behaviours.Single(b=>b.GetType().Name=="HoodedRogueSwordGrip");
                var heroLibrary=Clips(sourceHero);
                var zombieLibrary=Clips(sourceZombie);
                foreach(string key in HeroKeys) Require(heroLibrary.Any(e=>e.key==key),"Missing hero motion "+key);
                var hit=AssetDatabase.LoadAssetAtPath<AnimationClip>(Hunter+"Hunter_Hit.anim");
                var death=AssetDatabase.LoadAssetAtPath<AnimationClip>(Hunter+"Hunter_Death.anim");
                Require(hit && death,"Existing Hunter_Hit.anim and Hunter_Death.anim are required.");
                heroLibrary.Add(new MotionEntry{key="Hit",clip=hit});
                zombieLibrary.Add(new MotionEntry{key="Death",clip=death});
                Require(zombieLibrary.Count>=25,"Zombie preview must contain its 24 actions.");
                scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
                SceneManager.SetActiveScene(scene);
                var arena=new GameObject("Combat Arena").AddComponent<CombatArena>();
                var hero=Clone(sourceHero,heroLibrary,new Vector3(0,0,-4),true,arena);
                hero.name="Player - Hooded Rogue";hero.label="Hunter";hero.maxHealth=100;
                hero.idle="Sword Stance";hero.walk="Walk";hero.run="Run";hero.hit="Hit";hero.stagger="Hit";hero.death="Mixamo Sword Death";
                var weapon=hero.gameObject.AddComponent<CombatWeapon>();
                weapon.motion=hero.motion;weapon.hand=hero.motion.actor.GetBoneTransform(HumanBodyBones.RightHand);
                weapon.socket=weapon.hand.Find("Right Hand Sword Grip");
                Require(weapon.socket,"Original palm socket missing on cloned hero");
                weapon.sword=weapon.socket.GetChild(0);
                weapon.skin=hero.GetComponentsInChildren<SkinnedMeshRenderer>().First(r=>r.sharedMesh.blendShapeCount>0);
                weapon.gripShape=(int)Field(sourceGrip,"gripShape");
                weapon.equipped=false;weapon.sword.gameObject.SetActive(true);hero.weapon=weapon;
                hero.attacks=HeroAttacks(hero.motion);
                arena.hero=hero;
                var list=new List<CombatFighter>();
                for(int i=0;i<4;i++)
                {
                    var e=Clone(sourceZombie,zombieLibrary,new Vector3((i-1.5f)*2.8f,0,3+(i%2)*3),false,arena);
                    e.kind=i==3?0:i;e.label=e.kind==0?"Walker":e.kind==1?"Runner":"Brute";
                    e.name=e.label+" "+(i+1);e.maxHealth=e.kind==2?125:e.kind==1?55:70;
                    e.idle=new[]{"zombie idle","zombie idle (2)","zombie idle (3)","zombie idle (4)"}[i];
                    e.walk=i%2==0?"walking":"walking (2)";
                    e.intro=i==3?"zombie stand up":"";
                    e.hit=i%2==0?"zombie reaction hit":"zombie reaction hit (2)";
                    e.stagger="zombie stumbling";e.death="Death";
                    e.attacks=EnemyAttacks(e.motion,e.kind);list.Add(e);
                }
                arena.enemies=list.ToArray();
                var camera=new GameObject("Combat Camera").AddComponent<Camera>();
                camera.gameObject.tag="MainCamera";camera.gameObject.AddComponent<AudioListener>();
                camera.fieldOfView=58;camera.nearClipPlane=.1f;camera.farClipPlane=80;
                camera.transform.SetPositionAndRotation(new Vector3(0,3,-9),Quaternion.Euler(18,0,0));arena.view=camera;
                var light=new GameObject("Warm Key").AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.4f;
                light.shadows=LightShadows.Soft;light.transform.rotation=Quaternion.Euler(48,-30,0);
                RenderSettings.ambientLight=new Color(.36f,.4f,.48f);
                Scenery();
                EditorSceneManager.MarkSceneDirty(scene);
                Require(EditorSceneManager.SaveScene(scene,output),"Cannot save new combat scene");
                AssetDatabase.SaveAssets();
                File.WriteAllText(Root+"/MotionAudit.txt",audit);
                AssetDatabase.Refresh();
                Selection.activeGameObject=hero.gameObject;
                Debug.Log("COMBAT_BUILD PASS scene="+output+" hero="+heroLibrary.Count+" zombie="+zombieLibrary.Count+". Runtime and visual validation still required.");
            }
            catch { if(scene.IsValid()) EditorSceneManager.CloseScene(scene,true); throw; }
            finally {EditorSceneManager.CloseScene(preview,true);}
        }
        static object Field(object instance,string name)
        {
            if(instance==null) throw new InvalidOperationException("Missing source object for "+name);
            var field=instance.GetType().GetField(name);
            if(field==null) throw new InvalidOperationException("Missing review field "+name);
            return field.GetValue(instance);
        }
        static List<MotionEntry> Clips(Animator animator)
        {
            var controller=animator.runtimeAnimatorController as AnimatorController;
            Require(controller,"Expected existing preview AnimatorController");
            return controller.layers[0].stateMachine.states.Select(s=>new MotionEntry{
                key=s.state.name,clip=s.state.motion as AnimationClip,
                loop=s.state.name.Contains("idle")||s.state.name=="Idle"||s.state.name=="Walk"||s.state.name=="Run"||s.state.name=="Sword Stance"||s.state.name.Contains("walking")||s.state.name.Contains("running")
            }).Where(e=>e.clip).ToList();
        }
        static CombatFighter Clone(Animator source,List<MotionEntry> library,Vector3 position,bool player,CombatArena arena)
        {
            var model=Object.Instantiate(source.gameObject);
            model.transform.SetParent(null);model.transform.SetPositionAndRotation(position,Quaternion.identity);
            foreach(var component in model.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(component);
            foreach(var collider in model.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);
            foreach(var t in model.GetComponentsInChildren<Transform>(true)) t.gameObject.layer=9;
            var animator=model.GetComponent<Animator>();
            Require(animator && animator.avatar && animator.avatar.isHuman && animator.avatar.isValid,"Invalid cloned Humanoid");
            animator.applyRootMotion=false;
            var motion=model.AddComponent<CombatMotion>();motion.actor=animator;motion.library=library.ToArray();
            var fighter=model.AddComponent<CombatFighter>();fighter.player=player;fighter.motion=motion;fighter.arena=arena;
            var controller=model.AddComponent<CharacterController>();controller.height=1.8f;controller.center=Vector3.up*.9f;
            controller.radius=.32f;controller.stepOffset=.25f;controller.skinWidth=.025f;fighter.body=controller;
            return fighter;
        }
        static AttackDefinition[] HeroAttacks(CombatMotion m)
        {
            var result=new List<AttackDefinition>();
            result.AddRange(NormalPair());
            audit+="P8 normals: full Sword Attack 0..1, then complete historical P5 1..0; each cost 22 / damage 32. Same-pose handoff and separate recovery.\n";
            var special=Definition(m,"special","Mixamo Sword Combo",36,24,true,HumanBodyBones.RightHand);
            special.windows=LocalWindows(Peaks(m.actor,m.Find(special.motion).clip,3,HumanBodyBones.RightHand),0,1);
            if(special.windows.Length!=3) throw new InvalidOperationException("Three downstrokes need motion review; detected "+special.windows.Length);
            special.cancelWindows=new Vector2[special.windows.Length-1];
            for(int i=0;i<special.cancelWindows.Length;i++)
                special.cancelWindows[i]=new Vector2(special.windows[i].to+.004f,special.windows[i+1].from-.004f);
            special.cooldown=5;result.Add(special);return result.ToArray();
        }
        public static AttackDefinition[] NormalPair()
        {
            const float contactA=.18586956f, contactB=.35086957f;
            return new[]{
                new AttackDefinition{id="light0",motion="Sword Attack",from=0,to=1,speed=1.35f,cost=22,damage=32,heavy=true,recovery=.92f,
                    windows=new[]{new StrikeWindow{from=contactA,to=contactB}}},
                new AttackDefinition{id="light1",motion="Sword Attack",from=1,to=0,speed=1.35f,cost=22,damage=32,heavy=true,recovery=.92f,
                    windows=new[]{new StrikeWindow{from=1-contactB,to=1-contactA}}}
            };
        }
        [MenuItem("Vampire Demo/Combat Test/Apply Alternating Normal Attacks")]
        public static void ApplySingleNormalAttack()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play mode first.");
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene=EditorSceneManager.OpenScene(ScenePath);
            var hero=Object.FindObjectsOfType<CombatFighter>().Single(f=>f.player);
            hero.attacks=NormalPair().Concat(new[]{hero.attacks.Single(a=>a.id=="special")}).ToArray();
            EditorSceneManager.MarkSceneDirty(scene);Require(EditorSceneManager.SaveScene(scene),"Cannot save normal attack pair");
            Debug.Log("COMBAT_P8 normal pair: downstroke + backhand, same left mouse button, cost 22 and damage 32 each");
        }

        static AttackDefinition[] EnemyAttacks(CombatMotion m,int kind)
        {
            string[] keys=kind==0?new[]{"zombie attack","zombie punching"}:kind==1?new[]{"zombie punching (2)","zombie kicking"}:new[]{"zombie kicking (2)","zombie headbutt"};
            return keys.Select((key,i)=>{
                HumanBodyBones limb=key.Contains("kick")?HumanBodyBones.RightFoot:key.Contains("headbutt")?HumanBodyBones.Head:HumanBodyBones.RightHand;
                var a=Definition(m,key,key,0,kind==2?22:kind==1?12:15,kind==2,limb);
                a.unblockable=key.Contains("headbutt");a.reach=key.Contains("kick")?1.35f:1.1f;a.cooldown=2.2f;
                return a;
            }).ToArray();
        }
        static AttackDefinition Definition(CombatMotion m,string id,string key,float cost,float damage,bool heavy,HumanBodyBones limb)
        {
            var points=Peaks(m.actor,m.Find(key).clip,1,limb);
            return new AttackDefinition{id=id,motion=key,cost=cost,damage=damage,heavy=heavy,recovery=.78f,windows=LocalWindows(points,0,1,limb)};
        }
        static StrikeWindow[] LocalWindows(float[] peaks,float start,float end,HumanBodyBones limb=HumanBodyBones.RightHand)
        {
            float span=Mathf.Max(.01f,end-start);
            return peaks.Select(p=>new StrikeWindow{from=Mathf.Clamp((p-start)/span-.075f,.08f,.85f),to=Mathf.Clamp((p-start)/span+.09f,.16f,.94f),limb=limb}).ToArray();
        }
        static float[] SpeedSamples(Animator actor,AnimationClip clip,HumanBodyBones limb)
        {
            int count=Mathf.Max(30,Mathf.CeilToInt(clip.length*60));
            var values=new float[count];
            actor.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            actor.Rebind();actor.Update(0);
            var graph=PlayableGraph.Create("Combat offline motion audit");graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var playable=AnimationClipPlayable.Create(graph,clip);playable.SetSpeed(0);
            AnimationPlayableOutput.Create(graph,"Audit",actor).SetSourcePlayable(playable);graph.Play();
            Vector3 previous=Vector3.zero;
            try
            {
                for(int i=0;i<count;i++)
                {
                    playable.SetTime(clip.length*i/(count-1));graph.Evaluate(1f/60);
                    Vector3 point=actor.transform.InverseTransformPoint(actor.GetBoneTransform(limb).position);
                    values[i]=i==0?0:Vector3.Distance(previous,point)*count/clip.length;previous=point;
                }
            }
            finally {graph.Destroy();}
            audit+="SAMPLE "+clip.name+" min="+values.Min()+" max="+values.Max()+"\n";
            File.WriteAllText("Evidence/combat-test-20261129/sampling-debug.txt",audit);
            var smooth=(float[])values.Clone();
            for(int i=2;i<count-2;i++) smooth[i]=(values[i-2]+values[i-1]+values[i]+values[i+1]+values[i+2])/5;
            return smooth;
        }
        static float[] Peaks(Animator actor,AnimationClip clip,int desired,HumanBodyBones limb)
        {
            float[] speeds=SpeedSamples(actor,clip,limb);var indices=new List<int>();
            for(int i=2;i<speeds.Length-2;i++)
                if(speeds[i]>speeds[i-1] && speeds[i]>=speeds[i+1] && i/(float)speeds.Length>.08f && i/(float)speeds.Length<.88f) indices.Add(i);
            var chosen=new List<int>();
            foreach(int i in indices.OrderByDescending(i=>speeds[i]))
            {
                float gap=Mathf.Min(.22f,clip.length*.2f);
                if(chosen.All(j=>Mathf.Abs(i-j)*clip.length/speeds.Length>gap)) chosen.Add(i);
                if(chosen.Count==desired) break;
            }
            if(chosen.Count==0) chosen.Add(Array.IndexOf(speeds,speeds.Max()));
            float[] result=chosen.OrderBy(i=>i).Select(i=>i/(float)(speeds.Length-1)).ToArray();
            audit+=clip.name+" / "+limb+" / "+clip.length.ToString("F3")+"s peaks="+string.Join(",",result.Select(v=>v.ToString("F3")))+"\n";
            return result;
        }
        static float Valley(Animator actor,AnimationClip clip,float a,float b,HumanBodyBones limb)
        {
            var values=SpeedSamples(actor,clip,limb);
            int from=Mathf.Clamp(Mathf.RoundToInt((a+.035f)*(values.Length-1)),0,values.Length-1);
            int to=Mathf.Clamp(Mathf.RoundToInt((b-.035f)*(values.Length-1)),from,values.Length-1),best=from;
            for(int i=from;i<=to;i++) if(values[i]<values[best])best=i;
            return best/(float)(values.Length-1);
        }
        static void Scenery()
        {
            Surface("Arena Floor",new Vector3(0,-.2f,0),new Vector3(22,.4f,26),new Color(.2f,.24f,.27f));
            Surface("North wall",new Vector3(0,1.5f,13),new Vector3(22,3,1),new Color(.13f,.17f,.2f));
            Surface("South wall",new Vector3(0,1.5f,-13),new Vector3(22,3,1),new Color(.13f,.17f,.2f));
            Surface("West wall",new Vector3(-11,1.5f,0),new Vector3(1,3,26),new Color(.13f,.17f,.2f));
            Surface("East wall",new Vector3(11,1.5f,0),new Vector3(1,3,26),new Color(.13f,.17f,.2f));
            Surface("Line of sight test pillar",new Vector3(5,1.4f,1),new Vector3(1.4f,2.8f,1.4f),new Color(.3f,.25f,.2f));
            Surface("Dodge collision test",new Vector3(-5,.7f,-2),new Vector3(2,1.4f,1.5f),new Color(.3f,.25f,.2f));
        }
        static void Surface(string name,Vector3 position,Vector3 size,Color color)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.layer=8;go.transform.position=position;go.transform.localScale=size;
            string path=Root+"/"+name.Replace(" ","")+".mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!material){material=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(material,path);}
            material.color=color;go.GetComponent<Renderer>().sharedMaterial=material;
        }
        static void Require(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
    }
}

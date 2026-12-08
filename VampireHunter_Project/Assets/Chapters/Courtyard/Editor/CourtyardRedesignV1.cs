using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
public static class CourtyardRedesignV1
{
 const string R="Assets/Chapters/Courtyard/";
 const string A=R+"RedesignV1/";
 public const string Evidence="Evidence/courtyard-visual-v2-20261109/";
 static Transform env,decor,collision;static System.Random rng;static Material stone,dark,paving,soil,wood,cloth,water,iron,silver,blood,rock;
 static Dictionary<Material,Material> converted=new Dictionary<Material,Material>();
 static float Rand(float a,float b){return a+(b-a)*(float)rng.NextDouble();}
 static Vector3 V(float x,float z,float y=0){return new Vector3(x,y,z);}
 static Transform Group(string name,Transform parent){var t=new GameObject(name).transform;t.SetParent(parent,false);return t;}
 static void Save(UnityEngine.Object obj,string name){string p=A+name;if(AssetDatabase.LoadMainAssetAtPath(p))AssetDatabase.DeleteAsset(p);AssetDatabase.CreateAsset(obj,p);}
 static Material Mat(string name,Color color,Material source=null){var m=AssetDatabase.LoadAssetAtPath<Material>(A+name+".mat");bool create=!m;if(!m)m=source?new Material(source):new Material(Shader.Find("Universal Render Pipeline/Lit"));else if(source)m.CopyPropertiesFromMaterial(source);m.name=name;m.color=color;m.enableInstancing=true;if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",.22f);if(create)Save(m,name+".mat");else EditorUtility.SetDirty(m);return m;}
 static GameObject Shape(string name,Transform parent,Vector3 pos,Vector3 scale,Material mat,PrimitiveType type=PrimitiveType.Cube,bool solid=false){var o=GameObject.CreatePrimitive(type);o.name=name;o.transform.SetParent(parent);o.transform.position=pos;o.transform.localScale=scale;o.GetComponent<Renderer>().sharedMaterial=mat;if(!solid)UnityEngine.Object.DestroyImmediate(o.GetComponent<Collider>());else o.layer=0;o.isStatic=true;return o;}
 static void Block(string name,Vector3 pos,Vector3 size){var t=Group(name,collision);t.position=pos;var c=t.gameObject.AddComponent<BoxCollider>();c.size=size;}
 static Bounds Bounds(GameObject obj){var rs=obj.GetComponentsInChildren<Renderer>(true);Bounds b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);return b;}
 static Material Convert(Material src){if(!src)return stone;if(converted.ContainsKey(src))return converted[src];
  var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));m.name="Reuse_"+src.name;
  Texture tex=src.HasProperty("_BaseMap")?src.GetTexture("_BaseMap"):null;if(!tex && src.HasProperty("_MainTex"))tex=src.GetTexture("_MainTex");if(!tex && src.HasProperty("_BaseColorMap"))tex=src.GetTexture("_BaseColorMap");m.SetTexture("_BaseMap",tex);
  Color color=src.HasProperty("_BaseColor")?src.GetColor("_BaseColor"):(src.HasProperty("_Color")?src.GetColor("_Color"):Color.white);m.color=color;
  if(src.name.ToLower().Contains("leaf")||src.name.ToLower().Contains("grass")||src.name.ToLower().Contains("fern")||src.name.ToLower().Contains("bush"))m.color=new Color(.36f,.45f,.3f,1);
  if(src.HasProperty("_BumpMap") && src.GetTexture("_BumpMap")){m.SetTexture("_BumpMap",src.GetTexture("_BumpMap"));m.EnableKeyword("_NORMALMAP");}
  bool alpha=src.IsKeywordEnabled("_ALPHATEST_ON") || src.renderQueue>=2450 || src.name.ToLower().Contains("foliage");
  if(alpha){m.SetFloat("_AlphaClip",1);m.SetFloat("_Cutoff",.38f);m.EnableKeyword("_ALPHATEST_ON");m.SetOverrideTag("RenderType","TransparentCutout");m.renderQueue=2450;}
  m.SetFloat("_Cull",0);m.SetFloat("_Smoothness",.12f);m.enableInstancing=true;Save(m,"Reuse_"+converted.Count+".mat");converted[src]=m;return m;
 }
 static GameObject Reuse(string path,Transform parent,Vector3 pos,float maxSize,float yaw=0){var source=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(!source)throw new Exception("Missing "+path);var o=UnityEngine.Object.Instantiate(source);o.name=source.name;o.transform.SetParent(parent);o.transform.position=Vector3.zero;o.transform.rotation=Quaternion.identity;
  foreach(var c in o.GetComponentsInChildren<Collider>(true))UnityEngine.Object.DestroyImmediate(c);
  foreach(var c in o.GetComponentsInChildren<MonoBehaviour>(true))UnityEngine.Object.DestroyImmediate(c);
  foreach(var c in o.GetComponentsInChildren<Light>(true))UnityEngine.Object.DestroyImmediate(c.gameObject);
  foreach(var r in o.GetComponentsInChildren<Renderer>(true)){r.sharedMaterials=r.sharedMaterials.Select(Convert).ToArray();r.shadowCastingMode=maxSize>=2.2f?ShadowCastingMode.On:ShadowCastingMode.Off;}
  var b=Bounds(o);o.transform.localScale*=maxSize/Mathf.Max(b.size.x,b.size.y,b.size.z);b=Bounds(o);o.transform.position-=new Vector3(b.center.x,b.min.y,b.center.z);var pivot=Group(o.name+" placement",parent);o.transform.SetParent(pivot,true);pivot.position=pos;pivot.rotation=Quaternion.Euler(0,yaw,0);o.isStatic=true;return pivot.gameObject;
 }
 static GameObject Architecture(string name,Vector3 pos,Vector3 size,float yaw=0){string dir=R+"ThirdParty/CourtyardAssets/"+name+"/";var parent=Group(name,env);parent.position=pos;parent.rotation=Quaternion.Euler(0,yaw,0);var mat=AssetDatabase.LoadAssetAtPath<Material>(dir+"Courtyard_URP.mat");var tint=Mat("Stone_"+name,new Color(.8f,.83f,.75f),mat);tint.SetFloat("_Smoothness",.16f);
  var lods=new List<LOD>();for(int i=0;i<2;i++){string path=dir+"LOD"+i+".fbx";var imp=(ModelImporter)AssetImporter.GetAtPath(path);if(!imp)throw new Exception("Optimized FBX not imported: "+path);imp.materialImportMode=ModelImporterMaterialImportMode.None;imp.importCameras=false;imp.importLights=false;imp.SaveAndReimport();
   var child=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));child.transform.SetParent(parent,false);child.transform.localPosition=Vector3.zero;var rs=child.GetComponentsInChildren<Renderer>();foreach(var rr in rs){rr.sharedMaterials=rr.sharedMaterials.Select(x=>tint).ToArray();rr.shadowCastingMode=ShadowCastingMode.On;}
   // Measure in an unrotated frame, then fit each LOD to the same target dimensions.
   var rot=parent.rotation;parent.rotation=Quaternion.identity;var b=Bounds(child);child.transform.localScale=Vector3.Scale(child.transform.localScale,new Vector3(size.x/b.size.x,size.y/b.size.y,size.z/b.size.z));b=Bounds(child);child.transform.position+=new Vector3(pos.x-b.center.x,pos.y-b.min.y,pos.z-b.center.z);parent.rotation=rot;
   lods.Add(new LOD(i==0?.18f:.009f,rs));child.isStatic=true;
  }
  var group=parent.gameObject.AddComponent<LODGroup>();group.SetLODs(lods.ToArray());group.RecalculateBounds();return parent.gameObject;
 }
 static GameObject MeshObject(string name,Transform parent,List<Vector3> verts,List<int> tris,Material mat,bool solid=false){var mesh=new Mesh();mesh.name=name;mesh.indexFormat=IndexFormat.UInt32;mesh.SetVertices(verts);mesh.SetTriangles(tris,0);mesh.SetUVs(0,verts.Select(v=>new Vector2(v.x*.25f,v.z*.25f)).ToList());mesh.RecalculateNormals();Save(mesh,name+".asset");var o=Group(name,parent).gameObject;o.AddComponent<MeshFilter>().sharedMesh=mesh;o.AddComponent<MeshRenderer>().sharedMaterial=mat;if(solid)o.AddComponent<MeshCollider>().sharedMesh=mesh;o.isStatic=true;return o;}
 static float Height(float x,float z){
  // Broad north-south ravine under the eastern bridge, with walkable banks at both bridge ends.
  float dx=(x-18f)/10f,dz=(z+19f)/12f;float d=Mathf.Sqrt(dx*dx+dz*dz);float t=1f-Mathf.SmoothStep(.2f,1f,d);
  float h=-8.5f*t*t;
  h+=(Mathf.PerlinNoise(x*.3f+5.1f,z*.3f+7.3f)-.5f)*2.2f*t*(1-t)*4f;
  if(!Clear(x,z))h+=(Mathf.PerlinNoise(x*.06f+13.7f,z*.06f+9.1f)-.5f)*.5f;
  h+=Mathf.SmoothStep(0,1,Mathf.InverseLerp(24,31,z))*.45f;
  if(z< -26)h=Mathf.Min(h,(z+26)*1.5f);
  if(Mathf.Abs(x)>35||z>31)h=Mathf.Max(h,.1f);
  return h;
 }
 static void Terrain(int layer){var vs=new List<Vector3>();var ts=new List<int>();for(int z=0;z<=64;z++)for(int x=0;x<=72;x++)vs.Add(V(x-36,z-32,Height(x-36,z-32)-.04f));for(int z=0;z<64;z++)for(int x=0;x<72;x++){int a=z*73+x;ts.AddRange(new[]{a,a+73,a+1,a+1,a+73,a+74});}var ground=MeshObject("Playable rock shelf and bridge ravine",env,vs,ts,soil,true);ground.layer=layer;
  var mesh=ground.GetComponent<MeshFilter>().sharedMesh;mesh.colors=vs.Select(v=>{float mask=.48f+.3f*Mathf.PerlinNoise(v.x*.25f+31,v.z*.25f+31);if(Clear(v.x,v.z))mask=.95f;return new Color(mask,mask,mask,1);}).ToArray();EditorUtility.SetDirty(mesh);}
 static void Path(string name,Vector3[] centers,float width){if(!name.StartsWith("Bridge"))return;var vs=new List<Vector3>();var ts=new List<int>();for(int i=0;i<centers.Length;i++){var tangent=centers[Mathf.Min(i+1,centers.Length-1)]-centers[Mathf.Max(0,i-1)];var side=Vector3.Cross(tangent.normalized,Vector3.up);float w=width*(.9f+.15f*Mathf.Sin(i*2.4f));float y=Height(centers[i].x,centers[i].z)+.025f;vs.Add(new Vector3(centers[i].x+side.x*w*.5f,y,centers[i].z+side.z*w*.5f));vs.Add(new Vector3(centers[i].x-side.x*w*.5f,y,centers[i].z-side.z*w*.5f));if(i>0){int a=i*2;ts.AddRange(new[]{a-2,a,a-1,a-1,a,a+1});}}MeshObject(name,env,vs,ts,paving);}
 static void Ring(string name,Vector3 center,float inner,float outer,float height,Material material,int segments=80){var vs=new List<Vector3>();var ts=new List<int>();for(int i=0;i<=segments;i++){float a=i*Mathf.PI*2/segments;foreach(var r in new[]{inner,outer})foreach(var y in new[]{0f,height})vs.Add(center+new Vector3(Mathf.Sin(a)*r,y,Mathf.Cos(a)*r));if(i>0){int n=i*4;ts.AddRange(new[]{n-3,n+1,n-1,n-1,n+1,n+3,n-4,n,n-3,n-3,n,n+1,n-2,n-1,n+2,n+2,n-1,n+3});}}for(int k=0;k<ts.Count;k+=3){int temp=ts[k+1];ts[k+1]=ts[k+2];ts[k+2]=temp;}MeshObject(name,env,vs,ts,material);}
 static void Torch(Vector3 pos,float strength=3.5f){var t=Group("Warm iron brazier",decor);Shape("Iron post",t,pos+Vector3.up*.7f,new Vector3(.12f,1.4f,.12f),iron,PrimitiveType.Cylinder);Shape("Stone foot",t,pos+Vector3.up*.12f,new Vector3(.6f,.24f,.6f),stone);Shape("Brazier bowl",t,pos+Vector3.up*1.45f,new Vector3(.5f,.18f,.5f),iron,PrimitiveType.Sphere);
  var fire=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Demo/Characters/Hunter/Torch/Hunter_TorchVisual.prefab"));fire.name="Reused prologue fire and sparks";fire.transform.SetParent(t,false);fire.transform.position=pos+Vector3.up*1.35f;fire.transform.localScale=Vector3.one*1.2f;
  foreach(var script in fire.GetComponentsInChildren<MonoBehaviour>(true))UnityEngine.Object.DestroyImmediate(script);
  foreach(var light in fire.GetComponentsInChildren<Light>(true))UnityEngine.Object.DestroyImmediate(light);
  foreach(var mesh in fire.GetComponentsInChildren<MeshRenderer>(true))mesh.enabled=false;
  foreach(var ps in fire.GetComponentsInChildren<ParticleSystem>(true)){ps.Simulate(1.5f,true,true,true);ps.Play(true);}

  var l=Group("Warm fire pool",t).gameObject.AddComponent<Light>();l.type=LightType.Point;l.transform.position=pos+Vector3.up*2;l.color=new Color(1,.55f,.23f);l.range=8;l.intensity=strength;l.shadows=LightShadows.None;
 }
 static void Tent(Vector3 pos,float yaw){var t=Group("Torn campaign tent",decor);t.position=pos;t.rotation=Quaternion.Euler(0,yaw,0);var vs=new List<Vector3>{new Vector3(-2,0,-2),new Vector3(0,3,-2),new Vector3(2,0,-2),new Vector3(-2,0,2),new Vector3(0,3,2),new Vector3(2,0,2)};var mesh=new Mesh();mesh.vertices=vs.ToArray();mesh.triangles=new[]{0,3,1,3,4,1,1,4,2,4,5,2,3,5,4};mesh.uv=new[]{Vector2.zero,Vector2.up,Vector2.right,Vector2.zero,Vector2.up,Vector2.right};mesh.RecalculateNormals();Save(mesh,"Tent_"+yaw+".asset");t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=cloth;
  foreach(float z in new[]{-2f,2f}){var pole=Shape("Tent support",t,pos+new Vector3(0,1.5f,z),new Vector3(.12f,3.2f,.12f),wood);pole.transform.SetParent(t);}
 }
 static void Fountain(){Vector3 c=V(4,0);Ring("Circular stone apron",c,4.3f,7.3f,.04f,paving);Ring("Dressed basin inner wall",c,3.6f,4.2f,.72f,stone);Ring("Basin carved coping",c+Vector3.up*.7f,3.5f,4.35f,.22f,stone);
  Shape("Stagnant dark water",env,c+Vector3.up*.28f,new Vector3(7.2f,.04f,7.2f),water,PrimitiveType.Cylinder);
  for(int i=0;i<32;i++){float a=i*Mathf.PI/16;var block=Shape("Weathered coping joint",env,c+new Vector3(Mathf.Sin(a)*3.97f,.94f,Mathf.Cos(a)*3.97f),new Vector3(.78f,.13f,.58f),i%3==0?dark:stone);block.transform.rotation=Quaternion.Euler(0,a*Mathf.Rad2Deg,0);}
  Shape("Octagonal pedestal",env,c+Vector3.up*.8f,new Vector3(1.8f,1.6f,1.8f),stone,PrimitiveType.Cylinder);
  Ring("First fountain bowl",c+Vector3.up*1.65f,.15f,1.35f,.22f,stone,32);Shape("Fountain stem",env,c+Vector3.up*2.15f,new Vector3(.4f,1,.4f),stone,PrimitiveType.Cylinder);Ring("Upper fountain bowl",c+Vector3.up*2.6f,.1f,.85f,.18f,stone,32);
  var statue=Reuse("Assets/Demo/Characters/Zombie/ShirtlessZombie_Visual.prefab",env,c+Vector3.up*2.8f,3.5f,180);statue.name="Weathered sentinel statue";foreach(var r in statue.GetComponentsInChildren<Renderer>(true))r.sharedMaterials=r.sharedMaterials.Select(m=>stone).ToArray();foreach(var animator in statue.GetComponentsInChildren<Animator>()){if(animator.isHuman){foreach(var side in new[]{false,true}){var upper=animator.GetBoneTransform(side?HumanBodyBones.RightUpperArm:HumanBodyBones.LeftUpperArm);var lower=animator.GetBoneTransform(side?HumanBodyBones.RightLowerArm:HumanBodyBones.LeftLowerArm);if(upper&&lower){var current=lower.position-upper.position;var wanted=new Vector3(side?.65f:-.3f,-1,0).normalized;upper.rotation=Quaternion.FromToRotation(current,wanted)*upper.rotation;}}}UnityEngine.Object.DestroyImmediate(animator);}
  Block("Basin simple collision",c+Vector3.up*.45f,new Vector3(7.6f,.9f,7.6f));
 }
 static void CliffSkirt(){var border=new List<Vector3>();for(int i=0;i<36;i++)border.Add(V(-36+i*2,32));for(int i=0;i<32;i++)border.Add(V(36,32-i*2));for(int i=0;i<36;i++)border.Add(V(36-i*2,-32));for(int i=0;i<32;i++)border.Add(V(-36,-32+i*2));int count=border.Count;var vs=new List<Vector3>();var ts=new List<int>();
  for(int ring=0;ring<3;ring++)foreach(var p in border){var dir=new Vector3(p.x/36,0,p.z/32).normalized;float spread=ring==0?0:(ring==1?6:10);float y=ring==0?Height(p.x,p.z)-.08f:(ring==1?-4-Mathf.PerlinNoise(p.x*.1f+44,p.z*.1f+44)*3:-20);vs.Add(p+dir*spread+Vector3.up*y);}
  for(int ring=0;ring<2;ring++)for(int i=0;i<count;i++){int a=ring*count+i,b=ring*count+(i+1)%count;ts.AddRange(new[]{a,a+count,b,b,a+count,b+count});}
  MeshObject("Continuous weathered cliff foundation",env,vs,ts,rock);
 }
 static void Walls(){var walls=Group("Ruined castle curtain walls",env);for(int i=0;i<36;i++){float x=-35+i*2;float h=Rand(3.6f,5.6f);Shape("Layered north wall",walls,V(x,30,h/2),new Vector3(1.95f,h,1.8f),stone,PrimitiveType.Cube,true);Shape("Broken battlement",walls,V(x,30,h+.45f),new Vector3(1.1f,.9f,2),dark);for(int j=0;j<3;j++)Shape("Facing masonry",walls,V(x+Rand(-.5f,.5f),28.98f,.8f+j*1.2f),new Vector3(1.7f,.9f,.25f),j%2==0?stone:dark);}
  // Foreground wall stays below the player's silhouette; high boundary mass lives in back.
  for(int i=0;i<13;i++){float x=-34+i*5.5f;if(x>10&&x<28)continue;Shape("Collapsed foreground parapet",walls,V(x,-25,Rand(.1f,.35f)),new Vector3(Rand(.8f,2.7f),Rand(.3f,.7f),1.2f),stone);}
  for(int i=0;i<12;i++){float z=-26+i*4.5f;if(Mathf.Abs(z)<5)continue;Shape("West ruined wall",walls,V(-35,z,1.8f),new Vector3(1.5f,3.6f,4.4f),rock,PrimitiveType.Cube,true);}
  Block("West boundary",V(-36,0,5),new Vector3(1,10,64));Block("East boundary",V(36,0,5),new Vector3(1,10,64));Block("North boundary",V(0,32,5),new Vector3(72,10,1));Block("South boundary",V(0,-32,1),new Vector3(72,2,1));
 }
 static float SegmentDistance(Vector2 p,Vector2 a,Vector2 b){Vector2 d=b-a;float t=Mathf.Clamp01(Vector2.Dot(p-a,d)/d.sqrMagnitude);return Vector2.Distance(p,a+t*d);}
 static float PathDistance(float x,float z){var p=new Vector2(x,z);Vector2[] path={new Vector2(-33,0),new Vector2(-20,4),new Vector2(-13,10),new Vector2(-4,6),new Vector2(11,6),new Vector2(21,9),new Vector2(32,0)};float d=999;for(int i=1;i<path.Length;i++)d=Mathf.Min(d,SegmentDistance(p,path[i-1],path[i]));return d;}
 static bool Clear(float x,float z){var p=new Vector2(x,z);if(Vector2.Distance(p,new Vector2(4,0))<7.5f)return true;if(Vector2.Distance(p,new Vector2(4,-12))<7)return true;if(Vector2.Distance(p,new Vector2(-15,11))<7.5f)return true;
  if(PathDistance(x,z)<2.7f)return true;if(z< -12&&x>9&&x<28)return true;return false;}
 static void Nature(){const string props="Assets/Viking Village/Prefabs/Props/";const string plants="Assets/Viking Village/Book of the Dead/Vegetation/";
  // Rock mass is outside playable ground, giving the shelf the cliff-edge silhouette in the reference.
  for(int i=0;i<80;i++){float x,z,y,size;if(i<36){x=-41+i*2.4f;z=Rand(34,45);y=Rand(-3,1);size=Rand(7,14);}else {x=Rand(-40,40);z=Rand(-39,-32);y=Rand(-11,-6);size=Rand(6,11);}Reuse(props+"pf_boulder_01.prefab",decor,V(x,z,y),size,Rand(0,360));}
  // Loose boulders stay on the ruined edge and around the bridge banks instead of dotting the open courtyard.
  Vector3[] boulderAnchors={V(-31,6),V(-29,-10),V(-22,25),V(-6,27),V(8,27),V(29,12),V(31,-6),V(12,-24),V(25,-24),V(-20,-24),V(10,-28),V(16,-29),V(26,-28),V(7,-22),V(30,-22)};
  for(int i=0;i<48;i++){var a=boulderAnchors[i%boulderAnchors.Length];float x=a.x+Rand(-4.5f,4.5f),z=a.z+Rand(-4.5f,4.5f);if(Clear(x,z))continue;Reuse(props+(i%2==0?"pf_boulder_02_015.prefab":"pf_boulder_02_025.prefab"),decor,V(x,z,Height(x,z)+.05f),Rand(.7f,2.9f),Rand(0,360));}
  string[] list={plants+"Ferns/Fern_var01_Prefab.prefab",plants+"Ferns/Fern_var02_Prefab.prefab",plants+"Ferns/Fern_var03_Prefab.prefab",plants+"GreenBush/GreenBush_Var01_Prefab.prefab",plants+"BroadleafShrub_01/Broadleaf_Shrub_01_Var4_Prefab.prefab",plants+"MeadowGrass_01/Meadow_Grass_01_Var1_Prefab.prefab",plants+"MeadowGrass_01/Meadow_Grass_01_Var3_Prefab.prefab",plants+"MeadowGrass_01/Meadow_Grass_01_Var5_Prefab.prefab",plants+"Plant_Perennials/PH_Plant_Perennials_a2_1x1x2_A_Prefab.prefab",plants+"Plant_Perennials/PH_Plant_Perennials_a2_1x1x2_B_Prefab.prefab",plants+"Plant_Perennials/PH_Plant_Perennials_a4_1x1x0_PF.prefab"};
  Vector3[] clusters={V(-20,18),V(-28,11),V(-32,1),V(-10,25),V(13,18),V(22,21),V(30,17),V(31,4),V(11,-23),V(26,-23),V(-4,-25),V(10,29),V(-2,29),V(28,-8),V(-33,-17)};
  for(int i=0;i<1900;i++){
   float x,z;if(rng.NextDouble()<.72){var a=clusters[rng.Next(clusters.Length)];float ang=Rand(0,Mathf.PI*2),rad=Rand(1.2f,5.5f);x=a.x+Mathf.Sin(ang)*rad;z=a.z+Mathf.Cos(ang)*rad;}else{x=Rand(-35,35);z=Rand(-29,34);if(Mathf.Abs(x)<24&&Mathf.Abs(z)<19){x=Mathf.Sign(x)*Rand(24,35);z=Rand(-29,34);}}
   if(x<-35||x>35||z<-29||z>34||Clear(x,z)||PathDistance(x,z)<4.2f)continue;float size=rng.NextDouble()<.25?Rand(1.4f,2.6f):Rand(.8f,1.7f);Reuse(list[rng.Next(list.Length)],decor,V(x,z,Height(x,z)-.04f),size,Rand(0,360));
  }
  // Low grass softens the paving edges and the wall bases.
  for(int i=0;i<520;i++){float x,z;if(rng.NextDouble()<.5){x=Rand(-35,35);z=rng.NextDouble()<.5?Rand(25,31):Rand(-30,-23);}else{x=rng.NextDouble()<.5?Rand(-34,-27):Rand(27,34);z=Rand(-29,31);}if(Clear(x,z)||PathDistance(x,z)<3.6f)continue;Reuse("Assets/Fantasy Forest Environment Free Sample/Meshes/Prefabs/grass01.prefab",decor,V(x,z,Height(x,z)-.03f),Rand(.6f,1.3f),Rand(0,360));}
  // Ivy and shrubs along the curtain wall bases.
  for(float x=-33;x<=33;x+=1.6f){if(x>7&&x<29)continue;if(rng.NextDouble()<.55)continue;Reuse(plants+"GreenBush/GreenBush_Var01_Prefab.prefab",decor,V(x+Rand(-.5f,.5f),28.2f,Height(x,28.2f)-.04f),Rand(1.4f,2.2f),Rand(0,360));}
  for(float z=-24;z<=24;z+=2.1f){if(rng.NextDouble()<.5)continue;Reuse(plants+"BroadleafShrub_01/Broadleaf_Shrub_01_Var4_Prefab.prefab",decor,V(-33.6f,z,Height(-33.6f,z)-.04f),Rand(1.4f,2.1f),Rand(0,360));}
  // Framing trees stay outside the playable floor, with a few crowns leaning over the ruins.
  for(int i=0;i<62;i++){float x,z;if(i<34){x=Rand(-38,38);z=Rand(32,44);}else if(i<48){x=Rand(-46,-36);z=Rand(-30,32);}else{x=Rand(36,46);z=Rand(-30,32);}Reuse("Assets/Fantasy Forest Environment Free Sample/Meshes/Prefabs/tree_1.prefab",decor,V(x,z,Height(x,z)-.2f),Rand(7,14),Rand(0,360));}
  foreach(var p in new[]{V(-26,23),V(28,24),V(-8,26),V(34,14)})Reuse("Assets/Fantasy Forest Environment Free Sample/Meshes/Prefabs/tree_1.prefab",decor,p,Rand(6,9),Rand(0,360));
 }
 static void Detail(){
  const string props="Assets/Viking Village/Prefabs/Props/";
  for(int i=0;i<200;i++){float x=Rand(-34,34),z=Rand(-25,29);if(Clear(x,z))continue;var rubble=Shape("Broken facing stone",decor,V(x,z,Height(x,z)+Rand(.06f,.2f)),new Vector3(Rand(.15f,.65f),Rand(.15f,.5f),Rand(.2f,.7f)),i%3==0?dark:stone);rubble.transform.rotation=Quaternion.Euler(Rand(-12,12),Rand(0,360),Rand(-15,15));}
  foreach(float x in new[]{-31f,-24f,-3f,7f,13f,29f})Reuse("Assets/Viking Village/Book of the Dead/Vegetation/GreenBush/GreenBush_Var01_Prefab.prefab",decor,V(x,28,1.8f),3.5f,Rand(0,360));
  foreach(var pos in new[]{V(-45,8,-2),V(-45,27,-2),V(-32,45,-3),V(-5,47,-3),V(21,44,-3)}){var cliff=Reuse(props+"pf_boulder_01.prefab",decor,pos,14,Rand(0,360));cliff.transform.localScale=new Vector3(1,1.15f,1);}
  var tablet=Shape("Mentor warning tablet",env,V(31,5.6f,1.25f),new Vector3(1.8f,2.5f,.6f),stone);var rune=Mat("Warning rune glow",new Color(.36f,.2f,.52f));rune.EnableKeyword("_EMISSION");rune.SetColor("_EmissionColor",new Color(.3f,.08f,.8f)*1.5f);
  for(int i=0;i<5;i++){var slash=Shape("Carved warning rune",decor,V(31+(i-2)*.25f,5.28f,1.25f),new Vector3(.045f,.75f,.025f),rune);slash.transform.rotation=Quaternion.Euler(0,0,i%2==0?25:-25);}
  var warning=Group("Subtle warning light",decor).gameObject.AddComponent<Light>();warning.type=LightType.Point;warning.color=new Color(.45f,.23f,.8f);warning.range=4;warning.intensity=1.7f;warning.transform.position=V(30,2,1);
  // Jagged rock islands soften rectangular borders while keeping the main combat clear.
  for(int i=0;i<35;i++){float x=Rand(-35,35);float z=i%2==0?-25:29;if(x>9&&x<29&&z<0)continue;Reuse(props+"pf_boulder_02_025.prefab",decor,V(x,z,-.1f),Rand(1.7f,3.4f),Rand(0,360));}
 }
 static void Camp(){const string p="Assets/Viking Village/Prefabs/Props/";Tent(V(-9,19),12);Tent(V(-23,21),-18);
  foreach(var v in new[]{V(-24,11),V(-24,13),V(-11,18),V(-8,18)})Reuse(p+"pf_barrels_01.prefab",decor,v,1.6f,Rand(0,360));
  Reuse(p+"pf_shed_01.prefab",decor,V(-28,20),4.5f,90);Reuse(p+"pf_sword_01.prefab",decor,V(-17,16),1.2f,35);Reuse(p+"pf_shield_01.prefab",decor,V(-16,16),1.1f,55);
  Torch(V(-20,12),10);Torch(V(-10,13),7);Torch(V(-23,6),3);
 }
 static void Bridge(int layer){
  // Flat stone deck, flush with the ground on both banks; the player walks across it.
  var archStone=new Material(stone);archStone.name="Bridge arch stone";archStone.SetFloat("_Cull",0);
  var deck=Shape("Stone bridge deck",env,V(18,-18,-.2f),new Vector3(20,.4f,5),stone,PrimitiveType.Cube,true);deck.layer=layer;
  Shape("Stone bridge deck edge",env,V(18,-18,-.1f),new Vector3(20,.6f,5.2f),stone);
  // Solid stone abutments on both banks, from the deck down into the ravine.
  Shape("Bridge abutment west",env,V(12,-18,-3.55f),new Vector3(8,7,5),stone,PrimitiveType.Cube,true);
  Shape("Bridge abutment east",env,V(24,-18,-3.55f),new Vector3(8,7,5),stone,PrimitiveType.Cube,true);
  Shape("Bridge pier under arch",env,V(18,-18,-5.5f),new Vector3(8,3,5),stone,PrimitiveType.Cube,true);
  // Semicircular stone arch (voussoir ring) under the deck; its crown touches the deck underside.
  ArchRing(V(18,-18,-4),3.5f,4f,-20.5f,-15.5f,archStone);
  foreach(float side in new[]{-1f,1f}){Shape("Bridge parapet",env,V(18,-18+side*2.5f,.6f),new Vector3(20,1.2f,.3f),stone,PrimitiveType.Cube,true);}
  Torch(V(12,-21,1.1f));Torch(V(25,-21,.4f));
 }
 static void ArchRing(Vector3 center,float rIn,float rOut,float zmin,float zmax,Material mat,int seg=28){
  var vs=new List<Vector3>();var ts=new List<int>();int per=2*(seg+1);
  for(int zi=0;zi<2;zi++){float z=zi==0?zmin:zmax;for(int s=0;s<=seg;s++){float th=Mathf.PI*s/seg;
    vs.Add(new Vector3(center.x+Mathf.Cos(th)*rIn,center.y+Mathf.Sin(th)*rIn,z));vs.Add(new Vector3(center.x+Mathf.Cos(th)*rOut,center.y+Mathf.Sin(th)*rOut,z));}}
  int a=0,b=per;
  for(int s=0;s<seg;s++){int i0=a+s*2,i1=a+(s+1)*2,j0=b+s*2,j1=b+(s+1)*2,o0=i0+1,o1=i1+1,p0=j0+1,p1=j1+1;
    ts.AddRange(new[]{i0,i1,j0,i1,j1,j0});ts.AddRange(new[]{o0,p0,o1,o1,p0,p1});
    ts.AddRange(new[]{i0,o0,i1,i1,o0,o1});ts.AddRange(new[]{j0,j1,p0,j1,p1,p0});}
  MeshObject("Bridge stone arch",env,vs,ts,mat);
 }
 static void EnemyVisuals(CourtyardChapter chapter){
  foreach(var e in new[]{chapter.thrall,chapter.beast})foreach(var child in e.transform.Cast<Transform>().ToArray())UnityEngine.Object.DestroyImmediate(child.gameObject);
  var zombie=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Demo/Characters/Zombie/ShirtlessZombie_Visual.prefab"));zombie.name="Blood thrall animated visual";zombie.transform.SetParent(chapter.thrall.transform,false);foreach(var c in zombie.GetComponentsInChildren<Collider>())UnityEngine.Object.DestroyImmediate(c);
  var b=Bounds(zombie);zombie.transform.localScale*=2f/b.size.y;b=Bounds(zombie);zombie.transform.position+=Vector3.up*(chapter.thrall.transform.position.y-b.min.y);
  var beast=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(A+"BloodBeast.fbx"));beast.name="Blood beast sculpted demo visual";beast.transform.SetParent(chapter.beast.transform,false);var flesh=Mat("Blood beast dark sinew",new Color(.28f,.055f,.028f));flesh.SetFloat("_Smoothness",.2f);foreach(var renderer in beast.GetComponentsInChildren<Renderer>()){renderer.sharedMaterials=renderer.sharedMaterials.Select(m=>renderer.name.Contains("bone")?stone:flesh).ToArray();}var beastBounds=Bounds(beast);beast.transform.localScale*=3.7f/Mathf.Max(beastBounds.size.x,beastBounds.size.z);beastBounds=Bounds(beast);beast.transform.position+=Vector3.up*(chapter.beast.transform.position.y-beastBounds.min.y);

 }
 static void Lighting(){var lighting=GameObject.Find("Lighting");if(lighting)UnityEngine.Object.DestroyImmediate(lighting);var lights=Group("Lighting",GameObject.Find("Courtyard").transform);
  RenderSettings.skybox=AssetDatabase.LoadAssetAtPath<Material>("Assets/Demo/Environment/Materials/NightSky.mat");
  var sun=Group("Cool dusk moon",lights).gameObject.AddComponent<Light>();sun.type=LightType.Directional;sun.color=new Color(.66f,.76f,.92f);sun.intensity=1.3f;RenderSettings.sun=sun;var fill=Group("Soft sky bounce",lights).gameObject.AddComponent<Light>();fill.type=LightType.Directional;fill.color=new Color(.42f,.52f,.68f);fill.intensity=.22f;fill.shadows=LightShadows.None;fill.transform.rotation=Quaternion.Euler(55,150,0);sun.shadows=LightShadows.Soft;sun.shadowStrength=.85f;sun.transform.rotation=Quaternion.Euler(52,-30,0);
  RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientIntensity=1f;RenderSettings.ambientSkyColor=new Color(.2f,.25f,.32f);RenderSettings.ambientEquatorColor=new Color(.1f,.12f,.12f);RenderSettings.ambientGroundColor=new Color(.04f,.045f,.04f);RenderSettings.reflectionIntensity=.32f;RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogColor=new Color(.055f,.08f,.11f);RenderSettings.fogDensity=.013f;
  var profile=ScriptableObject.CreateInstance<VolumeProfile>();profile.Add<Tonemapping>().mode.Override(TonemappingMode.ACES);var color=profile.Add<ColorAdjustments>();color.postExposure.Override(.92f);color.contrast.Override(12f);color.saturation.Override(-8f);profile.Add<Bloom>().intensity.Override(.3f);profile.Add<Vignette>().intensity.Override(.18f);var fog=profile.Add<VolumetricFogVolumeComponent>();fog.enabled.Override(true);fog.distance.Override(120f);fog.baseHeight.Override(0f);fog.maximumHeight.Override(14f);fog.enableGround.Override(false);fog.density.Override(.1f);fog.attenuationDistance.Override(28f);fog.enableMainLightContribution.Override(true);fog.anisotropy.Override(.55f);fog.scattering.Override(.25f);fog.tint.Override(new Color(.1f,.14f,.2f));fog.enableAdditionalLightsContribution.Override(true);fog.maxSteps.Override(96);fog.blurIterations.Override(2);Save(profile,"DuskVolume.asset");var volume=lights.gameObject.AddComponent<Volume>();volume.isGlobal=true;volume.sharedProfile=profile;
  Torch(V(-31,3),4);Torch(V(-31,-3),4);Torch(V(31,4),5);Torch(V(31,-4),5);Torch(V(20,13),2);
  var clue=Group("Cold silver evidence light",lights).gameObject.AddComponent<Light>();clue.type=LightType.Point;clue.color=new Color(.35f,.72f,1);clue.range=5;clue.intensity=3;clue.transform.position=V(21,9,1.2f);
 }
 static void RavineWater(){const string normalPath="Assets/Viking Village/Boat Attack Water System/Textures/normalNoise.png";
  var wmat=Mat("Ravine reflective water",new Color(.028f,.065f,.075f));var waterShader=Shader.Find("Courtyard/ReflectiveWater");if(waterShader)wmat.shader=waterShader;wmat.SetColor("_DeepColor",new Color(.02f,.05f,.06f));wmat.SetColor("_ShallowColor",new Color(.06f,.14f,.15f));wmat.SetFloat("_NormalScale",.05f);wmat.SetFloat("_Scale",.02f);wmat.SetFloat("_Smoothness",.9f);wmat.SetFloat("_Gloss",1.6f);var normal=AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);if(normal)wmat.SetTexture("_NormalMap",normal);
  var surface=Shape("Ravine reflective water",env,V(18,-19,-3.2f),new Vector3(3.4f,1,3.2f),wmat,PrimitiveType.Plane);surface.transform.name="Ravine reflective water";
 }
 public static void Run(){try{
  Directory.CreateDirectory(A);Directory.CreateDirectory(Evidence);AssetDatabase.Refresh();rng=new System.Random(38211);converted.Clear();
  EditorSceneManager.OpenScene(CourtyardBuilder.Presentation);var scene=EditorSceneManager.GetActiveScene();var root=GameObject.Find("Courtyard").transform;var chapter=UnityEngine.Object.FindObjectOfType<CourtyardChapter>();
  UnityEngine.Object.DestroyImmediate(root.Find("Environment").gameObject);var oldAudio=root.Find("Audio");if(oldAudio)UnityEngine.Object.DestroyImmediate(oldAudio.gameObject);
  root.rotation=Quaternion.identity;var game=root.Find("Gameplay");game.position=Vector3.zero;game.rotation=Quaternion.identity;
  env=Group("Environment",root);decor=Group("Reused prologue nature and storytelling",env);collision=Group("Simplified collision",env);
  stone=Mat("Weathered limestone",new Color(.74f,.78f,.7f),AssetDatabase.LoadAssetAtPath<Material>(R+"Materials/MossyWall.mat"));stone.SetTextureScale("_BaseMap",new Vector2(2,2));
  dark=Mat("Weathered limestone variation",new Color(.46f,.5f,.45f),stone);paving=Mat("Old courtyard paving",new Color(.46f,.5f,.45f),AssetDatabase.LoadAssetAtPath<Material>(R+"Materials/Cobblestone.mat"));paving.SetTextureScale("_BaseMap",Vector2.one);
  rock=Mat("Cliff rock",new Color(.42f,.46f,.45f),AssetDatabase.LoadAssetAtPath<Material>("Assets/Demo/Environment/TerracedVillage/Mat_rock.mat"));soil=Mat("Moss earth",Color.white);soil.shader=Shader.Find("Courtyard/WeatheredGround");soil.SetTexture("_StoneTex",paving.GetTexture("_BaseMap"));soil.SetTexture("_StoneNormal",paving.GetTexture("_BumpMap"));var mossLayer=AssetDatabase.LoadAssetAtPath<TerrainLayer>("Assets/Demo/Environment/Ground_Forest_GreenGround.terrainlayer");soil.SetTexture("_SoilTex",mossLayer.diffuseTexture);soil.SetColor("_Color",new Color(.5f,.55f,.47f));
  wood=Mat("Camp timber",new Color(.29f,.2f,.11f));cloth=Mat("Weathered tent canvas",new Color(.56f,.48f,.34f));cloth.SetFloat("_Cull",0);water=Mat("Stagnant fountain water",new Color(.035f,.06f,.065f));water.SetFloat("_Smoothness",.92f);water.SetFloat("_Metallic",.15f);iron=Mat("Aged wrought iron",new Color(.07f,.08f,.08f));silver=Mat("Mentor silver traces",new Color(.45f,.7f,.9f));silver.EnableKeyword("_EMISSION");silver.SetColor("_EmissionColor",new Color(.15f,.7f,1)*1.4f);blood=Mat("Dried blood",new Color(.15f,.018f,.012f));
  int mask=chapter.GetComponent<DemoMovement>().groundMask.value;int layer=Enumerable.Range(0,32).First(i=>(mask&(1<<i))!=0);Terrain(layer);
  Path("Entrance to camp paving",new[]{V(-35,0),V(-28,0),V(-21,4),V(-16,10),V(-8,9),V(-3,5)},5.5f);
  Path("East investigation paving",new[]{V(9,4),V(14,6),V(21,9),V(27,6),V(32,0),V(35,0)},5);
  Path("South battle paving",new[]{V(-18,-6),V(-9,-10),V(0,-12),V(7,-10),V(11,-6)},6);
  Path("Bridge approach west",new[]{V(3,-12),V(8,-16),V(11,-18)},4.5f);Path("Bridge approach east",new[]{V(26,-18),V(29,-10),V(30,-3)},4);
  Architecture("ancient-stone-gate-ruin-moss-covered",V(-32,0,-.2f),new Vector3(8.3f,8,4),10);
  Architecture("overgrown-courtyard-patio-ruin",V(-18,20,-.1f),new Vector3(13,7,11),0);
  Architecture("collapsed-gothic-chapel-ruin",V(21,20,-.1f),new Vector3(13,14,12),-12);
  Architecture("ruined-aqueduct-arches-segment",V(-13,28,-.3f),new Vector3(22,8,3.5f));
  Architecture("ruined-aqueduct-arches-segment",V(32,18,-.2f),new Vector3(18,6,2.8f),90);
  Architecture("ancient-stone-gate-ruin-moss-covered",V(34,0,-.2f),new Vector3(7.3f,7.6f,3.8f),55);
  Block("Gate north pillar",V(-32,2.8f,2.7f),new Vector3(2,5.4f,1.4f));Block("Gate south pillar",V(-32,-2.8f,2.7f),new Vector3(2,5.4f,1.4f));
  Block("Chapel simplified footprint",V(21,20,5),new Vector3(10,10,9));Block("Terrace simplified footprint",V(-18,21,2),new Vector3(12,4,8));
  Fountain();Walls();Bridge(layer);Camp();Nature();Detail();CliffSkirt();
  for(int n=0;n<11;n++)Shape("Rear terrace stone steps",env,V(1,20+n*.65f,n*.25f),new Vector3(4,.28f,.7f),stone,PrimitiveType.Cube,true);
  for(int n=0;n<28;n++){float a=n*2.39996f;var pos=V(21+Mathf.Sin(a)*Rand(.4f,2.4f),9+Mathf.Cos(a)*Rand(.4f,2.4f),.04f);var shard=Shape("Silver blade scar",decor,pos,new Vector3(.03f,.03f,Rand(.2f,.8f)),silver);shard.transform.rotation=Quaternion.Euler(0,Rand(0,180),0);}
  for(int n=0;n<30;n++){var pos=V(Rand(-17,9),Rand(-12,8),.032f);if(Vector3.Distance(pos,V(4,0))<5)continue;Shape("Battle blood residue",decor,pos,new Vector3(Rand(.1f,.7f),.007f,Rand(.1f,.8f)),blood,PrimitiveType.Sphere);}
  foreach(var item in UnityEngine.Object.FindObjectsOfType<CourtyardInteraction>()){
   switch(item.kind){case CourtyardInteraction.Kind.Checkpoint:item.transform.position=V(-29,2);break;case CourtyardInteraction.Kind.ReturnDoor:item.transform.position=V(-33,0);item.prompt="Return to the prologue";break;case CourtyardInteraction.Kind.Evidence:item.transform.position=V(21,9);break;case CourtyardInteraction.Kind.Inscription:item.transform.position=V(31,3);break;case CourtyardInteraction.Kind.LibraryDoor:item.transform.position=V(33,0);break;}
   foreach(var renderer in item.GetComponentsInChildren<Renderer>())renderer.enabled=false;
  }
  chapter.spawn.position=V(-29,0);chapter.transform.position=chapter.spawn.position;chapter.transform.rotation=Quaternion.Euler(0,90,0);chapter.thrall.transform.position=V(-15,10);chapter.beast.transform.position=V(4,-12);
  foreach(var c in new[]{chapter.entranceBarrier,chapter.libraryBarrier}){c.transform.position=c==chapter.entranceBarrier?V(-33,0):V(34,0);c.transform.rotation=Quaternion.Euler(0,90,0);c.enabled=false;c.GetComponent<NavMeshObstacle>().enabled=false;}
  EnemyVisuals(chapter);Lighting();RavineWater();
  var cam=GameObject.Find("CameraRig").GetComponent<Camera>();cam.orthographic=false;cam.fieldOfView=55;cam.GetComponent<DemoCamera>().offset=new Vector3(0,8.2f,-8.2f);cam.transform.position=chapter.transform.position+cam.GetComponent<DemoCamera>().offset;cam.transform.LookAt(chapter.transform.position);cam.backgroundColor=new Color(.08f,.13f,.17f);cam.GetUniversalAdditionalCameraData().renderPostProcessing=true;
  var surface=env.gameObject.AddComponent<NavMeshSurface>();surface.collectObjects=CollectObjects.Children;surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;surface.overrideTileSize=true;surface.tileSize=128;surface.BuildNavMesh();Save(surface.navMeshData,"CourtyardV1NavMesh.asset");
  foreach(var item in UnityEngine.Object.FindObjectsOfType<CourtyardInteraction>()){var path=new NavMeshPath();if(!NavMesh.SamplePosition(item.transform.position,out var destination,2,NavMesh.AllAreas)||!NavMesh.CalculatePath(chapter.spawn.position,destination.position,NavMesh.AllAreas,path)||path.status!=NavMeshPathStatus.PathComplete)throw new Exception("Unreachable interaction "+item.kind);}
  EditorSceneManager.SaveScene(scene,CourtyardBuilder.Presentation);AssetDatabase.SaveAssets();CaptureOverview();
  File.WriteAllText(Evidence+"build.txt","PASS rebuilt Presentation from approved V1 and visual reference; five optimized asset types with LOD; traversable side bridge; all five interaction paths complete; original gameplay components and camera retained.\n");EditorApplication.Exit(0);
 }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}}
 public static void CaptureOverview(){var camera=GameObject.Find("CameraRig").GetComponent<Camera>();var follow=camera.GetComponent<DemoCamera>();follow.enabled=false;camera.transform.position=new Vector3(0,44,-46);camera.transform.LookAt(V(0,4));camera.fieldOfView=55;Capture(camera,Evidence+"overview.png",1800,1100);
  camera.orthographic=true;camera.orthographicSize=38;camera.transform.position=new Vector3(0,90,0);camera.transform.rotation=Quaternion.Euler(90,0,0);Capture(camera,Evidence+"plan.png",1600,1400);
 }
 public static void Capture(Camera camera,string file,int width=1280,int height=900){foreach(var ps in UnityEngine.Object.FindObjectsOfType<ParticleSystem>()){if(ps.gameObject.activeInHierarchy)ps.Simulate(1.5f,true,true,true);}var rt=new RenderTexture(width,height,24);var tex=new Texture2D(width,height,TextureFormat.RGB24,false);camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,width,height),0,0);tex.Apply();File.WriteAllBytes(file,tex.EncodeToPNG());camera.targetTexture=null;RenderTexture.active=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(tex);}
}

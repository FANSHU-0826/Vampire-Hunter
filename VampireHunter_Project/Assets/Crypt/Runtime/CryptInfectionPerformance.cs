using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace VampireHunter.Crypt
{
    // Chapter-local additive acting. Bone poses use one captured basis, including while paused.
    [DefaultExecutionOrder(410)]
    public sealed class CryptInfectionPerformance:MonoBehaviour
    {
        struct Bone {public Transform transform;public Quaternion rotation;public Vector3 position;}
        readonly List<Bone> bones=new List<Bone>();
        Transform spine,chest,head,leftUpper,leftLower,leftHand,rightUpper,rightLower,rightHand;
        readonly List<LineRenderer> marks=new List<LineRenderer>();
        Material material;Light glow;float seconds;bool playing;
        public float Distress=>playing?Mathf.SmoothStep(0,1,Mathf.InverseLerp(3,4.5f,seconds))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(7,9.5f,seconds))):0;
        public bool Active=>playing;
        public void Begin(Animator animator,Material blood)
        {
            if(!animator || !animator.isHuman)return;
            // Interaction is a shared locomotion-capable clip. Keep the planted idle base
            // and author the infection on top, without changing the shared controller.
            GetComponent<HunterGameplayAnimator>()?.SetState("Idle");
            var combat=GetComponent<CryptCombatDriver>();
            if(combat)combat.Fighter.EvaluateVisual(0);else{animator.Play("Idle",0,0);animator.Update(0);}
            spine=animator.GetBoneTransform(HumanBodyBones.Spine);chest=animator.GetBoneTransform(HumanBodyBones.Chest);head=animator.GetBoneTransform(HumanBodyBones.Head);
            leftUpper=animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);leftLower=animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);leftHand=animator.GetBoneTransform(HumanBodyBones.LeftHand);
            rightUpper=animator.GetBoneTransform(HumanBodyBones.RightUpperArm);rightLower=animator.GetBoneTransform(HumanBodyBones.RightLowerArm);rightHand=animator.GetBoneTransform(HumanBodyBones.RightHand);
            bones.Clear();foreach(var bone in new[]{spine,chest,head,leftUpper,leftLower,leftHand,rightUpper,rightLower,rightHand})if(bone)bones.Add(new Bone{transform=bone,rotation=bone.localRotation,position=bone.localPosition});
            if(!material)
            {
                material=new Material(blood);material.SetColor("_BaseColor",new Color(1.2f,.025f,.035f,.9f));
                for(int i=0;i<4;i++){var line=new GameObject("Curse under the hunter's armor").AddComponent<LineRenderer>();line.transform.SetParent(transform,false);line.useWorldSpace=true;line.positionCount=7;line.widthMultiplier=i==0?.027f:.014f;line.sharedMaterial=material;line.numCornerVertices=3;line.shadowCastingMode=ShadowCastingMode.Off;line.receiveShadows=false;marks.Add(line);}
                glow=new GameObject("Blood beneath the left wrist").AddComponent<Light>();glow.transform.SetParent(transform,false);glow.color=new Color(.85f,.025f,.035f);glow.range=1.3f;glow.shadows=LightShadows.None;
            }
            seconds=0;playing=true;
        }
        public void Sample(float value){seconds=value;}
        void ResetBones(){foreach(var bone in bones)if(bone.transform){bone.transform.localPosition=bone.position;bone.transform.localRotation=bone.rotation;}}
        void LateUpdate()
        {
            if(!playing)return;
            float strength=Distress;
            if(strength>0)
            {
                ResetBones();float breath=Mathf.Sin(seconds*5)*1.8f*strength;
                if(spine)spine.rotation=Quaternion.AngleAxis(27*strength+breath,transform.right)*spine.rotation;
                if(chest)chest.rotation=Quaternion.AngleAxis(17*strength,transform.right)*chest.rotation;
                if(head)head.rotation=Quaternion.AngleAxis(12*strength,transform.right)*head.rotation;
                if(leftUpper)leftUpper.rotation=Quaternion.AngleAxis((8+Mathf.Sin(seconds*15)*1.2f)*strength,transform.right)*leftUpper.rotation;
                if(rightUpper && rightLower && rightHand && leftLower && leftHand)
                {
                    Vector3 target=Vector3.Lerp(leftLower.position,leftHand.position,.65f)+Vector3.up*.015f;
                    Reach(rightUpper,rightLower,rightHand,Vector3.Lerp(rightHand.position,target,strength),transform.right+transform.forward*.3f);
                    rightHand.rotation=Quaternion.Slerp(rightHand.rotation,leftHand.rotation,strength*.7f);
                }
            }
            float alpha=Mathf.InverseLerp(3.1f,4.4f,seconds)*(1-Mathf.InverseLerp(10.5f,12.8f,seconds));
            if(glow){glow.enabled=alpha>0;glow.intensity=alpha*(1.1f+.25f*Mathf.Sin(seconds*6));if(leftHand)glow.transform.position=leftHand.position;}
            foreach(var mark in marks)mark.enabled=alpha>0;
            if(leftLower && leftHand)
            {
                Vector3 start=leftLower.position,end=leftHand.position;Vector3 toward=Camera.main?(Camera.main.transform.position-(start+end)*.5f).normalized:transform.forward;
                for(int j=0;j<marks.Count;j++)for(int i=0;i<7;i++)
                {float t=i/6f;Vector3 point=Vector3.Lerp(start,end,j==0?t:Mathf.Lerp(.3f,.85f,t));point+=toward*.07f+transform.right*(j==0?Mathf.Sin(t*17)*.015f:(j-2)*.025f*t);marks[j].SetPosition(i,point);}
            }
            if(material)material.SetColor("_BaseColor",new Color(1.2f,.025f,.035f,alpha*.9f));
        }
        static void Reach(Transform upper,Transform lower,Transform hand,Vector3 target,Vector3 pole)
        {
            Vector3 root=upper.position;float a=Vector3.Distance(root,lower.position),b=Vector3.Distance(lower.position,hand.position);Vector3 delta=target-root;
            float distance=Mathf.Clamp(delta.magnitude,Mathf.Abs(a-b)+.005f,a+b-.005f);Vector3 direction=delta.normalized;
            if(direction.sqrMagnitude<.1f)return;
            float along=(a*a-b*b+distance*distance)/(2*distance);Vector3 side=Vector3.ProjectOnPlane(pole,direction).normalized;
            Vector3 elbow=root+direction*along+side*Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
            upper.rotation=Quaternion.FromToRotation(lower.position-root,elbow-root)*upper.rotation;
            lower.rotation=Quaternion.FromToRotation(hand.position-lower.position,target-lower.position)*lower.rotation;
        }
        public void End()
        {
            if(playing)ResetBones();playing=false;foreach(var mark in marks)if(mark)mark.enabled=false;if(glow)glow.enabled=false;
        }
        void OnDisable(){End();}
        void OnDestroy(){if(material)Destroy(material);}
    }
}

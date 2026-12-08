using UnityEngine;
public class VillagerGesture:MonoBehaviour {
 public Animator animator;public DemoInteractable interaction;public Transform player,trail,emblem,forestGoal,mentor;
 public float lowerSeconds=.45f,pauseSeconds=1.5f,raiseSeconds=.55f;
 public enum Pose{Clasp,Lowering,Waiting,Pointing,Returning,Rest}
 public Pose Current{get;private set;}public float LoweredAt{get;private set;}public float PointStartedAt{get;private set;}public Transform PointTarget{get;private set;}
 const float BriefPointSeconds = 1.15f;
 Transform pendingTarget;
 bool briefPoint, heldCastle, holdAfterPoint;
 float since,lowerFromClasp=1,lowerFromPoint;bool subscribed, inConversation;
 void OnEnable(){if(!animator)animator=GetComponent<Animator>();if(!interaction)interaction=GetComponentInParent<DemoInteractable>();if(interaction){interaction.Activated+=Interact;subscribed=true;}Current=Pose.Clasp;}
 void OnDisable(){if(subscribed&&interaction)interaction.Activated-=Interact;subscribed=false;}
 public void BeginConversation(bool testimonyComplete = false)
 {
     inConversation = true;
     FacePlayer();
     if (testimonyComplete && (heldCastle || holdAfterPoint)) return;
     Current = Pose.Clasp;
     PointTarget = pendingTarget = null;
     briefPoint = heldCastle = holdAfterPoint = false;
     if (testimonyComplete) PointToCastle(true);
 }

 public void EndConversation() => inConversation = false;

 public void Interact()
 {
     if (inConversation || Current == Pose.Lowering || Current == Pose.Waiting) return;
     StartGesture(ChooseTarget());
 }

 public void PointToCastle(bool hold)
 {
     Transform gate = player && player.TryGetComponent(out CourtyardRegionLink link) ? link.overlookExit : null;
     Transform target = gate ? gate : forestGoal;
     if (!target || heldCastle) return;
     if (hold && briefPoint)
     {
         holdAfterPoint = true;
         return;
     }
     if (briefPoint) return;
     heldCastle = hold;
     briefPoint = !hold;
     StartGesture(target);
 }

 void StartGesture(Transform target)
 {
     lowerFromClasp = ClaspWeight();
     lowerFromPoint = PointWeight();
     pendingTarget = target;
     Current = Pose.Lowering;
     since = Time.time;
 }

 void FacePlayer()
 {
     if (!player) return;
     Vector3 toward = Vector3.ProjectOnPlane(player.position - transform.position, Vector3.up);
     if (toward.sqrMagnitude > .01f) transform.rotation = Quaternion.LookRotation(toward);
 }

 Transform ChooseTarget(){var inv=player?player.GetComponent<DemoInvestigation>():null;var flow=player?player.GetComponent<DemoPrologueFlow>():null;if(inv&&!inv.HasTrail&&trail)return trail;if(inv&&!inv.HasEvidence&&emblem)return emblem;if(flow&&flow.Current==DemoPrologueFlow.Stage.MentorClue&&mentor)return mentor;return forestGoal?forestGoal:trail;}
 void Update(){
 if (inConversation) FacePlayer();
 else if (player) {
     var direction = Vector3.ProjectOnPlane(player.position - transform.position, Vector3.up);
     if (direction.sqrMagnitude < 144f && direction.sqrMagnitude > .01f)
         transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), 1 - Mathf.Exp(-Time.deltaTime * 5));
     if (direction.sqrMagnitude > 64f && Current == Pose.Pointing && !heldCastle && !briefPoint) Current = Pose.Clasp;
 }
 float elapsed = Time.time - since;
 if (Current == Pose.Lowering && elapsed >= lowerSeconds)
 {
     Current = Pose.Waiting;
     since = LoweredAt = Time.time;
 }
 else if (Current == Pose.Waiting && elapsed >= pauseSeconds)
 {
     Current = Pose.Pointing;
     PointTarget = pendingTarget;
     since = PointStartedAt = Time.time;
 }
 else if (Current == Pose.Pointing && briefPoint && elapsed >= raiseSeconds + BriefPointSeconds)
 {
     Current = Pose.Returning;
     since = Time.time;
 }
 else if (Current == Pose.Returning && elapsed >= lowerSeconds)
 {
     Current = Pose.Rest;
     PointTarget = pendingTarget = null;
     briefPoint = false;
     if (holdAfterPoint)
     {
         holdAfterPoint = false;
         PointToCastle(true);
     }
 }
 if(animator&&animator.layerCount>2){float clasp=ClaspWeight();animator.SetLayerWeight(1,clasp);animator.SetLayerWeight(2,PointWeight());}}
 float ClaspWeight()=>Current==Pose.Clasp?1:Current==Pose.Lowering?lowerFromClasp*(1-Mathf.SmoothStep(0,1,Mathf.Clamp01((Time.time-since)/lowerSeconds))):0;
 float PointWeight()=>Current==Pose.Lowering?lowerFromPoint*(1-Mathf.SmoothStep(0,1,Mathf.Clamp01((Time.time-since)/lowerSeconds))):Current==Pose.Returning?1-Mathf.SmoothStep(0,1,Mathf.Clamp01((Time.time-since)/lowerSeconds)):Current==Pose.Pointing?Mathf.SmoothStep(0,1,Mathf.Clamp01((Time.time-since)/raiseSeconds)):0;
 void OnAnimatorIK(int layer){if(layer!=0||!animator)return;float clasp=ClaspWeight(),point=PointWeight();var origin=transform.position;var rot=transform.rotation;float breath=Mathf.Sin(Time.time*1.6f)*.006f;Vector3 left=origin+rot*new Vector3(-.075f,1.31f+breath,.29f),right=origin+rot*new Vector3(.075f,1.31f+breath,.29f);Quaternion leftRot=rot*Quaternion.Euler(0,65,-70),rightRot=rot*Quaternion.Euler(0,-65,70);
 if(point>0&&PointTarget){var shoulder=animator.GetBoneTransform(HumanBodyBones.LeftUpperArm).position;var direction=PointTarget.position+Vector3.up*.8f-shoulder;direction.y=Mathf.Clamp(direction.y,-.15f,.2f);direction.Normalize();left=shoulder+direction*.59f;leftRot=Quaternion.LookRotation(direction,Vector3.up)*Quaternion.Euler(0,0,90);}
 SetHand(AvatarIKGoal.LeftHand,left,leftRot,Mathf.Max(clasp,point));SetHand(AvatarIKGoal.RightHand,right,rightRot,clasp);animator.SetIKHintPositionWeight(AvatarIKHint.LeftElbow,Mathf.Max(clasp,point)*.7f);animator.SetIKHintPosition(AvatarIKHint.LeftElbow,origin+rot*new Vector3(-.38f,1.02f,.1f));animator.SetIKHintPositionWeight(AvatarIKHint.RightElbow,clasp*.7f);animator.SetIKHintPosition(AvatarIKHint.RightElbow,origin+rot*new Vector3(.38f,1.02f,.1f));if(player){animator.SetLookAtWeight(.45f,.05f,.7f,.4f,.6f);animator.SetLookAtPosition(player.position+Vector3.up*1.55f);}}
 void LateUpdate(){if(Current!=Pose.Pointing||!PointTarget||!animator)return;var hand=animator.GetBoneTransform(HumanBodyBones.LeftHand);var first=animator.GetBoneTransform(HumanBodyBones.LeftIndexProximal);var last=animator.GetBoneTransform(HumanBodyBones.LeftIndexDistal);if(!hand||!first||!last)return;var d=PointTarget.position-hand.position;d.y=0;d.Normalize();var desired=Quaternion.FromToRotation(last.position-first.position,d)*hand.rotation;hand.rotation=Quaternion.Slerp(hand.rotation,desired,PointWeight());}
 void SetHand(AvatarIKGoal goal,Vector3 p,Quaternion r,float w){animator.SetIKPositionWeight(goal,w);animator.SetIKRotationWeight(goal,w);animator.SetIKPosition(goal,p);animator.SetIKRotation(goal,r);}
}

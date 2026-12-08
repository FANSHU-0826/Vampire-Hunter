using UnityEngine;

namespace VampireHunter.Crypt
{
    [DefaultExecutionOrder(350)]
    public sealed class CryptSurvivorPose : MonoBehaviour
    {
        public Animator animator;
        Transform spine,head;Quaternion spineRest,headRest;bool captured;
        void LateUpdate()
        {
            if(!animator || !animator.isHuman)return;
            if(!captured)
            {
                spine=animator.GetBoneTransform(HumanBodyBones.Spine);head=animator.GetBoneTransform(HumanBodyBones.Head);
                if(spine)spineRest=spine.localRotation;if(head)headRest=head.localRotation;captured=true;
            }
            // Fixed bases prevent additive rotation accumulating while the game clock is frozen.
            float breath=Mathf.Sin(Time.time*1.7f)*.8f;
            if(spine)spine.localRotation=spineRest*Quaternion.Euler(14+breath,0,5);
            if(head)head.localRotation=headRest*Quaternion.Euler(10,-10,5);
        }
    }
}

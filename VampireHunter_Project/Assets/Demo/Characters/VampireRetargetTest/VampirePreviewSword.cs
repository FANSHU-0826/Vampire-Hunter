using UnityEngine;

public sealed class VampirePreviewSword : MonoBehaviour
{
    public Animator animator;
    public GameObject sword;

    void LateUpdate()
    {
        var state = animator.IsInTransition(0)
            ? animator.GetNextAnimatorStateInfo(0)
            : animator.GetCurrentAnimatorStateInfo(0);
        float phase = state.normalizedTime;
        bool visible = state.IsName("Sword Combo") || state.IsName("Rifle Block") ||
            (state.IsName("Withdrawing Sword") && phase >= 0.38f) ||
            (state.IsName("Sheathing Sword") && phase < 0.81f);
        if (sword.activeSelf != visible)
            sword.SetActive(visible);
    }
}

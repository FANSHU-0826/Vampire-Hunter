using System;
using System.Collections;
using UnityEngine;

public sealed class CourtyardLibraryFacade : MonoBehaviour
{
    public Transform leftLeaf, rightLeaf;
    public BoxCollider lockedBarrier;
    public Light[] doorLamps;
    Coroutine openRoutine;
    bool animating;

    public void SetOpen(bool open)
    {
        if (open && animating) return;
        if (openRoutine != null) { StopCoroutine(openRoutine); openRoutine = null; }
        animating = false;
        if (leftLeaf) leftLeaf.localRotation = Quaternion.Euler(0, open ? 96 : 0, 0);
        if (rightLeaf) rightLeaf.localRotation = Quaternion.Euler(0, open ? -96 : 0, 0);
        if (doorLamps != null)
            foreach (var lamp in doorLamps) if (lamp) lamp.enabled = open;
    }

    public void AnimateOpen(float duration = 1.6f, Action onCompleted = null)
    {
        if (openRoutine != null) StopCoroutine(openRoutine);
        openRoutine = StartCoroutine(OpenSequence(duration, onCompleted));
    }

    IEnumerator OpenSequence(float duration, Action onCompleted)
    {
        animating = true;
        if (doorLamps != null)
            foreach (var lamp in doorLamps) if (lamp) lamp.enabled = true;

        Quaternion leftStart = leftLeaf ? leftLeaf.localRotation : Quaternion.identity;
        Quaternion rightStart = rightLeaf ? rightLeaf.localRotation : Quaternion.identity;
        Quaternion leftEnd = Quaternion.Euler(0, 96, 0);
        Quaternion rightEnd = Quaternion.Euler(0, -96, 0);

        float elapsed = 0f;
        float span = Mathf.Max(.2f, duration);
        while (elapsed < span)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / span));
            if (leftLeaf) leftLeaf.localRotation = Quaternion.Slerp(leftStart, leftEnd, t);
            if (rightLeaf) rightLeaf.localRotation = Quaternion.Slerp(rightStart, rightEnd, t);
            yield return null;
        }

        if (leftLeaf) leftLeaf.localRotation = leftEnd;
        if (rightLeaf) rightLeaf.localRotation = rightEnd;
        animating = false;
        openRoutine = null;
        onCompleted?.Invoke();
    }
}

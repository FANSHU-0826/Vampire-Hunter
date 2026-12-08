using UnityEngine;

public sealed class ZombiePackReview : MonoBehaviour
{
    public Animator animator;
    public Transform focus;
    public string[] motions;

    int selected;
    Vector2 scroll;

    public void ShowMotions()
    {
        scroll = GUILayout.BeginScrollView(scroll, GUILayout.Height(162));
        const int columns = 3;
        for (int i = 0; i < motions.Length; i += columns)
        {
            GUILayout.BeginHorizontal();
            for (int j = i; j < Mathf.Min(i + columns, motions.Length); j++)
            {
                var originalColor = GUI.backgroundColor;
                if (j == selected)
                    GUI.backgroundColor = new Color(.40f, .75f, .95f);
                if (GUILayout.Button(motions[j]))
                {
                    selected = j;
                    Replay();
                }
                GUI.backgroundColor = originalColor;
            }
            GUILayout.EndHorizontal();
        }
        GUILayout.EndScrollView();
    }

    public void Replay()
    {
        animator.Play(Animator.StringToHash("Base Layer." + motions[selected]), 0, 0f);
        if (animator.speed == 0f)
            animator.Update(0f);
    }
}

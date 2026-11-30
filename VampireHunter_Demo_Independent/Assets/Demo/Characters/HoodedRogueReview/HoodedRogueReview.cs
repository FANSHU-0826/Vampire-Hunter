using UnityEngine;

public sealed class HoodedRogueReview : MonoBehaviour
{
    public static readonly string[] States = { "Sword Combo", "Sword Block", "Idle", "Walk", "Run", "Sword Attack", "Roll", "Light Slash A", "Light Slash Recovery", "Sword Stance",
        "Mixamo Sword Combo", "Mixamo Sword Death", "Mixamo Draw Sword", "Mixamo Sheathe Sword" };
    public Animator actor;
    public Camera view;
    public Transform pivot;
    public ZombiePackReview zombieReview;

    bool focusZombie;

    int selected = 2;
    float yaw = 28f, pitch = 8f, distance = 3.6f;
    float speed = 1f;
    bool paused;

    void Start() => Select(selected);

    void Update()
    {
        for (int i = 0; !focusZombie && i < States.Length; i++)
        {
            if (Input.GetKeyDown(i >= 10 ? KeyCode.F1 + (i - 10) : i == 9 ? KeyCode.Alpha0 : KeyCode.Alpha1 + i))
                Select(i);
        }

        float orbit = (Input.GetKey(KeyCode.E) ? 1 : 0) - (Input.GetKey(KeyCode.Q) ? 1 : 0);
        yaw += orbit * 95f * Time.unscaledDeltaTime;
        if (Input.GetMouseButton(1))
        {
            yaw += Input.GetAxisRaw("Mouse X") * 7f;
            pitch = Mathf.Clamp(pitch - Input.GetAxisRaw("Mouse Y") * 6f, -25f, 65f);
        }
        distance = Mathf.Clamp(distance - Input.mouseScrollDelta.y * .22f, 1.65f, 6f);

        if (Input.GetKeyDown(KeyCode.Space))
            SetPaused(!paused);
        if (Input.GetKeyDown(KeyCode.R))
            Replay();
    }

    void LateUpdate()
    {
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0);
        var focus = focusZombie ? zombieReview.focus : pivot;
        view.transform.SetPositionAndRotation(focus.position + rotation * Vector3.back * distance, rotation);
    }

    void Select(int index)
    {
        selected = index;
        actor.Play(Animator.StringToHash("Base Layer." + States[index]), 0, 0);
        if (paused)
            actor.Update(0f);
    }

    void SetPaused(bool value)
    {
        paused = value;
        actor.speed = paused ? 0f : speed;
        if (zombieReview)
            zombieReview.animator.speed = actor.speed;
    }

    void OnGUI()
    {
        GUILayout.BeginArea(new Rect(24, 42, Mathf.Min(Screen.width - 48, 610), focusZombie ? 280 : 290), GUI.skin.box);
        GUILayout.Label("Animation Review");
        if (zombieReview)
        {
            GUILayout.BeginHorizontal();
            if (GUILayout.Toggle(!focusZombie, "Hooded Rogue", GUI.skin.button))
                focusZombie = false;
            if (GUILayout.Toggle(focusZombie, "Zombie", GUI.skin.button))
                focusZombie = true;
            GUILayout.EndHorizontal();
        }

        if (focusZombie)
            zombieReview.ShowMotions();
        else
            ShowHunterMotions();
        GUILayout.BeginHorizontal();
        if (GUILayout.Button(paused ? "Play" : "Pause")) SetPaused(!paused);
        if (GUILayout.Button("Replay")) Replay();
        if (GUILayout.Button(speed < 1f ? "0.25x" : "1x"))
        {
            speed = speed < 1f ? 1f : .25f;
            SetPaused(paused);
        }
        GUILayout.EndHorizontal();
        GUILayout.Label("Right-drag / Q E orbit   |   Scroll zoom   |   Space pause");
        GUILayout.EndArea();
    }

    void Replay()
    {
        if (focusZombie)
            zombieReview.Replay();
        else
            Select(selected);
    }

    void ShowHunterMotions()
    {
        GUILayout.Label("Base moves");
        GUILayout.BeginHorizontal();
        ActionButton(2, "3  Idle");
        ActionButton(3, "4  Walk");
        ActionButton(4, "5  Run");
        ActionButton(5, "6  Attack");
        ActionButton(6, "7  Roll");
        GUILayout.EndHorizontal();
        GUILayout.Label("Sword moves");
        GUILayout.BeginHorizontal();
        ActionButton(0, "1  Combo");
        ActionButton(1, "2  Block");
        ActionButton(7, "8  Light slash");
        ActionButton(8, "9  Recovery");
        ActionButton(9, "0  Sword stance");
        GUILayout.EndHorizontal();
        GUILayout.Label("New Mixamo clips");
        GUILayout.BeginHorizontal();
        ActionButton(10, "F1  Sword Combo");
        ActionButton(11, "F2  Sword Death");
        ActionButton(12, "F3  Draw Sword");
        ActionButton(13, "F4  Sheathe Sword");
        GUILayout.EndHorizontal();
    }

    void ActionButton(int index, string label)
    {
        Color previous = GUI.backgroundColor;
        if (index == selected)
            GUI.backgroundColor = new Color(.40f, .75f, .95f);
        if (GUILayout.Button(label))
            Select(index);
        GUI.backgroundColor = previous;
    }
}

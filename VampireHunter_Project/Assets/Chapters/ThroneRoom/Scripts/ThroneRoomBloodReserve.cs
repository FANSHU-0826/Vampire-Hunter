using UnityEngine;

namespace VampireHunter.Finale
{

public class ThroneRoomBloodReserve : MonoBehaviour
{
    public ThroneRoomPlayer player;
    public Transform visualRoot;
    public int restoreAmount = 15;
    public float respawnDelay = 16f;
    float timer;
    bool available = true;
    Renderer[] renderers;

    void Awake()
    {
        renderers = GetComponentsInChildren<Renderer>(true);
    }

    void Update()
    {
        if (visualRoot != null) visualRoot.Rotate(0f, 24f * Time.deltaTime, 0f, Space.Self);
        timer -= Time.deltaTime;
        if (!available && timer <= 0f)
        {
            available = true;
            SetVisible(true);
        }
        Vector3 reservePosition = transform.position;
        Vector3 playerPosition = player != null ? player.transform.position : Vector3.zero;
        reservePosition.y = 0f;
        playerPosition.y = 0f;
        if (available && player != null && Vector3.Distance(reservePosition, playerPosition) < 1.6f)
        {
            player.RefillBlood(restoreAmount);
            available = false;
            timer = respawnDelay;
            SetVisible(false);
        }
    }

    void SetVisible(bool visible)
    {
        if (renderers == null) return;
        foreach (Renderer renderer in renderers)
            if (renderer != null) renderer.enabled = visible;
    }
}
}

using UnityEngine;

namespace VampireHunter.Finale
{

public class ThroneRoomSilverBolt : MonoBehaviour
{
    TrailRenderer trail;
    Vector3 targetPosition;
    ThroneRoomBoss targetBoss;
    ThroneRoomDirector director;
    float damage;
    bool launched;
    Material boltMaterial;

    public void Launch(Vector3 start, Vector3 end, ThroneRoomBoss boss, ThroneRoomDirector owner, float hitDamage)
    {
        transform.position = start;
        targetPosition = end;
        targetBoss = boss;
        director = owner;
        damage = hitDamage;
        launched = true;
        Mesh silver=Resources.Load<Mesh>("Combat/HunterDagger");
        if(silver!=null)
        {
            GameObject dart=new GameObject("Thrown Silver Blade");
            dart.transform.SetParent(transform,false);
            dart.transform.localRotation=Quaternion.Euler(90f,0f,0f);
            dart.transform.localScale=Vector3.one*0.32f;
            dart.AddComponent<MeshFilter>().sharedMesh=silver;
            dart.AddComponent<MeshRenderer>().sharedMaterial=Resources.Load<Material>("Combat/HunterSteel");
            transform.rotation=Quaternion.LookRotation((end-start).normalized);
        }

        trail = gameObject.AddComponent<TrailRenderer>();
        trail.time = 0.095f;
        trail.startWidth = 0.035f;
        trail.endWidth = 0.006f;
        trail.minVertexDistance = 0.03f;
        trail.numCornerVertices = 3;
        trail.numCapVertices = 3;
        boltMaterial = new Material(Shader.Find("Sprites/Default"));
        trail.sharedMaterial = boltMaterial;
        trail.startColor = new Color(0.72f, 0.94f, 1f, 0.95f);
        trail.endColor = new Color(0.48f, 0.72f, 1f, 0f);
        Destroy(gameObject, 2f);
    }

    void OnDestroy(){if(boltMaterial!=null)Destroy(boltMaterial);}

    void Update()
    {
        if (!launched) return;
        transform.position = Vector3.MoveTowards(transform.position, targetPosition, 26f * Time.deltaTime);
        if ((transform.position - targetPosition).sqrMagnitude > 0.04f) return;

        if (targetBoss != null && targetBoss.IsAlive && targetBoss.CombatActive &&
            Vector3.Distance(targetBoss.transform.position, targetPosition) < 2.5f && targetBoss.TakeDamage(damage))
        {
            ThroneRoomCombatImpact.Spawn(targetPosition,true);
            ThroneRoomPlayer hunter=FindObjectOfType<ThroneRoomPlayer>();
            if(hunter!=null)hunter.GainBlood(3);
        }
        else if (director != null && targetBoss != null && targetBoss.IsAlive && targetBoss.CombatActive)
        {
            ThroneRoomCombatImpact.Spawn(targetPosition,false);
            director.ShowMessage("The silver bolt glances off. Wait for an opening.");
        }
        launched = false;
        Destroy(gameObject, trail != null ? trail.time : 0f);
    }
}
}

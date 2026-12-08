using UnityEngine;
using UnityEngine.AI;
// Composes existing DemoEnemy health/target selection; only the Beast uses a separate movement pattern.
[RequireComponent(typeof(DemoEnemy),typeof(NavMeshAgent))]
public sealed class CourtyardEnemyAttack : MonoBehaviour
{
    public event System.Action AttackStarted;
    public bool beast;
    public bool active;
    public bool Telegraphing => active && Time.time < releaseAt;
    public int AttacksResolved { get; private set; }
    DemoEnemy enemy; NavMeshAgent agent; DemoHealth player; Collider hitbox;
    const float HitRange = 1.75f;
    const float LungeSpeed = 9f;
    float releaseAt, readyAt,stunnedUntil;
    bool lunging; Vector3 aim; bool winding;
    void Awake() { enemy=GetComponent<DemoEnemy>(); agent=GetComponent<NavMeshAgent>(); hitbox=GetComponent<Collider>(); }
    void Start() { player=FindObjectOfType<DemoHealth>(); }
    void Update()
    {
        if(!active || !enemy.IsAlive || !player || player.IsDead || !agent.isOnNavMesh || DemoPauseMenu.BlocksInput || EvidenceInspection.IsOpen) return;
        if(Time.time<stunnedUntil){enemy.enabled=false;agent.ResetPath();return;}
        if(!beast){enemy.enabled=true;return;}
        enemy.enabled=false;
        if(winding)
        {
            if(Time.time < releaseAt) return;
            winding=false;
            AttacksResolved++;
            if(DemoMelee.CanReach(transform,player.transform,HitRange))
                player.TakeDamage(18,transform.position);
            else if(NavMesh.SamplePosition(aim,out var destination,.65f,agent.areaMask))
            {
                // A pounce travels in a straight line and ends at the first navigation boundary.
                Vector3 end=destination.position;
                if(agent.Raycast(end,out var edge))end=Vector3.MoveTowards(edge.position,agent.nextPosition,.20f);
                agent.speed=LungeSpeed;
                lunging=agent.SetDestination(end);
            }
            readyAt=Time.time+1.5f;
            return;
        }
        if(lunging && !agent.pathPending)
        {
            bool contact=DemoMelee.CanReach(transform,player.transform,HitRange);
            if(contact)
            {
                player.TakeDamage(18,transform.position);
                StopLunge();
            }
            else if(!agent.hasPath || agent.remainingDistance<=agent.stoppingDistance+.08f || Time.time>=readyAt)
                StopLunge();
        }
        if(Time.time<readyAt) return;

        if(DemoMelee.HorizontalDistance(transform,player.transform)<=10f)
        {
            StopLunge();
            aim=player.transform.position;
            winding=true;
            releaseAt=Time.time+.9f;
            AttackStarted?.Invoke();
        }
    }

    void StopLunge()
    {
        lunging=false;
        if(!agent || !agent.isOnNavMesh)return;
        agent.ResetPath();
        agent.speed=3.3f;
    }

    public void Stun(float seconds)
    {
        stunnedUntil=Time.time+seconds;
        winding=false;
        releaseAt=0;
        StopLunge();
    }

    public void ResetAttack()
    {
        active=false;
        winding=false;
        releaseAt=readyAt=stunnedUntil=0;
        StopLunge();
    }

    void OnGUI() {
        if(!active || !enemy || !enemy.IsAlive || !Camera.main) return;
        var bounds=hitbox.bounds;
        var anchor=new Vector3(bounds.center.x,bounds.max.y+.28f,bounds.center.z);
        var p=Camera.main.WorldToScreenPoint(anchor);
        if(p.z<=0) return;
        GUI.color=Telegraphing ? new Color(1,.65f,.25f) : Color.white;
        string name=Telegraphing ? "POUNCE — DODGE!" : (beast?"Blood Beast":"Blood Thrall");
        float width=GUI.skin.label.CalcSize(new GUIContent(name)).x+6;
        GUI.Label(new Rect(p.x-width*.5f,Screen.height-p.y-24,width,24),name);
        GUI.color=Color.white;
    }
}

using UnityEngine;
using UnityEngine.AI;

public class DemoEnemy : MonoBehaviour
{
    public int maxHealth = 30;
    public int Health { get; private set; }
    public bool IsAlive => Health > 0;
    public float detectionRange = 6f;
    public float attackRange = 1.6f;
    public float windup = .7f;
    public float cooldown = 1.5f;
    public bool PreparingAttack { get; private set; }
    internal VampireCombatTest.CombatFighter Combat { get; private set; }

    internal void BindCombat(VampireCombatTest.CombatFighter actor)
    {
        Combat = actor;
        maxHealth = Mathf.CeilToInt(actor.maxHealth);
        Health = maxHealth;
        Combat.ChapterHealthChanged += UpdateCombatHealth;
    }

    void UpdateCombatHealth(VampireCombatTest.CombatFighter fighter)
    {
        Health = Mathf.CeilToInt(fighter.health);
        Damaged?.Invoke();
        if (IsAlive) return;
        Died?.Invoke();
        if (!player) player = FindObjectOfType<DemoHealth>();
        if (player) player.ShowVictory();
    }

    internal void SetCombatActive(bool active)
    {
        if (!Combat) return;
        Combat.hasControl = active;
        Combat.body.enabled = active && IsAlive;
    }
    public event System.Action AttackStarted;
    public event System.Action Retried;
    public event System.Action Died;
    public event System.Action Damaged;
    NavMeshAgent agent;
    DemoHealth player;
    float attackAt;
    float nextAttack;
    void Awake() { if (!Combat) Health = maxHealth; }
    void Start() { agent = GetComponent<NavMeshAgent>(); player = FindObjectOfType<DemoHealth>(); }
    void Update()
    {
        if (Combat || GetComponent<IDemoEnemyHooks>() != null) return;
        if (DemoPauseMenu.BlocksInput || EvidenceInspection.IsOpen || Time.frameCount <= EvidenceInspection.BlockWorldInputThroughFrame) return;
        if (!IsAlive || !player || player.IsDead || !agent || !agent.isOnNavMesh) return;
        float distance = DemoMelee.HorizontalDistance(transform, player.transform);
        if (PreparingAttack)
        {
            if (Time.time >= attackAt)
            {
                PreparingAttack = false;
                if (DemoMelee.CanReach(transform, player.transform, attackRange)) player.TakeDamage(15,transform.position);
                nextAttack = Time.time + cooldown;
            }
            return;
        }
        if (DemoMelee.CanReach(transform, player.transform, attackRange))
        {
            agent.ResetPath();
            if (Time.time >= nextAttack) { PreparingAttack = true; attackAt = Time.time + windup; AttackStarted?.Invoke(); }
        }
        else if (distance <= detectionRange) agent.SetDestination(player.transform.position);
        else if (agent.hasPath) agent.ResetPath();
    }
    void OnGUI()
    {
        if (EvidenceInspection.IsOpen) return;
        DemoUiStyle.Apply();
        if (PreparingAttack) GUI.Label(new Rect(12, 125, 320, 25), "Incoming strike!");
    }
    public void TakeDamage(int amount)
    {
        var chapter = GetComponent<IDemoEnemyHooks>();
        if (chapter != null) { chapter.ReceiveBasicHit(amount); return; }
        if (Combat) { Combat.ChapterDamage(amount); return; }
        ApplyChapterDamage(amount, true);
    }

    public void ApplyChapterDamage(int amount, bool notifyVictory = false)
    {
        if (!IsAlive || amount <= 0) return;
        Health = Mathf.Max(0, Health - amount);
        Damaged?.Invoke();
        if (!IsAlive) { Died?.Invoke(); if (notifyVictory && player) player.ShowVictory(); gameObject.SetActive(false); }
    }
    public void ResetForRetry(Vector3 position)
    {
        Health = maxHealth;
        PreparingAttack = false;
        attackAt = 0; nextAttack = 0;
        if (!agent) agent = GetComponent<NavMeshAgent>();
        if (agent && agent.isOnNavMesh) { agent.ResetPath(); agent.Warp(position); }
        if (Combat)
        {
            Combat.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            Combat.ResetChapterActor(Health);
        }
        Retried?.Invoke();
    }
}

using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;

// Standalone prototype: click navigation and WASD share one movement agent.
[RequireComponent(typeof(NavMeshAgent))]
public class DemoMovement : MonoBehaviour
{
    public Camera viewCamera;
    public LayerMask groundMask;
    DemoCamera follow;
    bool storyOnly;
    internal VampireCombatTest.FormalCombat Combat;
    public bool UsesChapterCombat => Combat;
    public bool UsesOrbitControls => follow && follow.orbit;
    public bool MouseLookActive => UsesOrbitControls && follow.MouseLookActive;
    public float speed = 4f;
    // Room 01 traversal test. Restore this to 1 to use the original serialized speeds.
    const float TestMoveSpeedMultiplier = 2f;
    public float EffectiveMoveSpeed => speed * TestMoveSpeedMultiplier;
    NavMeshAgent agent;
    NavMeshPath pursuitPath;
    bool wasManual;
    DemoInteractable interaction;
    DemoEnemy enemy;
    bool chaseEnemy;
    float nextAttack, nextPursuit;
    public float attackRange = 2f;
    public float attackInterval = .7f;
    public float dodgeDistance = 2.5f;
    public float dodgeDuration = .25f;
    public float dodgeInvulnerability = .15f;
    public float dodgeCooldown = 1f;
    float dodgeEnd;
    float invulnerableEnd;
    float dodgeReady;
    Vector3 dodgeDirection;
    public bool IsDodging => Combat ? Combat.Hunter.State == VampireCombatTest.CombatState.Roll : Time.time < dodgeEnd;
    public bool IsInvulnerable => Combat ? Combat.Hunter.IsInvulnerable : Time.time < invulnerableEnd;
    public DemoEnemy Target => enemy;
    public event System.Action<string> NavigationFailed;

    public bool CanHitTarget(DemoEnemy target)
    {
        if (!target || !target.IsAlive || Vector3.Distance(transform.position, target.transform.position) > attackRange)
            return false;
        return !Physics.Linecast(transform.position + Vector3.up, target.transform.position + Vector3.up * .4f, out var hit)
               || hit.collider.GetComponentInParent<DemoEnemy>() == target;
    }
    public string message = "Left-click to move; WASD takes over.";

    void Awake() { storyOnly = TryGetComponent(out CourtyardChapter courtyard) && courtyard.StoryOnly; agent = GetComponent<NavMeshAgent>(); agent.speed = EffectiveMoveSpeed; pursuitPath = new NavMeshPath(); }
    void Start() { if (viewCamera) follow = viewCamera.GetComponent<DemoCamera>(); }
    void Update()
    {
        if (Combat) return;
        if (CourtyardPresentation.BlocksInput || FieldNotesJournal.BlocksInput || PrologueNarrative.BlocksInput || EvidenceInspection.IsOpen || Time.frameCount <= EvidenceInspection.BlockWorldInputThroughFrame) return;
        var health = GetComponent<DemoHealth>();
        if (health && health.IsDead) { if (agent.isOnNavMesh && agent.hasPath) agent.ResetPath(); return; }
        if (!agent.isOnNavMesh) { message = "No footing beyond this edge."; return; }
        Vector3 input = new Vector3(Input.GetAxisRaw("Horizontal"), 0, Input.GetAxisRaw("Vertical"));
        Vector3 forward = Vector3.ProjectOnPlane(viewCamera.transform.forward, Vector3.up).normalized;
        Vector3 right = Vector3.ProjectOnPlane(viewCamera.transform.right, Vector3.up).normalized;
        if (!IsDodging && Input.GetKeyDown(KeyCode.Space))
        {
            Vector3 requested = (right * input.x + forward * input.z).normalized;
            TryDodge(requested.sqrMagnitude > .01f ? requested : transform.forward);
        }
        if (IsDodging)
        {
            Vector3 step = dodgeDirection * (dodgeDistance / Mathf.Max(.01f, dodgeDuration)) * Time.deltaTime;
            if (NavMesh.Raycast(transform.position, transform.position + step, out var edge, NavMesh.AllAreas))
                step = edge.position - transform.position;
            agent.Move(step);
            return;
        }
        if (UsesOrbitControls)
        {
            Vector3 move = (right * input.x + forward * input.z).normalized;
            if (move.sqrMagnitude > .01f)
            {
                agent.Move(move * EffectiveMoveSpeed * Time.deltaTime);
                if (Time.time >= nextAttack - attackInterval + .18f)
                    transform.rotation = Quaternion.LookRotation(move);
            }
            if (MouseLookActive && Input.GetMouseButtonDown(0) && WorldPointerAvailable())
                TrySwing(move.sqrMagnitude > .01f ? move : forward);
            return;
        }
        if (input.sqrMagnitude > .01f)
        {
            if (!wasManual) TakeManualControl();
            wasManual = true;
            Vector3 move = (right * input.x + forward * input.z).normalized;
            agent.Move(move * EffectiveMoveSpeed * Time.deltaTime);
            if (move.sqrMagnitude > .001f) transform.rotation = Quaternion.LookRotation(move);
            return;
        }
        wasManual = false;
        if (enemy && enemy.IsAlive)
        {
            if (DemoMelee.CanReach(transform, enemy.transform, attackRange))
            {
                if (agent.hasPath || agent.pathPending) agent.ResetPath();
                if (Time.time >= nextAttack)
                {
                    Vector3 facing = enemy.transform.position - transform.position;
                    facing.y = 0;
                    if (facing.sqrMagnitude > .01f) transform.rotation = Quaternion.LookRotation(facing);
                    enemy.TakeDamage(10);
                    nextAttack = Time.time + attackInterval;
                    message = enemy.IsAlive ? "Engaging." : "Target down.";
                }
            }
            else if (chaseEnemy && !agent.pathPending && Time.time >= nextPursuit)
            {
                nextPursuit = Time.time + .2f;
                if (NavMesh.SamplePosition(enemy.transform.position, out var enemyPoint, 2f, agent.areaMask) &&
                    agent.CalculatePath(enemyPoint.position, pursuitPath) && pursuitPath.status == NavMeshPathStatus.PathComplete)
                    agent.SetPath(pursuitPath);
            }
        }
        if (interaction && !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + .2f)
        {
            if (Vector3.Distance(transform.position, interaction.transform.position) <= interaction.range)
                message = interaction.Activate();
            else message = "Cannot reach that spot.";
            interaction = null;
            agent.ResetPath();
        }
        var investigation = GetComponent<DemoInvestigation>();
        if (Input.GetMouseButtonDown(0) && (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject())
            && (!investigation || !investigation.BlocksWorldClick(Input.mousePosition)))
        {
            interaction = null;
            if (Physics.Raycast(viewCamera.ScreenPointToRay(Input.mousePosition), out var objectHit, 200f))
            {
                var selectedEnemy = objectHit.collider.GetComponentInParent<DemoEnemy>();
                if (selectedEnemy && selectedEnemy.IsAlive) { SelectEnemy(selectedEnemy); return; }
                var selected = objectHit.collider.GetComponent<DemoInteractable>();
                if (selected) { BeginInteraction(selected); return; }
            }
            enemy = null; chaseEnemy = false;
            if (Physics.Raycast(viewCamera.ScreenPointToRay(Input.mousePosition), out var hit, 200f, groundMask))
            {
                var path = new NavMeshPath();
                if (NavMesh.SamplePosition(hit.point, out var target, .5f, NavMesh.AllAreas) &&
                    agent.CalculatePath(target.position, path) && path.status == NavMeshPathStatus.PathComplete)
                { agent.SetPath(path); message = "Moving."; }
                else { agent.ResetPath(); message = "No clear path there."; }
            }
        }
    }
    public bool TryWorldClick(Vector2 point, bool pointerOverUi)
    {
        if (!isActiveAndEnabled || !viewCamera || pointerOverUi || !agent.isOnNavMesh ||
            DemoGameplayGate.InputBlocked || GetComponent<IDemoChapterHooks>()?.BlocksWorldClick(point) == true)
            return false;
        var ray = viewCamera.ScreenPointToRay(point);
        if (Physics.Raycast(ray, out var hit, 200f))
        {
            var target = hit.collider.GetComponentInParent<DemoEnemy>();
            if (target && target.IsAlive) { SelectEnemy(target); return true; }
            var interactable = hit.collider.GetComponentInParent<DemoInteractable>();
            if (interactable) { BeginInteraction(interactable); return true; }
        }
        if (Physics.Raycast(ray, out hit, 200f, groundMask) &&
            NavMesh.SamplePosition(hit.point, out var floor, .5f, NavMesh.AllAreas) &&
            agent.CalculatePath(floor.position, pursuitPath) && pursuitPath.status == NavMeshPathStatus.PathComplete)
        {
            TakeManualControl();
            agent.SetPath(pursuitPath);
            return true;
        }
        NavigationFailed?.Invoke("No clear route.");
        return false;
    }

    internal bool WorldPointerAvailable()
    {
        if (Cursor.lockState != CursorLockMode.Locked && EventSystem.current && EventSystem.current.IsPointerOverGameObject())
            return false;
        var investigation = GetComponent<DemoInvestigation>();
        return Cursor.lockState == CursorLockMode.Locked || !investigation || !investigation.BlocksWorldClick(Input.mousePosition);
    }

    DemoEnemy[] cachedEnemies;
    DemoEnemy[] Enemies => cachedEnemies ?? (cachedEnemies = FindObjectsOfType<DemoEnemy>(true));

    public bool TrySwing(Vector3 facing)
    {
        if (Combat) return Combat.Hunter.Request(VampireCombatTest.CombatCommand.Light);
        if (storyOnly) return false;
        if (!UsesOrbitControls || follow.OrbitInputBlocked || !isActiveAndEnabled || IsDodging ||
            !agent.isOnNavMesh || Time.time < nextAttack || GetComponent<DemoHealth>().IsDead) return false;
        facing.y = 0f;
        if (facing.sqrMagnitude < .01f) return false;
        facing.Normalize();
        TakeManualControl();
        enemy = null;
        transform.rotation = Quaternion.LookRotation(facing);
        nextAttack = Time.time + attackInterval;
        DemoEnemy hit = null;
        float nearest = float.PositiveInfinity;
        foreach (var candidate in Enemies)
        {
            if (!candidate || !candidate.gameObject.activeInHierarchy || !candidate.IsAlive) continue;
            var encounter = candidate.GetComponent<CourtyardEnemyAttack>();
            if (encounter && !encounter.active) continue;
            Vector3 direction = candidate.transform.position - transform.position;
            direction.y = 0f;
            float distance = direction.sqrMagnitude;
            if (distance >= nearest || (distance > .01f && Vector3.Dot(facing, direction.normalized) < .42f) ||
                !DemoMelee.CanReach(transform, candidate.transform, attackRange)) continue;
            nearest = distance;
            hit = candidate;
        }
        if (hit) hit.TakeDamage(10);
        message = hit ? "Hit." : "Missed.";
        return true;
    }

    public bool TryDodge(Vector3 direction)
    {
        if (Combat)
        {
            Combat.Hunter.moveInput = direction.normalized;
            return Combat.Hunter.Request(VampireCombatTest.CombatCommand.Roll);
        }
        if (storyOnly) return false;
        if (EvidenceInspection.IsOpen) return false;
        var health = GetComponent<DemoHealth>();
        if (!agent || !agent.isOnNavMesh || (health && health.IsDead) || IsDodging || Time.time < dodgeReady) return false;
        direction.y = 0;
        if (direction.sqrMagnitude < .01f) return false;
        TakeManualControl();
        dodgeDirection = direction.normalized;
        transform.rotation = Quaternion.LookRotation(dodgeDirection);
        dodgeEnd = Time.time + dodgeDuration;
        invulnerableEnd = Time.time + Mathf.Min(dodgeInvulnerability, dodgeDuration);
        dodgeReady = Time.time + dodgeCooldown;
        message = "Dodged.";
        return true;
    }
    public void TakeManualControl()
    {
        if (agent && agent.isOnNavMesh) agent.ResetPath();
        interaction = null;
        chaseEnemy = false;
    }
    public void ResetAfterFailure()
    {
        TakeManualControl();
        enemy = null;
        dodgeEnd = 0; invulnerableEnd = 0; dodgeReady = 0; nextAttack = 0; wasManual = false;
        message = "Checkpoint reached.";
    }
    public void SelectEnemy(DemoEnemy selected)
    {
        interaction = null;
        enemy = selected;
        chaseEnemy = selected && selected.IsAlive;
        nextPursuit = 0;
        if (agent.isOnNavMesh) agent.ResetPath();
        message = "Target marked.";
    }
    public void BeginInteraction(DemoInteractable selected)
    {
        if (EvidenceInspection.IsOpen) return;
        if (!selected || !agent.isOnNavMesh) return;
        enemy = null; chaseEnemy = false;
        var path = new NavMeshPath();
        if (NavMesh.SamplePosition(selected.transform.position, out var target, selected.range, NavMesh.AllAreas) &&
            agent.CalculatePath(target.position, path) && path.status == NavMeshPathStatus.PathComplete)
        {
            interaction = selected;
            agent.SetPath(path);
            message = "Walking over...";
        }
        else { interaction = null; agent.ResetPath(); message = "Cannot reach that spot."; }
    }
    void OnGUI()
    {
        if (EvidenceInspection.IsOpen) return;
        DemoUiStyle.Apply();
        // Narrative feedback is presented by the chapter UI.
    }
}

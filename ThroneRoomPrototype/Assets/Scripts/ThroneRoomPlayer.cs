using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class ThroneRoomPlayer : MonoBehaviour
{
    public float moveSpeed = 4.4f;
    public float dodgeSpeed = 8.5f;
    public float dodgeDuration = 0.28f;
    public float bloodDashDistance = 7.5f;
    public float attackRange = 1.9f;
    public float attackDamage = 16f;
    public int maxHealth = 100;
    public int maxBlood = 60;
    public int health = 100;
    public int blood = 40;

    public ThroneRoomDirector director;
    public ThroneRoomBoss boss;
    public Transform cameraTransform;

    CharacterController controller;
    ThroneRoomPresentation presentationPose;
    Vector3 clickDestination;
    bool clickMoveActive;
    float attackCooldown;
    float rangedCooldown;
    int attackSequence;
    int lastMeleeSequence = -1, bufferedSequence = -1;
    float parryUntil = -1f, nextParry;
    float dodgeTimer;
    float dodgeCooldown;
    Vector3 dodgeDirection;
    Vector3 hitRecoilDirection;
    float hitRecoilStarted = -10f;
    float hitRecoilDistance;
    float invulnerableTimer;
    float bloodBurstCooldown;
    float counterEffectsUntil;
    int counterEffectsLeft;
    Vector3 previousManual, manualVelocity;
    Vector3 facing = Vector3.forward;
    const float DeflectArc = 75f;
    const float MeleeArc = 80f;
    Quaternion actionTurnStart, actionTurnTarget;
    float actionTurnStarted, actionTurnDuration;
    bool actionTurnUsesRealTime;
    int turningSequence = -1;
    int touchTapFingerId = -1;
    Vector2 touchTapStart;

    public bool IsInvulnerable => invulnerableTimer > 0f;
    public Vector3 Facing => facing;
    public bool IsDodging => dodgeTimer>0;
    ThroneRoomCamera duelCamera;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        presentationPose=GetComponent<ThroneRoomPresentation>();
    }

    void Start()
    {
        if (director == null) director = FindObjectOfType<ThroneRoomDirector>();
        if (boss == null) boss = FindObjectOfType<ThroneRoomBoss>();
        if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
        if(cameraTransform!=null)duelCamera=cameraTransform.GetComponent<ThroneRoomCamera>();
        health = maxHealth;

        AttachHeldTorchToHand();
    }

    void AttachHeldTorchToHand()
    {
        Transform[] children = GetComponentsInChildren<Transform>(true);
        Transform torch = null;
        foreach (Transform child in children)
        {
            if (child.name == "Hunter Handheld Torch") torch = child;
        }

        if (torch == null) return;

        // This imported rig's hand bone is offset from its rendered model and
        // has a very large scale. Follow the player root at the authored hand
        // position so the torch stays beside the hand instead of flying away.
        torch.SetParent(transform, false);
        torch.localScale = Vector3.one;
        torch.localPosition = new Vector3(-0.38f, 0.98f, 0.16f);
        torch.localRotation = Quaternion.Euler(0f, 0f, -12f);

        foreach (ParticleSystem particles in torch.GetComponentsInChildren<ParticleSystem>(true))
        {
            string effectName = particles.gameObject.name.ToLowerInvariant();
            if (effectName.Contains("smoke") || effectName.Contains("spark"))
            {
                particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                particles.gameObject.SetActive(false);
                continue;
            }

            ParticleSystem.MainModule main = particles.main;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.prewarm = false;
            main.startDelay = 0f;
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            particles.Play(true);
        }
    }

    void Update()
    {
        if(director!=null && director.InteractionLocksPlayer)return;
        float dt = Time.deltaTime;
        attackCooldown -= dt;
        rangedCooldown -= dt;
        bloodBurstCooldown -= dt;
        dodgeCooldown -= dt;
        invulnerableTimer -= dt;

        Vector3 manual = new Vector3(Input.GetAxisRaw("Horizontal"), 0f, Input.GetAxisRaw("Vertical"));
        bool manualMove = manual.sqrMagnitude > 0.02f;
        if (duelCamera != null && manualMove && Vector3.Dot(previousManual, manual) <= 0f)
            duelCamera.AlignMovementToView();
        previousManual = manual;
        float hitAge = Time.time - hitRecoilStarted;
        bool staggering = hitAge - dt < 0.22f;
        if (staggering || dodgeTimer > 0f) manualVelocity = Vector3.zero;
        if (staggering)
        {
            float moved = Mathf.SmoothStep(0f, 1f, hitAge / 0.22f);
            float previous = Mathf.SmoothStep(0f, 1f, (hitAge - dt) / 0.22f);
            controller.Move(hitRecoilDirection * (hitRecoilDistance * (moved - previous)));
        }
        else if ((manualMove || manualVelocity.sqrMagnitude > 0.0001f) && dodgeTimer<=0)
        {
            MoveManually(manual);
        }
        else if (clickMoveActive && dodgeTimer<=0)
        {
            Vector3 delta = clickDestination - transform.position;
            delta.y = 0f;
            if (delta.magnitude < 0.18f) clickMoveActive = false;
            else
            {
                Vector3 move = delta.normalized;
                facing = move;
                controller.Move(move * moveSpeed * (presentationPose!=null && presentationPose.IsAttacking?0.32f:1f) * dt);
            }
        }
        else if (!manualMove && dodgeTimer<=0 && (duelCamera==null||!duelCamera.IsLocked) && lockedTarget != null && lockedTarget.CombatActive && lockedTarget.IsAlive)
        {
            Vector3 delta = lockedTarget.transform.position - transform.position;
            delta.y = 0f;
            if (delta.magnitude > attackRange * 0.82f)
            {
                Vector3 move = delta.normalized;
                facing = move;
                controller.Move(move * moveSpeed * (presentationPose!=null && presentationPose.IsAttacking?0.32f:1f) * dt);
            }
        }

        UpdateFacing(dt);

        bool cameraOrbitModifier = Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);
        bool touchActive = Input.touchCount > 0;
        if (touchActive) ProcessTouchTap();
        else if (Input.GetMouseButtonDown(0) && !cameraOrbitModifier) HandleScreenClick(Input.mousePosition);
        if (Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift)) StartLeap();
        if (Input.GetKeyDown(KeyCode.Space)) StartDodge();
        if (Input.GetKeyDown(KeyCode.F)) StartParry();
        if (Input.GetKeyDown(KeyCode.J)) MeleeAttack();
        if (bufferedSequence == attackSequence && attackCooldown <= 0f)
        {
            bufferedSequence = -1;
            MeleeAttack();
        }
        if (Input.GetKeyDown(KeyCode.K)) RangedAttack();
        if (Input.GetKeyDown(KeyCode.Q)) BloodMistDash();
        if (Input.GetKeyDown(KeyCode.R)) BloodBurst();
        if (Input.GetKeyDown(KeyCode.E) && director != null)
        {
            if (!director.TryInspectNearbyLore(this)) director.TryBeginFinale(this);
        }

        if (dodgeTimer > 0f)
        {
            float previous = Mathf.SmoothStep(0f, 1f, 1f - dodgeTimer / dodgeDuration);
            dodgeTimer = Mathf.Max(0f, dodgeTimer - dt);
            float moved = Mathf.SmoothStep(0f, 1f, 1f - dodgeTimer / dodgeDuration);
            controller.Move(dodgeDirection * (dodgeSpeed * dodgeDuration * 0.74f * (moved - previous)));
        }

    }

    ThroneRoomBoss lockedTarget;

    bool HasTargetFocus => boss != null && (lockedTarget == boss ||
        (duelCamera != null && duelCamera.LockedTarget == boss.transform));

    Vector3 OpponentOffset => boss != null && boss.CombatActive && boss.IsAlive
        ? Vector3.ProjectOnPlane(boss.transform.position - transform.position, Vector3.up)
        : Vector3.zero;

    void UpdateFacing(float dt)
    {
        if (turningSequence == attackSequence)
        {
            float now = actionTurnUsesRealTime ? Time.unscaledTime : Time.time;
            float weight = Mathf.SmoothStep(0f, 1f, (now - actionTurnStarted) / actionTurnDuration);
            transform.rotation = Quaternion.Slerp(actionTurnStart, actionTurnTarget, weight);
            if (weight >= 1f) turningSequence = -1;
            return;
        }

        if (dodgeTimer > 0f || facing.sqrMagnitude < 0.01f || (presentationPose != null &&
            (presentationPose.IsAttacking || presentationPose.IsGuarding ||
             presentationPose.IsDodging || presentationPose.IsReacting))) return;

        Quaternion target = Quaternion.LookRotation(facing);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, target, 780f * dt);
    }

    void TurnForAction(Vector3 direction, float duration, bool useRealTime = false)
    {
        if (direction.sqrMagnitude < 0.01f) return;
        facing = direction.normalized;
        turningSequence = attackSequence;
        actionTurnStart = transform.rotation;
        actionTurnTarget = Quaternion.LookRotation(facing);
        actionTurnDuration = duration;
        actionTurnUsesRealTime = useRealTime;
        actionTurnStarted = useRealTime ? Time.unscaledTime : Time.time;
    }

    void MoveManually(Vector3 input)
    {
        clickMoveActive = false;
        lockedTarget = null;
        Vector3 move = CameraRelative(Vector3.ClampMagnitude(input, 1f));
        if (move.sqrMagnitude > 0.001f) facing = move.normalized;
        float speed = presentationPose != null && presentationPose.IsAttacking ? moveSpeed * 0.32f : moveSpeed;
        if (duelCamera != null && duelCamera.IsLocked && boss != null)
        {
            Vector3 toward = Vector3.ProjectOnPlane(boss.transform.position - transform.position, Vector3.up).normalized;
            float advance = Mathf.Clamp01(Vector3.Dot(move, toward));
            speed *= Mathf.Lerp(0.67f, 1f, advance);
        }
        float acceleration = input.sqrMagnitude > 0f ? 26f : 36f;
        if (presentationPose != null && presentationPose.Airborne) acceleration *= 0.35f;
        manualVelocity = Vector3.MoveTowards(manualVelocity, move * speed, acceleration * Time.deltaTime);
        controller.Move(manualVelocity * Time.deltaTime);
    }

    Vector3 CameraRelative(Vector3 input)
    {
        if(duelCamera!=null)return duelCamera.MovementDirection(input);
        if (cameraTransform == null) return input;
        Vector3 forward = cameraTransform.forward;
        Vector3 right = cameraTransform.right;
        forward.y = 0f;
        right.y = 0f;
        forward.Normalize();
        right.Normalize();
        return Vector3.ClampMagnitude(forward * input.z + right * input.x, 1f);
    }

    public void FaceMentor(Transform mentor)
    {
        Vector3 forward = -mentor.forward;
        controller.enabled = false;
        transform.position = mentor.position - forward * 3.8f;
        facing = forward;
        transform.rotation = Quaternion.LookRotation(facing);
        controller.enabled = true;
    }

    public void SuspendForAltar()
    {
        manualVelocity = Vector3.zero;
        clickMoveActive=false;lockedTarget=null;dodgeTimer=0f;attackSequence++;
        hitRecoilStarted = -10f;
        StopAllCoroutines();
        if(presentationPose!=null)presentationPose.CancelAttack();
    }

    void ProcessTouchTap()
    {
        if (Input.touchCount != 1)
        {
            touchTapFingerId = -1;
            return;
        }

        Touch touch = Input.GetTouch(0);
        if (touch.phase == TouchPhase.Began)
        {
            touchTapFingerId = touch.fingerId;
            touchTapStart = touch.position;
            return;
        }

        if (touch.fingerId != touchTapFingerId) return;
        if (touch.phase == TouchPhase.Ended)
        {
            if ((touch.position - touchTapStart).sqrMagnitude < 400f)
                HandleScreenClick(touch.position);
            touchTapFingerId = -1;
        }
        else if (touch.phase == TouchPhase.Canceled)
        {
            touchTapFingerId = -1;
        }
    }

    void HandleScreenClick(Vector2 screenPosition)
    {
        if (Camera.main == null) return;
        manualVelocity = Vector3.zero;
        Ray ray = Camera.main.ScreenPointToRay(screenPosition);
        RaycastHit hit;
        if (!Physics.Raycast(ray, out hit, 100f)) return;
        ThroneRoomBoss clickedBoss = hit.collider.GetComponentInParent<ThroneRoomBoss>();
        if (clickedBoss != null && clickedBoss.CombatActive && clickedBoss.IsAlive)
        {
            lockedTarget = clickedBoss;
            clickMoveActive = true;
            clickDestination = clickedBoss.transform.position - (clickedBoss.transform.position - transform.position).normalized * (attackRange * 0.78f);
            return;
        }
        // The carpet, altar approach, and arena floor are separate primitive colliders.
        // Treat low surfaces as walkable so clicking the red carpet still issues a move order.
        if (hit.collider.gameObject.name == "ArenaFloor" || hit.point.y <= 0.45f)
        {
            lockedTarget = null;
            clickDestination = hit.point;
            clickMoveActive = true;
        }
    }

    void StartLeap()
    {
        if (!CanStartAttack() || presentationPose == null || boss == null || !boss.CombatActive || !boss.IsAlive) return;
        if (presentationPose.BeginLeap(Vector3.zero)) { clickMoveActive = false; lockedTarget = null; }
    }

    void StartDodge()
    {
        Vector3 input=CameraRelative(new Vector3(Input.GetAxisRaw("Horizontal"),0,Input.GetAxisRaw("Vertical")));
        Vector3 fallback=boss!=null&&boss.CombatActive?(transform.position-boss.transform.position):facing;
        if (input.sqrMagnitude > 0.01f) DodgeInDirection(input);
        else BeginDodge(fallback, false);
    }

    void DodgeInDirection(Vector3 direction) => BeginDodge(direction, true);

    void BeginDodge(Vector3 direction, bool turnIntoRoll)
    {
        if ((presentationPose != null && presentationPose.InLeap) || health<=0 || dodgeCooldown>0f || (director!=null&&director.InteractionLocksPlayer)) return;
        hitRecoilStarted = -10f;
        attackSequence++;
        ThroneRoomPresentation pose=GetComponent<ThroneRoomPresentation>();
        if(pose!=null)pose.CancelAttack();
        direction.y=0;
        dodgeDirection=direction.sqrMagnitude>0.01f?direction.normalized:-facing;
        clickMoveActive=false;
        manualVelocity = Vector3.zero;
        parryUntil = -1f;
        dodgeTimer = dodgeDuration;
        dodgeCooldown = dodgeDuration+0.24f;
        invulnerableTimer = 0.34f;
        if (pose != null) pose.PlayDodge(dodgeDirection, dodgeDuration);
        if (turnIntoRoll) TurnForAction(dodgeDirection, dodgeDuration * 0.62f);
    }

    public const int BloodDashCost = 20;
    bool UsesBloodPact => director != null && director.StanceChosen && director.AcceptedPower;

    void BloodMistDash()
    {
        if (director == null || boss == null || !boss.CombatActive || !boss.IsAlive) return;
        if(dodgeTimer>0 || (presentationPose!=null&&(presentationPose.IsReacting||presentationPose.InLeap)))return;
        if (blood < BloodDashCost) { director.ShowMessage("Not enough BP for Blood Mist Dash."); return; }
        attackSequence++;
        ThroneRoomPresentation pose=GetComponent<ThroneRoomPresentation>();
        if(pose!=null)pose.CancelAttack();
        blood -= BloodDashCost;
        director.AddPendingCorruption(8f);
        Vector3 start = transform.position;
        Vector3 direction = CameraRelative(new Vector3(Input.GetAxisRaw("Horizontal"), 0f, Input.GetAxisRaw("Vertical")));
        if (direction.sqrMagnitude < 0.01f) direction = (boss.transform.position - transform.position).normalized;
        direction.y = 0f;
        direction.Normalize();
        facing = direction;
        invulnerableTimer = 0.16f;
        clickMoveActive = false;
        controller.Move(direction * bloodDashDistance);
        ThroneRoomDuelBurst.BloodDash(start, transform.position);
        director.ShowMessage("BP −20  ·  Corruption +8");
        boss.TryBreakBloodLock(start, transform.position);
    }

    void BloodBurst()
    {
        if (director == null || boss == null || !boss.CombatActive || !boss.IsAlive) return;
        if(dodgeTimer>0 || (presentationPose!=null&&(presentationPose.IsAttacking||presentationPose.IsReacting)))return;
        if (bloodBurstCooldown > 0f) return;
        if (blood < 25) { director.ShowMessage("Not enough BP for Blood Burst."); return; }
        blood -= 25;
        bloodBurstCooldown = 4.5f;
        bool empowered = UsesBloodPact;
        int corruption = empowered ? 15 : 12;
        director.AddPendingCorruption(corruption);
        ThroneRoomDuelBurst.GroundWave(transform.position, new Color(1f, 0.09f, 0.28f, 1.55f), 6.8f, 0.39f);
        if (empowered)
            ThroneRoomDuelBurst.GroundWave(transform.position, new Color(1f, 0.48f, 0.24f, 1.14f), 4.4f, 0.29f);
        if (HorizontalDistance(transform.position, boss.transform.position) <= 7f) boss.TakeDamage(empowered ? 42f : 34f);
        director.ShowMessage((empowered ? "Empowered Blood Burst" : "Blood Burst") + $" · BP −25 · Corruption +{corruption}");
    }

    public bool CanParry => (presentationPose == null || !presentationPose.InLeap) && CanStartAttack() && Time.time >= nextParry && boss != null && boss.CombatActive && boss.IsAlive;
    public bool ParryRaised => Time.time < parryUntil;

    public bool CanFaceToDeflect(Transform attacker)
    {
        Vector3 toward = Vector3.ProjectOnPlane(attacker.position - transform.position, Vector3.up);
        return (HasTargetFocus && attacker == boss.transform) || Vector3.Angle(transform.forward, toward) <= DeflectArc;
    }

    void StartParry()
    {
        if (!CanParry) return;
        parryUntil = Time.time + 0.22f;
        nextParry = Time.time + 0.65f;
        attackCooldown = 0.34f;
        if (HasTargetFocus) TurnForAction(OpponentOffset, 0.11f, useRealTime: true);
        if (presentationPose != null) presentationPose.PrepareGuard(0.34f);
    }

    public bool DeflectMelee(Transform attacker)
    {
        if (Time.time >= parryUntil || IsDodging || health <= 0) return false;
        Vector3 toward = Vector3.ProjectOnPlane(attacker.position - transform.position,Vector3.up);
        if (Vector3.Angle(transform.forward, toward) > DeflectArc) return false;
        parryUntil = -1f;
        attackCooldown = 0.08f;
        counterEffectsUntil = Time.time + 1.5f;
        counterEffectsLeft = 2;
        Vector3 contact = presentationPose != null ? presentationPose.GuardContactPoint : transform.position + Vector3.up;
        Vector3 edge = presentationPose != null ? presentationPose.BladeDirection : transform.right;
        var attackPose = attacker.GetComponent<ThroneRoomPresentation>();
        if (presentationPose != null && attackPose != null)
        {
            Vector3 attackingBlade = attackPose.BladePointNear(presentationPose.BladePointNear(contact));
            Vector3 guardBlade = presentationPose.BladePointNear(attackingBlade);
            if ((guardBlade - attackingBlade).sqrMagnitude < 0.36f * 0.36f)
                contact = (guardBlade + attackingBlade) * 0.5f;
        }
        ThroneRoomCombatImpact.Deflect(contact, edge);
        ThroneRoomDuelBurst.ParryRing(contact, toward);
        return true;
    }

    bool CanStartAttack()
    {
        return health>0 && dodgeTimer<=0f && attackCooldown<=0f && (presentationPose==null||(!presentationPose.IsReacting&&!presentationPose.IsDodging)) && (director==null||!director.InteractionLocksPlayer) &&
            (director==null || (director.stage!=ThroneRoomDirector.ChapterStage.FinalDialogue && !director.IsEnding));
    }

    Vector3 AimAttack()
    {
        Vector3 target = HasTargetFocus ? OpponentOffset : Vector3.zero;
        Vector3 heading = target.sqrMagnitude > 0.01f ? target.normalized : facing;
        TurnForAction(heading, 0.14f);
        return heading;
    }

    void MeleeAttack()
    {
        if (!CanStartAttack())
        {
            if (lastMeleeSequence == attackSequence && attackCooldown > 0f && attackCooldown <= 0.20f
                && presentationPose != null && presentationPose.IsAttacking && !presentationPose.IsReacting)
                bufferedSequence = attackSequence;
            return;
        }
        bufferedSequence = -1;
        attackCooldown=ThroneRoomPresentation.MeleeDuration+0.02f;
        int sequence=++attackSequence;
        lastMeleeSequence = sequence;
        Vector3 heading = AimAttack();
        bool counter = counterEffectsLeft > 0 && Time.time < counterEffectsUntil;
        if (counter) counterEffectsLeft--;
        if (presentationPose != null) presentationPose.PlayHunterAttack(blood: UsesBloodPact, counter: counter);
        Vector3 toward = OpponentOffset;
        float distance = toward.magnitude;
        bool aimingAtMentor = distance > 0.01f && Vector3.Angle(heading, toward) <= MeleeArc;
        if (aimingAtMentor && distance <= attackRange + 0.25f)
            boss.PrepareMeleeGuard(ThroneRoomPresentation.MeleeContact);
        Vector3 step = aimingAtMentor && distance <= attackRange + 0.15f
            ? toward.normalized * Mathf.Clamp(distance - 1.18f, 0f, 0.36f)
            : Vector3.zero;
        float turnAngle = Vector3.Angle(transform.forward, heading);
        float stepStart = Mathf.Lerp(0.055f, 0.115f, Mathf.InverseLerp(35f, 160f, turnAngle));
        StartCoroutine(ResolveMeleeStrike(sequence, counter, step, stepStart));
    }

    System.Collections.IEnumerator ResolveMeleeStrike(int sequence, bool counter, Vector3 step, float stepStart)
    {
        float started = Time.time;
        float advanced = 0f;
        do
        {
            yield return null;
            if (sequence != attackSequence || health <= 0) yield break;
            float eased = Mathf.SmoothStep(0f, 1f, (Time.time - started - stepStart) / (0.215f - stepStart));
            if (step.sqrMagnitude > 0f && eased > advanced)
                controller.Move(step * (eased - advanced));
            advanced = eased;
        } while (Time.time - started < ThroneRoomPresentation.MeleeContact);
        if(sequence!=attackSequence||health<=0||boss==null||!boss.IsAlive||!boss.CombatActive)yield break;
        Vector3 delta=boss.transform.position-transform.position;delta.y=0f;
        if(delta.magnitude>attackRange+0.15f || Vector3.Angle(transform.forward,delta)>MeleeArc)yield break;
        Vector3 contact = boss.transform.position + Vector3.up * 1.15f - delta.normalized * 0.38f;
        ThroneRoomPresentation defender = boss.GetComponent<ThroneRoomPresentation>();
        bool silverCounter = counter && director != null && director.StanceChosen && !UsesBloodPact;
        bool hit = boss.TakeDamage(attackDamage + (silverCounter ? 4f : 0f));
        if (!hit && defender != null) contact = defender.GuardContactPoint;
        ThroneRoomCombatImpact.Spawn(contact,hit);
        if(hit)
        {
            if (counter && presentationPose != null) presentationPose.ShowCounterImpact(contact, delta);
            GainBlood(5);
            // A clean hit can flow into the return cut during recovery.
            attackCooldown = Mathf.Min(attackCooldown, 0.29f);
        }
        else
        {
            bufferedSequence = -1;
            hitRecoilDirection = -transform.forward;
            hitRecoilStarted = Time.time;
            hitRecoilDistance = 0.16f;
            if(presentationPose!=null)presentationPose.PlayWeaponDeflection();
        }
    }

    void RangedAttack()
    {
        if(!CanStartAttack()||rangedCooldown>0f)return;
        attackCooldown=0.56f;
        rangedCooldown=0.82f;
        int sequence=++attackSequence;
        Vector3 heading = AimAttack();
        Vector3 toward = OpponentOffset;
        bool assist = toward.sqrMagnitude > 0.01f && (HasTargetFocus || Vector3.Angle(heading, toward) <= 9f);
        if (presentationPose != null) presentationPose.PlayRangedAttack();
        StartCoroutine(ReleaseSilverBolt(sequence, assist ? boss : null));
    }

    System.Collections.IEnumerator ReleaseSilverBolt(int sequence, ThroneRoomBoss aimedTarget)
    {
        yield return new WaitForSeconds(ThroneRoomPresentation.RangedContact);
        if(sequence!=attackSequence||health<=0)yield break;
        Vector3 start=transform.position+Vector3.up*1.3f+transform.forward*0.55f+transform.right*0.2f;
        Vector3 end = aimedTarget != null && aimedTarget.CombatActive && aimedTarget.IsAlive
            ? aimedTarget.transform.position + Vector3.up * 1.15f : start + transform.forward * 18f;
        GameObject bolt = new GameObject("Silver Hunter Bolt");
        bolt.AddComponent<ThroneRoomSilverBolt>().Launch(start, end, aimedTarget, director, 10f);
    }

    public void TakeDamage(int amount)
    {
        if (IsInvulnerable || health <= 0) return;
        counterEffectsLeft = 0;
        parryUntil = -1f;
        ThroneRoomPresentation presentation=GetComponent<ThroneRoomPresentation>();
        attackSequence++;
        if(presentation!=null)presentation.PlayDirectionalHit(boss!=null?boss.transform.position:transform.position+transform.forward);
        if (boss != null && boss.CombatActive && amount >= 10)
        {
            hitRecoilDirection = Vector3.ProjectOnPlane(transform.position - boss.transform.position, Vector3.up).normalized;
            if (hitRecoilDirection.sqrMagnitude < 0.01f) hitRecoilDirection = -transform.forward;
            hitRecoilStarted = Time.time;
            hitRecoilDistance = amount >= 18 ? 0.74f : 0.43f;
        }
        ThroneRoomCombatImpact.Spawn(transform.position+Vector3.up*1.1f, true,amount>=18?1.05f:0.65f);
        health = Mathf.Max(0, health - amount);
        if (health == 0 && director != null) director.HandlePlayerDefeated(this);
    }

    public void GainBlood(int amount)
    {
        blood = Mathf.Clamp(blood + amount, 0, maxBlood);
    }

    public void RefillBlood(int amount)
    {
        GainBlood(amount);
        if (director != null) director.ShowMessage("Blood reserve collected · BP +" + amount);
    }

    public void ResetForRetry()
    {
        if (presentationPose != null) presentationPose.ResetLeap();
        StopAllCoroutines();
        counterEffectsLeft = 0;
        nextParry = 0f; parryUntil = -1f; manualVelocity = Vector3.zero;
        attackSequence++;attackCooldown=0f;rangedCooldown=0f;
        health = maxHealth;
        blood = Mathf.Clamp(20, 0, maxBlood);
        clickMoveActive = false;
        dodgeTimer = 0f;
        hitRecoilStarted = -10f;
        dodgeCooldown=0f;
        invulnerableTimer = 0f;
        transform.position = new Vector3(0f, 0f, -8f);
    }

    public void RepositionForBloodAwakening()
    {
        counterEffectsLeft = 0;
        if (presentationPose != null) presentationPose.ResetLeap();
        if (controller != null) controller.enabled = false;
        transform.position = new Vector3(0f, 0f, -4.2f);
        facing = Vector3.forward;
        transform.rotation = Quaternion.LookRotation(facing, Vector3.up);
        if (controller != null) controller.enabled = true;
        invulnerableTimer = Mathf.Max(invulnerableTimer, 1.2f);
        hitRecoilStarted = -10f;
        clickMoveActive = false;
    }

    static float HorizontalDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f;
        b.y = 0f;
        return Vector3.Distance(a, b);
    }
}

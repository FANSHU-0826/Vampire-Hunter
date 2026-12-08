using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using VampireCombatTest;
using Object = UnityEngine.Object;

public static class PrologueConversationVerification
{
    const string Pending = "Vampire.PrologueConversationVerification";
    const string Evidence = "Evidence/prologue-deduction-20261207";
    const BindingFlags Instance = BindingFlags.NonPublic | BindingFlags.Instance;
    static double deadline;
    static int passed, failed;
    static bool started;
    static string report = "";

    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Demo/Scenes/Prologue_CastleVista.unity");
        SessionState.SetBool(Pending, true);
        EditorApplication.EnterPlaymode();
    }

    [InitializeOnLoadMethod]
    static void Arm()
    {
        if (!SessionState.GetBool(Pending, false)) return;
        deadline = EditorApplication.timeSinceStartup + 120;
        report = "Unity " + Application.unityVersion + " / " + SystemInfo.graphicsDeviceType + " / " + DateTime.Now.ToString("O") + "\n";
        EditorApplication.update += Tick;
    }

    static void Tick()
    {
        if (EditorApplication.timeSinceStartup > deadline)
        {
            Check(false, "Probe timed out");
            Finish();
            return;
        }
        if (started || !EditorApplication.isPlaying) return;
        var player = Object.FindObjectOfType<DemoMovement>();
        if (!player) return;
        started = true;
        player.StartCoroutine(Verify(player));
    }

    static void Check(bool condition, string description)
    {
        if (condition) passed++;
        else failed++;
        string result = (condition ? "PASS " : "FAIL ") + description;
        report += result + "\n";
        Debug.Log("PROLOGUE_CONVERSATION " + result);
    }

    static void Finish()
    {
        SessionState.EraseBool(Pending);
        Directory.CreateDirectory(Evidence);
        File.WriteAllText(Evidence + "/verification.txt", report + $"RESULT {passed}/{passed + failed}\n");
        EditorApplication.Exit(failed == 0 ? 0 : 1);
    }

    static void Invoke(PrologueNarrative narrative, string method, params object[] arguments)
        => typeof(PrologueNarrative).GetMethod(method, Instance).Invoke(narrative, arguments);

    static bool Visible(Camera camera, Vector3 point, Transform player, Transform witness)
    {
        Vector3 screen = camera.WorldToViewportPoint(point);
        if (screen.z < .45f || screen.x < .05f || screen.x > .95f || screen.y < .23f || screen.y > .95f)
            return false;
        Vector3 ray = point - camera.transform.position;
        return !Physics.RaycastAll(camera.transform.position, ray.normalized, ray.magnitude - .04f,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            .Any(hit => !hit.transform.IsChildOf(player) && !hit.transform.IsChildOf(witness));
    }

    static IEnumerator Verify(DemoMovement player)
    {
        yield return null;
        yield return new WaitUntil(() => !CinematicChapterReveal.IsPlaying);
        Directory.CreateDirectory(Evidence);
        var narrative = player.GetComponent<PrologueNarrative>();
        var investigation = player.GetComponent<DemoInvestigation>();
        var witness = Object.FindObjectsOfType<DemoInteractable>().Single(clue => clue.clueId == "witness");
        var gesture = witness.GetComponentInChildren<VillagerGesture>();
        var activeAnimators = witness.GetComponentsInChildren<Animator>();
        Check(activeAnimators.Length == 1 && witness.GetComponentsInChildren<VillagerGesture>().Length == 1,
            "Witness has one visible animated model and one gesture driver");
        var animator = gesture.animator;
        var meshes = animator.GetComponentsInChildren<SkinnedMeshRenderer>();
        Check(meshes.Count(mesh => mesh.enabled && mesh.sharedMesh) >= 3,
            "The animator driving the gesture owns the visible face and outfit meshes");
        Check(animator.isHuman && animator.layerCount >= 3, "Humanoid and both gesture layers are bound");

        var agent = player.GetComponent<NavMeshAgent>();
        Vector3 origin = player.transform.position;
        Vector3 direction = Vector3.ProjectOnPlane(origin - witness.transform.position, Vector3.up).normalized;
        bool sampled = NavMesh.SamplePosition(witness.transform.position + direction * 2.45f, out NavMeshHit near, 1.5f, NavMesh.AllAreas);
        Check(sampled && Vector3.Distance(near.position, witness.transform.position) <= witness.range, "Found a navigable interaction point on the village approach");
        if (!sampled) { Finish(); yield break; }
        agent.Warp(near.position);
        yield return new WaitForSecondsRealtime(.35f);

        var hand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
        float HandsGap() => Vector3.Distance(hand.position, animator.GetBoneTransform(HumanBodyBones.RightHand).position);
        float HandHeight() => hand.position.y - gesture.transform.position.y;
        Vector3 WitnessChest() => gesture.transform.position + Vector3.up * 1.35f;
        Vector3 HunterHead() => player.transform.position + Vector3.up * 1.52f;
        var hunter = player.GetComponent<FormalCombat>().Hunter;
        var torch = hunter.motion.actor.GetBoneTransform(HumanBodyBones.LeftHand).Find("Hunter Left Torch");
        var rightGrip = hunter.weapon.hand.Find("Right Grip Fingers");
        Check(rightGrip && rightGrip.Find("Right Grip Fingertips") && hunter.weapon.hand.Find("Right Grip Thumb") &&
            hunter.weapon.skin.bones.Contains(rightGrip), "Formal hunter owns the weighted finale finger joints");
        var looseGrip = rightGrip.localRotation;
        bool hasDetectedEnemy = (bool)typeof(CombatArena).GetProperty("HasDetectedEnemy", Instance).GetValue(hunter.arena);
        Check(!hasDetectedEnemy, "Stamina HUD is gated off at the village witness");
        Check(torch.gameObject.activeInHierarchy && torch.localPosition.y > .095f,
            $"Unarmed torch held at the finger position {torch.localPosition:F2}");
        hunter.motion.Play("Walk");
        hunter.EvaluateVisual(.2f);
        Vector3 positionBeforeDialogue = hunter.transform.position;
        float claspY = HandHeight();
        Check(gesture.Current == VillagerGesture.Pose.Clasp && HandsGap() < .24f,
            $"Before activation both hands are clasped (gap {HandsGap():F2} m)");
        var view = player.viewCamera;
        float originalFov = view.fieldOfView;
        witness.Activate();
        yield return null;
        Check(narrative.IsConversation && PrologueNarrative.BlocksInput && Time.timeScale > 0f && !investigation.HasWitness,
            "Real witness activation opens conversation, gates gameplay and leaves animation running");
        Check(gesture.Current == VillagerGesture.Pose.Clasp, "Witness greets with hands down in clasp");
        var toWitness = Vector3.ProjectOnPlane(gesture.transform.position - hunter.transform.position, Vector3.up).normalized;
        Check(Vector3.Angle(hunter.transform.forward, toWitness) < 2f &&
            Vector3.Angle(gesture.transform.forward, -toWitness) < 2f, "Visible actors face one another on entry");
        Check(hunter.motion.Key == "Idle", "Dialogue replaces a sampled walking pose with stationary Idle before first shot");
        Check(Mathf.Abs(view.fieldOfView - 51f) < .01f &&
            Visible(view, WitnessChest(), player.transform, witness.transform) &&
            Visible(view, HunterHead(), player.transform, witness.transform),
            "Opening two-shot frames both actors without scenery blocking either");
        report += $"Opening camera {view.transform.position:F2} / " +
                  $"witness viewport {view.WorldToViewportPoint(WitnessChest()):F2} / " +
                  $"hunter viewport {view.WorldToViewportPoint(HunterHead()):F2}\n";
        var openingPosition = view.transform.position;
        yield return new WaitForSecondsRealtime(.62f);
        Check(Vector3.Distance(openingPosition, view.transform.position) > .004f, "Opening camera tracks while subtitle is held");
        ScreenCapture.CaptureScreenshot(Evidence + "/01-arrival.png");
        yield return new WaitForSecondsRealtime(2.02f);
        Check(gesture.Current == VillagerGesture.Pose.Clasp && gesture.PointTarget == null &&
            Mathf.Abs(HandHeight() - claspY) < .08f, "No early pointing during the opening dialogue");
        Check(Vector3.Distance(hunter.transform.position, positionBeforeDialogue) < .01f &&
            hunter.motion.Key == "Idle", "Hunter remains planted through the opening camera move");

        Invoke(narrative, "SelectTopic", 0);
        yield return null;
        Check(Mathf.Abs(view.fieldOfView - 45f) < .01f &&
            Visible(view, WitnessChest(), player.transform, witness.transform), "Witness topic line cuts to clear witness coverage");
        yield return new WaitForSecondsRealtime(.25f);
        ScreenCapture.CaptureScreenshot(Evidence + "/02-witness.png");
        yield return new WaitForSecondsRealtime(.28f);
        Invoke(narrative, "AdvanceConversation");
        yield return null;
        Check(Mathf.Abs(view.fieldOfView - 43f) < .01f &&
            Visible(view, HunterHead(), player.transform, witness.transform), "Hunter response cuts to a clear reverse shot");
        yield return new WaitForSecondsRealtime(.25f);
        ScreenCapture.CaptureScreenshot(Evidence + "/03-hunter.png");
        yield return new WaitForSecondsRealtime(.3f);
        for (int i = 1; i < 6; i++) Invoke(narrative, "AdvanceConversation");
        Check(!investigation.HasWitness, "One topic alone does not complete the testimony");
        Invoke(narrative, "SelectTopic", 1);
        Check(gesture.Current == VillagerGesture.Pose.Clasp, "Selecting the route question does not point before the answer");
        Invoke(narrative, "AdvanceConversation");
        Check(gesture.Current == VillagerGesture.Pose.Lowering, "Pointing is cued by the witness's forest-direction answer");
        yield return new WaitForSecondsRealtime(.62f);
        Check(gesture.Current == VillagerGesture.Pose.Waiting && HandHeight() < claspY - .15f,
            $"The hands lower before the point ({claspY:F2} to {HandHeight():F2} m)");
        float relaxedY = HandHeight();
        yield return new WaitForSecondsRealtime(2.05f);
        Vector3 shoulder = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm).position;
        var castleGate = player.GetComponent<CourtyardRegionLink>().overlookExit;
        float bearingError = Vector3.Angle(Vector3.ProjectOnPlane(hand.position - shoulder, Vector3.up),
            Vector3.ProjectOnPlane(castleGate.position - shoulder, Vector3.up));
        Check(gesture.PointTarget == castleGate && gesture.Current == VillagerGesture.Pose.Pointing &&
            HandHeight() > relaxedY + .18f && bearingError < 30f, $"Visible left arm points at the actual castle gate ({bearingError:F1}°)");
        Check(gesture.PointStartedAt - gesture.LoweredAt >= gesture.pauseSeconds &&
            Vector3.Angle(gesture.transform.forward, -toWitness) < 2f,
            $"Witness holds the relaxed pose {gesture.PointStartedAt - gesture.LoweredAt:F2}s and faces the hunter while pointing");
        ScreenCapture.CaptureScreenshot(Evidence + "/04-castle-point.png");
        yield return new WaitForSecondsRealtime(.25f);
        for (int i = 1; i < 6; i++) Invoke(narrative, "AdvanceConversation");
        Invoke(narrative, "SelectTopic", 2);
        Invoke(narrative, "AdvanceConversation");
        yield return new WaitForSecondsRealtime(1.5f);
        Check(gesture.Current == VillagerGesture.Pose.Rest && gesture.PointTarget == null &&
            HandHeight() < relaxedY + .10f, "Route answer lowers the pointing arm before all topics finish");
        Invoke(narrative, "Close");
        yield return new WaitForSecondsRealtime(.25f);
        Check(!narrative.HasPanel && !PrologueNarrative.BlocksInput && Mathf.Abs(originalFov - view.fieldOfView) < .01f,
            "Closing restores gameplay input and the original orbit lens");
        witness.Activate();
        Invoke(narrative, "SelectTopic", 2);
        for (int i = 1; i < 9; i++) Invoke(narrative, "AdvanceConversation");
        Check(investigation.HasWitness, "Reopening resumes the interrupted topic and completes testimony after all three");
        yield return new WaitForSecondsRealtime(4.2f);
        Check(gesture.Current == VillagerGesture.Pose.Pointing && gesture.PointTarget == castleGate,
            "Completing all topics holds the castle point beyond the brief gesture duration");
        ScreenCapture.CaptureScreenshot(Evidence + "/06-final-point.png");
        yield return new WaitForSecondsRealtime(.25f);
        Invoke(narrative, "Close");
        yield return new WaitForSecondsRealtime(.15f);
        Check(gesture.Current == VillagerGesture.Pose.Pointing, "The final castle point stays up after closing the dialogue");
        Check(hunter.Request(CombatCommand.Equip), "Equip starts at the prologue witness");
        yield return new WaitForSecondsRealtime(.13f);
        Check(hunter.State == CombatState.Draw && !torch.gameObject.activeInHierarchy,
            "Fire, torch and light are hidden during draw");
        yield return new WaitUntil(() => hunter.State == CombatState.Free);
        Check(hunter.weapon.equipped && hunter.motion.Find("Sword Stance").clip.name == "Sword_Idle" &&
            Quaternion.Angle(rightGrip.localRotation, looseGrip) > 40f && !torch.gameObject.activeInHierarchy,
            "Finale stance is bound; fingers close around the sword and torch remains hidden");
        hunter.sprint = true;
        hunter.moveInput = hunter.transform.forward;
        var locomotion = typeof(CombatFighter).GetMethod("Update", Instance);
        for (int i = 0; i < 120 && hunter.motion.Key != "Run"; i++)
        {
            hunter.sprint = true;
            hunter.moveInput = hunter.transform.forward;
            locomotion.Invoke(hunter, null);
        }
        Check(hunter.weapon.equipped && hunter.motion.Key == "Run" &&
            hunter.motion.Find("Run").clip == AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Demo/Characters/Hunter/Run.anim"),
            "Armed movement at sprint speed selects the original Run.anim");
        agent.Warp(near.position);
        witness.Activate();
        Invoke(narrative, "SelectTopic", 1);
        yield return new WaitForSecondsRealtime(.35f);
        Check(hunter.weapon.equipped && hunter.motion.Key == "Idle" && !torch.gameObject.activeInHierarchy,
            "Even with a drawn sword the hunter stands upright in dialogue, with the torch off");
        ScreenCapture.CaptureScreenshot(Evidence + "/05-sword.png");
        yield return new WaitForSecondsRealtime(.25f);
        Invoke(narrative, "Close");
        yield return new WaitForSecondsRealtime(.2f);
        Check(hunter.Request(CombatCommand.Equip), "Sheathing starts outside combat");
        yield return new WaitUntil(() => hunter.State == CombatState.Free);
        yield return new WaitForSecondsRealtime(.22f);
        Check(!hunter.weapon.equipped && torch.gameObject.activeInHierarchy &&
            Quaternion.Angle(rightGrip.localRotation, looseGrip) < 2f,
            "Torch and relaxed fingers return after sheathing");
        var journal = FieldNotesJournal.Ensure();
        var trail = Object.FindObjectsOfType<DemoInteractable>().Single(item => item.clueId == "trail");
        trail.Activate();
        yield return new WaitForSecondsRealtime(.2f);
        Check(EvidenceInspection.IsOpen && investigation.HasTrail, "Inspecting the actual arm records the blood trail");
        EvidenceInspection.Active.Close();
        yield return new WaitForSecondsRealtime(.2f);
        journal.Open();
        bool ChoicesReady() => (bool)typeof(FieldNotesJournal).GetProperty("PrologueChoicesReady", Instance).GetValue(journal);
        Check(!ChoicesReady() && !journal.Resolve(true), "Arm and all questions without the silver cross remain locked");
        journal.Close();
        yield return new WaitForSecondsRealtime(.2f);
        var cross = Object.FindObjectsOfType<DemoInteractable>().Single(item => item.clueId == "emblem");
        cross.Activate();
        yield return new WaitForSecondsRealtime(.2f);
        if (EvidenceInspection.IsOpen) EvidenceInspection.Active.Close();
        yield return new WaitForSecondsRealtime(.2f);
        typeof(FieldNotesJournal).GetField("selected", Instance).SetValue(journal, "trail");
        journal.Open();
        yield return new WaitForSecondsRealtime(.35f);
        Check(investigation.HasEvidence && FieldNotesJournal.IsOpen && ChoicesReady() &&
            (string)typeof(FieldNotesJournal).GetField("selected", Instance).GetValue(journal) == "mission",
            "Silver cross, arm and all questions unlock visible choices immediately on opening Field Notes");
        ScreenCapture.CaptureScreenshot(Evidence + "/07-field-notes-choices.png");
        yield return new WaitForSecondsRealtime(.25f);
        Check(!journal.Resolve(false) && ChoicesReady() && !investigation.Concluded,
            "Wrong answer leaves the correct choice available");
        var flow = player.GetComponent<DemoPrologueFlow>();
        Check(journal.Resolve(true) && investigation.Concluded && flow.Current == DemoPrologueFlow.Stage.Hunt,
            "Selecting the forest records the deduction and starts the forest encounter");
        journal.Close();
        yield return new WaitForSecondsRealtime(.2f);
        var enemy = hunter.arena.enemies.Single();
        var enemyAgent = enemy.transform.parent.GetComponent<NavMeshAgent>();
        bool available = false;
        foreach (Vector3 directionToEnemy in new[] { -toWitness, Vector3.Cross(Vector3.up, toWitness), toWitness })
        {
            if (!NavMesh.SamplePosition(player.transform.position + directionToEnemy * 3f,
                out NavMeshHit detectionPoint, 1.5f, NavMesh.AllAreas)) continue;
            if (!enemyAgent || !enemyAgent.Warp(detectionPoint.position)) continue;
            Physics.SyncTransforms();
            available = (bool)typeof(CombatArena).GetProperty("HasDetectedEnemy", Instance).GetValue(hunter.arena);
            if (available) break;
        }
        Check(available, "Living visible enemy in range enables the stamina HUD");
        enemy.hasControl = false;
        Check(!(bool)typeof(CombatArena).GetProperty("HasDetectedEnemy", Instance).GetValue(hunter.arena),
            "An unavailable enemy does not keep the stamina HUD visible");
        Finish();
    }
}

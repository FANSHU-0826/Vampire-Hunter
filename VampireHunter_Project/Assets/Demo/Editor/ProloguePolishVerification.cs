using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using VampireCombatTest;
using Object = UnityEngine.Object;

public static class ProloguePolishVerification
{
    const string Pending = "Vampire.ProloguePolishVerification";
    const string Evidence = "Evidence/prologue-torch-20261207";
    static int passed, failed;
    static double deadline;
    static bool started;
    static string report;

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
        deadline = EditorApplication.timeSinceStartup + 100;
        report = $"Unity {Application.unityVersion} / {SystemInfo.graphicsDeviceType} / {DateTime.Now:O}\n";
        EditorApplication.update += Tick;
    }

    static void Tick()
    {
        if (EditorApplication.timeSinceStartup > deadline)
        {
            Check(false, "Probe timed out");
            Exit();
            return;
        }

        if (started || !EditorApplication.isPlaying) return;
        var player = Object.FindObjectOfType<DemoMovement>();
        if (!player) return;
        started = true;
        player.StartCoroutine(Verify(player));
    }

    static void Check(bool condition, string label)
    {
        if (condition) passed++; else failed++;
        string result = (condition ? "PASS " : "FAIL ") + label;
        report += result + "\n";
        Debug.Log("PROLOGUE_POLISH " + result);
    }

    static void Exit()
    {
        SessionState.EraseBool(Pending);
        File.WriteAllText(Evidence + "/verification.txt", report + $"RESULT {passed}/{passed + failed}\n");
        EditorApplication.Exit(failed == 0 ? 0 : 1);
    }

    static IEnumerator Frame(Camera view, Vector3 position, Vector3 focus, string name)
    {
        view.transform.SetPositionAndRotation(position, Quaternion.LookRotation(focus - position));
        yield return new WaitForSecondsRealtime(.32f);
        ScreenCapture.CaptureScreenshot(Evidence + "/" + name + ".png");
        yield return new WaitForSecondsRealtime(.26f);
    }

    static IEnumerator Verify(DemoMovement player)
    {
        Directory.CreateDirectory(Evidence);
        yield return null;
        yield return new WaitUntil(() => !CinematicChapterReveal.IsPlaying);
        var flow = player.GetComponent<DemoPrologueFlow>();
        var hero = player.GetComponent<FormalCombat>().Hunter;
        var heroAgent = player.GetComponent<NavMeshAgent>();
        var view = player.viewCamera;
        var follow = view.GetComponent<DemoCamera>();
        var hand = hero.motion.actor.GetBoneTransform(HumanBodyBones.LeftHand);
        var arm = hero.motion.actor.GetBoneTransform(HumanBodyBones.LeftLowerArm);
        var torch = hand.Find("Hunter Left Torch");
        Check(torch && torch.parent == hand && torch.gameObject.activeInHierarchy, "Exploration torch is parented to the animated left hand");
        Check(torch.localPosition.y > .095f, $"Torch handle sits on the fingers, {torch.localPosition:F3} in wrist coordinates");
        follow.enabled = false;
        hero.hasControl = false;
        Vector3 actor = hero.transform.position;
        Vector3 front = actor + hero.transform.forward * 2.6f - hero.transform.right * 2.25f + Vector3.up * 1.5f;
        Vector3 side = actor - hero.transform.right * 2.85f + Vector3.up * 1.54f;
        Vector3 focus = actor + Vector3.up * 1.17f;
        var headFill = player.transform.Find("Lantern near fill");
        hero.weapon.ToggleTorch();
        hero.EvaluateVisual(.22f);
        yield return new WaitForSecondsRealtime(.36f);
        float down = hand.position.y - actor.y;
        Check(!torch.gameObject.activeInHierarchy && headFill && !headFill.gameObject.activeInHierarchy &&
            !player.GetComponentsInChildren<Light>(true).Any(light => light.isActiveAndEnabled),
            "Extinguishing removes the fire, carried lantern and separate head-height fog light");
        yield return Frame(view, front, focus, "01-torch-off");
        hero.weapon.ToggleTorch();
        hero.EvaluateVisual(.22f);
        yield return new WaitForSecondsRealtime(.40f);
        Vector3 raised = Quaternion.Inverse(hero.transform.rotation) * (hand.position - actor);
        Check(torch.gameObject.activeInHierarchy && raised.y > down + .17f && raised.z > .2f,
            $"Relighting also raises the hand ({down:F2} m to {raised.y:F2} m; forward {raised.z:F2} m)");
        yield return Frame(view, front, focus, "02-torch-raised-front");
        yield return Frame(view, side, focus, "03-torch-raised-side");

        hero.motion.Play("Run", .02f);
        Vector3 grip = torch.localPosition;
        var runWrists = new Vector3[12];
        float minimumElbowClearance = float.PositiveInfinity;
        float mountError = 0f;
        for (int i = 0; i < runWrists.Length; i++)
        {
            hero.EvaluateVisual(.06f);
            runWrists[i] = hand.position;
            minimumElbowClearance = Mathf.Min(minimumElbowClearance,
                Vector3.Dot(arm.position - actor, -hero.transform.right));
            mountError = Mathf.Max(mountError, Vector3.Distance(hand.TransformPoint(grip), torch.position));
        }
        float travel = runWrists.Max(a => runWrists.Max(b => Vector3.Distance(a, b)));
        Check(travel > .035f && minimumElbowClearance > .19f && mountError < .002f,
            $"Raised run has {travel:F2} m wrist swing, elbow stays {minimumElbowClearance:F2} m left of centre, grip drift {mountError:F4} m");
        yield return Frame(view, side, focus, "04-torch-raised-run");

        hero.weapon.equipped = true;
        string previousIdle = "Assets/Demo/Characters/HoodedRogueReview/SwordMotions/sword_idle.fbx";
        var oldStance = AssetDatabase.LoadAllAssetsAtPath(previousIdle).OfType<AnimationClip>()
            .First(clip => !clip.name.StartsWith("__preview__"));
        var slot = hero.motion.Find("Sword Stance");
        var currentStance = slot.clip;
        slot.clip = oldStance;
        hero.motion.Play("Sword Stance", .02f);
        hero.EvaluateVisual(.24f);
        yield return Frame(view, front, focus, "previous-sword-idle");
        slot.clip = currentStance;
        hero.motion.Play("Walk", .02f);
        hero.EvaluateVisual(.24f);
        yield return Frame(view, side, focus, "previous-sword-walk");
        hero.motion.Play("Run", .02f);
        hero.EvaluateVisual(.24f);
        yield return Frame(view, side, focus, "previous-sword-sprint");
        Check(!torch.gameObject.activeInHierarchy && hero.motion.Find("Sword Stance").clip == currentStance,
            "Sword previews hide the torch, and no animation asset was changed");
        hero.weapon.equipped = false;
        hero.hasControl = true;
        hero.motion.Play("Idle", .05f);
        hero.EvaluateVisual(.22f);

        var trail = Object.FindObjectsOfType<DemoInteractable>().Single(item => item.clueId == "trail");
        var marker = trail.GetComponent<TrailClueMarker>();
        Check(marker && !marker.badge.gameObject.activeInHierarchy, "Severed Arm world label and gold diamond are hidden");
        Check(!GameObject.Find("broken crate") && !GameObject.Find("Forest path sign") && !GameObject.Find("gate board") &&
            !GameObject.Find("Subtle objective trail edge details"), "Brown evidence box, signpost and placement guides are hidden");
        Check(trail.TryGetComponent(out EvidenceInspection inspection) && inspection.displayModel &&
            inspection.displayModel.gameObject.activeInHierarchy && trail.GetComponent<BoxCollider>().enabled,
            "The evidence model and interaction remain available");
        var section = trail.transform.position;
        if (NavMesh.SamplePosition(section - Vector3.right * 1.5f, out var near, 2.3f, NavMesh.AllAreas))
            heroAgent.Warp(near.position);
        yield return Frame(view, section + new Vector3(-2.3f, 1.8f, -1.2f), section, "04-evidence-clean");

        flow.BeginHunt();
        yield return new WaitForSecondsRealtime(.24f);
        var enemyAgent = flow.enemy.GetComponent<NavMeshAgent>();
        var zombie = player.GetComponent<FormalCombat>().Arena.enemies.Single();
        zombie.hasControl = false;
        Vector3 spawn = flow.enemy.transform.position;
        var terrain = Object.FindObjectOfType<Terrain>();
        var animator = zombie.motion.actor;
        var left = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
        var right = animator.GetBoneTransform(HumanBodyBones.RightFoot);
        Vector3 foot = left.position.y < right.position.y ? left.position : right.position;
        float ground = terrain.SampleHeight(foot) + terrain.transform.position.y;
        Check(enemyAgent.isOnNavMesh && Mathf.Abs(enemyAgent.baseOffset) < .01f,
            $"Blood thrall starts on baked NavMesh with base offset {enemyAgent.baseOffset:F2} m");
        Check(Mathf.Abs(foot.y - ground) < .25f, $"Blood thrall lowest ankle is {foot.y - ground:F2} m above terrain");
        yield return Frame(view, spawn + new Vector3(-2.8f, 1.6f, -2.7f), spawn + Vector3.up * .85f, "05-thrall-ground");

        var exit = player.GetComponent<CourtyardRegionLink>().overlookExit;
        var path = new NavMeshPath();
        bool complete = NavMesh.SamplePosition(flow.mentorClue.transform.position, out var roadStart, 2.4f, NavMesh.AllAreas) &&
                        NavMesh.SamplePosition(exit.position, out var roadEnd, 2f, NavMesh.AllAreas) &&
                        NavMesh.CalculatePath(roadStart.position, roadEnd.position, NavMesh.AllAreas, path) &&
                        path.status == NavMeshPathStatus.PathComplete;
        Check(complete, "The Hunter's mark still connects to the castle gate on NavMesh");
        var fog = Object.FindObjectsOfType<Volume>().Select(volume => volume.profile)
            .FirstOrDefault(profile => profile && profile.TryGet<VolumetricFogVolumeComponent>(out _));
        VolumetricFogVolumeComponent fogComponent = null;
        if (fog) fog.TryGet(out fogComponent);
        var verge = GameObject.Find("Ridge verge ground").GetComponent<MeshFilter>();
        var roadVertices = verge.sharedMesh.vertices;
        Vector3 CenterAt(float x) => verge.transform.TransformPoint(Enumerable.Range(0, roadVertices.Length / 35)
            .Select(row => roadVertices[row * 35 + 17]).OrderBy(point => Mathf.Abs(point.x - x)).First());
        foreach (int x in new[] { 60, 135 })
        {
            Vector3 point = CenterAt(x);
            Vector3 cameraPosition = point + new Vector3(-4f, 1.55f, .45f);
            yield return Frame(view, cameraPosition, point + Vector3.right * 1.7f, $"road-{x}-fog");
            if (fogComponent != null)
            {
                bool wasEnabled = fogComponent.enabled.value;
                fogComponent.enabled.Override(false);
                yield return Frame(view, cameraPosition, point + Vector3.right * 1.7f, $"road-{x}-no-fog");
                fogComponent.enabled.Override(wasEnabled);
            }
            yield return Frame(view, point + new Vector3(4f, 1.8f, -1.05f), point, $"road-{x}-reverse");
        }
        Check(fogComponent != null && fogComponent.enabled.value, "Original volumetric fog remains enabled after the comparison");
        Exit();
    }
}

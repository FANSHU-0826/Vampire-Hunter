using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using VampireCombatTest;

namespace VampireHunter.Crypt
{
    // Chapter-owned input/resources. Imported CombatFighter remains the sole physical mover.
    [DefaultExecutionOrder(-40)]
    public sealed class CryptCombatDriver:MonoBehaviour,IDemoDamageHandler
    {
        public CombatFighter Fighter;
        public CombatArena Arena;
        public CryptChapter Chapter;
        DemoHealth health;
        NavMeshAgent anchor;
        bool captured,inspecting;
        bool uiReleased,captureBeforeUI;
        float lookAfter;
        float absorbHeld;
        bool absorbRequiresRelease,hasSafePoint;
        Vector3 safePoint;
        GameObject entranceBoundary;
        CryptInteractionFocus interactionFocus;
        CryptCameraObstruction obstruction;
        public bool Inspecting=>inspecting;
        public bool Automated;
        public bool ChapterActionReady => Fighter && Fighter.Alive && !Fighter.GuardHeld &&
            (Fighter.State==CombatState.Free || Fighter.State==CombatState.Recovery || Fighter.State==CombatState.Attack && Fighter.CanCancel());
        void Awake()
        {
            health=GetComponent<DemoHealth>();anchor=GetComponent<NavMeshAgent>();
            Arena.chapterDriven = true;
            // NavMeshAgent.updatePosition is runtime state, not a persisted scene option.
            anchor.updatePosition=false;anchor.updateRotation=false;
            GetComponent<DemoMovement>().enabled=false;
            // The old navigation motor supplied this edge constraint; the new body needs a collider.
            entranceBoundary=new GameObject("Crypt entrance safety boundary");entranceBoundary.layer=8;
            entranceBoundary.transform.position=new Vector3(0,2,-.25f);
            entranceBoundary.AddComponent<BoxCollider>().size=new Vector3(8.8f,4,.5f);
            var indicator=GetComponent<CryptTargetIndicator>();if(indicator)indicator.enabled=false;
            var visibility=Arena.view.GetComponent<CryptCameraVisibility>();
            if(!visibility)visibility=Arena.view.gameObject.AddComponent<CryptCameraVisibility>();
            visibility.Chapter=Chapter;
            interactionFocus=GetComponent<CryptInteractionFocus>();
            if(!interactionFocus)interactionFocus=gameObject.AddComponent<CryptInteractionFocus>();
            interactionFocus.Driver=this;
            obstruction=Arena.view.GetComponent<CryptCameraObstruction>();
            if(!obstruction)obstruction=Arena.view.gameObject.AddComponent<CryptCameraObstruction>();
            obstruction.Driver=this;Arena.CameraRig.ResolvePosition=obstruction.Resolve;
            Arena.TargetEligible=target=>target.gameObject!=Chapter.elite.gameObject || Chapter.progress.InCombat;
            var fill=new GameObject("New combat camera soft fill").AddComponent<Light>();
            fill.transform.SetParent(Arena.view.transform,false);fill.transform.localPosition=Vector3.forward*1.6f;
            fill.type=LightType.Point;fill.color=new Color(.55f,.65f,.85f);fill.intensity=2.2f;fill.range=7f;fill.shadows=LightShadows.None;
            BindTorch();
        }
        void BindTorch()
        {
            if (!Fighter || !Fighter.motion || !Fighter.motion.actor || !Fighter.weapon) return;
            var torch = GetComponentsInChildren<Transform>(true).FirstOrDefault(part => part.name == "Hunter Left Torch");
            var hand = Fighter.motion.actor.GetBoneTransform(HumanBodyBones.LeftHand);
            if (!torch || !hand) return;
            torch.SetParent(hand, true);
            Fighter.weapon.BindTorch(torch);
            foreach (var particles in torch.GetComponentsInChildren<ParticleSystem>(true))
                if (particles.name == "fx_fire")
                {
                    var settings = particles.main;
                    settings.simulationSpace = ParticleSystemSimulationSpace.Local;
                }
            foreach (var pose in GetComponentsInChildren<HunterTorchPose>(true)) pose.enabled = false;
            foreach (var ik in GetComponentsInChildren<HunterTorchHandIK>(true)) ik.enabled = false;
        }
        System.Collections.IEnumerator Start(){Capture(true);Arena.TickChapterCamera(.016f);yield return null;Fighter.health=health.Health;}
        public void Capture(bool value)
        {
            if(value && !captured)lookAfter=Time.unscaledTime+.08f;
            captured=value;
            if(!Automated){Cursor.lockState=value?CursorLockMode.Locked:CursorLockMode.None;Cursor.visible=!value;}
        }
        void Update()
        {
            bool externalUi = DemoPauseMenu.BlocksInput || FieldNotesJournal.BlocksInput || CinematicChapterReveal.BlocksInput;
            bool paused=Chapter.BlocksActions || inspecting || externalUi;
            bool blocked=paused || !health || health.IsDead;
            Fighter.hasControl=!blocked;
            // Death blocks commands, but its complete animation must keep advancing.
            Arena.ChapterPause(paused);
            if(blocked){Fighter.moveInput=Vector3.zero;Fighter.sprint=false;Fighter.SetGuardHeld(false);}
            bool ui=Chapter.SessionBlocked || Chapter.ModalOpen || Chapter.PreparationOpen || DemoPresentation.Active || inspecting || health.IsDead || externalUi;
            if(ui && !uiReleased){captureBeforeUI=true;uiReleased=true;Capture(false);}
            else if(!ui && uiReleased){uiReleased=false;Capture(true);}
            // The disabled legacy agent is a navigation/checkpoint anchor only.
            if(anchor && anchor.enabled && anchor.isOnNavMesh)anchor.nextPosition=transform.position;
        }
        void LateUpdate()
        {
            CheckTraversalSafety();
            if(inspecting && !Chapter.SessionBlocked){Fighter.EvaluateVisual(Time.unscaledDeltaTime);return;}
            if(DemoPresentation.Active)
            {
                var presenter=Arena.view.GetComponent<DemoPresentation>();
                if(!presenter.Paused)Fighter.EvaluateVisual(Time.unscaledDeltaTime);
            }
            else if(!Chapter.BlocksActions && health && !health.IsDead && !inspecting)Arena.TickChapterCamera(Time.deltaTime);
        }
        public void ProcessInput(CryptInputFrame input)
        {
            if(DemoPauseMenu.BlocksInput || FieldNotesJournal.BlocksInput || CinematicChapterReveal.BlocksInput)return;
            if(health.IsDead)return;
            if(!input.Absorb){absorbHeld=0;absorbRequiresRelease=false;}
            if(inspecting && (input.Escape || input.Inspect)){CloseInspection();return;}
            if(inspecting)return;
            if(input.Escape){if(Chapter.ModalOpen)Chapter.CloseModal();else if(Chapter.PreparationOpen)Chapter.TogglePreparation();return;}
            if(Input.GetKeyDown(KeyCode.P) && !Chapter.ModalOpen && !Chapter.BlocksActions){Chapter.TogglePreparation();return;}
            if(Chapter.BlocksActions){absorbHeld=0;return;}
            if(input.Inspect)
            {
                if(Fighter.State==CombatState.Free && !Fighter.GuardHeld && !DemoPresentation.Active)
                {inspecting=true;absorbHeld=0;Chapter.SetMotionInspection(true);}
                return;
            }
            if(Input.GetKeyDown(KeyCode.T) && Fighter && Fighter.weapon) Fighter.weapon.ToggleTorch();
            if(input.Tab)Capture(!captured);
            if(input.Recenter)Arena.yaw=transform.eulerAngles.y;
            bool pointerUI=!captured && (input.PointerOverUI || Chapter.IsHudPoint(input.Pointer));
            if(input.Lock && !pointerUI)
            {
                Arena.ToggleTargetLock();Capture(true);
                if(!Arena.Locked && Chapter.elite && Vector3.Distance(transform.position,Chapter.elite.transform.position)<=12)
                    Chapter.RejectUnstartedGuardian(Chapter.elite.GetComponent<DemoEnemy>());
            }
            if(Mathf.Abs(input.Wheel)>.01f)Arena.ScrollTargets(input.Wheel);
            if(captured && Time.unscaledTime>=lookAfter)Arena.ApplyLook(input.Look);
            Fighter.target=Arena.Locked;
            Fighter.moveInput=Quaternion.Euler(0,Arena.CameraYaw,0)*Vector3.ClampMagnitude(new Vector3(input.Move.x,0,input.Move.y),1);
            Fighter.sprint=input.Sprint;
            Fighter.SetGuardHeld(captured && !pointerUI && input.Guard);
            var interaction=NearestInteraction();
            if(input.Interact && ChapterActionReady && interaction)
            {
                absorbHeld=0;absorbRequiresRelease=true;
                interaction.GetComponent<DemoInteractable>().Activate();return;
            }
            // Share the HUD target. A tap investigates; only a deliberate hold starts essence.
            if(input.Absorb && !absorbRequiresRelease && !interaction && ChapterActionReady && EssenceNearby)
            {
                absorbHeld+=Time.deltaTime;
                if(absorbHeld>=.35f && Chapter.TryAbsorb()){absorbHeld=0;absorbRequiresRelease=true;return;}
            }
            else absorbHeld=0;
            if(input.Burst && ChapterActionReady && !pointerUI)
            {
                Vector2 aim=captured?new Vector2(Screen.width*.5f,Screen.height*.5f):input.Pointer;
                if(Physics.Raycast(Arena.view.ScreenPointToRay(aim),out var hit,100,1<<8) && Chapter.TryBurst(hit.point))return;
            }
            if((input.Potion || Input.GetKeyDown(KeyCode.H)) && ChapterActionReady && Chapter.TryHeal(false))return;
            if(input.Regenerate && ChapterActionReady && Chapter.TryHeal(true))return;
            if(input.Click && !captured && !pointerUI){Capture(true);return;}
            if(input.Click && captured && !pointerUI)
            {
                if(!Chapter.TryPreparationGuardianAttack())Fighter.Request(CombatCommand.Light);
            }
            if(input.Combo && !Chapter.TryPreparationGuardianAttack())Fighter.Request(CombatCommand.Special);
            if(input.Dodge)Fighter.Request(CombatCommand.Roll);
            if(input.Equip)Fighter.Request(CombatCommand.Equip);
        }
        public CryptInteractable NearestInteraction()
        {
            if(interactionFocus)return interactionFocus.Select();
            var nearby=FindObjectsOfType<CryptInteractable>().Where(x=>x.isActiveAndEnabled && x.GetComponent<DemoInteractable>().isActiveAndEnabled
                && !Chapter.IsInteractionCompleted(x.action)
                && Vector3.Distance(transform.position,x.transform.position)<=x.GetComponent<DemoInteractable>().range+.3f
                && !Physics.Linecast(transform.position+Vector3.up,x.transform.position+Vector3.up*.1f,1<<8,QueryTriggerInteraction.Ignore))
                .OrderBy(x=>(x.transform.position-transform.position).sqrMagnitude).FirstOrDefault();
            // Let essence itself win when closer, so a permanent nearby lectern/NPC cannot mask it.
            if(EssenceNearby && (!nearby || (Chapter.essencePoint.position-transform.position).sqrMagnitude<
                (nearby.transform.position-transform.position).sqrMagnitude))return null;
            return nearby;
        }
        public bool EssenceNearby => Chapter.EssenceVisible;
        public string InteractionHint
        {
            get
            {
                var nearby=NearestInteraction();
                return nearby ? CryptText.T("E / "+nearby.GetComponent<DemoInteractable>().evidenceText)
                    : EssenceNearby ? CryptText.T("Hold E / Absorb guardian essence")
                    : Chapter.EssenceInRange ? CryptText.T("Essence blocked / Move around the obstacle") : null;
            }
        }
        public void CloseInspection()
        {
            if(!inspecting)return;
            inspecting=false;Fighter.CancelForChapter();Chapter.SetMotionInspection(false);
        }
        void CheckTraversalSafety()
        {
            if(!health || health.IsDead || Chapter.BlocksActions || inspecting || !Fighter.body.enabled)return;
            if(transform.position.y < -2)
            {
                var fallback=Chapter.progress.infected?(Chapter.progress.resumeRoom==5?Chapter.preparationSpawn:Chapter.postInfectionSpawn):Chapter.preInfectionSpawn;
                Fighter.CancelForChapter();Teleport(hasSafePoint?safePoint:fallback.position);
                Fighter.Tell(CryptText.T("Returned to safe ground."));return;
            }
            if(Fighter.body.isGrounded)RememberSafePoint(transform.position);
        }
        void RememberSafePoint(Vector3 point)
        {
            if(NavMesh.SamplePosition(point,out var sample,.6f,NavMesh.AllAreas) && Mathf.Abs(sample.position.y-point.y)<.3f)
            {safePoint=sample.position;hasSafePoint=true;}
        }
        public bool HandleDamage(int amount,bool unblockable)
        {
            if(amount<=0 || Chapter.SessionBlocked || Chapter.ModalOpen || Chapter.PreparationOpen || !Fighter.Alive)return true;
            var attacker=Chapter.elite.GetComponent<CombatFighter>();
            bool damaged=Fighter.Receive(attacker,amount,false,unblockable);
            if(damaged){health.RestoreChapterHealth(Mathf.CeilToInt(Fighter.health));Chapter.OnPlayerDamaged();}
            return true;
        }
        public void HealthRestored(int hp,bool retry)
        {
            if(!Fighter || !Fighter.motion)return;
            if(retry || hp>0 && Fighter.State==CombatState.Dead){Fighter.ResetForChapter(hp);Arena.ClearChapterLock();}
            else Fighter.health=hp;
        }
        public void PauseImmediately(){Fighter.hasControl=false;Fighter.moveInput=Vector3.zero;Fighter.SetGuardHeld(false);Arena.ChapterPause(true);}
        public void SuspendForChapter(){Fighter.CancelForChapter();PauseImmediately();}
        public void Teleport(Vector3 point)
        {
            bool enabled=Fighter.body.enabled;Fighter.body.enabled=false;transform.position=point;Fighter.body.enabled=enabled;
            RememberSafePoint(point);
            Arena.CameraRig.Reset();
            if(obstruction)obstruction.ResetPose();
            Physics.SyncTransforms();
        }
        public bool PlayChapterPose(string next)
        {
            if(!Fighter || !Fighter.motion)return false;
            if(next=="Idle"){Fighter.CancelForChapter();return true;}
            if((next=="Walk" || next=="Run") && Fighter.motion.Key!=next)Fighter.motion.Play(next);
            if(next=="Interaction" && Fighter.motion.Find("Interaction")!=null)Fighter.motion.Play("Interaction");
            return true;
        }
        void OnGUI()
        {
            if(!health || health.IsDead || Chapter.SessionBlocked || Chapter.ModalOpen || Chapter.PreparationOpen || DemoPresentation.Active)return;
            var matrix=GUI.matrix;GUI.matrix=Matrix4x4.Scale(new Vector3(Screen.width/1440f,Screen.height/900f,1));
            if(Arena.TryGetLockMarker(out var point)){GUI.color=Color.white;GUI.DrawTexture(new Rect(point.x*1440-4,(1-point.y)*900-4,8,8),Texture2D.whiteTexture);}
            if(inspecting)
            {
                GUI.Box(new Rect(470,170,500,515),"MOTION LIBRARY / F8 to return");int i=0;
                foreach(var entry in Fighter.motion.library)
                    if(GUI.Button(new Rect(490+(i%2)*235,210+(i++/2)*42,225,35),entry.key))Fighter.motion.Play(entry.key);
            }
            GUI.matrix=matrix;
        }
        void OnDestroy(){Capture(false);if(Arena){Arena.CameraRig.ResolvePosition=null;Arena.TargetEligible=null;}if(entranceBoundary)Destroy(entranceBoundary);}
    }
}

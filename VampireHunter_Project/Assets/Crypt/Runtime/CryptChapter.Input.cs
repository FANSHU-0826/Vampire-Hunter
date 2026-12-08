using System;
using UnityEngine;

namespace VampireHunter.Crypt
{
    public sealed partial class CryptChapter
    {
        // These bounds also drive the HUD drawing at the same reference resolution.
        static readonly Rect ChapterHud = new Rect(24, 20, 420, 77);
        static readonly Rect PreparationButton = new Rect(1220, 26, 190, 44);
        static readonly Rect ObjectiveHud = new Rect(1098, 115, 312, 178);
        static readonly Rect StatusHud = new Rect(24, 790, 1386, 96);
        static readonly Rect GuardianHud = new Rect(480, 28, 480, 66);
        static readonly Rect MemoryHud = new Rect(455, 718, 530, 35);
        static readonly Rect ActionHud = new Rect(495, 635, 450, 75);
        bool ShowPreparationButton => string.IsNullOrEmpty(Action) || Action == "Basic Attack";
        bool ShowGuardianHud => elite && progress.InCombat && elite.gameObject.activeSelf;
        bool ShowMemoryHud => setPieces && setPieces.MemoryPlaying && !menu && !ModalOpen;
        bool ShowActionHud => !string.IsNullOrEmpty(Action) && Action != "Basic Attack" && Action != "Hit";

        CryptInputFrame inputFrame;
        public Vector2 MovementInput => inputFrame.Move;
        public bool DodgePressed => inputFrame.Dodge;
        public bool OwnsPointerInput => true;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // Inject sampled frames into the production Update path for deterministic combination tests.
        [NonSerialized] public Func<CryptInputFrame> InputOverride;
#endif
        public bool IsHudPoint(Vector2 point)
        {
            var gui = new Vector2(point.x * 1440 / Screen.width, (Screen.height - point.y) * 900 / Screen.height);
            return (!string.IsNullOrEmpty(SaveNotice) && SaveNoticeHud.Contains(gui)) || ChapterHud.Contains(gui) || ObjectiveHud.Contains(gui) || StatusHud.Contains(gui)
                || (ShowPreparationButton && PreparationButton.Contains(gui))
                || (ShowGuardianHud && GuardianHud.Contains(gui))
                || (ShowMemoryHud && MemoryHud.Contains(gui))
                || (ShowActionHud && ActionHud.Contains(gui));
        }
        void ReadAndProcessInput()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            inputFrame=InputOverride!=null?InputOverride():CryptInputFrame.Read();
#else
            inputFrame=CryptInputFrame.Read();
#endif
            var combat=GetComponent<CryptCombatDriver>();
            if(combat){combat.ProcessInput(inputFrame);return;}
            if(health.IsDead)return;
            if(inputFrame.Escape){if(ModalOpen)CloseModal();else TogglePreparation();return;}
            if(!CanRequestAction)return;
            // Explicit actions take precedence over locomotion; the motor remains the only mover.
            if(inputFrame.Burst && TryPointerBurst())return;
            if(inputFrame.Potion && TryHeal(false))return;
            if(inputFrame.Regenerate && TryHeal(true))return;
            if(inputFrame.Absorb && TryAbsorb())return;
            if(inputFrame.Dodge)
            {
                var forward=Vector3.ProjectOnPlane(movement.viewCamera.transform.forward,Vector3.up).normalized;
                var right=Vector3.ProjectOnPlane(movement.viewCamera.transform.right,Vector3.up).normalized;
                var direction=(right*inputFrame.Move.x+forward*inputFrame.Move.y).normalized;
                if(movement.TryDodge(direction.sqrMagnitude>.01f?direction:transform.forward))return;
            }
            if(inputFrame.Move.sqrMagnitude>.01f)
            {
                if(TryCancelBasicAttack()){movement.TakeManualControl();GetComponent<HunterGameplayAnimator>()?.SetState("Run");}
                return;
            }
            if(inputFrame.Click && !TryPreparationGuardianClick(inputFrame.Pointer,inputFrame.PointerOverUI) && !TryCryptInteractionClick(inputFrame.Pointer,inputFrame.PointerOverUI))movement.TryWorldClick(inputFrame.Pointer,inputFrame.PointerOverUI);
        }
        bool TryPreparationGuardianClick(Vector2 pointer,bool overUI)
        {
            if(overUI || IsHudPoint(pointer) || !elite || progress.InCombat)return false;
            if(!Physics.Raycast(movement.viewCamera.ScreenPointToRay(pointer),out var hit,200))return false;
            return RejectUnstartedGuardian(hit.collider.GetComponentInParent<DemoEnemy>());
        }
        public bool RejectUnstartedGuardian(DemoEnemy target)
        {
            if(!target || !elite || target.gameObject!=elite.gameObject || progress.InCombat || progress.cleared || !elite.gameObject.activeInHierarchy)return false;
            TryCancelBasicAttack();movement.SelectEnemy(null);movement.TakeManualControl();
            Notice="The ritual has not begun. Equip Blood Burst, then begin the fight from Preparation (Esc) or the Rune Stone.";
            return true;
        }
        public bool TryPreparationGuardianAttack()
        {
            if(!elite || progress.InCombat || progress.cleared || !elite.gameObject.activeInHierarchy)return false;
            Vector3 delta=elite.transform.position-transform.position;delta.y=0;
            if(delta.magnitude>2.7f || Vector3.Dot(transform.forward,delta.normalized)<.72f ||
                Physics.Linecast(transform.position+Vector3.up,elite.transform.position+Vector3.up,1<<8,QueryTriggerInteraction.Ignore))return false;
            return RejectUnstartedGuardian(elite.GetComponent<DemoEnemy>());
        }
        bool RejectPreparationBurst(Vector3 point)
        {
            return elite && !progress.InCombat && !progress.cleared && elite.gameObject.activeInHierarchy &&
                Vector3.Distance(point,elite.transform.position)<=3.2f && RejectUnstartedGuardian(elite.GetComponent<DemoEnemy>());
        }
        bool TryPointerBurst()
        {
            if(inputFrame.PointerOverUI || IsHudPoint(inputFrame.Pointer))
            {Notice="Move the pointer onto visible ground to aim Blood Burst.";return false;}
            if(Physics.Raycast(movement.viewCamera.ScreenPointToRay(inputFrame.Pointer),out var hit,100,movement.groundMask))return TryBurst(hit.point);
            Notice="Aim at visible ground within 8 metres.";return false;
        }
    }
}

using UnityEngine;

// The Room 01 Demo uses a short manual guard window for feedback testing.
public sealed class CourtyardGuard : MonoBehaviour
{
    CourtyardChapter chapter;
    CourtyardEffects effects;
    DemoMovement movement;
    float expires, readyAt;
    public bool IsGuarding => Time.time < expires;

    public void Initialize(CourtyardChapter owner,CourtyardEffects feedback)
    {
        chapter=owner;
        effects=feedback;
        movement=GetComponent<DemoMovement>();
    }

    void Update()
    {
        if(Input.GetMouseButtonDown(1))Raise();
    }

    public bool Raise()
    {
        if(!chapter || !chapter.CombatActive || Time.time<readyAt || chapter.PlayerHealth.IsDead ||
            movement.IsDodging || CourtyardPresentation.BlocksInput || FieldNotesJournal.BlocksInput)return false;
        expires=Time.time+.30f;
        readyAt=Time.time+.78f;
        return true;
    }

    public bool TryDeflect(Vector3 from)
    {
        if(!IsGuarding)return false;
        var direction=Vector3.ProjectOnPlane(from-transform.position,Vector3.up);
        if(direction.sqrMagnitude<.01f || Vector3.Dot(transform.forward,direction.normalized)<.34f)return false;
        expires=0;
        effects.Deflect(transform.position+Vector3.up*1.05f+direction.normalized*.52f);
        return true;
    }

    public void ResetGuard() => expires=readyAt=0;
}

using UnityEngine;

// Optional chapter contract. Existing prologue objects have no implementer.
public interface IDemoChapterHooks
{
    bool BlocksActions { get; }
    bool BlocksWorldClick(Vector2 screenPosition);
    void OnPlayerDamaged();
    void TickHealthInput();
}

public interface IDemoEnemyHooks
{
    void ReceiveBasicHit(int amount);
}

// Opt-in timed melee. Chapters without this interface retain their original motor.
public interface IDemoTimedCombatHooks
{
    bool TryBeginBasicAttack(DemoEnemy target);
    bool TryCancelBasicAttack();
}

// Optional frame input owner; old chapters keep reading Unity input directly.
public interface IDemoInputHooks
{
    Vector2 MovementInput { get; }
    bool DodgePressed { get; }
    bool OwnsPointerInput { get; }
}

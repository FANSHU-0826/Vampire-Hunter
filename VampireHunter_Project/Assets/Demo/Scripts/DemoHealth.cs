using UnityEngine;
using UnityEngine.SceneManagement;

public interface IDemoChapterHealthHandler
{
    void EnemyDefeated();
    bool RetryAtCheckpoint();
}

public interface IDemoDamageHandler
{
    bool HandleDamage(int amount, bool unblockable);
    void HealthRestored(int hp, bool retry);
}

public class DemoHealth : MonoBehaviour
{
    public int maxHealth = 100;
    public int Health { get; private set; }
    public bool IsDead => Health <= 0;
    public bool Victory { get; private set; }
    public event System.Action Damaged;
    float feedbackUntil;
    void Awake() { Health = maxHealth; }
    public void TakeDamage(int amount,Vector3 source)
    {
        var guard=GetComponent<CourtyardGuard>();
        if(amount>0 && !IsDead && guard && guard.TryDeflect(source))return;
        TakeDamage(amount);
    }
    public void TakeDamage(int amount, bool unblockable = false)
    {
        var damageHandler = GetComponent<IDemoDamageHandler>();
        if (damageHandler != null && damageHandler.HandleDamage(amount, unblockable)) return;
        if (!Victory && TryGetComponent(out VampireCombatTest.FormalCombat combat) && combat.Hunter)
        {
            if (!combat.Hunter.IsInvulnerable) combat.Hunter.ChapterDamage(amount);
            return;
        }
        var movement = GetComponent<DemoMovement>();
        if (IsDead || Victory || amount <= 0 || (movement && movement.IsInvulnerable)) return;
        Health = Mathf.Max(0, Health - amount);
        feedbackUntil = Time.time + 1f;
        Damaged?.Invoke();
    }
    public void ShowVictory()
    {
        if (IsDead) return;
        var chapter = GetComponent<IDemoChapterHealthHandler>();
        if (chapter != null) { chapter.EnemyDefeated(); return; }
        var flow = GetComponent<DemoPrologueFlow>();
        if (flow) flow.EnemyDefeated(); else Victory = true;
    }
    public void CompletePrologue() { if (!IsDead) Victory = true; }
    internal void ApplyCombatHealth(int hp)
    {
        bool damaged = hp < Health;
        Health = hp;
        if (!damaged) return;
        feedbackUntil = Time.time + 1f;
        Damaged?.Invoke();
    }

    public void RestoreChapterHealth(int value)
    {
        ApplyCombatHealth(Mathf.Clamp(value, 0, maxHealth));
        Victory = false;
        GetComponent<IDemoDamageHandler>()?.HealthRestored(Health, false);
    }

    public void RestoreHealth(int value)
    {
        Health = Mathf.Clamp(value, 1, maxHealth);
        Victory = false;
        if (TryGetComponent(out VampireCombatTest.FormalCombat combat)) combat.RestoreHealth(Health, false);
    }
    public void RestoreForRetry()
    {
        Health = maxHealth;
        Victory = false;
        feedbackUntil = 0;
        GetComponent<IDemoDamageHandler>()?.HealthRestored(Health, true);
        if (TryGetComponent(out VampireCombatTest.FormalCombat combat)) combat.RestoreHealth(Health, true);
    }
    void Update()
    {
        var chapterInput = GetComponent<IDemoChapterHooks>();
        if (chapterInput != null) { chapterInput.TickHealthInput(); return; }

        if (CourtyardPresentation.BlocksInput || FieldNotesJournal.BlocksInput || PrologueNarrative.BlocksInput || EvidenceInspection.IsOpen || Time.frameCount <= EvidenceInspection.BlockWorldInputThroughFrame) return;
        if ((IsDead || (Victory && !GetComponent<VampireCombatTest.FormalCombat>())) && Input.GetKeyDown(KeyCode.R))
        {
            var chapter = GetComponent<IDemoChapterHealthHandler>();
            if (IsDead && chapter != null && chapter.RetryAtCheckpoint()) return;
            var flow = GetComponent<DemoPrologueFlow>();
            if (IsDead && flow && flow.RetryAtCheckpoint()) return;
            FieldNotesJournal.Ensure().NewGame();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
    void OnGUI()
    {
        if(CinematicChapterReveal.IsPlaying || GetComponent<CourtyardPresentation>() || GetComponent<IDemoChapterHooks>() != null)return;
        if (EvidenceInspection.IsOpen) return;
        DemoUiStyle.Apply();
        // Health is drawn by the unified exploration HUD.
        if (IsDead || (Victory && !GetComponent<VampireCombatTest.FormalCombat>())) GUI.Box(new Rect(240, 72, 270, 45), IsDead ? "Fallen — R to retry" : "Area clear — R to restart");
    }
}

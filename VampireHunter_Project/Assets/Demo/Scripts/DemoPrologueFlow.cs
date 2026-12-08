using UnityEngine;
using UnityEngine.AI;

public class DemoPrologueFlow : MonoBehaviour
{
    public GameObject enemy;
    public GameObject mentorClue;
    public Transform checkpoint;
    [SerializeField] Transform castleRevealArrival;
    public bool CheckpointActive { get; private set; }
    Vector3 enemyStart;
    internal bool UsesCastleReveal => gameObject.scene.name == CourtyardRegionLink.OrbitPrologueScene;
    public enum Stage { Investigate, Hunt, MentorClue, Complete }
    public Stage Current { get; private set; } = Stage.Investigate;
    void Awake()
    {
        if (enemy) enemy.SetActive(false);
        if (mentorClue) mentorClue.SetActive(false);
    }
    public void BeginHunt()
    {
        if (Current != Stage.Investigate) return;
        Current = Stage.Hunt;
        if (enemy) { enemyStart = enemy.transform.position; enemy.SetActive(true); }
        RecordPrologueHuntProgress();
    }

    void RecordPrologueHuntProgress()
    {
        var save = CourtyardSave.Read();
        bool changed = false;
        if (!save.hiddenCPrologueHunt)
        {
            save.hiddenCPrologueHunt = true;
            save.hiddenCommittedC += 5;
            changed = true;
        }
        bool hasFormalCombat = GetComponent<VampireCombatTest.FormalCombat>() != null;
        if ((UsesCastleReveal || hasFormalCombat) && !save.holyWaterUnlocked)
        {
            save.holyWaterUnlocked = true;
            changed = true;
        }
        if (changed)
        {
            var health = GetComponent<DemoHealth>();
            if (health) save.hp = Mathf.Max(1, health.Health);
            save.fieldNotes = FieldNotesJournal.Ensure().ExportRecords();
            save.Write();
        }
        if (TryGetComponent(out VampireCombatTest.FormalCombat combat))
            combat.SetSkillsUnlocked(save.holyWaterUnlocked, save.silverDashUnlocked);
    }
    public void EnemyDefeated()
    {
        if (Current != Stage.Hunt) return;
        Current = Stage.MentorClue;
        if (mentorClue && !UsesCastleReveal) mentorClue.SetActive(true);
    }
    public void DiscoverMentorClue()
    {
        if (Current != Stage.MentorClue) return;
        if (!UsesCastleReveal && PrologueNarrative.Instance) PrologueNarrative.Instance.Mentor();
    }
    public void FinishMentorStory()
    {
        if(Current != Stage.MentorClue) return;
        Current = Stage.Complete;
        if (UsesCastleReveal) FieldNotesJournal.Ensure().Record("mentor");
        GetComponent<DemoHealth>().CompletePrologue();
    }
    void Update()
    {
        if (PrologueNarrative.BlocksInput || EvidenceInspection.IsOpen || Time.frameCount <= EvidenceInspection.BlockWorldInputThroughFrame) return;
        if (UsesCastleReveal && Current == Stage.MentorClue && mentorClue &&
            DemoMelee.HorizontalDistance(transform, mentorClue.transform) <= 2.8f &&
            Mathf.Abs(transform.position.y - mentorClue.transform.position.y) < 1.5f &&
            TryGetComponent(out CourtyardRegionLink link) && link.overlookExit)
        {
            var reveal = GetComponent<PrologueCastleReveal>();
            if (!reveal) reveal = gameObject.AddComponent<PrologueCastleReveal>();
            reveal.Begin(this, link.overlookExit, castleRevealArrival);
        }
        if (Current == Stage.Hunt && checkpoint && !CheckpointActive &&
            Vector3.Distance(transform.position, checkpoint.position) <= 5f) CheckpointActive = true;
    }
    public bool RetryAtCheckpoint()
    {
        if (!CheckpointActive || Current != Stage.Hunt || !checkpoint || !enemy) return false;
        var agent = GetComponent<NavMeshAgent>();
        if (!agent || !agent.isOnNavMesh || !NavMesh.SamplePosition(checkpoint.position, out var point, 3f, NavMesh.AllAreas)) return false;
        GetComponent<DemoMovement>().ResetAfterFailure();
        if (!agent.Warp(point.position)) return false;
        enemy.SetActive(true);
        enemy.GetComponent<DemoEnemy>().ResetForRetry(enemyStart);
        GetComponent<DemoHealth>().RestoreForRetry();
        return true;
    }
    public void ResumeCompletedRegion(int hp)
    {
        Current = Stage.Complete; CheckpointActive = true;
        if (enemy) enemy.SetActive(false);
        if (mentorClue && !UsesCastleReveal) mentorClue.SetActive(true);
        GetComponent<DemoHealth>().RestoreHealth(hp);
    }
    // Exploration objectives are presented by PrologueHud.
}

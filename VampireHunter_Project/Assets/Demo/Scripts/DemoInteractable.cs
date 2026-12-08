using UnityEngine;

public class DemoInteractable : MonoBehaviour
{
    public float range = 2.5f;
    [TextArea] public string evidenceText = "Evidence: A hunter's emblem lies in the dust.";
    public string clueId = "emblem";
    public event System.Action Activated;
    public bool examined { get; private set; }
    public string Activate()
    {
        if (clueId == "witness") { if (PrologueNarrative.Instance) PrologueNarrative.Instance.SpeakToWitness(this); Activated?.Invoke(); return "Speaking to the witness."; }
        if(!examined && PrologueNarrative.Instance) PrologueNarrative.Instance.Obtained(this);
        FieldNotesJournal.Ensure().Record(clueId);
        examined = true;
        var investigation = FindObjectOfType<DemoInvestigation>();
        if (investigation) investigation.Record(clueId);
        var flow = FindObjectOfType<DemoPrologueFlow>();
        if (flow && clueId == "mentor") flow.DiscoverMentorClue();
        Activated?.Invoke();
        return evidenceText;
    }
}

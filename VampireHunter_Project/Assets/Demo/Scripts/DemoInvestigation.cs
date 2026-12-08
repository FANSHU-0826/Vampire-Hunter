using UnityEngine;

public class DemoInvestigation : MonoBehaviour
{
    public bool HasEvidence { get; private set; }
    public bool HasWitness { get; private set; }
    public bool HasTrail { get; private set; }
    public bool requireTrail;
    public bool Concluded { get; private set; }
    public bool WrongAttempt { get; private set; }
    internal bool CanDeduce => !Concluded && HasEvidence && HasWitness && (!requireTrail || HasTrail);
    public void Record(string id)
    {
        FieldNotesJournal.Ensure().Record(id);
        if (id == "emblem") HasEvidence = true;
        if (id == "witness") HasWitness = true;
        if (id == "trail") HasTrail = true;
    }
    public bool Resolve(bool forest)
    {
        if (!CanDeduce) return false;
        if (!forest) { WrongAttempt = true; return false; }
        Concluded = true;
        FieldNotesJournal.Ensure().RecordConclusion();
        var flow = GetComponent<DemoPrologueFlow>();
        if (flow) flow.BeginHunt();
        return true;
    }
    void Awake() { if(!GetComponent<PrologueNarrative>()) gameObject.AddComponent<PrologueNarrative>(); }
    public bool BlocksWorldClick(Vector2 screenPosition)
    {
        return PrologueNarrative.BlocksInput || (screenPosition.x > Screen.width * (1812f/2048f) && screenPosition.y > Screen.height - Screen.width * (68f/2048f));
    }
}

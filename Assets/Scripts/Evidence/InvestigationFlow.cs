using UnityEngine;

public sealed class InvestigationFlow : MonoBehaviour
{
    [SerializeField] private EvidenceController evidence;
    [SerializeField] private DialogueRunner dialogue;
    [SerializeField] private SessionController session;
    [SerializeField] private PalmShadowCue shadow;
    [SerializeField] private ContactInput contact;

    public bool CanPresent => evidence.OpenNote != null && dialogue.CanBeginEvidenceDialogue &&
        (evidence.Status(evidence.OpenNote.id) == EvidenceController.EvidenceState.Read && NodeFor(evidence.OpenNote.id) != null ||
        evidence.Status(evidence.OpenNote.id) == EvidenceController.EvidenceState.ContradictionResolved &&
        evidence.NextUnresolvedNote() != null);

    private void OnEnable()
    {
        dialogue.ChoiceCompleted += ResolveChoice;
        dialogue.NodeCompleted += OnNodeCompleted;
        dialogue.ReplyStarted += OnReplyStarted;
        contact.TrackedContactWithdrawn += dialogue.RecordTrackedWithdrawal;
    }

    private void OnDisable()
    {
        dialogue.ChoiceCompleted -= ResolveChoice;
        dialogue.NodeCompleted -= OnNodeCompleted;
        dialogue.ReplyStarted -= OnReplyStarted;
        contact.TrackedContactWithdrawn -= dialogue.RecordTrackedWithdrawal;
    }

    public bool Present()
    {
        if (!CanPresent)
            return false;

        string id = evidence.OpenNote.id;
        bool repeated = evidence.Status(id) == EvidenceController.EvidenceState.ContradictionResolved;
        bool began = repeated ? dialogue.QueueEvidenceRemark("D17") : dialogue.BeginEvidenceDialogue(NodeFor(id));
        if (!began)
            return false;

        evidence.Close();
        return true;
    }

    private void ResolveChoice(string nodeId, DialogueChoice choice)
    {
        string note = nodeId switch { "D06" => "N1", "D08" => "N2", "D10" => "N3", _ => null };
        if (note != null && evidence.ResolveContradiction(note, choice.id) && note == "N3")
            session.Data.disputedClaims.Add(new JournalClaim("N3", "Эхо", "Если попрощаешься, Анна исчезнет"));
    }

    private void OnNodeCompleted(string nodeId)
    {
        if (nodeId == "D07")
            evidence.RevealNext("N2");
        else if (nodeId == "D09")
            evidence.RevealNext("N3");
        else if (nodeId == "D11")
            session.BeginFinale();
    }

    private void OnReplyStarted(string choiceId)
    {
        if (choiceId == "D10-В-2")
            shadow.PlayOnce();
    }

    private string NodeFor(string id) => id switch
    {
        "N1" => "D06",
        "N2" when session.Data.dateExposed => "D08",
        "N3" when session.Data.nicknameExposed => "D10",
        _ => null
    };
}

using UnityEngine;

public sealed class InvestigationFlow : MonoBehaviour
{
    [SerializeField] private EvidenceController evidence;
    [SerializeField] private DialogueRunner dialogue;

    public bool CanPresent => evidence.OpenNote != null &&
        evidence.OpenNote.id == "N1" &&
        evidence.Status("N1") == EvidenceController.EvidenceState.Read &&
        dialogue.CanBeginEvidenceDialogue;

    private void OnEnable()
    {
        dialogue.ChoiceCompleted += ResolveChoice;
        dialogue.NodeCompleted += OnNodeCompleted;
    }

    private void OnDisable()
    {
        dialogue.ChoiceCompleted -= ResolveChoice;
        dialogue.NodeCompleted -= OnNodeCompleted;
    }

    public bool Present()
    {
        if (!CanPresent || !dialogue.BeginEvidenceDialogue("D06"))
            return false;

        evidence.Close();
        return true;
    }

    private void ResolveChoice(string nodeId, DialogueChoice choice)
    {
        if (nodeId == "D06")
            evidence.ResolveContradiction("N1", choice.id);
    }

    private void OnNodeCompleted(string nodeId)
    {
        if (nodeId == "D07")
            evidence.RevealNext("N2");
    }
}

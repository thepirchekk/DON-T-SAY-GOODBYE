using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class EvidenceController : MonoBehaviour
{
    public enum EvidenceState { Hidden, Available, Read, ContradictionResolved }

    [Serializable]
    private sealed class Slot
    {
        public EvidenceDefinition definition;
        public GameObject view;
    }

    [SerializeField] private SessionController session;
    [SerializeField] private IntroductionFlow introduction;
    [SerializeField] private Slot[] slots;

    private readonly Dictionary<string, EvidenceState> states = new(StringComparer.Ordinal);

    public EvidenceDefinition OpenNote { get; private set; }
    public bool ShowsBack { get; private set; }
    public event Action Changed;
    public event Action<string> ContradictionResolved;
    public event Action Progressed;

    private void OnEnable()
    {
        session.OnPhaseChanged += OnPhaseChanged;
        session.OnSessionReset += ResetEvidence;
        introduction.N1Requested += OpenInitialNote;
    }

    private void OnDisable()
    {
        session.OnPhaseChanged -= OnPhaseChanged;
        session.OnSessionReset -= ResetEvidence;
        introduction.N1Requested -= OpenInitialNote;
    }

    public EvidenceState Status(string id) => states.TryGetValue(id, out var state) ? state : EvidenceState.Hidden;

    public static string SelectionLabel(int index) => index switch
    {
        0 => "Выбрать первую записку",
        1 => "Выбрать вторую записку",
        2 => "Выбрать третью записку",
        _ => throw new ArgumentOutOfRangeException(nameof(index))
    };

    public EvidenceDefinition Find(string id)
    {
        foreach (var slot in slots)
        {
            if (slot.definition.id == id)
                return slot.definition;
        }
        return null;
    }

    public string NextUnresolvedNote()
    {
        foreach (var slot in slots)
        {
            string id = slot.definition.id;
            if (Status(id) is EvidenceState.Available or EvidenceState.Read)
                return id;
        }
        return null;
    }

    public bool Open(string id)
    {
        if (session.State != GameState.Investigation || !session.CanSelectChoice || Status(id) == EvidenceState.Hidden)
            return false;

        EvidenceDefinition item = Find(id);
        if (item == null || OpenNote == item)
            return false;

        OpenNote = item;
        ShowsBack = false;
        Refresh();
        return true;
    }

    public void ToggleSide()
    {
        if (OpenNote == null)
            return;

        ShowsBack = !ShowsBack;
        Changed?.Invoke();
    }

    public bool MarkRead()
    {
        if (OpenNote == null || Status(OpenNote.id) != EvidenceState.Available)
            return false;

        states[OpenNote.id] = EvidenceState.Read;
        if (!session.Data.readNoteIds.Contains(OpenNote.id))
            session.Data.readNoteIds.Add(OpenNote.id);

        Progressed?.Invoke();
        Changed?.Invoke();
        return true;
    }

    public bool ResolveContradiction(string id, string choiceId)
    {
        EvidenceDefinition note = Find(id);
        if (session.State != GameState.Investigation || note == null || Status(id) != EvidenceState.Read ||
            !string.Equals(note.correctChoiceId, choiceId, StringComparison.Ordinal))
            return false;

        switch (id)
        {
            case "N1":
                session.Data.dateExposed = true;
                break;
            case "N2" when session.Data.dateExposed:
                session.Data.nicknameExposed = true;
                break;
            case "N3" when session.Data.nicknameExposed:
                session.Data.ruleExposed = true;
                break;
            default:
                return false;
        }
        states[id] = EvidenceState.ContradictionResolved;
        ContradictionResolved?.Invoke(id);
        Progressed?.Invoke();
        Changed?.Invoke();
        return true;
    }

    public bool RevealNext(string id)
    {
        bool prerequisite = id switch
        {
            "N2" => session.Data.dateExposed,
            "N3" => session.Data.nicknameExposed,
            _ => false
        };
        if (session.State != GameState.Investigation || !prerequisite || Status(id) != EvidenceState.Hidden)
            return false;

        Reveal(id);
        Refresh();
        return true;
    }

    public void Close()
    {
        if (OpenNote == null)
            return;

        OpenNote = null;
        ShowsBack = false;
        Refresh();
    }

#if UNITY_EDITOR
    public bool OpenForDebug(string id)
    {
        if (session.State != GameState.Investigation || Find(id) == null)
            return false;

        Reveal(id);
        return Open(id);
    }
#endif

    private void Reveal(string id)
    {
        if (Status(id) == EvidenceState.Hidden)
            states[id] = EvidenceState.Available;
    }

    private void OpenInitialNote() => Open("N1");

    private void ResetEvidence()
    {
        OpenNote = null;
        ShowsBack = false;
        states.Clear();
        Refresh();
    }

    private void OnPhaseChanged(GameState phase)
    {
        if (phase == GameState.Investigation && introduction.HasUnlockedN1)
            Reveal("N1");
        else if (phase != GameState.Investigation)
        {
            OpenNote = null;
            ShowsBack = false;
        }
        Refresh();
    }

    private void Refresh()
    {
        foreach (var slot in slots)
            slot.view.SetActive(session.State == GameState.Investigation &&
                Status(slot.definition.id) != EvidenceState.Hidden && OpenNote != slot.definition);
        Changed?.Invoke();
    }
}

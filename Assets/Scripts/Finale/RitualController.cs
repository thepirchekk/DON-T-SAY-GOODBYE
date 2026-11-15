using System;
using UnityEngine;

public sealed class RitualController : MonoBehaviour
{
    [SerializeField] private SessionController session;
    [SerializeField] private DialogueRunner dialogue;
    [SerializeField] private BoardView board;
    [SerializeField] private Transform note;

    private Vector3 originalNotePosition;
    private Quaternion originalNoteRotation;
    private Vector3 circle;
    private bool explanationHeard;
    private bool noteInCircle;
    private bool emptyCircleConfirmed;
    private bool needsPreamble;

    public FinalChoice Choice => session.Data.finalChoice;
    public RitualStep Step => session.Data.ritualStep;
    public bool NoteInCircle => noteInCircle;
    public bool EmptyCircleConfirmed => emptyCircleConfirmed;
    public bool ExplanationHeard => explanationHeard;
    public bool CanCancel => session.State == GameState.Finale && session.CanSelectChoice &&
        Choice != FinalChoice.None && Step != RitualStep.AwaitingEpilogue;
    public string Notice { get; private set; } = "";
    public RitualConfirmation Confirmation { get; private set; }

    public event Action Changed;
    public event Action<RitualConfirmation> Confirmed;

    private void Awake()
    {
        originalNotePosition = note.localPosition;
        originalNoteRotation = note.localRotation;
    }

    private void OnEnable()
    {
        dialogue.NodeCompleted += OnNodeCompleted;
        session.OnPhaseChanged += OnPhaseChanged;
        session.OnSessionReset += ResetRitual;
    }

    private void OnDisable()
    {
        dialogue.NodeCompleted -= OnNodeCompleted;
        session.OnPhaseChanged -= OnPhaseChanged;
        session.OnSessionReset -= ResetRitual;
    }

    private void Update()
    {
        if (session.State != GameState.Finale || !session.CanSelectChoice)
            return;

        if (needsPreamble && dialogue.QueueScripted("D12", includeAlternatePrefix: session.Data.invitationHeard))
            needsPreamble = false;

        if (Step != RitualStep.MovingNote)
            return;

        note.localPosition = Vector3.MoveTowards(note.localPosition, circle, 0.7f * Time.unscaledDeltaTime);
        if (note.localPosition != circle)
            return;

        noteInCircle = true;
        SetStep(RitualStep.RouteLine);
        dialogue.QueueScripted("D14", 1);
    }

    public bool AskExplanation()
    {
        if (!CanChooseRoute() || explanationHeard || !dialogue.QueueScripted("D13"))
            return false;

        SetStep(RitualStep.Explanation);
        return true;
    }

    public bool SelectRoute(FinalChoice choice)
    {
        if (!CanChooseRoute())
            return false;

        string id = choice switch
        {
            FinalChoice.NameAnna => "D14",
            FinalChoice.SealWithoutName => "D15",
            FinalChoice.LeaveOpen => "D16",
            _ => null
        };
        if (id == null || !dialogue.QueueScripted(id))
            return false;

        session.Data.finalChoice = choice;
        SetStep(RitualStep.RouteLine);
        return true;
    }

    public bool ChooseEvidence(string id)
    {
        if (!CanAct(RitualStep.ChooseNote))
            return false;

        if (id != "N2")
        {
            Notice = "Выберите личную записку про жёлтый шарф.";
            Changed?.Invoke();
            return false;
        }

        note.gameObject.SetActive(true);
        SetStep(RitualStep.PlaceNote);
        return true;
    }

    public bool PlaceNoteInCircle()
    {
        if (!CanAct(RitualStep.PlaceNote) || !board.TryGetSymbol("КРУГ", out circle))
            return false;

        circle.y = Mathf.Max(circle.y + 0.005f, originalNotePosition.y);
        note.localRotation = Quaternion.Euler(0, 90, 0);
        SetStep(RitualStep.MovingNote);
        return true;
    }

    public bool ConfirmEmptyCircle()
    {
        if (!CanAct(RitualStep.EmptyCircle) || noteInCircle)
            return false;

        emptyCircleConfirmed = true;
        SetStep(RitualStep.Confirm);
        return true;
    }

    public bool Cancel()
    {
        if (!CanCancel)
            return false;

        dialogue.StopScripted();
        session.Data.finalChoice = FinalChoice.None;
        ResetNote();
        SetStep(RitualStep.Routes);
        return true;
    }

    public bool Confirm(RitualConfirmation action)
    {
        if (!CanAct(RitualStep.Confirm) || Confirmation != RitualConfirmation.None)
            return false;

        bool valid = Choice switch
        {
            FinalChoice.NameAnna => noteInCircle && action == RitualConfirmation.Goodbye,
            FinalChoice.SealWithoutName => emptyCircleConfirmed && !noteInCircle && action == RitualConfirmation.Goodbye,
            FinalChoice.LeaveOpen => action == RitualConfirmation.Yes,
            _ => false
        };
        if (!valid)
            return false;

        Confirmation = action;
        SetStep(RitualStep.AwaitingEpilogue);
        Confirmed?.Invoke(action);
        session.BeginEnding();
        return true;
    }

    private bool CanChooseRoute() => CanAct(RitualStep.Routes);
    private bool CanAct(RitualStep step) => session.State == GameState.Finale && session.CanSelectChoice && Step == step;

    private void OnNodeCompleted(string id)
    {
        if (session.State != GameState.Finale)
            return;

        switch (id)
        {
            case "D12":
                SetStep(RitualStep.Routes);
                break;
            case "D13":
                explanationHeard = true;
                SetStep(RitualStep.Routes);
                break;
            case "D14":
                SetStep(noteInCircle ? RitualStep.Confirm : RitualStep.ChooseNote);
                break;
            case "D15":
                SetStep(RitualStep.EmptyCircle);
                break;
            case "D16":
                SetStep(RitualStep.Confirm);
                break;
        }
    }

    private void OnPhaseChanged(GameState phase)
    {
        if (phase == GameState.Finale && Step == RitualStep.Preamble && dialogue.CurrentNode == null)
            needsPreamble = true;
        if (phase == GameState.Finale && (Step == RitualStep.PlaceNote || Step == RitualStep.MovingNote || noteInCircle))
            note.gameObject.SetActive(true);
        Changed?.Invoke();
    }

    private void SetStep(RitualStep step)
    {
        session.Data.ritualStep = step;
        Notice = "";
        Changed?.Invoke();
    }

    private void ResetRitual()
    {
        explanationHeard = needsPreamble = false;
        Confirmation = RitualConfirmation.None;
        ResetNote();
        SetStep(RitualStep.Preamble);
    }

    private void ResetNote()
    {
        note.localPosition = originalNotePosition;
        note.localRotation = originalNoteRotation;
        note.gameObject.SetActive(false);
        noteInCircle = emptyCircleConfirmed = false;
    }
}

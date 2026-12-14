using UnityEngine;

public sealed class IntroductionFlow : MonoBehaviour
{
    private enum TrainingStep { WaitForContact, RemoveContact, RestoreContact, Complete }

    [SerializeField] private SessionController session;
    [SerializeField] private DialogueRunner dialogue;

    private TrainingStep training;
    [SerializeField] private GameObject note;

    public bool Acknowledged { get; private set; }
    public bool HasUnlockedN1 => session.Data.disputedClaims.Exists(claim => claim.evidenceId == "N2");
    public bool N1Opened { get; private set; }
    public bool AwaitingIntro => session.State == GameState.Introduction && !Acknowledged;
    public bool IsTraining => dialogue.IsPlaying && dialogue.CurrentNode != null &&
        dialogue.CurrentNode.id == "D01" && training != TrainingStep.Complete;
    public string TrainingInstruction(bool usesHands) => training switch
    {
        TrainingStep.RemoveContact => usesHands ? "Снимите ладонь с отметки." : "Отпустите Grip.",
        TrainingStep.RestoreContact => usesHands ? "Верните ладонь на отметку." : "Снова зажмите Grip над отметкой.",
        _ => ""
    };

    public event System.Action Changed;
    public event System.Action N1Requested;

    private void OnEnable()
    {
        dialogue.NodeCompleted += RecordNode;
        dialogue.IntroductionCompleted += OnIntroCompleted;
        dialogue.Changed += ObserveContact;
        session.OnOverlayChanged += ObserveContact;
        session.OnPhaseChanged += RefreshNote;
        session.OnSessionReset += ResetFlow;
    }

    private void OnDisable()
    {
        dialogue.NodeCompleted -= RecordNode;
        dialogue.IntroductionCompleted -= OnIntroCompleted;
        dialogue.Changed -= ObserveContact;
        session.OnOverlayChanged -= ObserveContact;
        session.OnPhaseChanged -= RefreshNote;
        session.OnSessionReset -= ResetFlow;
    }

    public void Acknowledge()
    {
        if (!AwaitingIntro)
            return;

        Acknowledged = true;
        Changed?.Invoke();
    }

    public void OpenN1()
    {
        if (!HasUnlockedN1)
            return;

        if (dialogue.IsOptional && !dialogue.IsPlaying && !dialogue.HasPendingNode)
        {
            if (!dialogue.SkipOptional())
                return;
        }

        N1Opened = true;
        N1Requested?.Invoke();
        Changed?.Invoke();
    }

    private void ObserveContact()
    {
        if (!IsTraining || session.IsPaused)
            return;

        TrainingStep next = training switch
        {
            TrainingStep.WaitForContact when session.CanAdvanceStory => TrainingStep.RemoveContact,
            TrainingStep.RemoveContact when session.ContactIdle => TrainingStep.RestoreContact,
            TrainingStep.RestoreContact when session.CanAdvanceStory => TrainingStep.Complete,
            _ => training
        };
        if (next == training)
            return;

        training = next;
        Changed?.Invoke();
    }

    private void RecordNode(string id)
    {
        if (id == "D03")
            RecordClaim("N1", "Эхо", "Десятого ноября. Девяносто восьмого. Я запомнила дату");
        else if (id == "D04")
        {
            RecordClaim("N2", "Эхо", "Он называл меня Ласточкой");
            session.BeginInvestigation();
        }
        Changed?.Invoke();
    }

    private void RecordClaim(string evidenceId, string speaker, string text)
    {
        if (!session.Data.disputedClaims.Exists(claim => claim.evidenceId == evidenceId))
            session.Data.disputedClaims.Add(new JournalClaim(evidenceId, speaker, text));
    }

    private void OnIntroCompleted() => Changed?.Invoke();

    private void RefreshNote(GameState phase) =>
        note.SetActive(HasUnlockedN1 && phase == GameState.Investigation);

    private void ResetFlow()
    {
        Acknowledged = false;
        N1Opened = false;
        note.SetActive(false);
        training = TrainingStep.WaitForContact;
        Changed?.Invoke();
    }
}

using System;
using UnityEngine;

public sealed class HintController : MonoBehaviour
{
    [SerializeField] private SessionController session;
    [SerializeField] private EvidenceController evidence;
    [SerializeField] private DialogueRunner dialogue;
    [SerializeField] private JournalPanel journal;
    [SerializeField] private AtmosphereController atmosphere;
    [SerializeField] private SettingsStore settings;
    [SerializeField] private DialogueNode instruction;
    [SerializeField] private GameObject helpButton;
    [SerializeField] private TextMesh hintText;
    [SerializeField, Min(1)] private float firstAfter = 45;
    [SerializeField, Min(1)] private float secondAfter = 90;

    private string target;
    private float elapsed;
    private int stage;
    private bool manual;

    public bool Available => session.State == GameState.Investigation && !session.IsPaused &&
        !journal.IsJournalOpen && !dialogue.IsPlaying && !dialogue.HasPendingNode &&
        !atmosphere.BlocksReply && !string.IsNullOrEmpty(target);

    public string HighlightedNote => Available && (manual || session.CanAdvanceStory) && stage > 0 ? target : null;
    public event Action Changed;

    private void OnEnable()
    {
        session.OnPhaseChanged += OnPhase;
        session.OnOverlayChanged += Refresh;
        session.OnSessionReset += ResetHint;
        evidence.Changed += FindTarget;
        evidence.Progressed += ResetTimer;
        dialogue.Changed += Refresh;
        journal.Changed += Refresh;
        settings.Changed += Refresh;
        atmosphere.Changed += Refresh;
    }

    private void OnDisable()
    {
        session.OnPhaseChanged -= OnPhase;
        session.OnOverlayChanged -= Refresh;
        session.OnSessionReset -= ResetHint;
        evidence.Changed -= FindTarget;
        evidence.Progressed -= ResetTimer;
        dialogue.Changed -= Refresh;
        journal.Changed -= Refresh;
        settings.Changed -= Refresh;
        atmosphere.Changed -= Refresh;
    }

    private void Update()
    {
        if (!Available || !session.CanAdvanceStory)
            return;

        elapsed += Time.unscaledDeltaTime;
        int next = elapsed >= secondAfter ? 2 : elapsed >= firstAfter ? 1 : 0;
        if (next <= stage)
            return;

        stage = next;
        Refresh();
    }

    public void ShowHelp()
    {
        if (!Available)
            return;

        stage = Mathf.Max(stage, 1);
        manual = true;
        Refresh();
    }

    private void OnPhase(GameState _) => FindTarget();

    private void FindTarget()
    {
        string note = evidence.NextUnresolvedNote();
        if (target == note)
            return;

        target = note;
        ResetTimer();
    }

    private void ResetHint()
    {
        target = null;
        ResetTimer();
    }

    private void ResetTimer()
    {
        elapsed = 0;
        stage = 0;
        manual = false;
        Refresh();
    }

    private void Refresh()
    {
        helpButton.SetActive(Available);
        bool visible = HighlightedNote != null;
        hintText.gameObject.SetActive(visible);
        if (visible)
        {
            string question = stage == 2 ? dialogue.ChoiceText(evidence.Find(target).correctChoiceId) : null;
            hintText.characterSize = 0.018f * settings.TextMultiplier;
            hintText.text = question == null ? target + "\n" + TableText.Wrap(instruction.text, 52) :
                target + "\n" + TableText.Wrap(question, 52);
        }
        Changed?.Invoke();
    }
}

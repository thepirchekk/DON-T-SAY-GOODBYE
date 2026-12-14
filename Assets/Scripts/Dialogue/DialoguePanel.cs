using UnityEngine;

public sealed class DialoguePanel : MonoBehaviour
{
    [SerializeField] private DialogueRunner runner;
    [SerializeField] private SessionController session;
    [SerializeField] private GameObject[] cards;
    [SerializeField] private TextMesh[] labels;
    [SerializeField] private TextMesh subtitle;
    [SerializeField] private IntroductionFlow introduction;
    [SerializeField] private JournalPanel journal;
    [SerializeField] private RitualPanel ritual;
    [SerializeField] private ResultsPanel results;
    [SerializeField] private AtmosphereController atmosphere;
    [SerializeField] private SettingsStore settings;
    [SerializeField] private HintController hints;

    private ContactInput contact;
    private string ContactPrompt => contact.UsesHands
        ? "Положите ладонь на отметку."
        : "Держите контроллер на 5–15 см над отметкой и зажмите Grip.";

    private void Awake() => contact = GetComponent<ContactInput>();

    private void OnEnable()
    {
        contact.InputSourceChanged += Refresh;
        runner.Changed += Refresh;
        if (atmosphere != null)
            atmosphere.Changed += Refresh;
        hints.Changed += Refresh;
        if (introduction != null)
            introduction.Changed += Refresh;
        if (ritual != null)
            ritual.Changed += Refresh;
    }

    private void OnDisable()
    {
        contact.InputSourceChanged -= Refresh;
        runner.Changed -= Refresh;
        if (atmosphere != null)
            atmosphere.Changed -= Refresh;
        hints.Changed -= Refresh;
        if (introduction != null)
            introduction.Changed -= Refresh;
        if (ritual != null)
            ritual.Changed -= Refresh;
    }

    public void Submit(int index)
    {
        if (atmosphere != null && atmosphere.BlocksReply)
            return;

        if (session.State == GameState.Ending && index == 2 && results != null)
            results.SkipEpilogue();
        else if (introduction != null && introduction.AwaitingIntro)
            introduction.Acknowledge();
        else if (runner.IsPlaying)
        {
            if (index == 0 && (introduction == null || !introduction.IsTraining || !runner.OutputComplete))
                runner.Advance();
            else if (index == 1)
                runner.Repeat();
        }
        else if (runner.IsOptional && index == runner.Options.Count)
        {
            if (introduction != null)
                introduction.OpenN1();
            else
                runner.SkipOptional();
        }
        else if (runner.CurrentNode == null && session.State == GameState.Investigation && journal != null)
        {
            journal.OpenSlot(index);
        }
        else if (runner.CurrentNode == null && session.State == GameState.Finale && ritual != null)
        {
            ritual.Submit(index);
        }
        else if (runner.IsFinished && introduction != null)
        {
            introduction.OpenN1();
        }
        else
        {
            runner.SelectChoice(index);
        }
    }

    public void Refresh()
    {
        if (session.IsPaused || session.ContactTrackingInterrupted || (journal != null && journal.IsShowing))
            return;

        if (session.State == GameState.Results && results != null)
        {
            results.Refresh();
            return;
        }

        if (atmosphere != null && atmosphere.BlocksReply)
        {
            ClearCards();
            TableText.SetStatus(subtitle, session.ContactIdle ? $"Связь прервана. {ContactPrompt}"
                : settings.Subtitles ? atmosphere.Caption : "", settings.TextMultiplier);
            return;
        }

        if (introduction != null && introduction.AwaitingIntro)
        {
            SetCard(0, "Начать сеанс");
            SetCard(1, null);
            SetCard(2, null);
            TableText.SetStatus(subtitle, "Все голоса и события постановочные. Паузу можно открыть в любой момент.", settings.TextMultiplier);
        }
        else if (runner.IsPlaying)
        {
            bool training = introduction != null && introduction.IsTraining;
            SetCard(0, !training || !runner.OutputComplete ? "Далее" : null);
            SetCard(1, "Повторить");
            SetCard(2, null);
            string text = settings.Subtitles ? runner.CurrentSubtitle : "";
            if (training)
                text += "\n\n" + introduction.TrainingInstruction(contact.UsesHands);
            TableText.SetStatus(subtitle, text.Trim(), settings.TextMultiplier);
            if (session.State == GameState.Ending && results != null)
                results.AddSkipCard();
        }
        else if (runner.HasPendingNode)
        {
            ClearCards();
            TableText.SetStatus(subtitle, $"Вопрос выбран.\n{ContactPrompt}", settings.TextMultiplier);
            if (session.State == GameState.Ending && results != null)
            {
                TableText.SetStatus(subtitle, $"Эпилог.\n{ContactPrompt}", settings.TextMultiplier);
                results.AddSkipCard();
            }
        }
        else if (runner.CurrentNode != null)
        {
            var choices = runner.Options;
            for (int i = 0; i < cards.Length; i++)
                SetCard(i, i < choices.Count ? choices[i].text :
                    runner.IsOptional && i == choices.Count ? introduction == null ? "Пропустить" : EvidenceController.SelectionLabel(0) : null);
            TableText.SetStatus(subtitle, runner.IsOptional ? "Дополнительный вопрос" :
                introduction != null && runner.CurrentNode.id == "D01"
                    ? $"Выберите вопрос. {ContactPrompt}" : "", settings.TextMultiplier);
        }
        else
        {
            if (session.State == GameState.Investigation && journal != null)
            {
                journal.ShowAvailableNotes();
                return;
            }
            if (ritual != null && (session.State is GameState.Finale or GameState.Ending))
            {
                ritual.Refresh();
                if (session.State == GameState.Ending && results != null)
                    results.AddSkipCard();
                return;
            }
            ClearCards();
            if (runner.IsFinished && introduction != null && introduction.HasUnlockedN1)
            {
                SetCard(0, EvidenceController.SelectionLabel(0));
                TableText.SetStatus(subtitle, "Рабочая карточка появилась\nу правой кромки доски.", settings.TextMultiplier);
            }
            else
            {
                TableText.SetStatus(subtitle, runner.IsFinished ? "Знакомство завершено." : "", settings.TextMultiplier);
            }
        }
    }

    private void ClearCards()
    {
        for (int i = 0; i < cards.Length; i++)
            SetCard(i, null);
    }

    private void SetCard(int index, string text)
    {
        cards[index].SetActive(text != null);
        if (text == null)
            return;

        TableText.SetCardLabel(labels[index], text);
    }

}

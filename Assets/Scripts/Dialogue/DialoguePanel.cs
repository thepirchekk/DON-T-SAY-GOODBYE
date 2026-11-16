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

    private void OnEnable()
    {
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

        subtitle.characterSize = 0.023f * settings.TextMultiplier;
        if (session.State == GameState.Results && results != null)
        {
            results.Refresh();
            return;
        }

        if (atmosphere != null && atmosphere.BlocksReply)
        {
            ClearCards();
            subtitle.text = session.ContactIdle ? "Связь прервана. Верните ладонь на отметку."
                : settings.Subtitles ? TableText.Wrap(atmosphere.Caption, 41) : "";
            return;
        }

        if (introduction != null && introduction.AwaitingIntro)
        {
            SetCard(0, "Начать сеанс");
            SetCard(1, null);
            SetCard(2, null);
            subtitle.text = TableText.Wrap("Это игра. Все голоса и события постановочные. В любой момент можно открыть паузу.", 41);
        }
        else if (runner.IsPlaying)
        {
            bool training = introduction != null && introduction.IsTraining;
            SetCard(0, !training || !runner.OutputComplete ? "Далее" : null);
            SetCard(1, "Повторить");
            SetCard(2, null);
            string text = settings.Subtitles ? runner.Subtitle : "";
            if (training)
                text += "\n\n" + introduction.TrainingInstruction;
            subtitle.text = TableText.Wrap(text, 41);
            if (session.State == GameState.Ending && results != null)
                results.AddSkipCard();
        }
        else if (runner.HasPendingNode)
        {
            ClearCards();
            subtitle.text = "Вопрос выбран.\nВерните ладонь, чтобы услышать ответ.";
            if (session.State == GameState.Ending && results != null)
            {
                subtitle.text = "Верните ладонь для эпилога.";
                results.AddSkipCard();
            }
        }
        else if (runner.CurrentNode != null)
        {
            var choices = runner.Options;
            for (int i = 0; i < cards.Length; i++)
                SetCard(i, i < choices.Count ? choices[i].text :
                    runner.IsOptional && i == choices.Count ? introduction == null ? "Пропустить" : "Открыть N1" : null);
            subtitle.text = runner.IsOptional ? "Дополнительный вопрос" :
                introduction != null && runner.CurrentNode.id == "D01"
                    ? "Выберите вопрос, затем положите ладонь на отметку." : "";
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
                SetCard(0, "Открыть N1");
                subtitle.text = "Рабочая карточка появилась\nу правой кромки доски.";
            }
            else
            {
                subtitle.text = runner.IsFinished ? "Знакомство завершено." : "";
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

using System;
using System.Text;
using UnityEngine;

public sealed class DialoguePanel : MonoBehaviour
{
    [SerializeField] private DialogueRunner runner;
    [SerializeField] private SessionController session;
    [SerializeField] private GameObject[] cards;
    [SerializeField] private TextMesh[] labels;
    [SerializeField] private TextMesh subtitle;
    [SerializeField] private IntroductionFlow introduction;

    private void OnEnable()
    {
        runner.Changed += Refresh;
        if (introduction != null)
            introduction.Changed += Refresh;
    }

    private void OnDisable()
    {
        runner.Changed -= Refresh;
        if (introduction != null)
            introduction.Changed -= Refresh;
    }

    public void Submit(int index)
    {
        if (introduction != null && introduction.AwaitingIntro)
            introduction.Acknowledge();
        else if (runner.IsPlaying)
        {
            if (index == 0 && (introduction == null || !introduction.IsTraining || !runner.OutputComplete))
                runner.Advance();
            else if (index == 1)
                runner.Repeat();
        }
        else if (runner.IsOptional && index == runner.CurrentNode.choices.Length)
        {
            if (introduction != null)
                introduction.OpenN1();
            else
                runner.SkipOptional();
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
        if (session.IsPaused)
            return;

        if (introduction != null && introduction.AwaitingIntro)
        {
            SetCard(0, "Начать сеанс");
            SetCard(1, null);
            SetCard(2, null);
            subtitle.text = Wrap("Это игра. Все голоса и события постановочные. В любой момент можно открыть паузу.", 41);
        }
        else if (runner.IsPlaying)
        {
            bool training = introduction != null && introduction.IsTraining;
            SetCard(0, !training || !runner.OutputComplete ? "Далее" : null);
            SetCard(1, "Повторить");
            SetCard(2, null);
            string text = training ? runner.Subtitle + "\n\n" + introduction.TrainingInstruction : runner.Subtitle;
            subtitle.text = Wrap(text, 41);
        }
        else if (runner.HasPendingNode)
        {
            ClearCards();
            subtitle.text = "Вопрос выбран.\nВерните ладонь, чтобы услышать ответ.";
        }
        else if (runner.CurrentNode != null)
        {
            var choices = runner.CurrentNode.choices;
            for (int i = 0; i < cards.Length; i++)
                SetCard(i, i < choices.Length ? choices[i].text :
                    runner.IsOptional && i == choices.Length ? introduction == null ? "Пропустить" : "Открыть N1" : null);
            subtitle.text = runner.IsOptional ? "Дополнительный вопрос" :
                introduction != null && runner.CurrentNode.id == "D01"
                    ? "Выберите вопрос, затем положите ладонь на отметку." : "";
        }
        else
        {
            ClearCards();
            if (runner.IsFinished && introduction != null && introduction.HasUnlockedN1)
            {
                SetCard(0, introduction.N1Opened ? null : "Открыть N1");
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

        labels[index].characterSize = 0.022f;
        labels[index].text = Wrap(text, 14);
    }

    private static string Wrap(string prose, int width)
    {
        var result = new StringBuilder();
        foreach (string paragraph in prose.Split('\n'))
        {
            if (result.Length > 0)
                result.Append('\n');
            int columns = 0;
            foreach (string word in paragraph.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                if (columns > 0)
                {
                    if (columns + 1 + word.Length > width)
                    {
                        result.Append('\n');
                        columns = 0;
                    }
                    else
                    {
                        result.Append(' ');
                        columns++;
                    }
                }
                result.Append(word);
                columns += word.Length;
            }
        }
        return result.ToString();
    }
}

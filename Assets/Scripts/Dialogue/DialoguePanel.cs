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

    private void OnEnable() => runner.Changed += Refresh;
    private void OnDisable() => runner.Changed -= Refresh;

    public void Submit(int index)
    {
        if (runner.IsPlaying)
        {
            if (index == 0)
                runner.Advance();
            else if (index == 1)
                runner.Repeat();
        }
        else if (runner.IsOptional && index == runner.CurrentNode.choices.Length)
        {
            runner.SkipOptional();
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

        if (runner.IsPlaying)
        {
            SetCard(0, "Далее");
            SetCard(1, "Повторить");
            SetCard(2, null);
            subtitle.text = Wrap(runner.Subtitle, 41);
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
                    runner.IsOptional && i == choices.Length ? "Пропустить" : null);
            subtitle.text = runner.IsOptional ? "Дополнительный вопрос" : "";
        }
        else
        {
            ClearCards();
            subtitle.text = runner.IsFinished ? "Знакомство завершено." : "";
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

using System;
using UnityEngine;

public sealed class RitualPanel : MonoBehaviour
{
    [SerializeField] private SessionController session;
    [SerializeField] private RitualController ritual;
    [SerializeField] private GameObject[] cards;
    [SerializeField] private TextMesh[] labels;
    [SerializeField] private TextMesh status;
    [SerializeField] private SettingsStore settings;
    [SerializeField] private GameObject explanation;
    [SerializeField] private GameObject cancel;
    [SerializeField] private GameObject circleHighlight;

    public event Action Changed;

    private void OnEnable()
    {
        ritual.Changed += Notify;
        session.OnOverlayChanged += Notify;
    }

    private void OnDisable()
    {
        ritual.Changed -= Notify;
        session.OnOverlayChanged -= Notify;
    }

    public void Explain() => ritual.AskExplanation();
    public void Cancel() => ritual.Cancel();

    public void Submit(int index)
    {
        switch (ritual.Step)
        {
            case RitualStep.Routes:
                ritual.SelectRoute(index switch
                {
                    0 => FinalChoice.NameAnna,
                    1 => FinalChoice.SealWithoutName,
                    2 => FinalChoice.LeaveOpen,
                    _ => FinalChoice.None
                });
                break;
            case RitualStep.ChooseNote when index is >= 0 and < 3:
                ritual.ChooseEvidence($"N{index + 1}");
                break;
            case RitualStep.PlaceNote when index == 0:
                ritual.PlaceNoteInCircle();
                break;
            case RitualStep.EmptyCircle when index == 0:
                ritual.ConfirmEmptyCircle();
                break;
            case RitualStep.Confirm when index == 0:
                ritual.Confirm(ritual.Choice == FinalChoice.LeaveOpen ? RitualConfirmation.Yes : RitualConfirmation.Goodbye);
                break;
        }
    }

    public void Refresh()
    {
        status.characterSize = 0.023f * settings.TextMultiplier;
        SetCard(0, null);
        SetCard(1, null);
        SetCard(2, null);

        switch (ritual.Step)
        {
            case RitualStep.Routes:
                status.text = "Как завершить сеанс?";
                SetCard(0, "Назвать Анну");
                SetCard(1, "Закрыть без имени");
                SetCard(2, "Оставить круг открытым");
                break;
            case RitualStep.ChooseNote:
                status.text = string.IsNullOrEmpty(ritual.Notice) ? "Выберите записку Ильи." : ritual.Notice;
                SetCard(0, "N1 — Рабочая карточка");
                SetCard(1, "N2 — Личная записка");
                SetCard(2, "N3 — Последняя инструкция");
                break;
            case RitualStep.PlaceNote:
                status.text = "Выберите подсвеченный круг.";
                SetCard(0, "Положить N2 в круг");
                break;
            case RitualStep.MovingNote:
                status.text = "Записка перемещается в круг.";
                break;
            case RitualStep.EmptyCircle:
                status.text = "Оставьте круг пустым.";
                SetCard(0, "Подтвердить пустой круг");
                break;
            case RitualStep.Confirm:
                bool invite = ritual.Choice == FinalChoice.LeaveOpen;
                status.text = invite ? "Голос сможет выйти в комнату." : "Подтвердите завершение сеанса.";
                SetCard(0, invite ? "ДА" : "ПРОЩАЙ");
                break;
            case RitualStep.AwaitingEpilogue:
                status.text = "Выбор принят. Верните ладонь для эпилога.";
                break;
            default:
                status.text = "Верните ладонь, чтобы услышать ответ.";
                break;
        }
    }

    private void Notify()
    {
        bool available = session.State == GameState.Finale && session.CanSelectChoice;
        explanation.SetActive(available && ritual.Step == RitualStep.Routes && !ritual.ExplanationHeard);
        cancel.SetActive(available && ritual.CanCancel);
        circleHighlight.SetActive(available && ritual.Step == RitualStep.PlaceNote);
        Changed?.Invoke();
    }

    private void SetCard(int index, string text)
    {
        cards[index].SetActive(text != null);
        if (text != null)
            TableText.SetCardLabel(labels[index], text);
    }
}

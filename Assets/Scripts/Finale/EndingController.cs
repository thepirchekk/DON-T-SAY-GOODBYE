using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class EndingController : MonoBehaviour
{
    [SerializeField] private SessionController session;
    [SerializeField] private RitualController ritual;
    [SerializeField] private DialogueRunner dialogue;
    [SerializeField] private EndingDefinition[] endings;
    [SerializeField] private string unlockKeyPrefix = "DontSayGoodbye.Ending.";
    [SerializeField] private GameObject echoCard;

    private bool needsEpilogue;

    public EndingDefinition Result { get; private set; }
    public event Action Changed;

    private void OnEnable()
    {
        ritual.Confirmed += OnConfirmed;
        dialogue.NodeCompleted += OnNodeCompleted;
        dialogue.Changed += UpdateEchoCard;
        session.OnPhaseChanged += OnPhaseChanged;
        session.OnSessionReset += ResetEnding;
    }

    private void OnDisable()
    {
        ritual.Confirmed -= OnConfirmed;
        dialogue.NodeCompleted -= OnNodeCompleted;
        dialogue.Changed -= UpdateEchoCard;
        session.OnPhaseChanged -= OnPhaseChanged;
        session.OnSessionReset -= ResetEnding;
    }

    private void Update()
    {
        if (needsEpilogue && Result != null && dialogue.QueueScripted(Result.id))
            needsEpilogue = false;
    }

    public bool ShowResults()
    {
        if (session.State != GameState.Ending || session.IsPaused || Result == null)
            return false;

        needsEpilogue = false;
        dialogue.StopScripted();
        return session.BeginResults();
    }

    public List<string> UnlockedTitles()
    {
        var result = new List<string>();
        foreach (var ending in endings)
        {
            if (PlayerPrefs.GetInt(unlockKeyPrefix + ending.id, 0) != 0)
                result.Add(ending.title);
        }
        return result;
    }

    private void OnConfirmed(RitualConfirmation confirmation)
    {
        if (!string.IsNullOrEmpty(session.Data.endingId))
            return;

        string id = EndingResolver.Resolve(session.Data, confirmation, ritual.NoteInCircle, ritual.EmptyCircleConfirmed);
        foreach (var item in endings)
        {
            if (item.id != id)
                continue;

            Result = item;
            session.Data.endingId = id;
            if (PlayerPrefs.GetInt(unlockKeyPrefix + id, 0) == 0)
            {
                PlayerPrefs.SetInt(unlockKeyPrefix + id, 1);
                PlayerPrefs.Save();
            }
            Changed?.Invoke();
            return;
        }
    }

    private void OnNodeCompleted(string id)
    {
        if (session.State == GameState.Ending && Result != null && Result.id == id)
            ShowResults();
    }

    private void OnPhaseChanged(GameState phase)
    {
        if (phase == GameState.Ending && Result != null && dialogue.CurrentNode == null)
            needsEpilogue = true;
        UpdateEchoCard();
        Changed?.Invoke();
    }

    private void UpdateEchoCard()
    {
        bool show = session.State == GameState.Ending && session.CanAdvanceStory && dialogue.IsPlaying &&
            Result != null && Result.id == "E_INVITE" &&
            dialogue.Subtitle.Contains("Ты ещё здесь?", StringComparison.Ordinal);
        echoCard.SetActive(show);
    }

    private void ResetEnding()
    {
        needsEpilogue = false;
        Result = null;
        echoCard.SetActive(false);
        Changed?.Invoke();
    }
}

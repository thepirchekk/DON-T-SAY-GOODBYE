using System;
using UnityEngine;

public sealed class InputRouter : MonoBehaviour
{
    [SerializeField] private SessionController session;

    private int pendingChoice = -1;
    private int commandFrame = -1;
    private bool contact;
    private bool pendingFromHands;

    public bool IsPaused => session.IsPaused;
    public event Action<int> ChoiceSelected;
    public event Action<int> ResponseStarted;
    public event Action MenuActionAccepted;

    public bool SelectChoice(int choice, bool allowWithContact = false, bool respondsToContact = true)
    {
        if (choice < 0 || !session.CanSelectChoice || (contact && !allowWithContact) ||
            pendingChoice >= 0 || commandFrame == Time.frameCount)
            return false;

        commandFrame = Time.frameCount;
        if (respondsToContact)
        {
            pendingChoice = choice;
            pendingFromHands = allowWithContact;
        }
        ChoiceSelected?.Invoke(choice);
        return true;
    }

    public bool SetContact(bool active)
    {
        if (contact == active && !(active && pendingFromHands))
            return false;

        contact = active;
        if (!active || !session.CanAdvanceStory || pendingChoice < 0 || commandFrame == Time.frameCount)
            return false;

        int choice = pendingChoice;
        pendingChoice = -1;
        pendingFromHands = false;
        commandFrame = Time.frameCount;
        ResponseStarted?.Invoke(choice);
        return true;
    }

    public void Pause()
    {
        if (commandFrame == Time.frameCount || !session.TryTogglePause())
            return;

        commandFrame = Time.frameCount;
    }

    public bool TryMenuAction()
    {
        if ((!session.CanUseJournal && session.State is not (GameState.Menu or GameState.Placement or GameState.Results)) ||
            session.IsPaused || commandFrame == Time.frameCount)
            return false;

        commandFrame = Time.frameCount;
        MenuActionAccepted?.Invoke();
        return true;
    }

    public bool TryPausedAction()
    {
        if (!session.IsStoryPhase || !session.IsPaused || commandFrame == Time.frameCount)
            return false;

        commandFrame = Time.frameCount;
        MenuActionAccepted?.Invoke();
        return true;
    }

    public void ResetInput()
    {
        pendingChoice = -1;
        pendingFromHands = false;
        contact = false;
        commandFrame = Time.frameCount;
    }
}

using System;
using UnityEngine;

public sealed class InputRouter : MonoBehaviour
{
    private int pendingChoice = -1;
    private int commandFrame = -1;
    private bool contact;
    private bool pendingFromHands;

    public bool IsPaused { get; private set; }
    public event Action<int> ChoiceSelected;
    public event Action<int> ResponseStarted;
    public event Action<bool> PauseChanged;

    public bool SelectChoice(int choice, bool allowWithContact = false)
    {
        if (choice < 0 || IsPaused || (contact && !allowWithContact) ||
            pendingChoice >= 0 || commandFrame == Time.frameCount)
            return false;

        commandFrame = Time.frameCount;
        pendingChoice = choice;
        pendingFromHands = allowWithContact;
        ChoiceSelected?.Invoke(choice);
        return true;
    }

    public bool SetContact(bool active)
    {
        if (contact == active && !(active && pendingFromHands))
            return false;

        contact = active;
        if (!active || IsPaused || pendingChoice < 0 || commandFrame == Time.frameCount)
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
        if (commandFrame == Time.frameCount)
            return;

        commandFrame = Time.frameCount;
        IsPaused = !IsPaused;
        PauseChanged?.Invoke(IsPaused);
    }

    public void ResetInput()
    {
        pendingChoice = -1;
        pendingFromHands = false;
        contact = false;
        IsPaused = false;
        commandFrame = Time.frameCount;
    }
}

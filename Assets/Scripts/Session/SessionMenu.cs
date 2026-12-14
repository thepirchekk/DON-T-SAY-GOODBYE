using UnityEngine;

public sealed class SessionMenu : MonoBehaviour
{
    [SerializeField] private SessionController session;
    [SerializeField] private SettingsStore settings;
    [SerializeField] private GameObject mainCards;
    [SerializeField] private GameObject settingsCards;
    [SerializeField] private GameObject continueCard;
    [SerializeField] private Transform startCard;
    [SerializeField] private TextMesh menuTitle;
    [SerializeField] private TextMesh checkpointNotice;
    [SerializeField] private TextMesh[] settingLabels;
    [SerializeField] private GameObject pauseActions;
    [SerializeField] private GameObject pauseTitle;
    [SerializeField] private GameObject repeatConfirmation;

    private bool settingsOpen;
    private bool confirming;
    public bool IsConfirmingRepeat => confirming;
    public event System.Action PauseViewChanged;

    private void OnEnable()
    {
        session.OnPhaseChanged += OnPhase;
        session.OnOverlayChanged += RefreshPause;
        settings.Changed += RefreshSettings;
    }

    private void OnDisable()
    {
        session.OnPhaseChanged -= OnPhase;
        session.OnOverlayChanged -= RefreshPause;
        settings.Changed -= RefreshSettings;
    }

    public void SubmitMenu(int command)
    {
        if (session.PassthroughBlocked)
        {
            if (command == -6)
                Exit();
            return;
        }

        if (settingsOpen)
        {
            switch (command)
            {
                case -20: settings.NextMaster(); break;
                case -21: settings.NextSpeech(); break;
                case -22: settings.NextEffects(); break;
                case -23: settings.ToggleSubtitles(); break;
                case -24: settings.NextTextSize(); break;
                case -25: settings.ToggleCalm(); break;
                case -26: settings.ToggleHand(); break;
                case -27: SetSettings(false); break;
            }
            return;
        }

        switch (command)
        {
            case -5: session.BeginNewSession(); break;
            case -13: SetSettings(true); break;
            case -14: session.ContinueSession(); break;
            case -6: Exit(); break;
        }
    }

    public void SubmitPaused(int command)
    {
        if (confirming)
        {
            if (command == -33)
                session.RestartPhase();
            else if (command == -34)
            {
                confirming = false;
                RefreshPause();
                PauseViewChanged?.Invoke();
            }
            return;
        }

        switch (command)
        {
            case -30: session.Relocate(); break;
            case -31:
                confirming = true;
                RefreshPause();
                PauseViewChanged?.Invoke();
                break;
            case -32: session.ResetSession(); break;
        }
    }

    private void OnPhase(GameState phase)
    {
        confirming = false;
        if (phase == GameState.Menu)
            SetSettings(false);
        RefreshPause();
    }

    private void SetSettings(bool open)
    {
        settingsOpen = open;
        mainCards.SetActive(!open);
        settingsCards.SetActive(open);
        TableText.Fit(menuTitle, open ? "Настройки" : "DON'T SAY GOODBYE", 0.55f, 0.067f, 0.0092f);
        if (open)
        {
            RefreshSettings();
            return;
        }

        bool hasCheckpoint = session.CheckpointStatus == CheckpointStore.LoadStatus.Valid;
        continueCard.SetActive(hasCheckpoint);
        Vector3 position = startCard.localPosition;
        position.x = hasCheckpoint ? -continueCard.transform.localPosition.x : 0f;
        startCard.localPosition = position;
        TableText.Fit(checkpointNotice, session.CheckpointStatus == CheckpointStore.LoadStatus.Damaged
            ? "Сохранение повреждено. Начните новый сеанс." : "", 0.55f, 0.05f, 0.0045f);
    }

    private void RefreshSettings()
    {
        if (!settingsOpen)
            return;

        SetLabel(0, $"Общая громкость\n{Mathf.RoundToInt(settings.Master * 100)}%");
        SetLabel(1, $"Речь\n{Mathf.RoundToInt(settings.Speech * 100)}%");
        SetLabel(2, $"Эффекты\n{Mathf.RoundToInt(settings.Effects * 100)}%");
        SetLabel(3, settings.Subtitles ? "Субтитры\nВкл." : "Субтитры\nВыкл.");
        SetLabel(4, settings.TextSize == 0 ? "Текст\nМелкий" : settings.TextSize == 2 ? "Текст\nКрупный" : "Текст\nСредний");
        SetLabel(5, settings.CalmEffects ? "Спокойные эффекты\nВкл." : "Спокойные эффекты\nВыкл.");
        SetLabel(6, settings.LeftHanded ? "Ведущая рука\nЛевая" : "Ведущая рука\nПравая");
    }

    private void SetLabel(int index, string value) => TableText.SetCardLabel(settingLabels[index], value, 0.0075f);

    private void RefreshPause()
    {
        if (!session.IsPaused || session.IsSafetyPaused)
            confirming = false;

        bool showActions = session.IsStoryPhase && session.IsPaused;
        pauseActions.SetActive(showActions && !confirming);
        pauseTitle.SetActive(!session.IsSafetyPaused && !session.ContactTrackingInterrupted);
        repeatConfirmation.SetActive(showActions && confirming);
    }

    private static void Exit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.ExitPlaymode();
#else
        Application.Quit();
#endif
    }
}

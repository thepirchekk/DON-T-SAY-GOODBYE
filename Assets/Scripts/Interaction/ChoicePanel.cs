using UnityEngine;
#if UNITY_EDITOR || UNITY_STANDALONE_WIN
using UnityEngine.InputSystem;
#endif

public sealed class ChoicePanel : MonoBehaviour
{
    [SerializeField] private RoomPlacementService placement;
    [SerializeField] private InputRouter router;
    [SerializeField] private SessionController session;
    [SerializeField] private ContactInput contactInput;
    [SerializeField] private DialoguePanel dialoguePanel;
    [SerializeField] private JournalPanel journal;
    [SerializeField] private RitualPanel ritual;
    [SerializeField] private ResultsPanel results;
    [SerializeField] private SessionMenu sessionMenu;
    [SerializeField] private HintController hints;
    [SerializeField] private PlacementControls placementControls;
    [SerializeField] private Transform boardRoot;
    [SerializeField] private GameObject panel;
    [SerializeField] private GameObject choices;
    [SerializeField] private TextMesh status;
    [SerializeField] private TextMesh pauseLabel;
#if UNITY_EDITOR || UNITY_STANDALONE_WIN
    [SerializeField] private Camera editorCamera;
    private bool editorUseHands;
#endif

    private bool ready;
    private bool responseStarted;
    private bool questionPending;

    private void OnEnable()
    {
        placement.PlacementConfirmed += Show;
        placement.PlacementCleared += Hide;
        router.ChoiceSelected += OnChoiceSelected;
        router.ResponseStarted += OnResponseStarted;
        session.OnOverlayChanged += RefreshOverlay;
        session.OnSessionReset += router.ResetInput;
        if (journal != null)
            journal.Changed += RefreshOverlay;
        if (results != null)
            results.Changed += RefreshOverlay;
    }

    private void OnDisable()
    {
        placement.PlacementConfirmed -= Show;
        placement.PlacementCleared -= Hide;
        router.ChoiceSelected -= OnChoiceSelected;
        router.ResponseStarted -= OnResponseStarted;
        session.OnOverlayChanged -= RefreshOverlay;
        session.OnSessionReset -= router.ResetInput;
        if (journal != null)
            journal.Changed -= RefreshOverlay;
        if (results != null)
            results.Changed -= RefreshOverlay;
    }

#if UNITY_EDITOR || UNITY_STANDALONE_WIN
    private void Update()
    {
        if ((ready || session.State == GameState.Menu || session.State == GameState.Placement) &&
            editorCamera != null && Keyboard.current != null && Mouse.current != null)
            ReadEditorInput();
    }
#endif

    public void SubmitCard(int index)
    {
        if (session.State == GameState.Placement && placementControls != null)
        {
            if (index is <= -7 and >= -12 && router.TryMenuAction())
                placementControls.Submit(index);
            return;
        }
        if (session.State == GameState.Menu && results != null)
        {
            if (router.TryMenuAction())
                sessionMenu.SubmitMenu(index);
            return;
        }
        if (session.State == GameState.Results && results != null)
        {
            if (index == 0 && router.TryMenuAction())
                results.ReturnToMenu();
            return;
        }
        if (!ready)
            return;

        if (index <= -30 && router.TryPausedAction())
            sessionMenu.SubmitPaused(index);
        else if (index == -15 && hints != null && hints.Available && router.TryMenuAction())
            hints.ShowHelp();
        else if (index == -2 && journal != null)
        {
            if (router.TryMenuAction())
                journal.ToggleJournal();
        }
        else if (index == -3 && ritual != null && router.TryMenuAction())
            ritual.Explain();
        else if (index == -4 && ritual != null && router.TryMenuAction())
            ritual.Cancel();
        else if (index == -1)
            router.Pause();
        else if (choices.activeInHierarchy && index < choices.transform.childCount)
            router.SelectChoice(index, dialoguePanel != null || contactInput.UsesHands, dialoguePanel == null);
    }

    private void Show(TablePlacement result)
    {
        router.ResetInput();
        ready = true;
        responseStarted = false;
        questionPending = false;
        choices.SetActive(true);
        panel.SetActive(true);
        contactInput.BeginInput();
        pauseLabel.text = "Пауза";
        if (dialoguePanel != null)
            dialoguePanel.Refresh();
        else
            SetDefaultStatus();
    }

    private void Hide()
    {
        ready = false;
        contactInput.StopInput();
        panel.SetActive(false);
        router.ResetInput();
    }

    private void OnChoiceSelected(int index)
    {
        if (journal != null && journal.IsShowing)
        {
            journal.Submit(index);
            return;
        }

        if (dialoguePanel != null)
        {
            dialoguePanel.Submit(index);
            return;
        }

        questionPending = true;
        responseStarted = false;
        status.text = $"Вопрос {index + 1} выбран.\nВернитесь к отметке и удерживайте Grip.";
    }

    private void OnResponseStarted(int index)
    {
        questionPending = false;
        responseStarted = true;
        status.text = $"Тестовый ответ на вопрос {index + 1} начался.";
    }

    private void RefreshOverlay()
    {
        if (!ready)
            return;

        bool paused = session.IsPaused;
        choices.SetActive(!paused && !session.ContactTrackingInterrupted);
        pauseLabel.transform.parent.gameObject.SetActive(!session.IsSafetyPaused || session.CanResume);
        pauseLabel.text = paused ? "Продолжить" : "Пауза";
        if (session.IsSafetyPaused)
            status.text = TableText.Wrap(session.SafetyNotice, 42) +
                (session.CanResume ? "\nЗатем выберите «Продолжить»." : "");
        else if (session.ContactTrackingInterrupted)
            status.text = "Связь прервана.\nДождитесь восстановления отслеживания.";
        else if (paused)
            status.text = "Пауза";
        else if (journal != null && journal.IsShowing)
            journal.Refresh();
        else if (dialoguePanel != null)
            dialoguePanel.Refresh();
        else if (questionPending)
            status.text = session.ContactIdle ? "Вопрос выбран. Вернитесь к отметке." : "Вопрос выбран.";
        else if (responseStarted)
            status.text = session.ContactIdle ? "Связь прервана. Вернитесь к отметке." : "Тестовый ответ начался.";
        else
            SetDefaultStatus();
    }

    private void SetDefaultStatus()
    {
#if UNITY_EDITOR || UNITY_STANDALONE_WIN
        if (editorCamera != null)
        {
            status.text = "ЛКМ — выбор · Tab — сменить способ ввода\nG — Grip · H — ладонь · I — потеря tracking · Esc — пауза";
            return;
        }
#endif
        status.text = "Выберите карточку Trigger.\nДля ответа удерживайте Grip над отметкой.";
    }

#if UNITY_EDITOR || UNITY_STANDALONE_WIN
    private void ReadEditorInput()
    {
        var mouse = Mouse.current;
        var keyboard = Keyboard.current;
        Ray ray = editorCamera.ScreenPointToRay(mouse.position.ReadValue());
        var plane = new Plane(Vector3.up, boardRoot.position);
        bool overContactMark = plane.Raycast(ray, out float distance) &&
            contactInput.IsOverContactMark(ray.GetPoint(distance));
        if (keyboard.tabKey.wasPressedThisFrame)
            editorUseHands = !editorUseHands;
        bool held = editorUseHands ? keyboard.hKey.isPressed : keyboard.gKey.isPressed;
        contactInput.UpdateEditorSample(editorUseHands, !keyboard.iKey.isPressed, held, overContactMark, Application.isFocused);

        if (keyboard.escapeKey.wasPressedThisFrame)
            SubmitCard(-1);
        else if (keyboard.jKey.wasPressedThisFrame)
            SubmitCard(-2);
        else if (mouse.leftButton.wasPressedThisFrame && !mouse.rightButton.isPressed &&
            Physics.Raycast(ray, out RaycastHit hit, 4f) &&
            hit.collider.GetComponentInParent<ChoiceCard>() is ChoiceCard card)
            card.Select();
    }
#endif
}

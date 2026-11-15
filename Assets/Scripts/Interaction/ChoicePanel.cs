using UnityEngine;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
#endif

public sealed class ChoicePanel : MonoBehaviour
{
    [SerializeField] private RoomPlacementService placement;
    [SerializeField] private InputRouter router;
    [SerializeField] private ControllerContactSensor sensor;
    [SerializeField] private Transform boardRoot;
    [SerializeField] private GameObject panel;
    [SerializeField] private GameObject choices;
    [SerializeField] private GameObject controllerInteractors;
    [SerializeField] private TextMesh status;
    [SerializeField] private TextMesh pauseLabel;
#if UNITY_EDITOR
    [SerializeField] private Camera editorCamera;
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
        router.PauseChanged += OnPauseChanged;
    }

    private void OnDisable()
    {
        placement.PlacementConfirmed -= Show;
        placement.PlacementCleared -= Hide;
        router.ChoiceSelected -= OnChoiceSelected;
        router.ResponseStarted -= OnResponseStarted;
        router.PauseChanged -= OnPauseChanged;
    }

    private void Update()
    {
        if (!ready)
            return;

#if UNITY_EDITOR
        if (editorCamera != null && Keyboard.current != null && Mouse.current != null)
        {
            ReadEditorInput();
            return;
        }
#endif
        router.SetContact(sensor.HasContact());
    }

    public void SubmitCard(int index)
    {
        if (!ready)
            return;

        if (index < 0)
            router.Pause();
        else if (choices.activeInHierarchy && index < choices.transform.childCount)
            router.SelectChoice(index);
    }

    private void Show(TablePlacement result)
    {
        router.ResetInput();
        ready = true;
        responseStarted = false;
        questionPending = false;
        choices.SetActive(true);
        panel.SetActive(true);
#if !UNITY_EDITOR
        controllerInteractors.SetActive(true);
#endif
        pauseLabel.text = "Пауза";
        SetDefaultStatus();
    }

    private void Hide()
    {
        ready = false;
        controllerInteractors.SetActive(false);
        panel.SetActive(false);
        router.ResetInput();
    }

    private void OnChoiceSelected(int index)
    {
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

    private void OnPauseChanged(bool paused)
    {
        choices.SetActive(!paused);
        pauseLabel.text = paused ? "Продолжить" : "Пауза";
        if (paused)
            status.text = "Пауза";
        else if (questionPending)
            status.text = "Отпустите Grip, вернитесь к отметке и удерживайте Grip.";
        else if (responseStarted)
            status.text = "Тестовый ответ начался.";
        else
            SetDefaultStatus();
    }

    private void SetDefaultStatus()
    {
#if UNITY_EDITOR
        if (editorCamera != null)
        {
            status.text = "Выберите карточку ЛКМ. Для Grip удерживайте G,\nнаведя указатель на отметку. Esc — пауза.";
            return;
        }
#endif
        status.text = "Выберите карточку Trigger.\nДля ответа удерживайте Grip над отметкой.";
    }

#if UNITY_EDITOR
    private void ReadEditorInput()
    {
        var mouse = Mouse.current;
        var keyboard = Keyboard.current;
        Ray ray = editorCamera.ScreenPointToRay(mouse.position.ReadValue());
        var plane = new Plane(Vector3.up, boardRoot.position);
        bool overContactMark = plane.Raycast(ray, out float distance) &&
            sensor.InZone(ray.GetPoint(distance) + Vector3.up * 0.1f);
        router.SetContact(keyboard.gKey.isPressed && overContactMark);

        if (keyboard.escapeKey.wasPressedThisFrame)
            SubmitCard(-1);
        else if (mouse.leftButton.wasPressedThisFrame && !mouse.rightButton.isPressed &&
            Physics.Raycast(ray, out RaycastHit hit, 4f) &&
            hit.collider.GetComponentInParent<ChoiceCard>() is ChoiceCard card)
            card.Select();
    }
#endif
}

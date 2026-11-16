using System;
using UnityEngine;

public sealed class ResultsPanel : MonoBehaviour
{
    [SerializeField] private SessionController session;
    [SerializeField] private EndingController endings;
    [SerializeField] private ContactInput contact;
    [SerializeField] private Camera playerCamera;
    [SerializeField] private GameObject menu;
    [SerializeField] private GameObject[] cards;
    [SerializeField] private TextMesh[] labels;
    [SerializeField] private TextMesh status;
    [SerializeField] private SettingsStore settings;

    public event Action Changed;

    private void OnEnable()
    {
        session.OnPhaseChanged += OnPhaseChanged;
        session.OnOverlayChanged += RefreshMenu;
        endings.Changed += Notify;
    }

    private void OnDisable()
    {
        session.OnPhaseChanged -= OnPhaseChanged;
        session.OnOverlayChanged -= RefreshMenu;
        endings.Changed -= Notify;
    }

    public void ReturnToMenu()
    {
        if (session.State == GameState.Results)
            session.ResetSession();
    }

    public void SkipEpilogue() => endings.ShowResults();

    public void AddSkipCard()
    {
        cards[2].SetActive(true);
        TableText.SetCardLabel(labels[2], "Перейти к результату");
    }

    public void Refresh()
    {
        if (session.State != GameState.Results || endings.Result == null)
            return;

        cards[0].SetActive(true);
        cards[1].SetActive(false);
        cards[2].SetActive(false);
        TableText.SetCardLabel(labels[0], "В меню");
        string unlocked = string.Join(", ", endings.UnlockedTitles());
        status.characterSize = 0.022f * settings.TextMultiplier;
        status.text = TableText.Wrap(endings.Result.title + "\n" + endings.Result.resultText + "\n\nОткрытые концовки\n" + unlocked, 43);
    }

    private void OnPhaseChanged(GameState phase)
    {
        RefreshMenu();
        if (phase is GameState.Menu or GameState.Placement)
            contact.BeginInput();
        Notify();
    }

    private void RefreshMenu()
    {
        bool show = session.State == GameState.Menu && !session.PassthroughBlocked;
        if (show && !menu.activeSelf)
        {
            var head = playerCamera.transform;
            Vector3 direction = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
            if (direction.sqrMagnitude < 0.0001f)
                direction = Vector3.forward;
            menu.transform.SetPositionAndRotation(head.position + direction * 1.15f - Vector3.up * 0.08f,
                Quaternion.LookRotation(direction, Vector3.up));
            menu.SetActive(true);
        }
        else if (!show && menu.activeSelf)
        {
            menu.SetActive(false);
        }
    }

    private void Notify() => Changed?.Invoke();
}

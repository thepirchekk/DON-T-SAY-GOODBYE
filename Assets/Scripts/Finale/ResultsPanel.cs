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
    [SerializeField] private SessionAudio sessionAudio;
    [SerializeField] private TextMesh calmEffectsLabel;

    public event Action Changed;

    private void OnEnable()
    {
        session.OnPhaseChanged += OnPhaseChanged;
        endings.Changed += Notify;
    }

    private void OnDisable()
    {
        session.OnPhaseChanged -= OnPhaseChanged;
        endings.Changed -= Notify;
    }

    public void StartSession()
    {
        if (session.State == GameState.Menu)
            session.BeginNewSession();
    }

    public void ReturnToMenu()
    {
        if (session.State == GameState.Results)
            session.ResetSession();
    }

    public void ToggleCalmEffects()
    {
        if (session.State != GameState.Menu || sessionAudio == null)
            return;

        sessionAudio.SetCalmEffects(!sessionAudio.CalmEffects);
        RefreshCalmEffectsLabel();
    }

    public void Exit()
    {
        if (session.State != GameState.Menu)
            return;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.ExitPlaymode();
#else
        Application.Quit();
#endif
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
        status.characterSize = 0.022f;
        status.text = TableText.Wrap(endings.Result.title + "\n" + endings.Result.resultText + "\n\nОткрытые концовки\n" + unlocked, 43);
    }

    private void OnPhaseChanged(GameState phase)
    {
        bool show = phase == GameState.Menu;
        if (show)
        {
            RefreshCalmEffectsLabel();
            var head = playerCamera.transform;
            Vector3 direction = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
            if (direction.sqrMagnitude < 0.0001f)
                direction = Vector3.forward;
            menu.transform.SetPositionAndRotation(head.position + direction * 1.15f - Vector3.up * 0.08f,
                Quaternion.LookRotation(direction, Vector3.up));
            menu.SetActive(true);
            contact.BeginInput();
        }
        else if (menu.activeSelf)
        {
            menu.SetActive(false);
        }
        if (phase == GameState.Placement)
            contact.BeginInput();
        Notify();
    }

    private void RefreshCalmEffectsLabel()
    {
        if (calmEffectsLabel != null)
            TableText.SetCardLabel(calmEffectsLabel, sessionAudio.CalmEffects
                ? "Спокойные эффекты: вкл." : "Спокойные эффекты: выкл.");
    }

    private void Notify() => Changed?.Invoke();
}

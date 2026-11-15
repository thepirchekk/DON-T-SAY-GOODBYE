using System;
using UnityEngine;

public sealed class SessionController : MonoBehaviour
{
    [SerializeField] private RoomPlacementService placement;
    [SerializeField] private bool startAtPlacement;

    private bool userPaused;
    private bool safetyPaused;
    private bool hasContact;
    private bool focused = true;
    private GameState phaseAfterPlacement = GameState.Introduction;
    private float elapsedBeforePlacement;

    public SessionData Data { get; private set; } = new();
    public GameState State => Data.phase;
    public bool IsSafetyPaused => safetyPaused;
    public bool IsPaused => userPaused || safetyPaused;
    public bool IsStoryPhase => State is GameState.Introduction or GameState.Investigation or GameState.Finale or GameState.Ending;
    public bool ContactIdle => IsStoryPhase && !hasContact;
    public bool CanSelectChoice => IsStoryPhase && !IsPaused;
    public bool CanAdvanceStory => CanSelectChoice && hasContact;
    public bool CanRunAtmosphere => CanAdvanceStory;
    public bool CanUseJournal => IsStoryPhase && !safetyPaused;
    public float PhaseElapsed { get; private set; }

    public event Action<GameState> OnPhaseChanged;
    public event Action OnOverlayChanged;
    public event Action<bool> OnSafetyPauseChanged;
    public event Action OnSessionReset;

    private void OnEnable()
    {
        placement.PlacementConfirmed += OnPlacementConfirmed;
        placement.PlacementCleared += OnPlacementCleared;
    }

    private void OnDisable()
    {
        placement.PlacementConfirmed -= OnPlacementConfirmed;
        placement.PlacementCleared -= OnPlacementCleared;
    }

    private void Start()
    {
        if (startAtPlacement)
            BeginNewSession();
        else
            ResetSession();
    }

    private void Update()
    {
        if (CanAdvanceStory)
            PhaseElapsed += Time.unscaledDeltaTime;
    }

    public void BeginNewSession()
    {
        ResetSession();
        SetPhase(GameState.Placement);
    }

    public void ResetSession()
    {
        Data = new SessionData { phase = GameState.Menu };
        PhaseElapsed = 0;
        userPaused = safetyPaused = hasContact = false;
        phaseAfterPlacement = GameState.Introduction;
        elapsedBeforePlacement = 0;
        placement.BeginManualPlacement();
        OnSessionReset?.Invoke();
        OnPhaseChanged?.Invoke(State);
        OnOverlayChanged?.Invoke();
    }

    private void OnPlacementConfirmed(TablePlacement result)
    {
        if (State != GameState.Placement)
            return;

        SetPhase(phaseAfterPlacement, elapsedBeforePlacement);
    }

    private void OnPlacementCleared()
    {
        if (!IsStoryPhase)
            return;

        phaseAfterPlacement = State;
        elapsedBeforePlacement = PhaseElapsed;
        SetContactAvailable(false);
        SetPhase(GameState.Placement);
    }

    public bool BeginInvestigation()
    {
        if (State != GameState.Introduction || IsPaused)
            return false;

        SetPhase(GameState.Investigation);
        return true;
    }

    public bool BeginFinale()
    {
        if (State != GameState.Investigation || IsPaused ||
            !Data.dateExposed || !Data.nicknameExposed || !Data.ruleExposed)
            return false;

        SetPhase(GameState.Finale);
        return true;
    }

    public bool BeginEnding()
    {
        if (State != GameState.Finale || !CanSelectChoice || Data.ritualStep != RitualStep.AwaitingEpilogue)
            return false;

        SetPhase(GameState.Ending);
        return true;
    }

    public bool BeginResults()
    {
        if (State != GameState.Ending || IsPaused || string.IsNullOrEmpty(Data.endingId))
            return false;

        SetPhase(GameState.Results);
        return true;
    }

#if UNITY_EDITOR
    public bool AdvanceDebugPhase()
    {
        if (!IsStoryPhase || IsPaused)
            return false;

        GameState next = State switch
        {
            GameState.Introduction => GameState.Investigation,
            GameState.Investigation => GameState.Finale,
            GameState.Finale => GameState.Ending,
            GameState.Ending => GameState.Results,
            _ => State
        };
        SetPhase(next);
        return true;
    }
#endif

    public bool TryTogglePause()
    {
        if (!IsStoryPhase || !focused)
            return false;

        if (safetyPaused)
        {
            safetyPaused = false;
            hasContact = false;
            OnSafetyPauseChanged?.Invoke(false);
        }
        else
        {
            userPaused = !userPaused;
        }

        OnOverlayChanged?.Invoke();
        return true;
    }

    public void SetContactAvailable(bool available)
    {
        bool next = IsStoryPhase && !safetyPaused && available;
        if (hasContact == next)
            return;

        hasContact = next;
        OnOverlayChanged?.Invoke();
    }

    public void SetFocus(bool hasFocus)
    {
        focused = hasFocus;
        if (focused || !IsStoryPhase || safetyPaused)
            return;

        safetyPaused = true;
        hasContact = false;
        OnSafetyPauseChanged?.Invoke(true);
        OnOverlayChanged?.Invoke();
    }

    private void OnApplicationFocus(bool hasFocus) => SetFocus(hasFocus);

    private void SetPhase(GameState phase, float elapsed = 0)
    {
        if (State == phase)
            return;

        Data.phase = phase;
        PhaseElapsed = elapsed;
        if (!IsStoryPhase)
            hasContact = false;

        OnPhaseChanged?.Invoke(phase);
        OnOverlayChanged?.Invoke();
    }
}

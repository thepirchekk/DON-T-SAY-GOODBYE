using System;
using System.IO;
using UnityEngine;

public sealed class SessionController : MonoBehaviour
{
    [Flags]
    public enum SafetyFault
    {
        None = 0,
        Focus = 1,
        ApplicationSuspended = 2,
        HeadsetRemoved = 4,
        HeadTracking = 8,
        ContactTracking = 16,
        Anchor = 32,
        Passthrough = 64,
        RuntimeFocus = 128
    }

    [SerializeField] private RoomPlacementService placement;
    [SerializeField] private bool startAtPlacement;
    [SerializeField] private string checkpointFile = "checkpoint.json";

    private CheckpointStore checkpoints;
    private SessionData menuCheckpoint;
    private SessionData phaseEntry;
    private bool userPaused;
    private bool safetyPaused;
    private bool hasContact;
    private bool invalidContactPose;
    private SafetyFault activeFaults;
    private SafetyFault safetyReason;
    private GameState phaseAfterPlacement = GameState.Introduction;
    private float elapsedBeforePlacement;

    public SessionData Data { get; private set; } = new();
    public GameState State => Data.phase;
    public bool IsSafetyPaused => safetyPaused;
    public bool IsPaused => userPaused || safetyPaused;
    public bool PassthroughBlocked => activeFaults.HasFlag(SafetyFault.Passthrough);
    public bool CanPlace => State == GameState.Placement && activeFaults == SafetyFault.None;
    public bool ContactTrackingInterrupted => invalidContactPose;
    public bool CanResume => !safetyPaused || activeFaults == SafetyFault.None;
    public bool IsStoryPhase => State is GameState.Introduction or GameState.Investigation or GameState.Finale or GameState.Ending;
    public bool ContactIdle => IsStoryPhase && !hasContact;
    public bool CanSelectChoice => IsStoryPhase && !IsPaused && !invalidContactPose;
    public bool CanAdvanceStory => CanSelectChoice && hasContact;
    public bool CanRunAtmosphere => CanAdvanceStory;
    public bool CanUseJournal => IsStoryPhase && !safetyPaused;
    public float PhaseElapsed { get; private set; }
    public CheckpointStore.LoadStatus CheckpointStatus { get; private set; }
    public string SafetyNotice => (activeFaults != SafetyFault.None ? activeFaults : safetyReason) switch
    {
        var fault when fault.HasFlag(SafetyFault.Anchor) => "Положение доски потеряно. Проверьте стол и переместите доску.",
        var fault when fault.HasFlag(SafetyFault.HeadTracking) => "Положение гарнитуры потеряно. Дождитесь восстановления отслеживания.",
        var fault when fault.HasFlag(SafetyFault.HeadsetRemoved) => "Сеанс приостановлен после снятия гарнитуры.",
        var fault when fault.HasFlag(SafetyFault.ContactTracking) => "Отслеживание контактной руки прервано. Проверьте положение доски.",
        _ => "Сеанс приостановлен. Проверьте положение доски."
    };

    public event Action<GameState> OnPhaseChanged;
    public event Action OnOverlayChanged;
    public event Action<bool> OnSafetyPauseChanged;
    public event Action OnSessionReset;

    private void Awake() => checkpoints = new CheckpointStore(Path.Combine(Application.persistentDataPath, checkpointFile));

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
            StartFrom(null);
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
        if (State != GameState.Menu || PassthroughBlocked)
            return;

        checkpoints.Clear();
        StartFrom(null);
    }

    public bool ContinueSession()
    {
        if (State != GameState.Menu || menuCheckpoint == null || PassthroughBlocked)
            return false;

        StartFrom(menuCheckpoint);
        return true;
    }

    public void ResetSession()
    {
        ResetRuntime();
        placement.BeginManualPlacement();
        CheckpointStatus = checkpoints.Load(out menuCheckpoint);
        OnPhaseChanged?.Invoke(State);
        OnOverlayChanged?.Invoke();
    }

    public bool Relocate()
    {
        if (!IsStoryPhase || !IsPaused || (activeFaults & ~SafetyFault.Anchor) != SafetyFault.None)
            return false;

        userPaused = safetyPaused = false;
        safetyReason = SafetyFault.None;
        placement.BeginManualPlacement();
        placement.UseManualPlacement();
        return true;
    }

    public bool RestartPhase()
    {
        if (!IsStoryPhase || !IsPaused || activeFaults != SafetyFault.None || phaseEntry == null || !placement.IsConfirmed)
            return false;

        var checkpoint = phaseEntry;
        ResetRuntime();
        LoadPhaseEntry(checkpoint);
        SetPhase(checkpoint.phase);
        return true;
    }

    private void StartFrom(SessionData checkpoint)
    {
        ResetRuntime();
        if (checkpoint != null)
            LoadPhaseEntry(checkpoint);
        else
            phaseEntry = CheckpointStore.Snapshot(Data, GameState.Introduction);
        phaseAfterPlacement = phaseEntry.phase;
        placement.BeginManualPlacement();
        SetPhase(GameState.Placement);
    }

    private void ResetRuntime()
    {
        Data = new SessionData { phase = GameState.Menu };
        PhaseElapsed = 0;
        userPaused = safetyPaused = hasContact = invalidContactPose = false;
        safetyReason = SafetyFault.None;
        phaseAfterPlacement = GameState.Introduction;
        elapsedBeforePlacement = 0;
        phaseEntry = null;
        OnSessionReset?.Invoke();
    }

    private void LoadPhaseEntry(SessionData checkpoint)
    {
        phaseEntry = checkpoint;
        Data = CheckpointStore.Snapshot(checkpoint, checkpoint.phase);
        Data.phase = GameState.Menu;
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

        SavePhaseEntry(GameState.Investigation);
        SetPhase(GameState.Investigation);
        return true;
    }

    public bool BeginFinale()
    {
        if (State != GameState.Investigation || IsPaused ||
            !Data.dateExposed || !Data.nicknameExposed || !Data.ruleExposed)
            return false;

        SavePhaseEntry(GameState.Finale);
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

        checkpoints.Clear();
        SetPhase(GameState.Results);
        return true;
    }

    private void SavePhaseEntry(GameState phase)
    {
        phaseEntry = CheckpointStore.Snapshot(Data, phase);
        checkpoints.Save(phaseEntry);
    }

#if UNITY_EDITOR
    public void RestartDebugSession() => StartFrom(null);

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
        if (!IsStoryPhase || activeFaults != SafetyFault.None)
            return false;

        if (safetyPaused)
        {
            safetyPaused = false;
            hasContact = false;
            safetyReason = SafetyFault.None;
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

    public void SetFocus(bool hasFocus) => SetSafetyFault(SafetyFault.Focus, !hasFocus);

    public void SetSafetyFault(SafetyFault fault, bool active)
    {
        SafetyFault next = active ? activeFaults | fault : activeFaults & ~fault;
        if (activeFaults == next)
            return;

        activeFaults = next;
        if (active && IsStoryPhase)
            RequireSafetyAcknowledgement(fault);
        else
            OnOverlayChanged?.Invoke();
    }

    public void SetContactTrackingInterrupted(bool interrupted)
    {
        if (invalidContactPose == interrupted)
            return;

        invalidContactPose = interrupted;
        OnOverlayChanged?.Invoke();
    }

    public void RequireSafetyAcknowledgement(SafetyFault reason)
    {
        if (!IsStoryPhase)
            return;

        if ((safetyReason & reason) != reason)
            Debug.Log($"Session safety: {reason}", this);
        safetyReason |= reason;
        if (!safetyPaused)
        {
            safetyPaused = true;
            hasContact = false;
            invalidContactPose = false;
            OnSafetyPauseChanged?.Invoke(true);
        }
        OnOverlayChanged?.Invoke();
    }

    private void OnApplicationFocus(bool hasFocus) => SetFocus(hasFocus);
    private void OnApplicationPause(bool paused) => SetSafetyFault(SafetyFault.ApplicationSuspended, paused);

    private void SetPhase(GameState phase, float elapsed = 0)
    {
        if (State == phase)
            return;

        Data.phase = phase;
        PhaseElapsed = elapsed;
        if (!IsStoryPhase)
            hasContact = invalidContactPose = false;
        else if (activeFaults != SafetyFault.None)
            RequireSafetyAcknowledgement(activeFaults);

        OnPhaseChanged?.Invoke(phase);
        OnOverlayChanged?.Invoke();
    }
}

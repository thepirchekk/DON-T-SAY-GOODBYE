using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class DialogueRunner : MonoBehaviour
{
    private enum OutputCommand { None, Advance, Repeat }

    [SerializeField] private SessionController session;
    [SerializeField] private PlanchetteAnimator planchette;
    [SerializeField] private AudioSource voice;
    [SerializeField] private AtmosphereController atmosphere;
    [SerializeField] private DialogueNode[] nodes;
    [SerializeField] private string entryNodeId = "D01";
    [SerializeField] private string optionalNodeId = "D05";

    private readonly Dictionary<string, DialogueNode> byId = new(StringComparer.Ordinal);
    private readonly List<DialogueChoice> options = new();
    private DialogueNode currentNode;
    private DialogueNode pendingNode;
    private DialogueNode activeNode;
    private DialogueChoice selectedChoice;
    private DialogueSegment[] segments;
    private int segmentIndex;
    private float remainingSegment;
    private bool pausedPlayback;
    private bool textComplete;
    private bool dialogueFinished;
    private bool evidenceDialogue;
    private bool scriptedDialogue;
    private DialogueSegment prefix;
    private bool pendingReassurance;
    private OutputCommand pendingCommand;
    private int commandFrame = -1;

    public event Action Changed;
    public event Action<string> NodeCompleted;
    public event Action<string, DialogueChoice> ChoiceCompleted;
    public event Action<string> ReplyStarted;
    public event Action IntroductionCompleted;

    public DialogueNode CurrentNode => currentNode;
    public bool HasPendingNode => pendingNode != null;
    public bool IsPlaying => activeNode != null;
    public bool IsFinished => dialogueFinished && currentNode == null;
    public bool IsOptional => currentNode != null && currentNode.id == optionalNodeId;
    public string Subtitle { get; private set; } = "";
    public string CurrentSubtitle { get; private set; } = "";
    public bool OutputComplete => activeNode != null && textComplete && !planchette.IsPlaying;
    public IReadOnlyList<DialogueChoice> Options => options;
    public bool CanBeginEvidenceDialogue => session.State == GameState.Investigation &&
        !session.IsPaused && currentNode == null;

    private void Awake()
    {
        try
        {
            DialogueGraph.Validate(nodes);
        }
        catch (InvalidOperationException error)
        {
            Debug.LogError(error.Message, this);
            enabled = false;
            return;
        }
        foreach (var node in nodes)
            byId.Add(node.id, node);
    }

    private void OnEnable()
    {
        session.OnPhaseChanged += OnPhaseChanged;
        session.OnSessionReset += ClearDialogue;
        session.OnOverlayChanged += UpdateVoicePlayback;
        session.OnSafetyPauseChanged += OnSafetyPause;
        planchette.Completed += OnPlanchetteCompleted;
    }

    private void OnDisable()
    {
        session.OnPhaseChanged -= OnPhaseChanged;
        session.OnSessionReset -= ClearDialogue;
        session.OnOverlayChanged -= UpdateVoicePlayback;
        session.OnSafetyPauseChanged -= OnSafetyPause;
        planchette.Completed -= OnPlanchetteCompleted;
        if (voice != null)
            voice.Stop();
    }

    private void OnPlanchetteCompleted() => Changed?.Invoke();

    private void Update()
    {
        if (!session.CanAdvanceStory)
            return;

        if (pendingReassurance && activeNode != null)
        {
            pendingReassurance = false;
            CurrentSubtitle = "Анна: Так можно. Убрать руку — не значит согласиться";
            Subtitle += "\n\n" + CurrentSubtitle;
            remainingSegment = Mathf.Max(remainingSegment, 1.3f);
            Changed?.Invoke();
        }

        if (pendingNode != null && (atmosphere == null || !atmosphere.BlocksReply))
            StartReply(pendingNode);
        if (activeNode == null)
            return;

        if (pendingCommand != OutputCommand.None)
        {
            OutputCommand command = pendingCommand;
            pendingCommand = OutputCommand.None;
            Apply(command);
            return;
        }

        if (!textComplete)
            UpdateSubtitle(Time.unscaledDeltaTime);
    }

    private void UpdateVoicePlayback()
    {
        bool shouldPause = !session.CanAdvanceStory;
        if (activeNode == null || pausedPlayback == shouldPause)
            return;

        pausedPlayback = shouldPause;
        if (pausedPlayback)
            voice.Pause();
        else
            voice.UnPause();
        Changed?.Invoke();
    }

    private void OnSafetyPause(bool paused)
    {
        if (paused)
            pendingCommand = OutputCommand.None;
    }

    public bool SelectChoice(int index)
    {
        if (!session.CanSelectChoice || currentNode == null || pendingNode != null || activeNode != null ||
            index < 0 || index >= options.Count || !ReserveInput())
            return false;

        selectedChoice = options[index];
        if (selectedChoice.returnImmediately)
        {
            SetCurrent(byId[selectedChoice.returnNodeId]);
            selectedChoice = null;
            Changed?.Invoke();
            return true;
        }
        pendingNode = currentNode;
        Changed?.Invoke();
        return true;
    }

    public void Advance() => RequestCommand(OutputCommand.Advance);
    public void Repeat() => RequestCommand(OutputCommand.Repeat);

    public void RecordTrackedWithdrawal()
    {
        if (activeNode == null || selectedChoice.kind != DialogueChoice.Kind.Dangerous ||
            !session.CanSelectChoice || session.Data.withdrewOnce || session.Data.dangerAskedIds.Count != 0)
            return;

        session.Data.withdrewOnce = true;
        pendingReassurance = true;
    }

    public bool BeginEvidenceDialogue(string nodeId)
    {
        if (!CanBeginEvidenceDialogue || !byId.TryGetValue(nodeId, out DialogueNode node) || !CanEnter(node))
            return false;

        evidenceDialogue = true;
        SetCurrent(node);
        Changed?.Invoke();
        return true;
    }

    public bool QueueEvidenceRemark(string nodeId)
    {
        if (!CanBeginEvidenceDialogue || !byId.TryGetValue(nodeId, out var node) || node.choices.Length != 1)
            return false;

        if (!BeginEvidenceDialogue(nodeId))
            return false;

        selectedChoice = node.choices[0];
        pendingNode = node;
        Changed?.Invoke();
        return true;
    }

    public string ChoiceText(string choiceId)
    {
        int separator = choiceId.IndexOf('-');
        if (separator < 1 || !byId.TryGetValue(choiceId.Substring(0, separator), out var node))
            return null;

        foreach (var choice in node.choices)
            if (choice.id == choiceId)
                return choice.text;
        return null;
    }

    public bool QueueScripted(string nodeId, int choiceIndex = 0, bool includeAlternatePrefix = false)
    {
        if (session.State is not (GameState.Finale or GameState.Ending) || !session.CanSelectChoice ||
            currentNode != null || !byId.TryGetValue(nodeId, out var node) || !CanEnter(node) ||
            choiceIndex < 0 || choiceIndex >= node.choices.Length)
            return false;

        scriptedDialogue = true;
        SetCurrent(node);
        selectedChoice = node.choices[choiceIndex];
        pendingNode = node;
        prefix = includeAlternatePrefix ? node.alternatePrefix : null;
        Changed?.Invoke();
        return true;
    }

    public void StopScripted()
    {
        if (!scriptedDialogue)
            return;

        scriptedDialogue = false;
        SetCurrent(null);
        pendingNode = activeNode = null;
        selectedChoice = null;
        prefix = null;
        pausedPlayback = textComplete = false;
        pendingCommand = OutputCommand.None;
        Subtitle = CurrentSubtitle = "";
        voice.Stop();
        planchette.ResetAnimation();
        Changed?.Invoke();
    }

    public bool SkipOptional()
    {
        if (!session.CanSelectChoice || !IsOptional || pendingNode != null || activeNode != null || !ReserveInput())
            return false;

        FinishIntroduction();
        return true;
    }

    private void RequestCommand(OutputCommand command)
    {
        if (activeNode == null || !session.CanSelectChoice || pendingCommand != OutputCommand.None || !ReserveInput())
            return;

        if (!session.CanAdvanceStory)
        {
            pendingCommand = command;
            return;
        }

        Apply(command);
    }

    private bool ReserveInput()
    {
        if (commandFrame == Time.frameCount)
            return false;

        commandFrame = Time.frameCount;
        return true;
    }

    private void Apply(OutputCommand command)
    {
        if (command == OutputCommand.Repeat)
        {
            planchette.ResetAnimation();
            StartReply(activeNode);
            return;
        }

        if (!OutputComplete)
        {
            voice.Stop();
            for (int i = segmentIndex + 1; i < segments.Length; i++)
                AppendSubtitle(segments[i]);
            segmentIndex = segments.Length - 1;
            textComplete = true;
            planchette.Finish();
            Changed?.Invoke();
            return;
        }

        DialogueNode completed = activeNode;
        DialogueChoice choice = selectedChoice;
        bool optional = IsOptional;
        string next = !string.IsNullOrEmpty(choice.returnNodeId) ? choice.returnNodeId :
            string.IsNullOrEmpty(choice.nextId) ? completed.nextId : choice.nextId;
        activeNode = null;
        selectedChoice = null;
        Subtitle = CurrentSubtitle = "";
        if (choice.kind == DialogueChoice.Kind.Dangerous && choice.oncePerSession &&
            !session.Data.dangerAskedIds.Contains(choice.id))
        {
            session.Data.dangerAskedIds.Add(choice.id);
            session.Data.invitationHeard = true;
        }
        ChoiceCompleted?.Invoke(completed.id, choice);

        if (choice.followUps is { Length: > 0 })
        {
            ShowFollowUps(choice.followUps);
        }
        else if (!string.IsNullOrEmpty(next))
        {
            DialogueNode nextNode = byId[next];
            SetCurrent(CanEnter(nextNode) ? nextNode : null);
        }
        else if (evidenceDialogue || scriptedDialogue)
        {
            SetCurrent(null);
            evidenceDialogue = scriptedDialogue = false;
            prefix = null;
        }
        else if (!optional)
        {
            SetCurrent(byId[optionalNodeId]);
        }

        NodeCompleted?.Invoke(completed.id);
        if (optional)
        {
            FinishIntroduction();
            return;
        }
        Changed?.Invoke();
    }

    private void StartReply(DialogueNode node)
    {
        pendingNode = null;
        activeNode = node;
        segmentIndex = 0;
        Subtitle = CurrentSubtitle = "";
        textComplete = false;
        pausedPlayback = false;
        segments = selectedChoice.replyOverride is { Length: > 0 } ? selectedChoice.replyOverride :
            node.segments.Length > 0 ? node.segments : new[] { new DialogueSegment { speaker = node.speaker, text = node.text } };
        if (prefix != null && !string.IsNullOrWhiteSpace(prefix.text))
        {
            var prefixed = new DialogueSegment[segments.Length + 1];
            prefixed[0] = prefix;
            Array.Copy(segments, 0, prefixed, 1, segments.Length);
            segments = prefixed;
        }
        string word = string.IsNullOrEmpty(selectedChoice.boardText) ? node.boardText : selectedChoice.boardText;
        if (!string.IsNullOrEmpty(word))
            planchette.Play(word, selectedChoice.stopBeforeTarget);
        BeginSegment();
        ReplyStarted?.Invoke(selectedChoice.id);
    }

    private void UpdateSubtitle(float deltaTime)
    {
        remainingSegment -= deltaTime;
        if (remainingSegment > 0)
            return;

        if (segmentIndex + 1 < segments.Length)
        {
            segmentIndex++;
            BeginSegment();
            return;
        }

        textComplete = true;
        Changed?.Invoke();
    }

    private void BeginSegment()
    {
        var segment = segments[segmentIndex];
        AppendSubtitle(segment);
        voice.Stop();
        voice.clip = segment.voice;
        if (voice.clip != null)
            voice.Play();
        float readingTime = Mathf.Max(1.2f, segment.text.Length * 0.045f);
        remainingSegment = voice.clip != null ? Mathf.Max(readingTime, voice.clip.length) : readingTime;
        Changed?.Invoke();
    }

    private void AppendSubtitle(DialogueSegment segment)
    {
        if (Subtitle.Length > 0)
            Subtitle += "\n\n";
        CurrentSubtitle = $"{segment.speaker}: {segment.text}";
        Subtitle += CurrentSubtitle;
    }

    private void OnPhaseChanged(GameState phase)
    {
        if (phase == GameState.Placement)
        {
            if (activeNode != null)
            {
                pendingNode = activeNode;
                activeNode = null;
                Subtitle = CurrentSubtitle = "";
                pendingCommand = OutputCommand.None;
                voice.Stop();
                Changed?.Invoke();
            }
            return;
        }

        if (phase == GameState.Investigation && (IsOptional || evidenceDialogue))
            return;
        if ((phase is GameState.Finale or GameState.Ending) && scriptedDialogue)
            return;

        if (phase != GameState.Introduction)
        {
            if (currentNode != null)
                ClearDialogue();
            return;
        }

        if (currentNode == null && !dialogueFinished)
        {
            SetCurrent(byId[entryNodeId]);
            Changed?.Invoke();
        }
    }

    private void ClearDialogue()
    {
        SetCurrent(null);
        pendingNode = activeNode = null;
        selectedChoice = null;
        prefix = null;
        pendingCommand = OutputCommand.None;
        dialogueFinished = pausedPlayback = textComplete = evidenceDialogue = scriptedDialogue = false;
        pendingReassurance = false;
        Subtitle = CurrentSubtitle = "";
        voice.Stop();
        planchette.ResetAnimation();
        Changed?.Invoke();
    }

    private void FinishIntroduction()
    {
        SetCurrent(null);
        dialogueFinished = true;
        IntroductionCompleted?.Invoke();
        Changed?.Invoke();
    }

    private void SetCurrent(DialogueNode node)
    {
        currentNode = node;
        options.Clear();
        if (node == null)
            return;

        foreach (var choice in node.choices)
        {
            if (!choice.oncePerSession || !session.Data.dangerAskedIds.Contains(choice.id))
                options.Add(choice);
        }
    }

    private void ShowFollowUps(DialogueFollowUp[] followUps)
    {
        options.Clear();
        foreach (var choice in followUps)
        {
            options.Add(new DialogueChoice
            {
                id = choice.id,
                text = choice.text,
                returnNodeId = choice.returnNodeId,
                kind = DialogueChoice.Kind.Clarify,
                replyOverride = choice.reply,
                returnImmediately = choice.reply.Length == 0
            });
        }
    }

    private bool CanEnter(DialogueNode node) => node.requiredFlag switch
    {
        "DateExposed" => session.Data.dateExposed,
        "NicknameExposed" => session.Data.nicknameExposed,
        "RuleExposed" => session.Data.ruleExposed,
        null or "" => true,
        _ => false
    };
}

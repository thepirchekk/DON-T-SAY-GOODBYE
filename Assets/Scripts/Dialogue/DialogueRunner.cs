using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class DialogueRunner : MonoBehaviour
{
    private enum OutputCommand { None, Advance, Repeat }

    [SerializeField] private SessionController session;
    [SerializeField] private PlanchetteAnimator planchette;
    [SerializeField] private AudioSource voice;
    [SerializeField] private DialogueNode[] nodes;
    [SerializeField] private string entryNodeId = "D01";
    [SerializeField] private string optionalNodeId = "D05";

    private readonly Dictionary<string, DialogueNode> byId = new(StringComparer.Ordinal);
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
    private OutputCommand pendingCommand;
    private int commandFrame = -1;

    public event Action Changed;
    public event Action<string> NodeCompleted;
    public event Action IntroductionCompleted;

    public DialogueNode CurrentNode => currentNode;
    public bool HasPendingNode => pendingNode != null;
    public bool IsPlaying => activeNode != null;
    public bool IsFinished => dialogueFinished;
    public bool IsOptional => currentNode != null && currentNode.id == optionalNodeId;
    public string Subtitle { get; private set; } = "";
    public bool OutputComplete => activeNode != null && textComplete && !planchette.IsPlaying;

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
        planchette.Completed += OnPlanchetteCompleted;
    }

    private void OnDisable()
    {
        session.OnPhaseChanged -= OnPhaseChanged;
        session.OnSessionReset -= ClearDialogue;
        planchette.Completed -= OnPlanchetteCompleted;
        voice.Stop();
    }

    private void OnPlanchetteCompleted() => Changed?.Invoke();

    private void Update()
    {
        if (!session.CanAdvanceStory)
        {
            if (activeNode != null && !pausedPlayback)
            {
                voice.Pause();
                pausedPlayback = true;
                Changed?.Invoke();
            }
            return;
        }

        if (pausedPlayback)
        {
            voice.UnPause();
            pausedPlayback = false;
            Changed?.Invoke();
        }

        if (pendingNode != null)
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

    public bool SelectChoice(int index)
    {
        if (!session.CanSelectChoice || currentNode == null || pendingNode != null || activeNode != null ||
            index < 0 || index >= currentNode.choices.Length || !ReserveInput())
            return false;

        selectedChoice = currentNode.choices[index];
        pendingNode = currentNode;
        Changed?.Invoke();
        return true;
    }

    public void Advance() => RequestCommand(OutputCommand.Advance);
    public void Repeat() => RequestCommand(OutputCommand.Repeat);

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
        bool optional = IsOptional;
        string next = string.IsNullOrEmpty(selectedChoice.nextId) ? completed.nextId : selectedChoice.nextId;
        activeNode = null;
        selectedChoice = null;
        Subtitle = "";
        if (!string.IsNullOrEmpty(next))
            currentNode = byId[next];
        else if (!optional)
            currentNode = byId[optionalNodeId];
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
        Subtitle = "";
        textComplete = false;
        pausedPlayback = false;
        segments = selectedChoice.replyOverride.Length > 0 ? selectedChoice.replyOverride :
            node.segments.Length > 0 ? node.segments : new[] { new DialogueSegment { speaker = node.speaker, text = node.text } };
        if (!string.IsNullOrEmpty(node.boardText))
            planchette.Play(node.boardText);
        BeginSegment();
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
        remainingSegment = voice.clip != null ? voice.clip.length : Mathf.Max(1.2f, segment.text.Length * 0.045f);
        Changed?.Invoke();
    }

    private void AppendSubtitle(DialogueSegment segment)
    {
        if (Subtitle.Length > 0)
            Subtitle += "\n\n";
        Subtitle += $"{segment.speaker}: {segment.text}";
    }

    private void OnPhaseChanged(GameState phase)
    {
        if (phase == GameState.Placement)
        {
            if (activeNode != null)
            {
                pendingNode = activeNode;
                activeNode = null;
                Subtitle = "";
                pendingCommand = OutputCommand.None;
                voice.Stop();
                Changed?.Invoke();
            }
            return;
        }

        if (phase == GameState.Investigation && IsOptional)
            return;

        if (phase != GameState.Introduction)
        {
            if (currentNode != null)
                ClearDialogue();
            return;
        }

        if (currentNode == null && !dialogueFinished)
        {
            currentNode = byId[entryNodeId];
            Changed?.Invoke();
        }
    }

    private void ClearDialogue()
    {
        currentNode = pendingNode = activeNode = null;
        selectedChoice = null;
        pendingCommand = OutputCommand.None;
        dialogueFinished = pausedPlayback = textComplete = false;
        Subtitle = "";
        voice.Stop();
        planchette.ResetAnimation();
        Changed?.Invoke();
    }

    private void FinishIntroduction()
    {
        currentNode = null;
        dialogueFinished = true;
        IntroductionCompleted?.Invoke();
        Changed?.Invoke();
    }
}

using System;
using UnityEngine;

[Serializable]
public sealed class DialogueSegment
{
    public string speaker;
    [TextArea] public string text;
    public AudioClip voice;
}

[Serializable]
public sealed class DialogueFollowUp
{
    public string id;
    public string text;
    public string returnNodeId;
    public DialogueSegment[] reply = Array.Empty<DialogueSegment>();
}

[Serializable]
public sealed class DialogueChoice
{
    public enum Kind { Progress, Clarify, Dangerous }

    public string id;
    public string text;
    public Kind kind;
    public string nextId;
    public string returnNodeId;
    public bool oncePerSession;
    public string boardText;
    public bool stopBeforeTarget;
    public DialogueFollowUp[] followUps = Array.Empty<DialogueFollowUp>();
    public DialogueSegment[] replyOverride = Array.Empty<DialogueSegment>();
    [NonSerialized] public bool returnImmediately;
}

[CreateAssetMenu(menuName = "Don't Say Goodbye/Dialogue Node")]
public sealed class DialogueNode : ScriptableObject
{
    public string id;
    public string speaker;
    [TextArea] public string text;
    public string boardText;
    public string nextId;
    public string requiredFlag;
    public string setFlag;
    public DialogueSegment alternatePrefix;
    public DialogueChoice[] choices = Array.Empty<DialogueChoice>();
    public DialogueSegment[] segments = Array.Empty<DialogueSegment>();
}

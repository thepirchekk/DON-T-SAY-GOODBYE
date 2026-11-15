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
public sealed class DialogueChoice
{
    public enum Kind { Progress, Clarify, Dangerous }

    public string id;
    public string text;
    public Kind kind;
    public string nextId;
    public string returnNodeId;
    public bool oncePerSession;
    public DialogueSegment[] replyOverride = Array.Empty<DialogueSegment>();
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
    public DialogueChoice[] choices = Array.Empty<DialogueChoice>();
    public DialogueSegment[] segments = Array.Empty<DialogueSegment>();
}

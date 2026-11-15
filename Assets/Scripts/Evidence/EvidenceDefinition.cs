using UnityEngine;

[CreateAssetMenu(menuName = "Don't Say Goodbye/Evidence")]
public sealed class EvidenceDefinition : ScriptableObject
{
    public string id;
    public string title;
    [TextArea] public string text;
    [TextArea] public string disputedQuote;
    public string correctChoiceId;
}

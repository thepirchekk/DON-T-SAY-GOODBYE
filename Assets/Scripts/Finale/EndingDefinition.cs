using UnityEngine;

[CreateAssetMenu(menuName = "Don't Say Goodbye/Ending")]
public sealed class EndingDefinition : DialogueNode
{
    public string title;
    [TextArea] public string resultText;
}

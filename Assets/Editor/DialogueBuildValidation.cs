using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

public sealed class DialogueBuildValidation : IPreprocessBuildWithReport
{
    public int callbackOrder => 0;

    public void OnPreprocessBuild(BuildReport report) => Validate();

    [MenuItem("Tools/Don't Say Goodbye/Validate dialogue assets")]
    public static void Validate()
    {
        var nodes = AssetDatabase.FindAssets("t:DialogueNode").Concat(AssetDatabase.FindAssets("t:EndingDefinition")).Distinct()
            .Select(guid => AssetDatabase.LoadAssetAtPath<DialogueNode>(AssetDatabase.GUIDToAssetPath(guid)))
            .ToArray();
        try
        {
            DialogueGraph.Validate(nodes);
        }
        catch (System.InvalidOperationException error)
        {
            throw new BuildFailedException(error.Message);
        }
    }
}

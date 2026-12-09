using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class InterfaceValidation
{
    [MenuItem("Tools/Don't Say Goodbye/Validate interface")]
    public static void Validate()
    {
        var errors = new List<string>();
        var nodes = Content<DialogueNode>("t:DialogueNode").Concat(Content<DialogueNode>("t:EndingDefinition")).Distinct();
        var choices = nodes.SelectMany(node => node.choices)
            .SelectMany(choice => new[] { choice.text }.Concat(choice.followUps.Select(followUp => followUp.text)))
            .Where(text => !string.IsNullOrEmpty(text)).Distinct().ToArray();
        var notes = Content<EvidenceDefinition>("t:EvidenceDefinition").ToArray();
        var endings = Content<EndingDefinition>("t:EndingDefinition").ToArray();

        foreach (string sceneName in new[] { "Seance", "SeanceTest" })
        {
            var scene = EditorSceneManager.OpenPreviewScene($"Assets/Scenes/{sceneName}.unity");
            try
            {
                var table = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                    .Single(item => item.name == "Table Placement");
                ValidateScene(table, sceneName, choices, notes, endings, errors);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        if (errors.Count != 0)
            throw new System.InvalidOperationException(string.Join("\n", errors));

        Debug.Log($"Interface validation passed in Seance and SeanceTest ({choices.Length} dialogue choices, {notes.Length} notes, {endings.Length} endings).");
    }

    private static void ValidateScene(Transform table, string scene, string[] choices, EvidenceDefinition[] notes,
        EndingDefinition[] endings, List<string> errors)
    {
        var ui = table.Find("BoardRoot/Choice Panel");
        var menu = table.Find("Controller Interaction/Main Menu");
        CheckRow(menu.Find("Main Cards"), scene, errors);
        CheckRow(menu.Find("Settings Cards"), scene, errors);
        CheckRow(table.Find("Placement Controls"), scene, errors);
        CheckRow(ui.Find("Choices"), scene, errors);
        CheckRow(ui.Find("Pause Actions"), scene, errors);
        CheckRow(ui.Find("Repeat Confirmation"), scene, errors);
        foreach (string contextual in new[] { "Help", "Explanation", "Cancel Ritual" })
            CheckFaces(ui, new[] { ui.Find("Пауза/Face"), ui.Find("Journal/Face"), ui.Find(contextual + "/Face") }, scene, errors);

        foreach (ChoiceCard card in table.GetComponentsInChildren<ChoiceCard>(true))
        {
            TextMesh caption = card.transform.Find("Label").GetComponent<TextMesh>();
            if (!string.IsNullOrEmpty(caption.text))
                CheckCard(caption, card.name, scene, errors);
        }

        var label = ui.Find("Choices").GetChild(0).Find("Label").GetComponent<TextMesh>();
        foreach (string choice in choices)
        {
            TableText.SetCardLabel(label, choice);
            CheckCard(label, choice, scene, errors);
        }

        var status = ui.Find("Choice Status").GetComponent<TextMesh>();
        string unlocked = string.Join(", ", endings.Select(ending => ending.title));
        foreach (float size in new[] { 0.85f, 1f, 1.18f })
        {
            foreach (var note in notes)
                CheckReading(status, $"{note.title}\n{note.text}\n\nСпорная реплика\n{note.disputedQuote}", note.id, size, scene, errors);
            foreach (var ending in endings)
                CheckReading(status, $"{ending.title}\n{ending.resultText}\n\nОткрытые концовки: {unlocked}", ending.id, size, scene, errors);
        }

        foreach (var glyph in table.Find("BoardRoot/Board Visual").GetComponentsInChildren<TextMesh>(true))
            if (glyph.text.Length == 1 && glyph.GetComponent<Renderer>().localBounds.size.x > 0.023f)
                errors.Add($"{scene}: board symbol {glyph.text} is too wide for its slot.");
    }

    private static void CheckReading(TextMesh status, string text, string id, float size, string scene, List<string> errors)
    {
        TableText.SetReading(status, text, size);
        if (status.characterSize < 0.0028f)
            errors.Add($"{scene}: {id} is too small to read at text scale {size}.");
    }

    private static void CheckCard(TextMesh label, string description, string scene, List<string> errors)
    {
        Vector3 labelSize = label.GetComponent<Renderer>().localBounds.size;
        Vector3 cardSize = label.transform.parent.Find("Face").GetComponent<Renderer>().localBounds.size;
        cardSize = Vector3.Scale(cardSize, label.transform.parent.Find("Face").localScale);
        if (labelSize.x > cardSize.x - 0.01f || labelSize.y > cardSize.y - 0.008f || label.characterSize < 0.0028f)
            errors.Add($"{scene}: label does not fit its card at a readable size ({description}).");
    }

    private static void CheckRow(Transform parent, string scene, List<string> errors) =>
        CheckFaces(parent, parent.Cast<Transform>().Select(child => child.Find("Face")).Where(face => face != null).ToArray(), scene, errors);

    private static void CheckFaces(Transform parent, Transform[] faces, string scene, List<string> errors)
    {
        var rectangles = faces.Select(face =>
        {
            Vector3 center = parent.InverseTransformPoint(face.position);
            Vector3 size = Vector3.Scale(face.GetComponent<Renderer>().localBounds.size, face.localScale);
            return new Rect(center.x - size.x * 0.5f, center.y - size.y * 0.5f, size.x, size.y);
        }).ToArray();

        for (int i = 0; i < rectangles.Length; i++)
        for (int j = i + 1; j < rectangles.Length; j++)
            if (rectangles[i].Overlaps(rectangles[j]))
                errors.Add($"{scene}: {faces[i].parent.name} overlaps {faces[j].parent.name} in {parent.name}.");
    }

    private static IEnumerable<T> Content<T>(string filter) where T : UnityEngine.Object =>
        AssetDatabase.FindAssets(filter).Select(id => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(id)));
}

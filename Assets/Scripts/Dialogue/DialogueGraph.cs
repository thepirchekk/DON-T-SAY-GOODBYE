using System;
using System.Collections.Generic;

public static class DialogueGraph
{
    public static void Validate(IReadOnlyList<DialogueNode> nodes)
    {
        if (nodes == null || nodes.Count == 0)
            throw new InvalidOperationException("Dialogue graph has no nodes.");

        var known = new HashSet<string>(StringComparer.Ordinal);
        foreach (var node in nodes)
        {
            if (node == null || string.IsNullOrWhiteSpace(node.id) || !known.Add(node.id))
                throw new InvalidOperationException("Dialogue graph has a missing or duplicate node ID.");
        }

        var choices = new HashSet<string>(StringComparer.Ordinal);
        foreach (var node in nodes)
        {
            CheckLink(node.id, node.nextId);
            foreach (var choice in node.choices)
            {
                if (string.IsNullOrWhiteSpace(choice.id) || !choices.Add(choice.id))
                    throw new InvalidOperationException($"Node {node.id} has a missing or duplicate choice ID.");
                CheckLink(choice.id, choice.nextId);
                CheckLink(choice.id, choice.returnNodeId);
                foreach (var followUp in choice.followUps ?? Array.Empty<DialogueFollowUp>())
                {
                    if (string.IsNullOrWhiteSpace(followUp.id) || !choices.Add(followUp.id))
                        throw new InvalidOperationException($"Choice {choice.id} has a missing or duplicate follow-up ID.");
                    CheckLink(followUp.id, followUp.returnNodeId);
                }
            }
        }

        void CheckLink(string nodeId, string nextId)
        {
            if (!string.IsNullOrEmpty(nextId) && !known.Contains(nextId))
                throw new InvalidOperationException($"Broken dialogue link {nodeId} → {nextId}.");
        }
    }
}

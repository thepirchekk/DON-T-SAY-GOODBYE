using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class BoardView : MonoBehaviour
{
    [Serializable]
    private struct SymbolPoint
    {
        public string symbol;
        public Transform point;
    }

    [SerializeField] private Transform neutral;
    [SerializeField] private SymbolPoint[] symbolPoints;

    private readonly Dictionary<string, Transform> points = new(StringComparer.Ordinal);

    public Vector3 NeutralPosition => neutral.localPosition;

    private void Awake()
    {
        foreach (var entry in symbolPoints)
        {
            if (!points.TryAdd(entry.symbol, entry.point))
                Debug.LogWarning($"Duplicate board symbol '{entry.symbol}'.", this);
        }
    }

    public bool TryGetSymbol(string symbol, out Vector3 position)
    {
        if (points.TryGetValue(symbol, out Transform point))
        {
            position = point.localPosition;
            return true;
        }

        position = default;
        return false;
    }
}

using UnityEngine;

public readonly struct TablePlacement
{
    public enum Source
    {
        Auto,
        Manual
    }

    public Pose Pose { get; }
    public Vector2 AvailableSize { get; }
    public Source PlacementSource { get; }

    public TablePlacement(Pose pose, Vector2 availableSize, Source source)
    {
        Pose = pose;
        AvailableSize = availableSize;
        PlacementSource = source;
    }
}

using System.Collections.Generic;
using UnityEngine;

public readonly struct RoomTableSurface
{
    public Vector3 Center { get; }
    public Vector3 DepthDirection { get; }
    public Vector3 WidthDirection { get; }
    public Vector3 Normal { get; }
    public Vector2 Size { get; }

    public RoomTableSurface(Vector3 center, Vector3 widthDirection, Vector3 depthDirection, Vector3 normal, Vector2 size)
    {
        Center = center;
        WidthDirection = widthDirection;
        DepthDirection = depthDirection;
        Normal = normal;
        Size = size;
    }
}

public static class RoomTableFilter
{
    public static bool TryChoose(IEnumerable<RoomTableSurface> surfaces, Pose viewer, out TablePlacement placement)
    {
        placement = default;
        float bestScore = float.PositiveInfinity;
        foreach (RoomTableSurface surface in surfaces)
        {
            if (surface.Normal.sqrMagnitude < 0.9f || Vector3.Angle(surface.Normal, Vector3.up) > 8f)
                continue;

            var fromViewer = Vector3.ProjectOnPlane(surface.Center - viewer.position, Vector3.up);
            var viewerForward = Vector3.ProjectOnPlane(viewer.rotation * Vector3.forward, Vector3.up).normalized;
            if (fromViewer.sqrMagnitude < 0.01f || fromViewer.sqrMagnitude > 9f ||
                Vector3.Dot(fromViewer.normalized, viewerForward) < 0f)
                continue;

            Evaluate(surface, surface.DepthDirection, surface.Size, fromViewer, ref bestScore, ref placement);
            Evaluate(surface, surface.WidthDirection, new Vector2(surface.Size.y, surface.Size.x),
                fromViewer, ref bestScore, ref placement);
        }

        return !float.IsPositiveInfinity(bestScore);
    }

    private static void Evaluate(RoomTableSurface surface, Vector3 direction, Vector2 size,
        Vector3 fromViewer, ref float bestScore, ref TablePlacement placement)
    {
        if (!(size.x >= ManualSessionPlacement.RequiredArea.x && size.y >= ManualSessionPlacement.RequiredArea.y))
            return;

        Vector3 forward = Vector3.ProjectOnPlane(direction, Vector3.up).normalized;
        if (forward.sqrMagnitude < 0.9f)
            return;

        float alignment = Vector3.Dot(forward, fromViewer.normalized);
        float score = fromViewer.sqrMagnitude + (1 - Mathf.Abs(alignment)) * 0.30f;
        if (score >= bestScore)
            return;

        bestScore = score;
        if (alignment < 0)
            forward = -forward;
        placement = new TablePlacement(new Pose(surface.Center, Quaternion.LookRotation(forward, Vector3.up)),
            size, TablePlacement.Source.Auto);
    }
}

using UnityEngine;

public sealed class ManualSessionPlacement
{
    public static readonly Vector2 RequiredArea = new(0.70f, 0.45f);

    public bool HasSurface { get; private set; }
    public bool IsConfirmed { get; private set; }
    public Pose Pose { get; private set; } = Pose.identity;

    public bool TrySelect(Ray ray, float surfaceHeight, Vector3 playerPosition)
    {
        if (IsConfirmed || !TryPointOnPlane(ray, surfaceHeight, out Vector3 point))
            return false;

        Vector3 forward = Vector3.ProjectOnPlane(point - playerPosition, Vector3.up);
        Quaternion rotation = forward.sqrMagnitude > 0.0001f
            ? Quaternion.LookRotation(forward.normalized, Vector3.up)
            : Quaternion.identity;
        Pose = new Pose(point, rotation);
        HasSurface = true;
        return true;
    }

    public void Adjust(float heightDelta, float yawDelta)
    {
        if (!HasSurface || IsConfirmed)
            return;

        Pose = new Pose(Pose.position + Vector3.up * heightDelta,
            Quaternion.AngleAxis(yawDelta, Vector3.up) * Pose.rotation);
    }

    public bool TryConfirm(Vector2 availableSize, out TablePlacement placement)
    {
        placement = default;
        if (!HasSurface || IsConfirmed ||
            !(availableSize.x >= RequiredArea.x && availableSize.y >= RequiredArea.y))
            return false;

        placement = new TablePlacement(Pose, availableSize, TablePlacement.Source.Manual);
        IsConfirmed = true;
        return true;
    }

    public void Reset()
    {
        HasSurface = false;
        IsConfirmed = false;
        Pose = Pose.identity;
    }

    public static bool TryPointOnPlane(Ray ray, float surfaceHeight, out Vector3 point)
    {
        var plane = new Plane(Vector3.up, new Vector3(0, surfaceHeight, 0));
        if (ray.direction.y < -0.01f && plane.Raycast(ray, out float distance) && distance <= 4f)
        {
            point = ray.GetPoint(distance);
            return true;
        }

        point = default;
        return false;
    }
}

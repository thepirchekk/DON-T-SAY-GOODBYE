using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

public sealed class AnchorService : MonoBehaviour, IAnchorService
{
    public bool Available => !Application.isEditor && Application.platform == RuntimePlatform.Android;

    public bool IsTracked(TableAnchor handle) => handle.Transform != null &&
        handle.Transform.TryGetComponent(out OVRSpatialAnchor anchor) && anchor.Localized && anchor.IsTracked;

    public async Task<TableAnchor> Create(Pose pose)
    {
        var anchor = NewAnchor(pose);
        try
        {
            float deadline = Time.realtimeSinceStartup + 5;
            while (anchor != null && Time.realtimeSinceStartup < deadline)
            {
                if (anchor.Created && anchor.Localized && anchor.IsTracked)
                    return new TableAnchor(anchor.transform, anchor.Uuid);
                await Task.Yield();
            }
            return null;
        }
        finally
        {
            if (anchor != null && !(anchor.Created && anchor.Localized && anchor.IsTracked))
                Destroy(anchor.gameObject);
        }
    }

    public async Task<TableAnchor> Load(Guid id)
    {
        var found = new List<OVRSpatialAnchor.UnboundAnchor>();
        var result = await OVRSpatialAnchor.LoadUnboundAnchorsAsync(new[] { id }, found);
        if (!result.Success || found.Count == 0)
            return null;

        var source = found[0];
        if ((!source.Localized && !await source.LocalizeAsync(5)) || !source.TryGetPose(out Pose pose))
            return null;

        var anchor = NewAnchor(pose);
        try
        {
            source.BindTo(anchor);
            return new TableAnchor(anchor.transform, source.Uuid);
        }
        catch
        {
            Destroy(anchor.gameObject);
            throw;
        }
    }

    public async Task<bool> Save(TableAnchor handle)
    {
        if (handle.Transform == null || !handle.Transform.TryGetComponent(out OVRSpatialAnchor anchor))
            return false;

        var result = await anchor.SaveAnchorAsync();
        return result.Success;
    }

    private static OVRSpatialAnchor NewAnchor(Pose pose)
    {
        var host = new GameObject("Table Spatial Anchor");
        host.transform.SetPositionAndRotation(pose.position, pose.rotation);
        return host.AddComponent<OVRSpatialAnchor>();
    }
}

using System;
using System.Threading.Tasks;
using UnityEngine;

public interface IAnchorService
{
    bool Available { get; }
    bool IsTracked(TableAnchor anchor);
    Task<TableAnchor> Create(Pose pose);
    Task<TableAnchor> Load(Guid id);
    Task<bool> Save(TableAnchor anchor);
}

public sealed class TableAnchor
{
    public Transform Transform { get; }
    public Guid Id { get; }

    public TableAnchor(Transform transform, Guid id)
    {
        Transform = transform;
        Id = id;
    }

    public void Release()
    {
        if (Transform != null)
            UnityEngine.Object.Destroy(Transform.gameObject);
    }
}

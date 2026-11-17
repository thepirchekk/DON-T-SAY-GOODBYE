#if UNITY_EDITOR || UNITY_STANDALONE_WIN
using System;
using System.Threading.Tasks;
using UnityEngine;

public sealed class MockAnchorService : MonoBehaviour, IAnchorService
{
    [SerializeField] private bool failCreate;
    [SerializeField] private bool failLoad;
    [SerializeField] private bool failSave;
    [SerializeField] private bool loseTracking;

    public bool Available => true;
    public bool IsTracked(TableAnchor anchor) => !loseTracking && anchor.Transform != null;

    public Task<TableAnchor> Create(Pose pose) =>
        Task.FromResult(failCreate ? null : MakeAnchor(pose, Guid.NewGuid()));

    public Task<TableAnchor> Load(Guid id) =>
        Task.FromResult(failLoad ? null : MakeAnchor(new Pose(new Vector3(0, -.3275f, .65f), Quaternion.identity), id));

    public Task<bool> Save(TableAnchor anchor) => Task.FromResult(!failSave);

    private static TableAnchor MakeAnchor(Pose pose, Guid id)
    {
        var host = new GameObject("Mock Table Anchor");
        host.transform.SetPositionAndRotation(pose.position, pose.rotation);
        return new TableAnchor(host.transform, id);
    }
}
#endif

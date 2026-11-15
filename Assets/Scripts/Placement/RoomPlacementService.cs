using System;
using UnityEngine;

public sealed class RoomPlacementService : MonoBehaviour
{
    [SerializeField] private Transform boardRoot;
    [SerializeField] private GameObject preview;
    [SerializeField] private GameObject board;

    private readonly ManualSessionPlacement manualPlacement = new();

    public bool HasSurface => manualPlacement.HasSurface;
    public bool IsConfirmed => manualPlacement.IsConfirmed;
    public Pose PreviewPose => manualPlacement.Pose;
    public TablePlacement? CurrentPlacement { get; private set; }
    public event Action<TablePlacement> PlacementConfirmed;
    public event Action PlacementCleared;

    private void Awake() => BeginManualPlacement();

    public void BeginManualPlacement()
    {
        manualPlacement.Reset();
        CurrentPlacement = null;
        preview.SetActive(false);
        board.SetActive(false);
        PlacementCleared?.Invoke();
    }

    public bool SelectSurface(Ray ray, float height, Vector3 playerPosition)
    {
        if (!manualPlacement.TrySelect(ray, height, playerPosition))
            return false;

        ApplyPreviewPose();
        preview.SetActive(true);
        return true;
    }

    public void AdjustPreview(float heightDelta, float yawDelta)
    {
        if (!HasSurface || IsConfirmed)
            return;

        manualPlacement.Adjust(heightDelta, yawDelta);
        ApplyPreviewPose();
    }

    public bool ConfirmManualPlacement(Vector2 availableSize)
    {
        if (!manualPlacement.TryConfirm(availableSize, out TablePlacement placement))
            return false;

        CurrentPlacement = placement;
        preview.SetActive(false);
        board.SetActive(true);
        PlacementConfirmed?.Invoke(placement);
        return true;
    }

    private void ApplyPreviewPose()
    {
        Pose pose = PreviewPose;
        boardRoot.SetPositionAndRotation(pose.position, pose.rotation);
    }
}

using System;
using UnityEngine;

public sealed class RoomPlacementService : MonoBehaviour
{
    [SerializeField] private Transform boardRoot;
    [SerializeField] private GameObject preview;
    [SerializeField] private GameObject board;

    private readonly ManualSessionPlacement manualPlacement = new();
    private TablePlacement? automatic;
    private bool manualPreferred;

    public bool HasSurface => automatic.HasValue || manualPlacement.HasSurface;
    public bool IsConfirmed => CurrentPlacement.HasValue;
    public bool IsAutoPreview => automatic.HasValue;
    public bool AcceptsAutomatic => !manualPreferred && !HasSurface && !IsConfirmed;
    public Pose PreviewPose => automatic?.Pose ?? manualPlacement.Pose;
    public TablePlacement? CurrentPlacement { get; private set; }
    public string PlacementNotice { get; private set; }
    public event Action<TablePlacement> PlacementConfirmed;
    public event Action PlacementCleared;
    public event Action PlacementNoticeChanged;

    private void Awake() => BeginManualPlacement();

    public void BeginManualPlacement()
    {
        manualPlacement.Reset();
        automatic = null;
        manualPreferred = false;
        CurrentPlacement = null;
        PlacementNotice = null;
        preview.SetActive(false);
        board.SetActive(false);
        PlacementCleared?.Invoke();
    }

    public void ReportPlacementNotice(string notice)
    {
        PlacementNotice = notice;
        PlacementNoticeChanged?.Invoke();
    }

    public bool SelectSurface(Ray ray, float height, Vector3 playerPosition)
    {
        if (IsConfirmed || !manualPlacement.TrySelect(ray, height, playerPosition))
            return false;

        automatic = null;
        manualPreferred = true;
        ApplyPreviewPose();
        preview.SetActive(true);
        ReportPlacementNotice(null);
        return true;
    }

    public void AdjustPreview(float heightDelta, float yawDelta)
    {
        if (!manualPlacement.HasSurface || IsConfirmed)
            return;

        manualPlacement.Adjust(heightDelta, yawDelta);
        ApplyPreviewPose();
    }

    public bool ConfirmManualPlacement(Vector2 availableSize)
    {
        if (!manualPlacement.TryConfirm(availableSize, out TablePlacement placement))
            return false;

        CompletePlacement(placement);
        return true;
    }

    public bool OfferAutomaticPlacement(TablePlacement placement)
    {
        if (!AcceptsAutomatic || placement.PlacementSource != TablePlacement.Source.Auto ||
            !(placement.AvailableSize.x >= ManualSessionPlacement.RequiredArea.x &&
              placement.AvailableSize.y >= ManualSessionPlacement.RequiredArea.y))
            return false;

        automatic = placement;
        ApplyPreviewPose();
        preview.SetActive(true);
        return true;
    }

    public void FlipAutomaticFacing()
    {
        if (automatic is not TablePlacement candidate || IsConfirmed)
            return;

        Pose pose = new Pose(candidate.Pose.position, Quaternion.AngleAxis(180, Vector3.up) * candidate.Pose.rotation);
        automatic = new TablePlacement(pose, candidate.AvailableSize, TablePlacement.Source.Auto);
        ApplyPreviewPose();
    }

    public void UseManualPlacement()
    {
        if (IsConfirmed)
            return;

        automatic = null;
        manualPreferred = true;
        manualPlacement.Reset();
        preview.SetActive(false);
        ReportPlacementNotice(null);
    }

    public bool ConfirmPlacement(Vector2 availableSize)
    {
        if (IsConfirmed)
            return false;
        if (automatic is not TablePlacement candidate)
            return ConfirmManualPlacement(availableSize);

        automatic = null;
        CompletePlacement(candidate);
        return true;
    }

    private void CompletePlacement(TablePlacement placement)
    {
        CurrentPlacement = placement;
        preview.SetActive(false);
        board.SetActive(true);
        PlacementConfirmed?.Invoke(placement);
    }

    private void ApplyPreviewPose()
    {
        Pose pose = PreviewPose;
        boardRoot.SetPositionAndRotation(pose.position, pose.rotation);
    }
}

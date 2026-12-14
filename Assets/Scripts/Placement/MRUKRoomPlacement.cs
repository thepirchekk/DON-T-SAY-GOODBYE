using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Meta.XR.MRUtilityKit;
using UnityEngine;
using UnityEngine.Android;

public sealed class MRUKRoomPlacement : MonoBehaviour
{
    public enum FallbackReason { EditorManual, ScenePermissionDenied, NoRoomModel, NoSuitableTable, DeviceLoadFailed }

    [SerializeField] private SessionController session;
    [SerializeField] private RoomPlacementService placement;
    [SerializeField] private MRUK roomKit;
    [SerializeField] private Camera playerCamera;
    [SerializeField] private TableAnchorBinding anchorBinding;

    private int requestVersion;
    private bool permissionRequested;
    private Task<MRUK.LoadDeviceResult> loading;

    private void OnEnable() => session.OnPhaseChanged += OnPhaseChanged;

    private void OnDisable()
    {
        session.OnPhaseChanged -= OnPhaseChanged;
        requestVersion++;
    }

    private void OnPhaseChanged(GameState state)
    {
        int version = ++requestVersion;
        if (state != GameState.Placement)
            return;
        if (anchorBinding != null && anchorBinding.HasSavedAnchor)
            return;

        if (Application.isEditor || Application.platform != RuntimePlatform.Android)
        {
            Fallback(FallbackReason.EditorManual);
            return;
        }

        string scenePermission = OVRPermissionsRequester.ScenePermission;
        if (Permission.HasUserAuthorizedPermission(scenePermission))
        {
            LoadCandidate(version);
            return;
        }

        if (permissionRequested)
        {
            Fallback(FallbackReason.ScenePermissionDenied);
            return;
        }

        permissionRequested = true;
        placement.ReportPlacementNotice("Разрешите доступ к пространственным данным для поиска стола.");
        var callbacks = new PermissionCallbacks();
        callbacks.PermissionGranted += _ =>
        {
            if (this != null && isActiveAndEnabled && session.State == GameState.Placement && placement.AcceptsAutomatic)
                LoadCandidate(requestVersion);
        };
        callbacks.PermissionDenied += _ =>
        {
            if (IsCurrent(version))
                Fallback(FallbackReason.ScenePermissionDenied);
        };
        Permission.RequestUserPermission(scenePermission, callbacks);
    }

    private async void LoadCandidate(int version)
    {
        try
        {
            placement.ReportPlacementNotice("Загружаем модель комнаты…");
            if (!roomKit.IsInitialized)
            {
                if (loading == null || loading.IsCompleted)
                    loading = roomKit.LoadSceneFromDevice(requestSceneCaptureIfNoDataFound: false);
                MRUK.LoadDeviceResult result = await loading;
                if (!IsCurrent(version))
                    return;
                if (result != MRUK.LoadDeviceResult.Success)
                {
                    Fallback(result switch
                    {
                        MRUK.LoadDeviceResult.NoScenePermission => FallbackReason.ScenePermissionDenied,
                        MRUK.LoadDeviceResult.NoRoomsFound => FallbackReason.NoRoomModel,
                        _ => FallbackReason.DeviceLoadFailed
                    });
                    return;
                }
            }

            if (!IsCurrent(version))
                return;
            MRUKRoom room = roomKit.GetCurrentRoom();
            if (room == null)
            {
                Fallback(FallbackReason.NoRoomModel);
                return;
            }

            var surfaces = new List<RoomTableSurface>();
            foreach (var anchor in room.Anchors)
            {
                if (anchor.HasAnyLabel(MRUKAnchor.SceneLabels.TABLE) && TrySurface(anchor, out var surface))
                    surfaces.Add(surface);
            }

            Transform head = playerCamera.transform;
            if (RoomTableFilter.TryChoose(surfaces, new Pose(head.position, head.rotation), out var candidate))
            {
                if (placement.OfferAutomaticPlacement(candidate))
                {
                    placement.ReportPlacementNotice(null);
                    Debug.Log("RoomPlacement: Table found in room model.", this);
                }
            }
            else
                Fallback(FallbackReason.NoSuitableTable);
        }
        catch (Exception error)
        {
            Debug.LogException(error, this);
            if (IsCurrent(version))
                Fallback(FallbackReason.DeviceLoadFailed);
        }
    }

    private static bool TrySurface(MRUKAnchor anchor, out RoomTableSurface surface)
    {
        Transform frame = anchor.transform;
        if (anchor.PlaneRect is Rect rect && Mathf.Abs(Vector3.Dot(frame.forward, Vector3.up)) >= 0.99f)
        {
            Vector3 center = frame.TransformPoint(new Vector3(rect.center.x, rect.center.y, 0));
            var size = new Vector2(frame.TransformVector(Vector3.right * rect.width).magnitude,
                frame.TransformVector(Vector3.up * rect.height).magnitude);
            surface = new RoomTableSurface(center, frame.right, frame.up, Vector3.up, size);
            return true;
        }

        if (anchor.VolumeBounds is Bounds bounds)
        {
            Vector3[] basis = { Vector3.right, Vector3.up, Vector3.forward };
            int vertical = 0;
            for (int i = 1; i < basis.Length; i++)
            {
                if (Mathf.Abs(Vector3.Dot(frame.TransformDirection(basis[i]), Vector3.up)) >
                    Mathf.Abs(Vector3.Dot(frame.TransformDirection(basis[vertical]), Vector3.up)))
                    vertical = i;
            }

            Vector3 normal = frame.TransformDirection(basis[vertical]);
            float up = Vector3.Dot(normal, Vector3.up);
            if (Mathf.Abs(up) >= 0.99f)
            {
                int width = (vertical + 1) % 3;
                int depth = (vertical + 2) % 3;
                Vector3 top = bounds.center + basis[vertical] * (Mathf.Sign(up) * bounds.extents[vertical]);
                surface = new RoomTableSurface(frame.TransformPoint(top), frame.TransformDirection(basis[width]),
                    frame.TransformDirection(basis[depth]), normal * Mathf.Sign(up),
                    new Vector2(frame.TransformVector(basis[width] * bounds.size[width]).magnitude,
                        frame.TransformVector(basis[depth] * bounds.size[depth]).magnitude));
                return true;
            }
        }

        surface = default;
        return false;
    }

    private bool IsCurrent(int version) => this != null && isActiveAndEnabled && version == requestVersion &&
        session.State == GameState.Placement && placement.AcceptsAutomatic;

    private void Fallback(FallbackReason reason)
    {
        Debug.Log($"RoomPlacement fallback: {reason}", this);
        if (reason == FallbackReason.EditorManual)
            return;

        placement.ReportPlacementNotice(reason switch
        {
            FallbackReason.ScenePermissionDenied => "Доступ к данным комнаты закрыт. Укажите стол вручную.",
            FallbackReason.NoRoomModel => "Нет модели комнаты. Укажите стол вручную или настройте пространство в Quest.",
            FallbackReason.NoSuitableTable => "Подходящий стол не найден. Укажите поверхность вручную.",
            _ => "Не удалось загрузить комнату. Укажите стол вручную."
        });
    }
}

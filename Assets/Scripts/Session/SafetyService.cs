using UnityEngine;
using static SessionController.SafetyFault;

[DefaultExecutionOrder(-60)]
public sealed class SafetyService : MonoBehaviour
{
    public enum RoomView { Starting, Available, Unavailable }

    [SerializeField] private SessionController session;
    [SerializeField] private TableAnchorBinding alignment;
    [SerializeField] private OVRPassthroughLayer passthrough;
    [SerializeField] private Camera playerCamera;
    [SerializeField] private GameObject panel;
    [SerializeField] private TextMesh message;
    [SerializeField, Min(1)] private float startupTimeout = 6f;

    private RoomView room = RoomView.Available;
    private float missingRoomSince = -1f;
    private bool UsingHeadset => !Application.isEditor && Application.platform == RuntimePlatform.Android;

    private void OnEnable()
    {
        if (!UsingHeadset)
            return;

        OVRManager.HMDUnmounted += OnHeadsetRemoved;
        OVRManager.InputFocusLost += OnRuntimeFocusLost;
        OVRManager.VrFocusLost += OnRuntimeFocusLost;
        OVRManager.TrackingLost += OnHeadTrackingLost;
    }

    private void OnDisable()
    {
        if (!UsingHeadset)
            return;

        OVRManager.HMDUnmounted -= OnHeadsetRemoved;
        OVRManager.InputFocusLost -= OnRuntimeFocusLost;
        OVRManager.VrFocusLost -= OnRuntimeFocusLost;
        OVRManager.TrackingLost -= OnHeadTrackingLost;
    }

    private void OnHeadsetRemoved() => session.SetSafetyFault(HeadsetRemoved, true);
    private void OnRuntimeFocusLost() => session.SetSafetyFault(RuntimeFocus, true);
    private void OnHeadTrackingLost() => session.SetSafetyFault(HeadTracking, true);

    private void Start()
    {
        if (UsingHeadset)
            SetRoomView(RoomView.Starting);
    }

    private void Update()
    {
        session.SetSafetyFault(Anchor, alignment.HasLostCurrentAnchor);
        if (!UsingHeadset)
            return;

        var manager = OVRManager.instance;
        bool headsetPresent = manager != null && OVRManager.isHmdPresent;
        bool wearing = headsetPresent && manager.isUserPresent;
        bool focused = headsetPresent && OVRManager.hasVrFocus && OVRManager.hasInputFocus;
        session.SetSafetyFault(HeadsetRemoved, headsetPresent && !wearing);
        session.SetSafetyFault(HeadTracking, !headsetPresent || !OVRManager.tracker.isPositionTracked);
        session.SetSafetyFault(RuntimeFocus, !focused);

        if (!wearing || !focused || !Application.isFocused)
        {
            missingRoomSince = -1f;
            return;
        }
        UpdateRoomView(manager);
    }

    private void UpdateRoomView(OVRManager manager)
    {
        bool layerActive = passthrough != null && passthrough.isActiveAndEnabled && !passthrough.hidden;
        bool roomVisible = layerActive && manager.isInsightPassthroughEnabled &&
            OVRManager.IsInsightPassthroughInitialized();
        if (roomVisible)
        {
            missingRoomSince = -1;
            SetRoomView(RoomView.Available);
            return;
        }

        if (missingRoomSince < 0)
            missingRoomSince = Time.unscaledTime;
        bool unavailable = !layerActive || !manager.isInsightPassthroughEnabled ||
            !OVRManager.IsInsightPassthroughSupported() || OVRManager.HasInsightPassthroughInitFailed() ||
            Time.unscaledTime - missingRoomSince >= startupTimeout;
        SetRoomView(unavailable ? RoomView.Unavailable : RoomView.Starting);
    }

    public void SetRoomView(RoomView next)
    {
        if (next == room)
            return;

        room = next;
        session.SetSafetyFault(Passthrough, next != RoomView.Available);
        if (next == RoomView.Unavailable)
        {
            Debug.LogWarning("RoomView: PassthroughUnavailable", this);
            if (session.State != GameState.Menu)
                session.ResetSession();
        }

        if (next == RoomView.Available)
        {
            panel.SetActive(false);
            return;
        }

        Transform head = playerCamera.transform;
        Vector3 forward = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
        if (forward.sqrMagnitude < 0.0001f)
            forward = Vector3.forward;
        panel.transform.SetPositionAndRotation(head.position + forward * 1.1f,
            Quaternion.LookRotation(forward, Vector3.up));
        message.text = next == RoomView.Unavailable
            ? "Комната не видна.\nПроверьте режим смешанной реальности."
            : "Подключаем режим смешанной реальности…";
        panel.SetActive(true);
    }
}

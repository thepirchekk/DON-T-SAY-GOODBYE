using UnityEngine;
#if UNITY_EDITOR || UNITY_STANDALONE_WIN
using UnityEngine.InputSystem;
#endif

public sealed class TablePlacementController : MonoBehaviour
{
    private const float DefaultTableOffset = 0.55f;
    private const float VerticalSpeed = 0.12f;
    private const float RotationSpeed = 65f;
    private const string SafetyText =
        "Уберите со стола лишние предметы.\nПроверьте, что вся рамка находится\nна поверхности. Не двигайте стол во время игры.";

    [SerializeField] private RoomPlacementService placement;
    [SerializeField] private SessionController session;
    [SerializeField] private ContactInput contact;
    [SerializeField] private OVRCameraRig rig;
    [SerializeField] private Camera playerCamera;
    [SerializeField] private LineRenderer rayView;
    [SerializeField] private TextMesh instructions;
#if UNITY_EDITOR || UNITY_STANDALONE_WIN
    [SerializeField] private BoxCollider editorTable;
#endif

    private float planeHeight;
    private bool hasInitialHeight;
    private string feedback;
    private OVRInput.Controller activeController = OVRInput.Controller.RTouch;
    private int placementStartFrame;
    private bool horizontalHeld;
    private bool waitForPinchRelease = true;

    private void OnEnable()
    {
        session.OnPhaseChanged += OnPhaseChanged;
        placement.PlacementNoticeChanged += UpdateInstructions;
    }

    private void OnDisable()
    {
        session.OnPhaseChanged -= OnPhaseChanged;
        placement.PlacementNoticeChanged -= UpdateInstructions;
    }

    private void OnPhaseChanged(GameState phase)
    {
        if (phase == GameState.Placement)
        {
            placementStartFrame = Time.frameCount;
            waitForPinchRelease = true;
            hasInitialHeight = false;
            horizontalHeld = false;
            feedback = null;
        }
        else
            rayView.enabled = false;

        instructions.gameObject.SetActive(phase == GameState.Placement || session.IsStoryPhase);
    }

#if UNITY_EDITOR || UNITY_STANDALONE_WIN
    private void Awake()
    {
        rig.enabled = false;
        if (editorTable != null)
        {
            playerCamera.transform.SetPositionAndRotation(new Vector3(0, 0.20f, -0.45f),
                Quaternion.Euler(19, 0, 0));
        }
    }
#endif

    private void Start()
    {
        Transform head = playerCamera.transform;
        Vector3 forward = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
        instructions.transform.SetPositionAndRotation(
            head.position + forward * 1.15f + Vector3.up * 0.12f,
            Quaternion.LookRotation(forward, Vector3.up));
        UpdateInstructions();
    }

    private void Update()
    {
        if (session.State is not (GameState.Placement or GameState.Introduction or GameState.Investigation or GameState.Finale) ||
            session.IsPaused || (session.State == GameState.Placement &&
                (!session.CanPlace || placementStartFrame == Time.frameCount)))
        {
            rayView.enabled = false;
            return;
        }

        if (!ReadInput(out Ray ray, out Vector2 adjust, out bool select,
                out bool confirm, out bool reset))
        {
            rayView.enabled = false;
            return;
        }

        EnsureInitialHeight();

        if (reset)
        {
            if (session.State == GameState.Placement)
                placement.UseManualPlacement();
            else
                placement.BeginManualPlacement();
            hasInitialHeight = false;
            feedback = null;
            UpdateInstructions();
            return;
        }

        rayView.enabled = session.State == GameState.Placement && !placement.IsConfirmed;
        if (session.State != GameState.Placement || placement.IsConfirmed)
            return;

        if (placement.IsAutoPreview)
        {
            planeHeight = placement.PreviewPose.position.y;
            if (!horizontalHeld && Mathf.Abs(adjust.x) > 0.5f)
                placement.FlipAutomaticFacing();
        }
        else
        {
            AdjustManual(adjust.y * VerticalSpeed * Time.unscaledDeltaTime, adjust.x * RotationSpeed * Time.unscaledDeltaTime);
        }
        horizontalHeld = Mathf.Abs(adjust.x) > 0.5f;

        bool pointsAtPlane = ManualSessionPlacement.TryPointOnPlane(ray, planeHeight, out Vector3 end);
        rayView.SetPosition(0, ray.origin);
        rayView.SetPosition(1, pointsAtPlane ? end : ray.GetPoint(2f));

        if (select && !PointsAtControl(ray))
        {
            feedback = placement.SelectSurface(ray, planeHeight, playerCamera.transform.position)
                ? null : "Направьте луч вниз на поверхность стола.";
        }
        else if (confirm)
        {
            Confirm();
        }

        UpdateInstructions();
    }

    public void UseManualPlacement()
    {
        placement.UseManualPlacement();
        hasInitialHeight = false;
        feedback = null;
        UpdateInstructions();
    }

    public void AdjustFromPanel(float height, float yaw)
    {
        EnsureInitialHeight();
        if (placement.IsAutoPreview)
        {
            if (yaw != 0)
                placement.FlipAutomaticFacing();
        }
        else
        {
            AdjustManual(height, yaw);
        }
        UpdateInstructions();
    }

    public void Confirm()
    {
        if (!session.CanPlace)
            return;

        if (!placement.HasSurface)
            feedback = "Сначала укажите поверхность лучом.";
        else if (!placement.ConfirmPlacement(MeasureAvailableArea()))
            feedback = "Рамка не помещается. Выберите другой участок стола.";
        UpdateInstructions();
    }

    private void EnsureInitialHeight()
    {
        if (hasInitialHeight)
            return;

        planeHeight = playerCamera.transform.position.y - DefaultTableOffset;
#if UNITY_EDITOR || UNITY_STANDALONE_WIN
        if (editorTable != null)
            planeHeight = editorTable.bounds.max.y;
#endif
        hasInitialHeight = true;
    }

    private void AdjustManual(float height, float yaw)
    {
        if (height == 0f && yaw == 0f)
            return;

        planeHeight += height;
        placement.AdjustPreview(height, yaw);
    }

    private static bool PointsAtControl(Ray ray) =>
        Physics.Raycast(ray, out RaycastHit hit, 4f) && hit.collider.GetComponentInParent<ChoiceCard>() != null;

    private Vector2 MeasureAvailableArea()
    {
#if UNITY_EDITOR || UNITY_STANDALONE_WIN
        if (editorTable != null && placement.HasSurface)
        {
            Pose pose = placement.PreviewPose;
            Vector2 halfSize = ManualSessionPlacement.RequiredArea * 0.5f;
            Bounds bounds = editorTable.bounds;
            for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
            {
                Vector3 corner = pose.position + pose.rotation * new Vector3(x * halfSize.x, 0, z * halfSize.y);
                if (corner.x < bounds.min.x || corner.x > bounds.max.x ||
                    corner.z < bounds.min.z || corner.z > bounds.max.z)
                    return Vector2.zero;
            }

            return new Vector2(bounds.size.x, bounds.size.z);
        }
#endif
        // Confirm is the player's check that the full frame fits on the physical table.
        return ManualSessionPlacement.RequiredArea;
    }

    private bool ReadInput(out Ray ray, out Vector2 adjust, out bool select, out bool confirm, out bool reset)
    {
#if UNITY_EDITOR || UNITY_STANDALONE_WIN
        if (editorTable != null)
        {
            Keyboard keys = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (keys != null && mouse != null)
            {
                Transform cameraTransform = playerCamera.transform;
                if (mouse.rightButton.isPressed)
                {
                    Vector2 movement = mouse.delta.ReadValue() * 0.14f;
                    Vector3 angles = cameraTransform.eulerAngles;
                    float pitch = Mathf.Clamp(Mathf.DeltaAngle(0, angles.x) - movement.y, -70, 70);
                    cameraTransform.rotation = Quaternion.Euler(pitch, angles.y + movement.x, 0);
                }

                var motion = new Vector3(KeyAxis(keys.aKey.isPressed, keys.dKey.isPressed), 0,
                    KeyAxis(keys.sKey.isPressed, keys.wKey.isPressed));
                cameraTransform.position += Quaternion.Euler(0, cameraTransform.eulerAngles.y, 0) *
                    Vector3.ClampMagnitude(motion, 1) * (0.7f * Time.unscaledDeltaTime);
                ray = playerCamera.ScreenPointToRay(mouse.position.ReadValue());
                adjust = new Vector2(KeyAxis(keys.leftArrowKey.isPressed, keys.rightArrowKey.isPressed),
                    KeyAxis(keys.downArrowKey.isPressed, keys.upArrowKey.isPressed));
                select = mouse.leftButton.wasPressedThisFrame && !mouse.rightButton.isPressed;
                confirm = keys.enterKey.wasPressedThisFrame;
                reset = keys.rKey.wasPressedThisFrame;
                return true;
            }
        }
#endif
        if (session.State == GameState.Placement && contact.UsesHands)
        {
            adjust = Vector2.zero;
            confirm = reset = false;
            bool valid = contact.TryGetPlacementPointer(out ray, out bool held);
            select = valid && held && !waitForPinchRelease;
            waitForPinchRelease = !valid || held;
            return valid;
        }

        waitForPinchRelease = true;
        const OVRInput.Controller left = OVRInput.Controller.LTouch;
        const OVRInput.Controller right = OVRInput.Controller.RTouch;
        bool leftTracked = IsTracked(left);
        bool rightTracked = IsTracked(right);
        if (leftTracked && (!rightTracked || OVRInput.GetActiveController() == left))
            activeController = left;
        else if (rightTracked && (!leftTracked || OVRInput.GetActiveController() == right))
            activeController = right;

        Transform anchor = activeController == left ? rig.leftControllerAnchor : rig.rightControllerAnchor;
        ray = new Ray(anchor.position, anchor.forward);
        adjust = OVRInput.Get(OVRInput.Axis2D.PrimaryThumbstick, activeController);
        if (adjust.sqrMagnitude < 0.12f)
            adjust = Vector2.zero;
        select = OVRInput.GetDown(OVRInput.Button.PrimaryIndexTrigger, activeController);
        confirm = OVRInput.GetDown(OVRInput.Button.One, activeController);
        reset = OVRInput.GetDown(OVRInput.Button.Two, activeController);
        return activeController == left ? leftTracked : rightTracked;
    }

    private static bool IsTracked(OVRInput.Controller controller) =>
        OVRInput.GetControllerPositionTracked(controller) && OVRInput.GetControllerOrientationTracked(controller);

#if UNITY_EDITOR || UNITY_STANDALONE_WIN
    private static float KeyAxis(bool negative, bool positive) =>
        (positive ? 1f : 0f) - (negative ? 1f : 0f);
#endif

    private void UpdateInstructions()
    {
        bool desktop = false;
#if UNITY_EDITOR || UNITY_STANDALONE_WIN
        desktop = editorTable != null;
#endif
        string controls = desktop
            ? "ЛКМ — поверхность · Стрелки — высота и поворот\nEnter — рамка помещается · R — разместить заново"
            : contact.UsesHands
                ? "Pinch — выбрать поверхность лучом.\nВысота, поворот и подтверждение — на карточках."
                : "Trigger — поверхность · Стик — высота и поворот\nA/X — рамка помещается · B/Y — ручное размещение";
        string restart = desktop ? "R" : "B/Y";
        string message = placement.IsConfirmed
            ? $"Доска размещена.\n{restart} — разместить заново."
            : placement.IsAutoPreview
                ? $"Найден подходящий стол. Проверьте передний край.\n{SafetyText}\n\n{controls}\n{feedback}"
                : $"{SafetyText}\n\n{controls}\n{feedback}";
        if (!string.IsNullOrEmpty(placement.PlacementNotice))
            message += "\n" + placement.PlacementNotice;
        if (instructions.text != message)
            instructions.text = message;
    }
}

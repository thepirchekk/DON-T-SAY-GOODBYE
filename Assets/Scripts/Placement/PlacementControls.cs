using UnityEngine;

public sealed class PlacementControls : MonoBehaviour
{
    [SerializeField] private SessionController session;
    [SerializeField] private TablePlacementController placement;
    [SerializeField] private Camera playerCamera;
    [SerializeField] private GameObject panel;

    private void OnEnable() => session.OnPhaseChanged += OnPhaseChanged;
    private void OnDisable() => session.OnPhaseChanged -= OnPhaseChanged;

    public void Submit(int command)
    {
        if (session.State != GameState.Placement || session.IsPaused)
            return;

        switch (command)
        {
            case -7: placement.AdjustFromPanel(0.02f, 0); break;
            case -8: placement.AdjustFromPanel(-0.02f, 0); break;
            case -9: placement.AdjustFromPanel(0, -5); break;
            case -10: placement.AdjustFromPanel(0, 5); break;
            case -11: placement.Confirm(); break;
            case -12: placement.UseManualPlacement(); break;
        }
    }

    private void OnPhaseChanged(GameState phase)
    {
        bool visible = phase == GameState.Placement && !Application.isEditor;
        if (visible)
        {
            Transform head = playerCamera.transform;
            Vector3 forward = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < 0.001f)
                forward = Vector3.forward;
            Vector3 left = Vector3.Cross(forward, Vector3.up);
            panel.transform.SetPositionAndRotation(head.position + forward * 1.12f + left * 0.38f - Vector3.up * 0.18f,
                Quaternion.LookRotation(forward, Vector3.up));
        }
        panel.SetActive(visible);
    }
}

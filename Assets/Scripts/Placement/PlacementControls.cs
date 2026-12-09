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
        if (!session.CanPlace)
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
        bool visible = phase == GameState.Placement && Application.platform == RuntimePlatform.Android;
        if (visible)
            TableText.PositionPanel(panel.transform, playerCamera.transform, 1.18f, -0.085f);
        panel.SetActive(visible);
    }
}

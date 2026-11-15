using UnityEngine;

public sealed class ControllerContactSensor : MonoBehaviour
{
    [SerializeField] private Transform boardRoot;
    [SerializeField] private Transform contactMark;
    [SerializeField] private OVRCameraRig rig;

    public static readonly Vector2 ContactSize = new(0.12f, 0.14f);
    public const float MinimumHeight = 0.05f;
    public const float MaximumHeight = 0.15f;

    public bool HasContact()
    {
        return InContact(OVRInput.Controller.LTouch, rig.leftControllerAnchor) ||
            InContact(OVRInput.Controller.RTouch, rig.rightControllerAnchor);
    }

    public bool InZone(Vector3 worldPosition)
    {
        Vector3 point = boardRoot.InverseTransformPoint(worldPosition);
        Vector3 mark = boardRoot.InverseTransformPoint(contactMark.position);
        return Mathf.Abs(point.x - mark.x) <= ContactSize.x * 0.5f &&
            Mathf.Abs(point.z - mark.z) <= ContactSize.y * 0.5f &&
            point.y >= MinimumHeight && point.y <= MaximumHeight;
    }

    private bool InContact(OVRInput.Controller controller, Transform anchor) =>
        OVRInput.GetControllerPositionTracked(controller) &&
        OVRInput.Get(OVRInput.Button.PrimaryHandTrigger, controller) &&
        InZone(anchor.position);
}

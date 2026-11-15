using UnityEngine;

public sealed class ControllerContactSensor : MonoBehaviour
{
    [SerializeField] private Transform boardRoot;
    [SerializeField] private Transform contactMark;
    [SerializeField] private OVRCameraRig rig;

    public static readonly Vector2 ContactSize = new(0.12f, 0.14f);

    public bool HasContact(ContactConfig config)
    {
        return InContact(OVRInput.Controller.LTouch, rig.leftControllerAnchor, config) ||
            InContact(OVRInput.Controller.RTouch, rig.rightControllerAnchor, config);
    }

    public bool InZone(Vector3 worldPosition, ContactConfig config)
    {
        Vector3 point = boardRoot.InverseTransformPoint(worldPosition);
        Vector3 mark = boardRoot.InverseTransformPoint(contactMark.position);
        return Mathf.Abs(point.x - mark.x) <= config.zoneSize.x * 0.5f &&
            Mathf.Abs(point.z - mark.z) <= config.zoneSize.y * 0.5f &&
            point.y >= config.minControllerHeight && point.y <= config.maxControllerHeight;
    }

    private bool InContact(OVRInput.Controller controller, Transform anchor, ContactConfig config) =>
        OVRInput.GetControllerPositionTracked(controller) &&
        OVRInput.Get(OVRInput.Button.PrimaryHandTrigger, controller) &&
        InZone(anchor.position, config);
}

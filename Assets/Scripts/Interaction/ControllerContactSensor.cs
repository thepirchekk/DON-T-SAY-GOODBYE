using UnityEngine;

public sealed class ControllerContactSensor : MonoBehaviour
{
    private const float GripPress = 0.35f;
    private const float GripRelease = 0.22f;

    [SerializeField] private Transform boardRoot;
    [SerializeField] private Transform contactMark;
    [SerializeField] private OVRCameraRig rig;

    public static readonly Vector2 ContactSize = new(0.12f, 0.14f);

    public static bool GripsReleased =>
        ReadGrip(OVRInput.Controller.LTouch) < GripRelease &&
        ReadGrip(OVRInput.Controller.RTouch) < GripRelease;

    public bool Sample(ContactConfig config, bool leftHanded, ref OVRInput.Controller owner,
        out bool insideEntry, out bool insideExit)
    {
        const OVRInput.Controller left = OVRInput.Controller.LTouch;
        const OVRInput.Controller right = OVRInput.Controller.RTouch;
        if (owner == OVRInput.Controller.None)
        {
            bool leftReady = InContact(left, rig.leftControllerAnchor, config);
            bool rightReady = InContact(right, rig.rightControllerAnchor, config);
            owner = leftReady && (!rightReady || leftHanded) ? left : rightReady ? right : OVRInput.Controller.None;
        }

        bool valid = owner != OVRInput.Controller.None && OVRInput.GetControllerPositionTracked(owner);
        var anchor = owner == left ? rig.leftControllerAnchor : rig.rightControllerAnchor;
        bool held = valid && ReadGrip(owner) >= GripRelease;
        insideEntry = held && InZone(anchor.position, config);
        insideExit = held && InZone(anchor.position, config, config.exitMargin);
        return valid;
    }

    public bool InZone(Vector3 worldPosition, ContactConfig config, float margin = 0f)
    {
        Vector3 offset = boardRoot.InverseTransformVector(worldPosition - contactMark.position);
        return Mathf.Abs(offset.x) <= config.zoneSize.x * 0.5f + margin &&
            Mathf.Abs(offset.z) <= config.zoneSize.y * 0.5f + margin &&
            offset.y >= config.minControllerHeight - margin && offset.y <= config.maxControllerHeight + margin;
    }

    private bool InContact(OVRInput.Controller controller, Transform anchor, ContactConfig config) =>
        OVRInput.GetControllerPositionTracked(controller) && ReadGrip(controller) >= GripPress &&
        InZone(anchor.position, config);

    private static float ReadGrip(OVRInput.Controller controller) =>
        OVRInput.Get(OVRInput.Axis1D.PrimaryHandTrigger, controller);
}

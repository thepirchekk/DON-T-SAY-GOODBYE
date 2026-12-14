using Oculus.Interaction.Input;
using UnityEngine;

public sealed class PalmContactSensor : MonoBehaviour
{
    [SerializeField] private Hand hand;
    [SerializeField] private Transform boardRoot;
    [SerializeField] private Transform contactMark;

    public bool HasTrackedPose => hand.IsTrackedDataValid;
    public bool IsTracked => HasTrackedPose && hand.IsHighConfidence;
    public bool PinchHeld => hand.GetIndexFingerIsPinching();

    public bool TryGetPointer(out Ray ray)
    {
        if (IsTracked && hand.GetPointerPose(out Pose pose))
        {
            ray = new Ray(pose.position, pose.rotation * Vector3.forward);
            return true;
        }

        ray = default;
        return false;
    }

    public bool TrySample(ContactConfig config, out bool insideEntry, out bool insideExit)
    {
        insideEntry = insideExit = false;
        if (!IsTracked ||
            !hand.GetJointPose(HandJointId.HandWristRoot, out Pose wrist) ||
            !hand.GetJointPose(HandJointId.HandIndex1, out Pose index) ||
            !hand.GetJointPose(HandJointId.HandPinky1, out Pose pinky))
            return false;

        Vector3 knuckles = (index.position + pinky.position) * 0.5f;
        Vector3 palm = (wrist.position + knuckles) * 0.5f;
        Vector3 palmNormal = Vector3.Cross(pinky.position - index.position, knuckles - wrist.position);
        if (palmNormal.sqrMagnitude < 0.00000001f)
            return false;

        if (hand.Handedness == Handedness.Left)
            palmNormal = -palmNormal;

        Vector3 local = boardRoot.InverseTransformPoint(palm);
        Vector3 mark = boardRoot.InverseTransformPoint(contactMark.position);
        bool alignment = Vector3.Angle(palmNormal, -boardRoot.up) <= config.maxPalmAngle &&
            local.y >= config.minPalmHeight && local.y <= config.maxPalmHeight;
        if (!alignment)
            return true;

        float x = Mathf.Abs(local.x - mark.x);
        float z = Mathf.Abs(local.z - mark.z);
        insideEntry = x <= config.zoneSize.x * 0.5f && z <= config.zoneSize.y * 0.5f;
        insideExit = x <= config.zoneSize.x * 0.5f + config.exitMargin &&
            z <= config.zoneSize.y * 0.5f + config.exitMargin;
        return true;
    }
}

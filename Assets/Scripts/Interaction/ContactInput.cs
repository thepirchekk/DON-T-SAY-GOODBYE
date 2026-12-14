using UnityEngine;

[DefaultExecutionOrder(-50)]
public sealed class ContactInput : MonoBehaviour
{
    private const OVRInput.RawButton IndexTriggers = OVRInput.RawButton.LIndexTrigger | OVRInput.RawButton.RIndexTrigger;
    private enum Source { None, Controllers, Hands }

    [SerializeField] private ContactConfig config = new();
    [SerializeField] private InputRouter router;
    [SerializeField] private SessionController session;
    [SerializeField] private ControllerContactSensor controllerContact;
    [SerializeField] private GameObject controllerInteractors;
    [SerializeField] private GameObject handData;
    [SerializeField] private PalmContactSensor leftPalm;
    [SerializeField] private PalmContactSensor rightPalm;
    [SerializeField] private GameObject leftInteractors;
    [SerializeField] private GameObject rightInteractors;
    [SerializeField] private SettingsStore settings;

    private ContactGate gate;
    private Source source;
    private PalmContactSensor contactHand;
    private OVRInput.Controller contactController;
    private bool controllerReady;
    private bool leftReady;
    private bool rightReady;
    private bool shown;
#if UNITY_EDITOR || UNITY_STANDALONE_WIN
    private bool editorContactArmed;
#endif
    private bool handContactArmed;

    public ContactGate Gate => gate;
    public bool UsesHands => source == Source.Hands;
    public event System.Action InputSourceChanged;
    public event System.Action TrackedContactWithdrawn;

    public bool IsOverContactMark(Vector3 point) =>
        controllerContact.InZone(point + controllerContact.transform.up * 0.1f, config);

    public bool TryGetPlacementPointer(out Ray ray, out bool pinch)
    {
        bool leftValid = leftPalm.TryGetPointer(out Ray leftRay);
        bool rightValid = rightPalm.TryGetPointer(out Ray rightRay);
        bool leftPinch = leftValid && leftPalm.PinchHeld;
        bool rightPinch = rightValid && rightPalm.PinchHeld;
        if (leftValid && (!rightValid || (leftPinch != rightPinch ? leftPinch : settings.LeftHanded)))
        {
            ray = leftRay;
            pinch = leftPinch;
            return true;
        }

        ray = rightRay;
        pinch = rightPinch;
        return rightValid;
    }

    private void Awake() => gate = new ContactGate(config);

    private void OnEnable()
    {
        gate.ContactChanged += RouteContact;
        session.OnSafetyPauseChanged += ResetContactCycle;
        session.OnSessionReset += ResetSessionContact;
    }

    private void OnDisable()
    {
        gate.ContactChanged -= RouteContact;
        session.OnSafetyPauseChanged -= ResetContactCycle;
        session.OnSessionReset -= ResetSessionContact;
        StopInput();
    }

    public void BeginInput()
    {
        shown = true;
        if (Application.platform == RuntimePlatform.Android)
            handData.SetActive(true);
    }

    public void StopInput()
    {
        shown = false;
        if (gate == null)
            return;

        ChangeSource(Source.None);
        handData.SetActive(false);
    }

#if UNITY_EDITOR || UNITY_STANDALONE_WIN
    public void UpdateEditorSample(bool palmMode, bool valid, bool held, bool inZone, bool focused)
    {
        if (!shown)
            return;

        Source mode = palmMode ? Source.Hands : Source.Controllers;
        if (source != mode)
        {
            gate.Reset();
            source = mode;
            editorContactArmed = false;
            InputSourceChanged?.Invoke();
        }

        editorContactArmed |= !held;
        bool contact = editorContactArmed && held && inZone;
        UpdateGate(valid, contact, contact, focused);
        if (UsesHands && gate.PlaybackAllowed)
            router.SetContact(true);
    }
#endif

    private void Update()
    {
        if (Application.platform != RuntimePlatform.Android || !shown)
            return;

        if (!Application.isFocused)
        {
            if (source != Source.None)
                ChangeSource(Source.None);
            return;
        }

        var active = OVRInput.GetActiveController();
        bool controllerAction = (active & OVRInput.Controller.Touch) != 0 &&
            (OVRInput.Get(IndexTriggers) || !ControllerContactSensor.GripsReleased ||
                OVRInput.GetControllerIsInHandState(OVRInput.Hand.HandLeft) == OVRInput.ControllerInHandState.ControllerInHand ||
                OVRInput.GetControllerIsInHandState(OVRInput.Hand.HandRight) == OVRInput.ControllerInHandState.ControllerInHand);
        bool handMode = !controllerAction && (leftPalm.HasTrackedPose || rightPalm.HasTrackedPose ||
            (active & OVRInput.Controller.Hands) != 0);
        Source nextSource = handMode ? Source.Hands : Source.Controllers;
        if (source != nextSource)
        {
            Debug.Log($"Input mode: {nextSource}. Active device: {active}.");
            ChangeSource(nextSource);
        }

        if (source == Source.Hands)
            UpdateHands();
        else
            UpdateControllers();
    }

    private void UpdateControllers()
    {
        if (!controllerReady)
        {
            controllerReady = !OVRInput.Get(IndexTriggers) && ControllerContactSensor.GripsReleased;
            controllerInteractors.SetActive(controllerReady);
        }
        bool insideEntry = false;
        bool insideExit = false;
        bool valid = session.IsStoryPhase && controllerReady &&
            controllerContact.Sample(config, settings.LeftHanded, ref contactController, out insideEntry, out insideExit);
        UpdateGate(valid, insideEntry, insideExit, true);
        if (gate.State is ContactGate.ContactState.NoContact or ContactGate.ContactState.ContactIdle)
            contactController = OVRInput.Controller.None;
    }

    private void UpdateHands()
    {
        bool leftValid = leftPalm.TrySample(config, out bool leftEntry, out bool leftExit);
        bool rightValid = rightPalm.TrySample(config, out bool rightEntry, out bool rightExit);
        if (!session.IsStoryPhase)
            leftEntry = leftExit = rightEntry = rightExit = false;
        handContactArmed |= (leftValid || rightValid) && !leftEntry && !rightEntry;
        if (contactHand == null && handContactArmed)
            contactHand = leftEntry && (!rightEntry || settings.LeftHanded) ? leftPalm : rightEntry ? rightPalm : null;

        bool leftOwns = contactHand == leftPalm;
        bool rightOwns = contactHand == rightPalm;
        UpdateGate(leftOwns ? leftValid : rightOwns && rightValid,
            leftOwns ? leftEntry : rightOwns && rightEntry,
            leftOwns ? leftExit : rightOwns && rightExit,
            true);

        if (gate.State == ContactGate.ContactState.NoContact ||
            gate.State == ContactGate.ContactState.ContactIdle)
            contactHand = null;

        leftReady = UpdateHandInteractor(leftInteractors, leftReady, leftValid, leftPalm.PinchHeld,
            leftEntry || contactHand == leftPalm);
        rightReady = UpdateHandInteractor(rightInteractors, rightReady, rightValid, rightPalm.PinchHeld,
            rightEntry || contactHand == rightPalm);
        if (gate.PlaybackAllowed)
            router.SetContact(true);
    }

    private static bool UpdateHandInteractor(GameObject interactors, bool wasEnabled,
        bool validPose, bool pinchHeld, bool contactHand)
    {
        bool enabled = validPose && !contactHand && (wasEnabled || !pinchHeld);
        interactors.SetActive(enabled);
        return enabled;
    }

    private void ChangeSource(Source next)
    {
        bool changed = source != next;
        controllerInteractors.SetActive(false);
        leftInteractors.SetActive(false);
        rightInteractors.SetActive(false);
        source = next;
        controllerReady = leftReady = rightReady = false;
        handContactArmed = false;
        contactHand = null;
        contactController = OVRInput.Controller.None;
        gate.Reset();
        router.SetContact(false);
        session.SetContactTrackingInterrupted(false);
        if (changed)
            InputSourceChanged?.Invoke();
    }

    private void ResetContactCycle(bool _) => ChangeSource(Source.None);

    private void ResetSessionContact() => ChangeSource(Source.None);

    private void UpdateGate(bool valid, bool insideEntry, bool insideExit, bool focused)
    {
        bool active = gate.State == ContactGate.ContactState.Active;
        bool allowed = focused && !router.IsPaused;
        session.SetContactTrackingInterrupted(allowed && active && !valid);
        gate.Update(valid, insideEntry, insideExit, allowed, Time.unscaledDeltaTime);
        if (allowed && active && gate.State == ContactGate.ContactState.ContactIdle)
        {
            if (!valid)
                session.RequireSafetyAcknowledgement(SessionController.SafetyFault.ContactTracking);
            else if (!insideExit)
                TrackedContactWithdrawn?.Invoke();
        }
    }

    private void RouteContact(bool active)
    {
        session.SetContactAvailable(active);
        router.SetContact(active);
    }
}

using System;

public sealed class ContactGate
{
    public enum ContactState { NoContact, Arming, Active, ContactIdle }

    private readonly ContactConfig config;
    private float entryTime;
    private float exitTime;
    private float invalidTime;
    private bool hasConnected;

    public ContactState State { get; private set; }
    public bool PlaybackAllowed { get; private set; }
    public event Action<bool> ContactChanged;

    public ContactGate(ContactConfig config) => this.config = config;

    public void Update(bool validPose, bool insideEntry, bool insideExit, bool canPlay, float deltaTime)
    {
        if (State == ContactState.Active)
        {
            invalidTime = validPose ? 0 : invalidTime + deltaTime;
            exitTime = validPose && !insideExit ? exitTime + deltaTime : 0;
            if (invalidTime >= config.invalidPoseDelay || exitTime >= config.exitDelay)
                BecomeIdle();
        }
        else if (validPose && insideEntry)
        {
            State = ContactState.Arming;
            entryTime += deltaTime;
            if (entryTime >= config.enterDelay)
            {
                hasConnected = true;
                State = ContactState.Active;
                entryTime = 0;
            }
        }
        else
        {
            BecomeIdle();
        }

        Publish(State == ContactState.Active && validPose && canPlay);
    }

    public void Reset()
    {
        hasConnected = false;
        BecomeIdle();
        Publish(false);
    }

    private void BecomeIdle()
    {
        State = hasConnected ? ContactState.ContactIdle : ContactState.NoContact;
        entryTime = exitTime = invalidTime = 0;
    }

    private void Publish(bool allowed)
    {
        if (PlaybackAllowed == allowed)
            return;

        PlaybackAllowed = allowed;
        ContactChanged?.Invoke(allowed);
    }
}

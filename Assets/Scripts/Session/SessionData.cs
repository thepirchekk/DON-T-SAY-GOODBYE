using System;
using System.Collections.Generic;

[Serializable]
public sealed class SessionData
{
    public int schemaVersion = 2;
    public GameState phase = GameState.Boot;
    public bool dateExposed;
    public bool nicknameExposed;
    public bool ruleExposed;
    public List<string> readNoteIds = new();
    public FinalChoice finalChoice;
    public RitualStep ritualStep;
    public string endingId;
    public List<string> dangerAskedIds = new();
    public List<JournalClaim> disputedClaims = new();
    public bool invitationHeard;
    public bool withdrewOnce;
}

using System;

[Serializable]
public sealed class JournalClaim
{
    public string evidenceId;
    public string speaker;
    public string text;

    public JournalClaim(string evidenceId, string speaker, string text)
    {
        this.evidenceId = evidenceId;
        this.speaker = speaker;
        this.text = text;
    }
}

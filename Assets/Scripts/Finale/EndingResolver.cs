public static class EndingResolver
{
    public static string Resolve(SessionData data, RitualConfirmation action, bool noteInCircle, bool emptyCircle)
    {
        if (data == null || data.phase != GameState.Finale || data.ritualStep != RitualStep.AwaitingEpilogue ||
            !data.dateExposed || !data.nicknameExposed || !data.ruleExposed)
            return null;

        return data.finalChoice switch
        {
            FinalChoice.NameAnna when noteInCircle && !emptyCircle && action == RitualConfirmation.Goodbye => "E_RELEASE",
            FinalChoice.SealWithoutName when emptyCircle && !noteInCircle && action == RitualConfirmation.Goodbye => "E_SEAL",
            FinalChoice.LeaveOpen when action == RitualConfirmation.Yes => "E_INVITE",
            _ => null
        };
    }
}

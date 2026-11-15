#if UNITY_EDITOR
using UnityEngine;

public sealed class SessionDebugView : MonoBehaviour
{
    [SerializeField] private SessionController session;
    [SerializeField] private PlanchetteAnimator planchette;
    private bool journal;

    private void OnGUI()
    {
        GUILayout.BeginArea(new Rect(12, 12, 295, 248), GUI.skin.box);
        string phase = session.State switch
        {
            GameState.Introduction => "Знакомство",
            GameState.Investigation => "Записки",
            GameState.Finale => "Финал",
            GameState.Ending => "Эпилог",
            GameState.Results => "Результаты",
            _ => "Размещение"
        };
        GUILayout.Label(phase);
        GUILayout.Label(session.IsSafetyPaused ? "Пауза безопасности" :
            session.IsPaused ? "Пауза" : session.ContactIdle ? "Связь прервана" : "");
        GUI.enabled = session.IsStoryPhase && !session.IsPaused;
        if (GUILayout.Button("Следующая фаза (отладка)"))
            session.AdvanceDebugPhase();
        if (planchette != null)
        {
            GUI.enabled = session.CanSelectChoice && !planchette.IsPlaying;
            if (GUILayout.Button("АННА (проверка планшетки)"))
                planchette.Play("АННА");
            GUI.enabled = session.CanSelectChoice && planchette.IsPlaying;
            if (GUILayout.Button("Далее"))
                planchette.Finish();
        }
        GUI.enabled = session.CanUseJournal;
        if (GUILayout.Button(journal ? "Закрыть журнал" : "Открыть журнал"))
            journal = !journal;
        GUI.enabled = true;
        if (journal && session.CanUseJournal)
        {
            if (session.Data.disputedClaims.Count == 0)
                GUILayout.Label("Журнал пока пуст.");
            foreach (var claim in session.Data.disputedClaims)
                GUILayout.Label($"{claim.speaker}: {claim.text}");
        }
        if (GUILayout.Button("Новый сеанс"))
        {
            journal = false;
            session.BeginNewSession();
        }
        GUILayout.EndArea();
    }
}
#endif

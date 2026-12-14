using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class JournalPanel : MonoBehaviour
{
    [SerializeField] private SessionController session;
    [SerializeField] private EvidenceController evidence;
    [SerializeField] private InvestigationFlow investigation;
    [SerializeField] private GameObject[] cards;
    [SerializeField] private TextMesh[] labels;
    [SerializeField] private TextMesh readingText;
    [SerializeField] private TextMesh noteReadingText;
    [SerializeField] private HintController hints;
    [SerializeField] private SettingsStore settings;

    private bool journalOpen;
    private int page;
    private static readonly string[] NoteIds = { "N1", "N2", "N3" };

    public bool IsShowing => journalOpen || evidence.OpenNote != null;
    public bool IsJournalOpen => journalOpen;
    public event Action Changed;

    private void OnEnable()
    {
        evidence.Changed += OnEvidenceChanged;
        session.OnSessionReset += ResetView;
        session.OnPhaseChanged += OnPhaseChanged;
    }

    private void OnDisable()
    {
        evidence.Changed -= OnEvidenceChanged;
        session.OnSessionReset -= ResetView;
        session.OnPhaseChanged -= OnPhaseChanged;
    }

    public void ToggleJournal()
    {
        if (!session.CanUseJournal || !session.CanSelectChoice)
            return;

        journalOpen = !journalOpen;
        if (journalOpen && evidence.OpenNote != null)
            evidence.Close();
        page = 0;
        Changed?.Invoke();
    }

    public void Submit(int index)
    {
        if (journalOpen)
        {
            if (index == 2)
                ToggleJournal();
            else
            {
                page += index == 0 ? -1 : 1;
                Changed?.Invoke();
            }
            return;
        }

        if (index == 0)
        {
            if (investigation != null && investigation.CanPresent && !evidence.ShowsBack)
                investigation.Present();
            else
                evidence.MarkRead();
        }
        else if (index == 1)
            evidence.ToggleSide();
        else if (index == 2)
            evidence.Close();
    }

    public void Refresh()
    {
        if (session.IsPaused || session.ContactTrackingInterrupted)
        {
            HideReading();
            return;
        }

        if (journalOpen)
        {
            var pages = BuildPages();
            page = Mathf.Clamp(page, 0, Mathf.Max(0, pages.Count - 1));
            string content = pages.Count == 0 ? "Журнал пока пуст." : pages[page];
            ShowText("Журнал\n" + content);
            SetCard(0, page > 0 ? "Предыдущая" : null);
            SetCard(1, page + 1 < pages.Count ? "Следующая" : null);
            SetCard(2, "Закрыть");
        }
        else if (evidence.OpenNote is EvidenceDefinition note)
        {
            ShowText(evidence.ShowsBack ? note.title : note.title + "\n\n" + note.text);
            string action = evidence.Status(note.id) == EvidenceController.EvidenceState.Available
                ? "Я прочитал"
                : investigation != null && investigation.CanPresent ? "Предъявить" : null;
            SetCard(0, evidence.ShowsBack ? null : action);
            SetCard(1, "Перевернуть");
            SetCard(2, "Закрыть");
        }
    }

    public bool OpenSlot(int index)
    {
        return index >= 0 && index < NoteIds.Length && evidence.Open(NoteIds[index]);
    }

    public void ShowAvailableNotes()
    {
        HideReading();
        TableText.SetStatus(readingText, "Выберите записку.", settings.TextMultiplier);
        for (int i = 0; i < NoteIds.Length; i++)
        {
            string id = NoteIds[i];
            string marker = hints.HighlightedNote == id ? "→ " : "";
            SetCard(i, evidence.Status(id) == EvidenceController.EvidenceState.Hidden ? null : marker + EvidenceController.SelectionLabel(i));
        }
    }

    private List<string> BuildPages()
    {
        var result = new List<string>();
        var written = new HashSet<string>(StringComparer.Ordinal);
        foreach (var claim in session.Data.disputedClaims)
        {
            EvidenceDefinition note = evidence.Find(claim.evidenceId);
            bool read = session.Data.readNoteIds.Contains(claim.evidenceId);
            result.Add(read && note != null
                ? $"{note.title}\n{note.text}\n\n{claim.speaker}: {claim.text}"
                : $"{claim.speaker}: {claim.text}");
            written.Add(claim.evidenceId);
        }

        foreach (string id in session.Data.readNoteIds)
        {
            EvidenceDefinition note = evidence.Find(id);
            if (note != null && !written.Contains(id))
                result.Add($"{note.title}\n{note.text}\n\nСпорная реплика\n{note.disputedQuote}");
        }
        return result;
    }

    private void ShowText(string text)
    {
        readingText.text = "";
        noteReadingText.gameObject.SetActive(true);
        TableText.SetReading(noteReadingText, text, settings.TextMultiplier);
    }

    public void HideReading() => noteReadingText.gameObject.SetActive(false);

    private void SetCard(int index, string text)
    {
        cards[index].SetActive(text != null);
        if (text == null)
            return;
        TableText.SetCardLabel(labels[index], text);
    }

    private void OnEvidenceChanged() => Changed?.Invoke();

    private void OnPhaseChanged(GameState state)
    {
        if (state is GameState.Placement or GameState.Menu)
            ResetView();
    }

    private void ResetView()
    {
        journalOpen = false;
        page = 0;
        HideReading();
        Changed?.Invoke();
    }
}

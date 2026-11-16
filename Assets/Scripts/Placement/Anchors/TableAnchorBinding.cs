using System;
using System.Threading.Tasks;
using UnityEngine;

public sealed class TableAnchorBinding : MonoBehaviour
{
    [SerializeField] private SessionController session;
    [SerializeField] private RoomPlacementService placement;
    [SerializeField] private Transform boardRoot;
    [SerializeField] private MonoBehaviour provider;
    [SerializeField] private string preferenceKey = "DontSayGoodbye.TableAnchorId";

    private IAnchorService Service => (IAnchorService)provider;
    private Transform originalParent;
    private TableAnchor proposed;
    private TableAnchor bound;
    private int revision;
    private bool restorationRequested;
    private bool quitting;

    public bool HasSavedAnchor => Service.Available && ReadId(out _);
    public bool HasLostCurrentAnchor => bound != null && !Service.IsTracked(bound);

    private void Awake() => originalParent = boardRoot.parent;

    private void OnEnable()
    {
        session.OnPhaseChanged += OnPhaseChanged;
        placement.PlacementConfirmed += OnConfirmed;
        placement.PlacementCleared += Clear;
    }

    private void OnDisable()
    {
        session.OnPhaseChanged -= OnPhaseChanged;
        placement.PlacementConfirmed -= OnConfirmed;
        placement.PlacementCleared -= Clear;
        if (!quitting && gameObject.scene.isLoaded)
            Clear();
        else
            revision++;
    }

    private void OnApplicationQuit() => quitting = true;

    private void OnPhaseChanged(GameState state)
    {
        restorationRequested = state == GameState.Placement && HasSavedAnchor;
    }

    private void Update()
    {
        if (!restorationRequested)
            return;

        restorationRequested = false;
        if (placement.AcceptsAutomatic && ReadId(out Guid id))
            OfferStored(id, revision);
    }

    private async void OfferStored(Guid id, int generation)
    {
        TableAnchor restored = await TryGet(Service.Load, id, "LoadFailed");
        if (!IsCurrent(generation) || session.State != GameState.Placement || !placement.AcceptsAutomatic)
        {
            restored?.Release();
            return;
        }

        if (restored == null)
        {
            placement.ReportPlacementNotice("Не удалось восстановить привязку. Разместите доску вручную.");
            return;
        }

        Transform target = restored.Transform;
        proposed = restored;
        if (!placement.OfferAutomaticPlacement(new TablePlacement(new Pose(target.position, target.rotation),
            ManualSessionPlacement.RequiredArea, TablePlacement.Source.Auto)))
        {
            proposed = null;
            restored.Release();
        }
        else
        {
            placement.ReportPlacementNotice("Предыдущее положение найдено. Проверьте стол и подтвердите рамку.");
        }
    }

    private async void OnConfirmed(TablePlacement selection)
    {
        if (!Service.Available)
            return;

        int generation = ++revision;
        var stored = proposed;
        proposed = null;
        if (stored != null)
        {
            Transform target = stored.Transform;
            if (selection.PlacementSource == TablePlacement.Source.Auto &&
                Vector3.Distance(target.position, selection.Pose.position) < 0.04f &&
                Quaternion.Angle(target.rotation, selection.Pose.rotation) < 5)
            {
                Bind(stored);
                return;
            }
            stored.Release();
        }

        PlayerPrefs.DeleteKey(preferenceKey);
        PlayerPrefs.Save();
        var created = await TryGet(Service.Create, selection.Pose, "CreateFailed");
        if (!IsCurrent(generation) || !placement.IsConfirmed)
        {
            created?.Release();
            return;
        }
        if (created == null)
        {
            placement.ReportPlacementNotice("Не удалось привязать доску. Ручное размещение остаётся доступно.");
            return;
        }

        Bind(created);
        bool saved;
        try { saved = await Service.Save(created); }
        catch (Exception) { saved = false; }
        if (!IsCurrent(generation))
            return;

        if (saved)
        {
            PlayerPrefs.SetString(preferenceKey, created.Id.ToString("D"));
            PlayerPrefs.Save();
        }
        else
        {
            Debug.Log("TableAnchor fallback: SaveFailed", this);
            placement.ReportPlacementNotice("При следующем запуске доску нужно будет разместить заново.");
        }
    }

    private async Task<TableAnchor> TryGet<T>(Func<T, Task<TableAnchor>> operation, T input, string reason)
    {
        try
        {
            var result = await operation(input);
            if (result != null)
                return result;
        }
        catch (Exception) { }

        if (this != null)
            Debug.Log($"TableAnchor fallback: {reason}", this);
        return null;
    }

    private void Bind(TableAnchor anchor)
    {
        bound = anchor;
        boardRoot.SetParent(anchor.Transform, false);
        boardRoot.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
    }

    private void Clear()
    {
        revision++;
        if (bound != null && boardRoot != null && boardRoot.parent == bound.Transform)
            boardRoot.SetParent(originalParent, true);
        bound?.Release();
        proposed?.Release();
        proposed = bound = null;
    }

    private bool ReadId(out Guid id) => Guid.TryParse(PlayerPrefs.GetString(preferenceKey, ""), out id);
    private bool IsCurrent(int generation) => this != null && isActiveAndEnabled && generation == revision;
}

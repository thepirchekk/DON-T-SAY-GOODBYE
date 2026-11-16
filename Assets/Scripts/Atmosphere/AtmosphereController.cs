using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class AtmosphereController : MonoBehaviour
{
    [SerializeField] private SessionController session;
    [SerializeField] private EvidenceController evidence;
    [SerializeField] private SessionAudio settings;
    [SerializeField] private Animator tremble;
    [SerializeField] private Renderer calmMark;
    [SerializeField] private Renderer palmShadow;
    [SerializeField] private AudioSource source;
    [SerializeField] private AtmosphereCue[] cues;

    private static readonly int ColorProperty = Shader.PropertyToID("_BaseColor");
    private readonly HashSet<string> started = new(StringComparer.Ordinal);
    private readonly Queue<AtmosphereCue> pending = new();
    private MaterialPropertyBlock properties;
    private AtmosphereCue active;
    private int queuedCaptions;
    private float elapsed;
    private bool playing;

    public string Caption => active != null && session.CanRunAtmosphere ? active.subtitle : "";
    public bool BlocksReply => queuedCaptions > 0 || HasCaption(active);
    public event Action Changed;

    private void Awake() => properties = new MaterialPropertyBlock();

    private void Start()
    {
        tremble.speed = 0;
        Render(0);
    }

    private void OnEnable()
    {
        evidence.ContradictionResolved += Schedule;
        session.OnOverlayChanged += RefreshPlayback;
        session.OnPhaseChanged += OnPhaseChanged;
        session.OnSessionReset += ResetCues;
    }

    private void OnDisable()
    {
        evidence.ContradictionResolved -= Schedule;
        session.OnOverlayChanged -= RefreshPlayback;
        session.OnPhaseChanged -= OnPhaseChanged;
        session.OnSessionReset -= ResetCues;
        pending.Clear();
        queuedCaptions = 0;
        playing = false;
        active = null;
        if (source != null)
            source.Stop();
        if (calmMark != null && palmShadow != null && tremble != null)
            Render(0);
    }

    private void Update()
    {
        if (active == null || !playing)
            return;

        elapsed += Time.unscaledDeltaTime;
        float duration = Duration(active);
        if (elapsed >= duration)
            StopCue();
        else
            Render(elapsed / duration);
    }

    private void Schedule(string id)
    {
        foreach (var cue in cues)
        {
            if (cue.id == id && HasFlag(cue.triggerFlag) && started.Add(cue.id))
            {
                pending.Enqueue(cue);
                if (HasCaption(cue))
                {
                    queuedCaptions++;
                    if (active != null)
                        Changed?.Invoke();
                }
                RefreshPlayback();
                return;
            }
        }
    }

    private bool HasFlag(string flag) => flag switch
    {
        "DateExposed" => session.Data.dateExposed,
        "NicknameExposed" => session.Data.nicknameExposed,
        "RuleExposed" => session.Data.ruleExposed,
        _ => false
    };

    private void RefreshPlayback()
    {
        bool canPlay = session.State == GameState.Investigation && session.CanRunAtmosphere;
        if (active == null)
        {
            if (!canPlay || pending.Count == 0)
                return;

            active = pending.Dequeue();
            if (HasCaption(active))
                queuedCaptions--;
            elapsed = 0;
            playing = true;
            source.outputAudioMixerGroup = active.output;
            source.clip = active.audio;
            if (source.clip != null)
                source.Play();
            Render(0);
            Changed?.Invoke();
        }
        else if (playing != canPlay)
        {
            playing = canPlay;
            if (playing)
                source.UnPause();
            else
                source.Pause();
            Render(elapsed / Duration(active));
            Changed?.Invoke();
        }
    }

    private static float Duration(AtmosphereCue cue) =>
        cue.audio != null ? Mathf.Max(cue.duration, cue.audio.length) : cue.duration;

    private static bool HasCaption(AtmosphereCue cue) => cue != null && !string.IsNullOrEmpty(cue.subtitle);

    private void Render(float progress)
    {
        bool animation = playing && active != null && active.animation != null;
        bool soften = animation && settings.CalmEffects;
        bool showShadow = playing && active != null && active.id == "N2";
        if (tremble.isActiveAndEnabled)
        {
            tremble.Play("Tremble", 0, animation && !soften ? progress : 1f);
            tremble.Update(0);
        }
        ShowFade(calmMark, soften, progress, new Color(0.72f, 0.52f, 0.26f, 0.25f));
        ShowFade(palmShadow, showShadow, progress, new Color(0.12f, 0.07f, 0.06f, 0.34f));
    }

    private void ShowFade(Renderer target, bool visible, float progress, Color color)
    {
        target.enabled = visible;
        if (!visible)
            return;

        color.a *= Mathf.SmoothStep(0, 1, Mathf.Min(progress * 3f, (1f - progress) * 3f));
        properties.SetColor(ColorProperty, color);
        target.SetPropertyBlock(properties);
    }

    private void OnPhaseChanged(GameState phase)
    {
        if (phase is not (GameState.Investigation or GameState.Placement))
            ClearPlayback();
        else
            RefreshPlayback();
    }

    private void ResetCues()
    {
        started.Clear();
        ClearPlayback();
    }

    private void ClearPlayback()
    {
        pending.Clear();
        queuedCaptions = 0;
        StopCue();
    }

    private void StopCue()
    {
        if (active == null)
            return;

        source.Stop();
        active = null;
        playing = false;
        Render(0);
        Changed?.Invoke();
        RefreshPlayback();
    }
}

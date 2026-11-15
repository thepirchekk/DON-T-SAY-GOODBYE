using UnityEngine;

public sealed class PalmShadowCue : MonoBehaviour
{
    [SerializeField] private SessionController session;
    [SerializeField] private Renderer shadow;

    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    private MaterialPropertyBlock properties;
    private float time;
    private bool started;
    private bool playing;

    private void Awake() => properties = new MaterialPropertyBlock();

    private void OnEnable() => session.OnSessionReset += ResetCue;
    private void OnDisable() => session.OnSessionReset -= ResetCue;

    public void PlayOnce()
    {
        if (started)
            return;

        started = playing = true;
        time = 0;
    }

    private void Update()
    {
        if (session.State != GameState.Investigation && session.State != GameState.Placement)
            playing = false;

        bool visible = playing && session.CanRunAtmosphere;
        shadow.enabled = visible;
        if (!visible)
            return;

        time += Time.unscaledDeltaTime;
        if (time >= 1.05f)
        {
            playing = false;
            shadow.enabled = false;
            return;
        }

        float alpha = 0.34f * Mathf.Min(Mathf.Clamp01(time / 0.2f), Mathf.Clamp01((1.05f - time) / 0.40f));
        properties.SetColor(BaseColor, new Color(0.12f, 0.07f, 0.06f, alpha));
        shadow.SetPropertyBlock(properties);
    }

    private void ResetCue()
    {
        started = playing = false;
        time = 0;
        shadow.enabled = false;
    }
}

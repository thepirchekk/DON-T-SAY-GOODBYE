using UnityEngine;
using UnityEngine.Audio;

public sealed class SessionAudio : MonoBehaviour
{
    [SerializeField] private AudioMixer mixer;
    [SerializeField] private InputRouter input;
    [SerializeField] private AudioSource uiSource;
    [SerializeField] private AudioClip selection;
    [SerializeField, Range(0, 1)] private float master = 0.85f;
    [SerializeField, Range(0, 1)] private float voice = 0.9f;
    [SerializeField, Range(0, 1)] private float effects = 0.65f;

    public bool CalmEffects { get; private set; }

    private void Start() => ApplyVolumes(master, voice, effects);

    private void OnEnable()
    {
        input.ChoiceSelected += PlayChoice;
        input.MenuActionAccepted += PlaySelection;
    }

    private void OnDisable()
    {
        input.ChoiceSelected -= PlayChoice;
        input.MenuActionAccepted -= PlaySelection;
    }

    public void SetCalmEffects(bool active) => CalmEffects = active;

    public void ApplyVolumes(float overall, float speech, float soundEffects)
    {
        mixer.SetFloat("MasterVolume", Decibels(overall));
        mixer.SetFloat("VoiceVolume", Decibels(speech));
        mixer.SetFloat("AmbienceVolume", Decibels(soundEffects));
        mixer.SetFloat("UIVolume", Decibels(soundEffects));
    }

    private void PlaySelection() => uiSource.PlayOneShot(selection);

    private void PlayChoice(int _) => PlaySelection();

    private static float Decibels(float level) => 20f * Mathf.Log10(Mathf.Clamp(level, 0.0001f, 1f));
}

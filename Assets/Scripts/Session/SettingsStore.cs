using System;
using UnityEngine;

public sealed class SettingsStore : MonoBehaviour
{
    [SerializeField] private SessionAudio audioProfile;
    [SerializeField] private string preferenceKey = "DontSayGoodbye.Settings.v1";

    [Serializable]
    private sealed class Profile
    {
        public float master = 0.85f;
        public float speech = 0.9f;
        public float effects = 0.65f;
        public bool subtitles = true;
        public int textScale = 1;
        public bool calmEffects;
        public bool leftHanded;
    }

    private Profile current = new();
    public float Master => current.master;
    public float Speech => current.speech;
    public float Effects => current.effects;
    public bool Subtitles => current.subtitles;
    public int TextSize => current.textScale;
    public float TextMultiplier => TextSize == 0 ? 0.85f : TextSize == 2 ? 1.18f : 1f;
    public bool CalmEffects => current.calmEffects;
    public bool LeftHanded => current.leftHanded;
    public event Action Changed;

    private void Awake()
    {
        try
        {
            JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString(preferenceKey, "{}"), current);
        }
        catch (ArgumentException)
        {
            current = new Profile();
        }
        current.master = Mathf.Clamp01(current.master);
        current.speech = Mathf.Clamp01(current.speech);
        current.effects = Mathf.Clamp01(current.effects);
        current.textScale = Mathf.Clamp(current.textScale, 0, 2);
        audioProfile.SetCalmEffects(current.calmEffects);
    }

    private void Start() => ApplyAudio();

    public void NextMaster() { current.master = NextVolume(Master); Save(); }
    public void NextSpeech() { current.speech = NextVolume(Speech); Save(); }
    public void NextEffects() { current.effects = NextVolume(Effects); Save(); }
    public void ToggleSubtitles() { current.subtitles = !Subtitles; Save(); }
    public void NextTextSize() { current.textScale = (TextSize + 1) % 3; Save(); }
    public void ToggleCalm() { current.calmEffects = !CalmEffects; Save(); }
    public void ToggleHand() { current.leftHanded = !LeftHanded; Save(); }

    private void Save()
    {
        ApplyAudio();
        PlayerPrefs.SetString(preferenceKey, JsonUtility.ToJson(current));
        PlayerPrefs.Save();
        Changed?.Invoke();
    }

    private void ApplyAudio()
    {
        audioProfile.SetCalmEffects(current.calmEffects);
        audioProfile.ApplyVolumes(current.master, current.speech, current.effects);
    }

    private static float NextVolume(float value) => value >= 0.99f ? 0f :
        Mathf.Min(1f, (Mathf.Floor(value * 10f + 0.001f) + 1f) / 10f);
}

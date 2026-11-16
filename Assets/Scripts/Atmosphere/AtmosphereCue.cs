using UnityEngine;
using UnityEngine.Audio;

[CreateAssetMenu(menuName = "Don't Say Goodbye/Atmosphere Cue")]
public sealed class AtmosphereCue : ScriptableObject
{
    public string id;
    public string triggerFlag;
    public AnimationClip animation;
    public AudioClip audio;
    public AudioMixerGroup output;
    [TextArea] public string subtitle;
    [Min(0.1f)] public float duration = 1f;
}

using UnityEngine;

namespace Vaelthorn.Game.UI
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class SoundEffectVolume : MonoBehaviour
    {
        AudioSource source;
        float authoredVolume;

        void Awake()
        {
            source = GetComponent<AudioSource>();
            authoredVolume = source.volume;
        }

        void OnEnable()
        {
            GameSettings.Changed += Apply;
            Apply();
        }

        void OnDisable() => GameSettings.Changed -= Apply;

        void Apply() => source.volume = authoredVolume * GameSettings.SoundGain;
    }
}

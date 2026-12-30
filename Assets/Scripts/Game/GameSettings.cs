using System;
using UnityEngine;

namespace Vaelthorn.Game
{
    public static class GameSettings
    {
        const string MasterKey = "settings.masterVolume";
        const string SoundKey = "settings.soundVolume";
        const string EffectsKey = "settings.visualEffects";

        public static event Action Changed;

        public static float MasterVolume { get; private set; } = 1f;

        public static float SoundVolume { get; private set; } = 1f;

        public static bool VisualEffects { get; private set; } = true;

        public static float SoundGain => Gain(SoundVolume);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Load()
        {
            MasterVolume = PlayerPrefs.GetFloat(MasterKey, 1f);
            SoundVolume = PlayerPrefs.GetFloat(SoundKey, 1f);
            VisualEffects = PlayerPrefs.GetInt(EffectsKey, 1) != 0;
            AudioListener.volume = Gain(MasterVolume);
        }

        public static void SetMasterVolume(float value)
        {
            MasterVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(MasterKey, MasterVolume);
            AudioListener.volume = Gain(MasterVolume);
            Changed?.Invoke();
        }

        public static void SetSoundVolume(float value)
        {
            SoundVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(SoundKey, SoundVolume);
            Changed?.Invoke();
        }

        public static void SetVisualEffects(bool shown)
        {
            VisualEffects = shown;
            PlayerPrefs.SetInt(EffectsKey, shown ? 1 : 0);
            Changed?.Invoke();
        }

        public static void Save() => PlayerPrefs.Save();

        static float Gain(float volume) => volume * volume;
    }
}

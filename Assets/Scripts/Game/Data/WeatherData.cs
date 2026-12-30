using UnityEngine;
using Vaelthorn.Rules;

namespace Vaelthorn.Game
{
    [CreateAssetMenu(menuName = "Vaelthorn/Weather")]
    public sealed class WeatherData : ScriptableObject
    {
        [Header("Rule")]
        [SerializeField] Weather weather = Weather.Blizzard;

        [Header("Texts")]
        [SerializeField] string displayName;
        [Tooltip("{0} becomes the number this weather works with, so the text always matches the rules.")]
        [SerializeField, TextArea] string description;

        [Header("Look And Sound")]
        [SerializeField] Sprite art;
        [Tooltip("Colors the frame of the card.")]
        [SerializeField] Color tint = Color.white;
        [SerializeField] AudioClip sound;

        public Weather Weather => weather;
        public string DisplayName => displayName;
        public string Description => string.Format(description, weather.Amount());
        public Sprite Art => art;
        public Color Tint => tint;
        public AudioClip Sound => sound;
    }
}

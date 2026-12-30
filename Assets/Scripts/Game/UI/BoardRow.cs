using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Vaelthorn.Game.UI
{
    [RequireComponent(typeof(UiMotion))]
    public sealed class BoardRow : MonoBehaviour, IPointerClickHandler
    {
        const float WeatherFade = 0.8f;

        static readonly Color LaneShade = new(0.05f, 0.04f, 0.07f);

        [Header("Lane")]
        [SerializeField] Image lane;
        [Tooltip("Shown while the player can choose this row.")]
        [SerializeField] UiMotion glow;
        [Tooltip("Units line up inside this area.")]
        [SerializeField] RectTransform cardArea;
        [Tooltip("How much of the kingdom's color shows in the lane.")]
        [SerializeField, Range(0f, 1f)] float laneTint = 0.4f;
        [SerializeField, Range(0f, 1f)] float laneOpacity = 0.8f;

        [Header("Score")]
        [SerializeField] ScoreCounter score;

        [Header("Weather")]
        [Tooltip("Covers the lane while weather lies over this row.")]
        [SerializeField] UiMotion weatherShade;
        [SerializeField] ParticleSystem weatherEffect;

        bool glowing;
        bool covered;

        public event Action<BoardRow> Clicked;

        public UiMotion Motion { get; private set; }
        public RectTransform CardArea => cardArea;
        public ScoreCounter Score => score;
        public bool Glowing => glowing;

        void Awake() => Motion = GetComponent<UiMotion>();

        void OnEnable() => GameSettings.Changed += UpdateWeatherEffect;

        void OnDisable() => GameSettings.Changed -= UpdateWeatherEffect;

        void Start()
        {
            glow.Snap(Vector2.zero, 1f, 0f);
            weatherShade.Snap(Vector2.zero, 1f, 0f);
        }

        public void Show(KingdomData kingdom)
        {
            Color color = Color.Lerp(LaneShade, kingdom.Primary, laneTint);
            color.a = laneOpacity;
            lane.color = color;
        }

        public void SetGlow(bool shown)
        {
            if (glowing == shown)
                return;

            glowing = shown;
            glow.To(Vector2.zero, 1f, shown ? 1f : 0f, 0.2f);
        }

        public void SetWeather(bool shown)
        {
            if (covered == shown)
                return;

            covered = shown;
            weatherShade.To(Vector2.zero, 1f, shown ? 1f : 0f, WeatherFade);
            UpdateWeatherEffect();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
                Clicked?.Invoke(this);
        }

        void UpdateWeatherEffect()
        {
            if (covered && GameSettings.VisualEffects)
                weatherEffect.Play(true);
            else
                weatherEffect.Stop(true, GameSettings.VisualEffects
                    ? ParticleSystemStopBehavior.StopEmitting
                    : ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }
}

using System;
using UnityEngine;

namespace Vaelthorn.Game.UI
{
    public static class Ease
    {
        const float Overshoot = 1.1f;

        public static readonly Func<float, float> OutCubic = t => 1f - (1f - t) * (1f - t) * (1f - t);
        public static readonly Func<float, float> InCubic = t => t * t * t;
        public static readonly Func<float, float> InOut = t => t * t * (3f - 2f * t);
        public static readonly Func<float, float> Glide = t => t * t * t * (t * (6f * t - 15f) + 10f);
        public static readonly Func<float, float> OutBack = t =>
            1f + (Overshoot + 1f) * (t - 1f) * (t - 1f) * (t - 1f) + Overshoot * (t - 1f) * (t - 1f);
    }

    /// <summary>
    /// Moves, scales and fades one element relative to the position it was authored at.
    /// A new move always starts from the current pose, so any transition can be interrupted.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class UiMotion : MonoBehaviour
    {
        const float GrowthPerLift = 0.0028f;

        [Header("Time")]
        [Tooltip("For menus that have to move while the game is paused.")]
        [SerializeField] bool ignoreTimeScale;

        RectTransform rect;
        CanvasGroup group;
        Vector2 home;
        Func<float, float> ease;
        Vector2 fromPosition;
        Vector2 toPosition;
        float fromScale;
        float toScale;
        float fromAlpha;
        float toAlpha;
        float lift;
        float duration;
        float delay;
        float time;
        bool started;

        public bool Visible { get; private set; }
        public bool Moving => enabled;

        void Awake()
        {
            rect = (RectTransform)transform;
            group = GetComponent<CanvasGroup>();
            home = rect.anchoredPosition;
            enabled = false;
        }

        public void Snap(Vector2 offset, float scale, float alpha)
        {
            enabled = false;
            SetInteractive(alpha);
            Apply(home + offset, scale, alpha);
        }

        public void To(Vector2 offset, float scale, float alpha, float duration, float delay = 0f,
            Func<float, float> ease = null)
        {
            SetInteractive(alpha);
            toPosition = home + offset;
            toScale = scale;
            toAlpha = alpha;
            this.duration = duration;
            this.delay = delay;
            this.ease = ease ?? Ease.OutCubic;
            lift = 0f;
            time = 0f;
            started = false;
            enabled = true;
        }

        public void Glide(Vector2 offset, float scale, float alpha, float duration, float delay, float lift)
        {
            To(offset, scale, alpha, duration, delay, Ease.Glide);
            this.lift = lift;
        }

        void Update()
        {
            float step = ignoreTimeScale ? Time.unscaledDeltaTime : Time.deltaTime;
            if (delay > 0f)
            {
                delay -= step;
                return;
            }

            if (!started)
                StartFromCurrentPose();

            time += step;
            if (time >= duration)
            {
                Apply(toPosition, toScale, toAlpha);
                enabled = false;
                return;
            }

            float t = time / duration;
            float eased = ease(t);
            float height = lift * 4f * eased * (1f - eased);
            Apply(Vector2.LerpUnclamped(fromPosition, toPosition, eased) + new Vector2(0f, height),
                Mathf.LerpUnclamped(fromScale, toScale, eased) + height * GrowthPerLift,
                Mathf.Lerp(fromAlpha, toAlpha, Ease.OutCubic(t)));
        }

        void StartFromCurrentPose()
        {
            started = true;
            fromPosition = rect.anchoredPosition;
            fromScale = rect.localScale.x;
            fromAlpha = group.alpha;
        }

        void Apply(Vector2 position, float scale, float alpha)
        {
            rect.anchoredPosition = position;
            rect.localScale = new Vector3(scale, scale, 1f);
            group.alpha = alpha;
        }

        void SetInteractive(float targetAlpha)
        {
            Visible = targetAlpha > 0f;
            group.interactable = Visible;
            group.blocksRaycasts = Visible;
        }
    }
}

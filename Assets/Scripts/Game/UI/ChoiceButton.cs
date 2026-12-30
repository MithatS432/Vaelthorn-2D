using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Vaelthorn.Game.UI
{
    [RequireComponent(typeof(Button), typeof(UiMotion))]
    public sealed class ChoiceButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        const float GlowSpeed = 6f;
        const float HoverScale = 0.04f;
        const float SwingStiffness = 70f;
        const float SwingDamping = 4.5f;
        const float MaxSpringStep = 1f / 30f;

        static readonly Color DimmedTint = new(0.42f, 0.42f, 0.48f);

        [Header("Parts")]
        [Tooltip("Swings and grows. Separate from the root, so the clickable area stays still.")]
        [SerializeField] RectTransform visual;
        [SerializeField] Image art;
        [SerializeField] CanvasGroup highlight;
        [SerializeField] TMP_Text label;

        [Header("Feel")]
        [Tooltip("Degrees per second added when the mouse enters. Zero for rigid options.")]
        [SerializeField] float hoverSwing;

        bool picked;
        float glow;
        float angle;
        float angularVelocity;

        public event Action<ChoiceButton> HoverChanged;
        public event Action<ChoiceButton> Chosen;

        public UiMotion Motion { get; private set; }
        public bool Hovered { get; private set; }

        void Awake()
        {
            Motion = GetComponent<UiMotion>();
            GetComponent<Button>().onClick.AddListener(() => Chosen?.Invoke(this));
            highlight.alpha = 0f;
        }

        public void Bind(Sprite sprite, string text, Color textColor)
        {
            art.sprite = sprite;
            label.text = text;
            label.color = textColor;
        }

        public void SetPicked(bool isPicked, bool dimmed)
        {
            picked = isPicked;
            art.CrossFadeColor(dimmed ? DimmedTint : Color.white, 0.25f, false, false);
        }

        public void Swing(float degreesPerSecond) => angularVelocity += degreesPerSecond;

        public void OnPointerEnter(PointerEventData eventData)
        {
            Hovered = true;
            Swing(hoverSwing);
            HoverChanged?.Invoke(this);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            Hovered = false;
            HoverChanged?.Invoke(this);
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, MaxSpringStep);

            glow = Mathf.MoveTowards(glow, Hovered || picked ? 1f : 0f, dt * GlowSpeed);
            float eased = Ease.InOut(glow);
            highlight.alpha = eased;

            angularVelocity -= (SwingStiffness * angle + SwingDamping * angularVelocity) * dt;
            angle += angularVelocity * dt;

            float scale = 1f + HoverScale * eased;
            visual.localScale = new Vector3(scale, scale, 1f);
            visual.localRotation = Quaternion.Euler(0f, 0f, angle);
        }
    }
}

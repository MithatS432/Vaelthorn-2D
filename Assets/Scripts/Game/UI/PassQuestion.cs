using System;
using UnityEngine;
using UnityEngine.UI;

namespace Vaelthorn.Game.UI
{
    [RequireComponent(typeof(UiMotion))]
    public sealed class PassQuestion : MonoBehaviour
    {
        const float FadeTime = 0.2f;

        static readonly Vector2 ClosedOffset = new(0f, 24f);

        [Header("Answers")]
        [SerializeField] Button yesButton;
        [SerializeField] Button noButton;

        UiMotion motion;

        public event Action<bool> Answered;

        public bool IsOpen { get; private set; }

        void Awake() => motion = GetComponent<UiMotion>();

        void Start()
        {
            yesButton.onClick.AddListener(() => Answer(true));
            noButton.onClick.AddListener(() => Answer(false));
            motion.Snap(ClosedOffset, 1f, 0f);
        }

        public void Open()
        {
            IsOpen = true;
            motion.To(Vector2.zero, 1f, 1f, FadeTime);
        }

        void Answer(bool pass)
        {
            if (!IsOpen)
                return;

            IsOpen = false;
            motion.To(ClosedOffset, 1f, 0f, FadeTime);
            Answered?.Invoke(pass);
        }
    }
}

using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Vaelthorn.Game.UI
{
    public sealed class Tutorial : MonoBehaviour, IPointerClickHandler
    {
        const string SeenKey = "tutorial.seen";

        static readonly Vector2 TextEntry = new(0f, -18f);

        [Serializable]
        struct Step
        {
            public string title;
            [TextArea(2, 5)] public string text;
            [Tooltip("Lit area of this step.")]
            public RectTransform focus;
            [Tooltip("Middle of the text window, from the middle of the screen.")]
            public Vector2 windowPosition;
        }

        [Header("Steps")]
        [SerializeField] Step[] steps;

        [Header("Parts")]
        [SerializeField] UiMotion screen;
        [SerializeField] SpotlightGraphic spotlight;
        [SerializeField] UiMotion window;
        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text text;
        [SerializeField] TMP_Text progress;
        [SerializeField] Button skipButton;

        [Header("Sound")]
        [SerializeField] AudioSource sound;
        [SerializeField] AudioClip nextSound;

        int current;

        public static bool Seen => PlayerPrefs.GetInt(SeenKey, 0) != 0;

        void Start()
        {
            skipButton.onClick.AddListener(Skip);
            current = steps.Length;
            screen.Snap(Vector2.zero, 1f, 0f);
        }

        public IEnumerator Run()
        {
            screen.To(Vector2.zero, 1f, 1f, 0.4f);
            Show(0);
            while (current < steps.Length)
                yield return null;

            PlayerPrefs.SetInt(SeenKey, 1);
            PlayerPrefs.Save();
            screen.To(Vector2.zero, 1f, 0f, 0.3f);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (current >= steps.Length || eventData.button != PointerEventData.InputButton.Left)
                return;

            sound.PlayOneShot(nextSound);
            Show(current + 1);
        }

        void Skip()
        {
            sound.PlayOneShot(nextSound);
            current = steps.Length;
        }

        void Show(int index)
        {
            current = index;
            if (index >= steps.Length)
                return;

            Step step = steps[index];
            title.text = step.title;
            text.text = step.text;
            progress.SetText("{0} / {1}", index + 1, steps.Length);
            spotlight.Focus(step.focus);
            window.Snap(step.windowPosition + TextEntry, 1f, 0f);
            window.To(step.windowPosition, 1f, 1f, 0.35f, 0.1f);
        }

        [ContextMenu("Show Tutorial Again")]
        void Forget() => PlayerPrefs.DeleteKey(SeenKey);
    }
}

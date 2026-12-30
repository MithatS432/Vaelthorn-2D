using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using Vaelthorn.Rules;

namespace Vaelthorn.Game.UI
{
    [RequireComponent(typeof(UiMotion))]
    public sealed class DiscardView : MonoBehaviour
    {
        const float FadeTime = 0.25f;
        const float CardStagger = 0.02f;

        static readonly Vector2 CardEntry = new(0f, -30f);

        [Header("Parts")]
        [SerializeField] TMP_Text title;
        [SerializeField] CardView cardPrefab;
        [SerializeField] RectTransform grid;
        [SerializeField] CardFocus focus;

        [Header("Layout")]
        [SerializeField, Min(1)] int columns = 10;
        [SerializeField] Vector2 cellSize = new(146f, 214f);
        [SerializeField] float cardScale = 1.2f;

        [Header("Sound")]
        [SerializeField] AudioSource sound;
        [SerializeField] AudioClip openSound;
        [SerializeField] AudioClip closeSound;

        readonly List<CardView> views = new(DeckBuilder.DeckSize);
        IReadOnlyList<Card> cards;
        CardTable table;
        UiMotion motion;

        public bool IsOpen { get; private set; }

        void Awake() => motion = GetComponent<UiMotion>();

        void Start() => motion.Snap(Vector2.zero, 1f, 0f);

        void Update()
        {
            Mouse mouse = Mouse.current;
            if (IsOpen && !focus.IsOpen && Time.timeScale > 0f && mouse != null && mouse.rightButton.wasPressedThisFrame)
                Close();
        }

        public void Open(string heading, IReadOnlyList<Card> pile, CardTable source)
        {
            table = source;
            IsOpen = true;
            cards = pile;
            title.text = heading;
            while (views.Count < pile.Count)
                AddView();

            for (int i = 0; i < views.Count; i++)
            {
                if (i >= pile.Count)
                {
                    views[i].Motion.Snap(Vector2.zero, cardScale, 0f);
                    continue;
                }

                Vector2 place = Place(i, pile.Count);
                views[i].Show(pile[i], table.Face(pile[i]));
                views[i].Motion.Snap(place + CardEntry, cardScale, 0f);
                views[i].Motion.To(place, cardScale, 1f, FadeTime, i * CardStagger);
            }

            sound.PlayOneShot(openSound);
            motion.To(Vector2.zero, 1f, 1f, FadeTime);
        }

        void Close()
        {
            IsOpen = false;
            sound.PlayOneShot(closeSound);
            motion.To(Vector2.zero, 1f, 0f, FadeTime);
        }

        void AddView()
        {
            int index = views.Count;
            CardView view = Instantiate(cardPrefab, grid);
            view.HoverChanged += (_, hovered) => view.SetLifted(hovered);
            view.Clicked += _ => focus.Open(cards[index], table.Face(cards[index]));
            views.Add(view);
        }

        Vector2 Place(int index, int count)
        {
            int row = index / columns;
            int rows = (count + columns - 1) / columns;
            int inRow = Mathf.Min(columns, count - row * columns);
            float x = (index % columns - (inRow - 1) * 0.5f) * cellSize.x;
            float y = ((rows - 1) * 0.5f - row) * cellSize.y;
            return new Vector2(x, y);
        }
    }
}

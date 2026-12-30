using System;
using System.Collections.Generic;
using UnityEngine;
using Vaelthorn.Rules;

namespace Vaelthorn.Game.UI
{
    public sealed class CardTable : MonoBehaviour
    {
        const int CardCount = DeckBuilder.DeckSize * 2;
        const float HandScale = 0.95f;
        const float BoardScale = 0.7f;
        const float WeatherScale = 0.52f;
        const float CardGap = 6f;
        public const float PlayTime = 1.1f;
        public const float StageTime = 0.7f;

        const float DrawTime = 0.75f;
        const float DiscardTime = 0.85f;
        const float ShiftTime = 0.45f;
        const float DrawStagger = 0.12f;
        const float DiscardStagger = 0.04f;
        const float PlayLift = 70f;
        const float StageScale = 3f;
        const float DrawLift = 26f;

        enum Zone { None, Deck, Hand, Board, Weather, Discard }

        struct Slot
        {
            public Zone zone;
            public BoardRow row;
            public Vector2 position;
            public bool shown;
        }

        [Header("Parts")]
        [SerializeField] CardView cardPrefab;
        [SerializeField] BoardSide player;
        [SerializeField] BoardSide rival;
        [Tooltip("Where lasting weather lies. In the order of the rows: melee, ranged, siege.")]
        [SerializeField] RectTransform[] weatherSpots;
        [Tooltip("Weather that strikes once is played here, over the board.")]
        [SerializeField] RectTransform stage;

        readonly CardView[] views = new CardView[CardCount];
        readonly Slot[] slots = new Slot[CardCount];
        readonly Card[] cards = new Card[CardCount];
        CardFace[] faces;
        Match match;
        Card placed;
        float cardWidth;
        float settledAt;
        int flights;

        public event Action<Card> Clicked;
        public event Action<Card, bool> HoverChanged;
        public event Action<Side> DiscardOpened;

        public bool Settled => Time.time >= settledAt;

        void Awake()
        {
            cardWidth = ((RectTransform)cardPrefab.transform).rect.width;

            for (int i = 0; i < CardCount; i++)
            {
                int id = i;
                CardView view = Instantiate(cardPrefab, transform);
                view.Motion.Snap(Vector2.zero, BoardScale, 0f);
                view.Clicked += _ => Clicked?.Invoke(cards[id]);
                view.RightClicked += _ => OnRightClicked(id);
                view.HoverChanged += (_, hovered) => HoverChanged?.Invoke(cards[id], hovered);
                views[i] = view;
            }
        }

        public void Show(Match shownMatch, CardFace[] shownFaces)
        {
            match = shownMatch;
            faces = shownFaces;
            Bind(match[Side.Player].Deck);
            Bind(match[Side.Player].Hand);
            Bind(match[Side.Rival].Deck);
            Bind(match[Side.Rival].Hand);
        }

        public void Clear()
        {
            ClearMarks();
            for (int i = 0; i < CardCount; i++)
            {
                if (slots[i].shown)
                    views[i].Motion.To(slots[i].position, BoardScale, 0f, ShiftTime);
                slots[i] = default;
            }
        }

        public void Refresh()
        {
            flights = 0;
            settledAt = 0f;
            Arrange(match[Side.Player], player, showHand: true);
            Arrange(match[Side.Rival], rival, showHand: false);
            ArrangeWeather();
        }

        /// <summary>Moves only the played unit. What it changes on the field shows with the next refresh.</summary>
        public void Place(Card card)
        {
            Side side = card.Kind == CardKind.Spy ? card.Owner.Other() : card.Owner;
            BoardRow row = (side == Side.Player ? player : rival).RowOf(card.Row);

            placed = card;
            Spread(match[Side.Player].Hand, Zone.Hand, null, player.HandSpot, HandScale);
            Spread(match[side].Units(card.Row), Zone.Board, row, row.CardArea, BoardScale);
            placed = null;
        }

        public CardFace Face(Card card) => faces[card.Id];

        public CardView ViewOf(Card card) => views[card.Id];

        public bool InHand(Card card) => slots[card.Id].zone == Zone.Hand && slots[card.Id].shown;

        public Vector3 PositionOf(Card card) => transform.TransformPoint(slots[card.Id].position);

        public BoardRow RowUnder(Card card) => slots[card.Id].row;

        public void Discard(Card card)
        {
            BoardSide board = card.Owner == Side.Player ? player : rival;
            flights = 0;
            Put(card, Zone.Discard, null, Point(board.DiscardSpot), BoardScale, true);
        }

        public void Stage(Card card)
        {
            views[card.Id].transform.SetAsLastSibling();
            views[card.Id].Motion.To(Point(stage), StageScale, 1f, StageTime);
        }

        public void SetLifted(Card card, bool lifted) => views[card.Id].SetLifted(lifted);

        public void SetGlow(Card card, bool glowing) => views[card.Id].SetGlow(glowing);

        public void MarkPair(Card card, bool glowing)
        {
            for (int i = 0; i < CardCount; i++)
                if (cards[i] == card || cards[i].Paired && cards[i].IsPartnerOf(card))
                    views[i].SetGlow(glowing);
        }

        public void MarkAffected(Side side)
        {
            for (int i = 0; i < CardCount; i++)
                views[i].SetGlow(match.IsAffected(side, cards[i]));
        }

        public void MarkDecoyTargets(Side side)
        {
            for (int i = 0; i < CardCount; i++)
                views[i].SetGlow(match.IsDecoyTarget(side, cards[i]));
        }

        public void ClearMarks()
        {
            for (int i = 0; i < CardCount; i++)
            {
                views[i].SetGlow(false);
                views[i].SetLifted(false);
            }
        }

        void OnRightClicked(int id)
        {
            if (slots[id].zone == Zone.Discard)
                DiscardOpened?.Invoke(cards[id].Owner);
        }

        void Bind(IReadOnlyList<Card> dealt)
        {
            for (int i = 0; i < dealt.Count; i++)
            {
                Card card = dealt[i];
                cards[card.Id] = card;
                slots[card.Id] = default;
                views[card.Id].Show(card, faces[card.Id]);
            }
        }

        void Arrange(MatchSide state, BoardSide board, bool showHand)
        {
            Vector2 deck = Point(board.DeckSpot);
            for (int i = 0; i < state.Deck.Count; i++)
                Put(state.Deck[i], Zone.Deck, null, deck, BoardScale, false);

            if (showHand)
                Spread(state.Hand, Zone.Hand, null, board.HandSpot, HandScale);
            else
                for (int i = 0; i < state.Hand.Count; i++)
                    Put(state.Hand[i], Zone.Hand, null, Point(board.HandSpot), BoardScale, false);

            for (int r = 0; r < MatchSide.RowCount; r++)
            {
                BoardRow row = board.RowOf((Row)r);
                Spread(state.Units((Row)r), Zone.Board, row, row.CardArea, BoardScale);
            }

            Vector2 discard = Point(board.DiscardSpot);
            for (int i = 0; i < state.Discard.Count; i++)
                Put(state.Discard[i], Zone.Discard, null, discard, BoardScale, i == state.Discard.Count - 1);
        }

        void ArrangeWeather()
        {
            for (int r = 0; r < MatchSide.RowCount; r++)
                if (match.WeatherCard((Row)r) is Card card)
                    Put(card, Zone.Weather, null, Point(weatherSpots[r]), WeatherScale, true);
        }

        void Spread(IReadOnlyList<Card> line, Zone zone, BoardRow row, RectTransform area, float scale)
        {
            Vector2 center = Point(area);
            float spacing = Spacing(line.Count, area.rect.width, cardWidth * scale);
            for (int i = 0; i < line.Count; i++)
            {
                float x = center.x + (i - (line.Count - 1) * 0.5f) * spacing;
                Put(line[i], zone, row, new Vector2(x, center.y), scale, true);
            }
        }

        static float Spacing(int count, float width, float card) =>
            count < 2 ? 0f : Mathf.Min(card + CardGap, (width - card) / (count - 1));

        void Put(Card card, Zone zone, BoardRow row, Vector2 position, float scale, bool shown)
        {
            Slot old = slots[card.Id];
            CardView view = views[card.Id];
            if (placed == null)
                view.Refresh(card);
            else if (card != placed && old.zone != zone)
                return;

            if (old.zone == zone && old.row == row && old.position == position && old.shown == shown)
                return;

            slots[card.Id] = new Slot { zone = zone, row = row, position = position, shown = shown };
            float alpha = shown ? 1f : 0f;

            if (old.zone == Zone.None && zone == Zone.Deck)
            {
                view.Motion.Snap(position, scale, alpha);
                return;
            }

            if (old.zone == zone && old.row == row)
            {
                float wait = old.shown && !shown ? DiscardTime : 0f;
                view.Motion.To(position, scale, alpha, ShiftTime, wait, Ease.InOut);
                return;
            }

            if (!old.shown && !shown)
            {
                view.Motion.Snap(position, scale, 0f);
                return;
            }

            if (old.zone == Zone.None)
                view.Motion.Snap(position, scale, 0f);

            view.transform.SetAsLastSibling();
            Fly(view, position, scale, alpha, zone);
        }

        void Fly(CardView view, Vector2 position, float scale, float alpha, Zone zone)
        {
            bool played = zone is Zone.Board or Zone.Weather;
            float duration = played ? PlayTime : zone == Zone.Hand ? DrawTime : DiscardTime;
            float delay = played ? 0f : flights++ * (zone == Zone.Hand ? DrawStagger : DiscardStagger);

            view.Motion.Glide(position, scale, alpha, duration, delay, played ? PlayLift : DrawLift);
            settledAt = Mathf.Max(settledAt, Time.time + delay + duration);
        }

        Vector2 Point(RectTransform spot) => transform.InverseTransformPoint(spot.TransformPoint(spot.rect.center));
    }
}

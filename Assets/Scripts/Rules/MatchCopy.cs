using System;
using System.Collections.Generic;

namespace Vaelthorn.Rules
{
    /// <summary>A copy of a match that can be played on without touching the original. Reused, so it never allocates again.</summary>
    sealed class MatchCopy
    {
        Card[] twins = new Card[MatchSide.Capacity];

        public Match Match { get; }

        public MatchCopy(Match source, int seed) => Match = new Match(source, seed);

        public void Reset(Match source) => Match.CopyFrom(source, this);

        public Move Translate(Move move) => move.With(Find(move.Card), Find(move.Target));

        internal void Copy(List<Card> source, List<Card> copy)
        {
            copy.Clear();
            for (int i = 0; i < source.Count; i++)
                copy.Add(TwinOf(source[i]));
        }

        internal Card TwinOf(Card card)
        {
            if (card == null)
                return null;

            if (card.Id >= twins.Length)
                Array.Resize(ref twins, card.Id * 2);

            Card twin = twins[card.Id] ??= new Card(card);
            twin.CopyState(card);
            return twin;
        }

        Card Find(Card card) => card == null ? null : twins[card.Id];
    }
}

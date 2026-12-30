using System;

namespace Vaelthorn.Rules
{
    public enum MoveKind { Pass, PlayCard, UseAbility }

    public readonly struct Move : IEquatable<Move>
    {
        public MoveKind Kind { get; }
        public Card Card { get; }
        public Card Target { get; }
        public Row? Row { get; }

        Move(MoveKind kind, Card card, Row? row, Card target = null)
        {
            Kind = kind;
            Card = card;
            Row = row;
            Target = target;
        }

        public static Move Pass => default;
        public static Move Play(Card card, Card target = null) => new(MoveKind.PlayCard, card, card.Row, target);
        public static Move UseAbility => new(MoveKind.UseAbility, null, null);
        public static Move UseAbilityOn(Card unit) => new(MoveKind.UseAbility, unit, unit.Row);
        public static Move UseAbilityOn(Row row) => new(MoveKind.UseAbility, null, row);

        public bool Equals(Move other) =>
            Kind == other.Kind && Card == other.Card && Target == other.Target && Row == other.Row;

        internal Move With(Card card, Card target) => new(Kind, card, Row, target);
    }
}

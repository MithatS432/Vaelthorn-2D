using System.Collections.Generic;

namespace Vaelthorn.Rules
{
    public readonly struct Army
    {
        public IReadOnlyList<Card> Deck { get; }
        public KingAbility Ability { get; }
        public RoundTrait Victory { get; }
        public RoundTrait Defeat { get; }

        public Army(IReadOnlyList<Card> deck, KingAbility ability, RoundTrait victory, RoundTrait defeat)
        {
            Deck = deck;
            Ability = ability;
            Victory = victory;
            Defeat = defeat;
        }
    }
}

using System;
using System.Collections.Generic;

namespace Vaelthorn.Rules.Tests
{
    static class TestDecks
    {
        const int SideIdOffset = 100;
        const int AbilitiesPerKingdom = 3;
        const int HeroesPerKingdom = 4;
        const int Decoys = 3;
        const int CallingPower = 7;

        static readonly int[] SoldierPowers = { 3, 4, 4, 5, 5, 6, 6, 7 };
        static readonly int[] HeroPowers = { 8, 10, 12 };
        static readonly int[] SpyPowers = { 1, 2, 3 };
        static readonly int[] PairedPowers = { 4, 5 };

        static List<Card> Mixed(Side owner, int kingdom)
        {
            var cards = new List<Card>();
            for (int row = 0; row < MatchSide.RowCount; row++)
            {
                foreach (int power in SoldierPowers)
                {
                    int pair = Array.IndexOf(PairedPowers, power) + 1;
                    int number = (kingdom * MatchSide.RowCount + row) * PairedPowers.Length + pair;
                    bool calls = power == CallingPower && row != (int)Row.Ranged;
                    cards.Add(NewCard(cards.Count, CardKind.Soldier, (Row)row, power, owner, pair == 0 ? 0 : number,
                        callsSupport: calls));
                }
                HeroSkill skill = FirstSkillOf(kingdom) + row;
                cards.Add(NewCard(cards.Count, CardKind.Hero, (Row)row, HeroPowers[row], owner, skill: skill));
                cards.Add(NewCard(cards.Count, CardKind.Spy, (Row)row, SpyPowers[row], owner));
            }
            for (Weather weather = Weather.Blizzard; weather <= Weather.DawnSignal; weather++)
                cards.Add(new Card(IdOf(cards.Count, owner), weather, owner));
            for (int i = 0; i < Decoys; i++)
                cards.Add(NewCard(cards.Count, CardKind.Decoy, default, 0, owner));
            return cards;
        }

        public static Army Kingdom(Side owner, KingAbility ability)
        {
            int kingdom = (int)ability / AbilitiesPerKingdom;
            return new Army(Mixed(owner, kingdom), ability, (RoundTrait)(kingdom * 2), (RoundTrait)(kingdom * 2 + 1));
        }

        public static List<Card> Of(Side owner, Row row, (CardKind kind, int power)[] cards,
            HeroSkill skill = HeroSkill.None, int pairedPower = 0, int callingPower = 0)
        {
            var deck = new List<Card>();
            foreach ((CardKind kind, int power) in cards)
                deck.Add(kind == CardKind.Weather
                    ? new Card(IdOf(deck.Count, owner), (Weather)power, owner)
                    : NewCard(deck.Count, kind, row, power, owner, power == pairedPower ? 1 : 0,
                        kind == CardKind.Hero ? skill : HeroSkill.None,
                        kind == CardKind.Soldier && power == callingPower));
            return deck;
        }

        public static Match PlayerStarts(Func<int, Match> create, int handPower = 0, CardKind? handKind = null)
        {
            for (int seed = 0; ; seed++)
            {
                Match match = create(seed);
                if (match.Active == Side.Player && (handPower == 0 || Holds(match, card => card.Power == handPower))
                    && (handKind == null || Holds(match, card => card.Kind == handKind)))
                    return match;
            }
        }

        static bool Holds(Match match, Func<Card, bool> wanted)
        {
            foreach (Card card in match[Side.Player].Hand)
                if (wanted(card))
                    return true;
            return false;
        }

        static HeroSkill FirstSkillOf(int kingdom) => (HeroSkill)(kingdom * HeroesPerKingdom + 1);

        static Card NewCard(int index, CardKind kind, Row row, int power, Side owner, int pair = 0,
            HeroSkill skill = HeroSkill.None, bool callsSupport = false) =>
            new(IdOf(index, owner), kind, row, power, owner, pair, skill, callsSupport);

        static int IdOf(int index, Side owner) => index + (owner == Side.Rival ? SideIdOffset : 0);
    }
}
